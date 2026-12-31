using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Models.Navegacion;
namespace Sigav.Services.TalentoHumano;
public partial class AdministracionThService
{
 private async Task Validar(object x)
 {
  var errores=new List<ValidationResult>();if(!Validator.TryValidateObject(x,new ValidationContext(x),errores,true))throw new ReglaThException(string.Join(" ",errores.Select(e=>e.ErrorMessage)));
  foreach(var p in Propiedades(x))
  {
   var valor=p.PropertyInfo!.GetValue(x);var t=Nullable.GetUnderlyingType(p.ClrType)??p.ClrType;
   if(valor!=null&&t.IsEnum&&!Enum.IsDefined(t,valor))throw new ReglaThException("Selecciona un valor válido para "+Etiqueta(p.Name)+".");
   if(valor is DateOnly fecha&&(fecha.Year<1900||fecha.Year>2200)||valor is DateTimeOffset instante&&(instante.Year<1900||instante.Year>2200))throw new ReglaThException("Revisa la fecha de "+Etiqueta(p.Name)+".");
   if(valor is decimal n&&(n<0||n>999999999999m||decimal.Round(n,2)!=n))throw new ReglaThException("Revisa "+Etiqueta(p.Name)+": usa valores no negativos con hasta dos decimales.");
  }
  foreach(var fk in Meta(x.GetType()).GetForeignKeys())
  {
   var valores=fk.Properties.Select(p=>p.PropertyInfo!.GetValue(x)).ToList();if(valores.All(v=>v==null))continue;
   if(valores.Any(v=>v==null)){if(fk.IsRequired)throw new ReglaThException("Completa la asociación "+Etiqueta(fk.Properties.First().Name)+".");continue;}
   var condiciones=fk.PrincipalKey.Properties.Select((p,i)=>new{p.Name,Valor=valores[i]}).ToDictionary(p=>p.Name,p=>p.Valor);
   if((await Consultar(fk.PrincipalEntityType.ClrType,condiciones,limite:1)).Count==0)throw new ReglaThException("La asociación "+Etiqueta(fk.Properties.First().Name)+" no existe.");
  }
  switch(x)
  {
   case ThEmpleado e:
    if(e.FechaNacimiento>RelojTh.Hoy||e.FechaNacimiento>e.FechaIngreso)throw new ReglaThException("Revisa las fechas de nacimiento e ingreso.");
    if(e.UsuarioId.HasValue&&(!await db.Usuarios.AnyAsync(u=>u.idCliente==e.UsuarioId&&u.estado&&u.Rol.estado&&u.idTipoIdentificacion==e.TipoIdentificacionId&&u.numeroIdentificacion==e.NumeroIdentificacion)||await db.ThEmpleados.AnyAsync(o=>o.Id!=e.Id&&o.UsuarioId==e.UsuarioId)))throw new ReglaThException("La cuenta debe corresponder a la misma identificación y no estar vinculada a otro colaborador. Puedes vincularla más adelante.");
    if(await db.ThEmpleados.AnyAsync(o=>o.Id!=e.Id&&o.TipoIdentificacionId==e.TipoIdentificacionId&&o.NumeroIdentificacion==e.NumeroIdentificacion))throw new ReglaThException("Ya existe un colaborador con esta identificación.");break;
   case ThContrato c:
    if(c.Fin<c.Inicio||c.Tipo==TipoContrato.Fijo&&c.Fin==null)throw new ReglaThException("Revisa las fechas; el contrato fijo requiere fecha final.");
    if(c.Estado==EstadoContrato.Activo&&await db.ThContratos.AnyAsync(o=>o.Id!=c.Id&&o.EmpleadoId==c.EmpleadoId&&o.Estado==EstadoContrato.Activo&&(c.Fin==null||o.Inicio<=c.Fin)&&(o.Fin==null||o.Fin>=c.Inicio)))throw new ReglaThException("El contrato se superpone con otro contrato activo del colaborador.");break;
   case ThVencimiento v:if(v.Tipo==TipoVencimiento.CursoNormativo&&v.EmpleadoId==null)throw new ReglaThException("El curso normativo requiere un colaborador.");break;
   case ThDocumento d:if(d.EmpleadoId.HasValue==d.CandidatoId.HasValue)throw new ReglaThException("El documento debe pertenecer a un colaborador o candidato, exclusivamente.");break;
   case ThSolicitudDocumento s:
    if(s.Estado is not "Pendiente" and not "Atendida" and not "Rechazada" and not "Anulada")throw new ReglaThException("Estado de solicitud inválido.");
    if(s.DocumentoId.HasValue&&!await db.ThDocumentos.AnyAsync(d=>d.Id==s.DocumentoId&&d.EmpleadoId==s.EmpleadoId))throw new ReglaThException("El documento de respuesta debe pertenecer al colaborador de la solicitud.");
    if(await db.ThCertificados.AnyAsync(c=>c.SolicitudId==s.Id&&c.EmpleadoId!=s.EmpleadoId))throw new ReglaThException("La solicitud tiene certificados de otro colaborador. Corrige primero sus asociaciones.");break;
   case ThAusencia a:
    if(a.Fin<=a.Inicio||a.Horas<=0||a.Horas>10000||a.Horas>(decimal)(a.Fin-a.Inicio).TotalHours)throw new ReglaThException("Revisa la duración y las horas de la novedad.");
    if(a.Estado!=EstadoNovedad.Anulada&&await db.ThAusencias.AnyAsync(o=>o.Id!=a.Id&&o.EmpleadoId==a.EmpleadoId&&o.Estado!=EstadoNovedad.Anulada&&o.Inicio<a.Fin&&o.Fin>a.Inicio))throw new ReglaThException("La novedad se superpone con otro registro.");break;
   case ThTurno t:
    if(t.Fin<=t.Inicio||(t.Fin-t.Inicio).TotalHours>36||t.DescansoMinutos<0||t.DescansoMinutos>=(t.Fin-t.Inicio).TotalMinutes)throw new ReglaThException("Revisa las fechas y el descanso del turno.");
    if(!t.Anulado&&await db.ThTurnos.AnyAsync(o=>o.Id!=t.Id&&o.EmpleadoId==t.EmpleadoId&&!o.Anulado&&o.Inicio<t.Fin&&o.Fin>t.Inicio))throw new ReglaThException("El turno se superpone con otro del colaborador.");break;
   case ThVacacion v:
    if(v.CausacionFin<v.CausacionInicio||v.Fin<v.Inicio||v.Reintegro<=v.Fin||v.Fin.DayNumber-v.Inicio.DayNumber>800)throw new ReglaThException("Revisa causación, descanso y reintegro.");
    v.DiasHabiles=CalculoVacaciones.Dias(v.Inicio,v.Fin,v.SabadoLaboral);if(v.DiasHabiles==0)throw new ReglaThException("Esas fechas no tienen días hábiles. Revisa el descanso.");
    if(v.Estado!=EstadoNovedad.Anulada&&await db.ThVacaciones.AnyAsync(o=>o.Id!=v.Id&&o.EmpleadoId==v.EmpleadoId&&o.Estado!=EstadoNovedad.Anulada&&o.Inicio<=v.Fin&&o.Fin>=v.Inicio))throw new ReglaThException("Las vacaciones se superponen con otro período.");break;
   case ThPrestamo p:
    if(decimal.Round(p.MontoTotal,0)!=p.MontoTotal||decimal.Round(p.ValorCuota,0)!=p.ValorCuota)throw new ReglaThException("Los préstamos se registran en pesos, sin centavos.");
    var abonado=await db.ThAbonosPrestamo.Where(a=>a.PrestamoId==p.Id&&!a.Anulado).SumAsync(a=>(decimal?)a.Valor)??0;
    if(abonado>p.MontoTotal||abonado>0&&p.Estado!=EstadoNovedad.Aprobada)throw new ReglaThException("El monto no puede ser menor a los abonos ni se puede anular una obligación con abonos vigentes.");
    if(await db.ThAbonosPrestamo.AnyAsync(a=>a.PrestamoId==p.Id&&!a.Anulado&&a.FechaPago<p.InicioDescuento))throw new ReglaThException("El inicio del descuento no puede ser posterior a sus abonos.");break;
   case ThAbonoPrestamo a:
    if(a.DeNomina)throw new ReglaThException("Este abono viene de Nómina y se corrige allá.");if(decimal.Round(a.Valor,0)!=a.Valor)throw new ReglaThException("Los abonos se registran en pesos, sin centavos.");
    var prestamo=await db.ThPrestamos.SingleAsync(p=>p.Id==a.PrestamoId);var otros=await db.ThAbonosPrestamo.Where(o=>o.Id!=a.Id&&o.PrestamoId==a.PrestamoId&&!o.Anulado).SumAsync(o=>(decimal?)o.Valor)??0;
    if(a.FechaPago>RelojTh.Hoy||a.FechaPago<prestamo.InicioDescuento||!a.Anulado&&(prestamo.Estado!=EstadoNovedad.Aprobada||otros+a.Valor>prestamo.MontoTotal))throw new ReglaThException("Revisa fecha, estado del préstamo y saldo disponible.");break;
   case ThCertificado c:if(c.SolicitudId.HasValue&&!await db.ThSolicitudes.AnyAsync(s=>s.Id==c.SolicitudId&&s.EmpleadoId==c.EmpleadoId))throw new ReglaThException("La solicitud debe pertenecer al colaborador del certificado.");break;
   case ThEvaluacion e:
    if(e.Fin<e.Inicio||e.Estado!=EstadoProceso.Borrador&&!await db.ThPreguntas.AnyAsync(p=>p.EvaluacionId==e.Id))throw new ReglaThException("Revisa fechas y preguntas de la evaluación.");break;
   case ThPregunta p:if(p.Orden<1)throw new ReglaThException("El orden debe ser mayor que cero.");if(await db.ThRespuestas.AnyAsync(r=>r.PreguntaId==p.Id&&r.Asignacion.EvaluacionId!=p.EvaluacionId))throw new ReglaThException("La pregunta tiene respuestas de otra evaluación.");break;
   case ThAsignacionEvaluacion a:
    if(db.Entry(a).Property(p=>p.Completada).OriginalValue!=null&&a.Completada==null&&await db.ThRespuestas.AnyAsync(r=>r.AsignacionId==a.Id))throw new ReglaThException("Para reabrir una evaluación, elimina primero sus respuestas registradas desde la administración.");
    if(await db.ThRespuestas.AnyAsync(r=>r.AsignacionId==a.Id&&r.Pregunta.EvaluacionId!=a.EvaluacionId))throw new ReglaThException("Las respuestas deben corresponder a la evaluación asignada.");break;
   case ThRespuestaEvaluacion r:
    if(r.Puntaje is <1 or >5||!await db.ThAsignacionesEvaluacion.AnyAsync(a=>a.Id==r.AsignacionId&&db.ThPreguntas.Any(p=>p.Id==r.PreguntaId&&p.EvaluacionId==a.EvaluacionId)))throw new ReglaThException("La respuesta debe corresponder a una pregunta de la evaluación y tener puntaje de 1 a 5.");break;
   case ThPasoInduccion p:
    if(!string.IsNullOrWhiteSpace(p.Pregunta)&&string.IsNullOrWhiteSpace(p.RespuestaHash))throw new ReglaThException("Registra la respuesta de verificación para la pregunta del paso.");
    if(p.Orden<1||p.RecursoUrl!=null&&(!Uri.TryCreate(p.RecursoUrl,UriKind.Absolute,out var enlace)||enlace.Scheme is not "https" and not "http"))throw new ReglaThException("Revisa el orden y la dirección del recurso.");
    if(await db.ThProgresos.AnyAsync(a=>a.PasoId==p.Id&&a.Asignacion.RutaId!=p.RutaId))throw new ReglaThException("El paso tiene avances de participantes de otra ruta.");break;
   case ThAsignacionInduccion a:if(await db.ThProgresos.AnyAsync(p=>p.AsignacionId==a.Id&&p.Paso.RutaId!=a.RutaId))throw new ReglaThException("Los avances deben pertenecer a la ruta asignada.");break;
   case ThProgresoInduccion p:if(!await db.ThAsignacionesInduccion.AnyAsync(a=>a.Id==p.AsignacionId&&db.ThPasos.Any(s=>s.Id==p.PasoId&&s.RutaId==a.RutaId)))throw new ReglaThException("El avance debe corresponder a un paso de la ruta asignada.");break;
   case ThEleccion e:
    if(e.Fin<e.Inicio||e.Estado!=EstadoProceso.Borrador&&await db.ThPostulaciones.CountAsync(p=>p.EleccionId==e.Id)<2)throw new ReglaThException("Revisa el período y los dos candidatos necesarios para publicar.");break;
   case ThVoto v:
    if(!await db.ThPostulaciones.AnyAsync(p=>p.Id==v.CandidatoId&&p.EleccionId==v.EleccionId))throw new ReglaThException("La postulación no pertenece a la elección.");
    if(await db.ThElecciones.AnyAsync(e=>e.Id==v.EleccionId&&!e.PermitirAutovoto)&&await db.ThPostulaciones.AnyAsync(p=>p.Id==v.CandidatoId&&p.EmpleadoId==v.VotanteId))throw new ReglaThException("La elección no admite autovoto.");break;
   case ThVacante v:if(v.Cierre<v.Apertura)throw new ReglaThException("Revisa las fechas de la vacante.");break;
  }
 }
}
