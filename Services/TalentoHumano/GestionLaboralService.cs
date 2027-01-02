using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using System.Text.Json;
namespace Sigav.Services.TalentoHumano;
public class GestionLaboralService(SigavSeguridadContext db,TalentoHumanoService th,NavegacionService nav)
{
 public async Task<FirmanteActual> FirmanteSesion()
 {
  var u=await db.Usuarios.AsNoTracking().SingleOrDefaultAsync(u=>u.idCliente==nav.UsuarioId&&u.estado)??throw new ReglaThException("La sesión del firmante no está disponible.");
  var e=await db.ThEmpleados.AsNoTracking().Include(e=>e.Cargo).SingleOrDefaultAsync(e=>e.UsuarioId==u.idCliente);
  var cargo=e?.Cargo is {Activo:true}?e.Cargo:null;
  var nombre=!string.IsNullOrWhiteSpace(u.nombre)?u.nombre.Trim():e?.NombreCompleto??u.usuario;
  return new(nombre,cargo?.Id,cargo?.Nombre,e?.FirmaImagen??u.FirmaImagen,e?.FirmaImagen!=null?e.FirmaTipo:u.FirmaTipo);
 }
 private static void Fecha(DateOnly fecha){if(fecha.Year<1900||fecha.Year>2100)throw new ReglaThException("Registra fechas válidas entre 1900 y 2100.");}
 public async Task GuardarVacacion(ThVacacion x)
 {
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
  await PrepararVacacion(x);await db.SaveChangesAsync();await tx.CommitAsync();
 }
 /// <summary>Valida y agrega el período al contexto. Quien llama abre la transacción serializable y guarda.</summary>
 public async Task<ThVacacion> PrepararVacacion(ThVacacion x)
 {
  if(x.Observaciones?.Length>1000)throw new ReglaThException("Las observaciones admiten hasta 1000 caracteres.");
  await th.ExigirEmpleado(x.EmpleadoId);
  foreach(var f in new[]{x.CausacionInicio,x.CausacionFin,x.Inicio,x.Fin,x.Reintegro})Fecha(f);
  if(x.CausacionFin<x.CausacionInicio||x.Fin<x.Inicio||x.Reintegro<=x.Fin||x.Fin.DayNumber-x.Inicio.DayNumber>800)throw new ReglaThException("Revisa el período de causación, los días de disfrute y el reintegro posterior a la finalización.");
  x.DiasHabiles=CalculoVacaciones.Dias(x.Inicio,x.Fin,x.SabadoLaboral);// Lo que envíe el formulario es solo la vista previa.
  if(x.DiasHabiles==0)throw new ReglaThException("Esas fechas no tienen días hábiles. Revisa el descanso.");
  if(await db.ThVacaciones.AnyAsync(v=>v.EmpleadoId==x.EmpleadoId&&v.Estado!=EstadoNovedad.Anulada&&v.Inicio<=x.Fin&&v.Fin>=x.Inicio))throw new ReglaThException("El colaborador ya tiene vacaciones registradas que se superponen con estas fechas.");
  var v=new ThVacacion{EmpleadoId=x.EmpleadoId,CausacionInicio=x.CausacionInicio,CausacionFin=x.CausacionFin,Inicio=x.Inicio,Fin=x.Fin,Reintegro=x.Reintegro,DiasHabiles=x.DiasHabiles,SabadoLaboral=x.SabadoLaboral,Observaciones=x.Observaciones,RegistradoPorId=nav.UsuarioId,Fecha=RelojTh.Ahora};
  db.ThVacaciones.Add(v);return v;
 }
 /// <summary>Período propuesto al abrir el formulario: 15 días hábiles, los de un año de servicio.</summary>
 public async Task<ThVacacion> Proponer(ThVacacion x)
 {
  var sabado=x.SabadoLaboral=(await nav.ParametrosAsync()).SabadoHabilVacaciones=="S";x.DiasHabiles=15;x.Fin=CalculoVacaciones.Fin(x.Inicio,15,sabado);x.Reintegro=CalculoVacaciones.Reintegro(x.Fin,sabado);return x;
 }
 /// <summary>Turnos que ya estaban programados en los días de descanso.</summary>
 public async Task<int> TurnosEnVacacion(int id)
 {
  var v=await db.ThVacaciones.AsNoTracking().SingleOrDefaultAsync(v=>v.Id==id);if(v==null)return 0;var desde=RelojTh.Inicio(v.Inicio);var hasta=RelojTh.Inicio(v.Fin.AddDays(1));
  return await db.ThTurnos.CountAsync(t=>t.EmpleadoId==v.EmpleadoId&&!t.Anulado&&t.Inicio<hasta&&t.Fin>desde);
 }
 public async Task EstadoVacacion(int id,string version,bool aprobar)
 {
  await using var tx=db.Database.CurrentTransaction==null?await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable):null;
  await Sigav.Services.Tickets.ControlDependenciasTicket.Bloquear(db);
  var v=await db.ThVacaciones.SingleOrDefaultAsync(v=>v.Id==id)??throw new ReglaThException("Período no encontrado.");th.Version(v,version);
  if(aprobar){if(v.Estado!=EstadoNovedad.Pendiente)throw new ReglaThException("El período ya fue procesado.");await th.ExigirEmpleado(v.EmpleadoId);v.Estado=EstadoNovedad.Aprobada;}
  else{if(v.Estado==EstadoNovedad.Anulada)throw new ReglaThException("El período ya está anulado.");v.Estado=EstadoNovedad.Anulada;}
  await Sigav.Services.Tickets.SincronizacionGestion.DesdeLaboral(db,null,id,aprobar,nav.UsuarioId);
  await db.SaveChangesAsync();if(tx!=null)await tx.CommitAsync();
 }
 public async Task GuardarPrestamo(ThPrestamo x)
 {
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
  await th.ExigirEmpleado(x.EmpleadoId);Fecha(x.InicioDescuento);
  if(!Enum.IsDefined(x.Tipo)||x.MontoTotal<=0||x.ValorCuota<=0||x.ValorCuota>x.MontoTotal||x.Cuotas<1||x.Cuotas>600||decimal.Round(x.ValorCuota,0)!=x.ValorCuota||decimal.Round(x.MontoTotal,0)!=x.MontoTotal||!Enum.IsDefined(x.Frecuencia))throw new ReglaThException("Revisa el valor total, las cuotas y el valor acordado por cuota. Se registran en pesos, sin centavos.");
  if(x.ValorCuota*x.Cuotas<x.MontoTotal||x.ValorCuota*(x.Cuotas-1)>=x.MontoTotal)throw new ReglaThException("Las cuotas deben cubrir el total; únicamente la última cuota puede ser menor al valor habitual.");
  var entidad=x.Entidad.Trim();var referencia=x.Referencia.Trim();
  if(entidad.Length==0||referencia.Length==0)throw new ReglaThException("Registra la entidad y la referencia de la autorización.");
  if(await db.ThPrestamos.AnyAsync(p=>p.EmpleadoId==x.EmpleadoId&&p.Entidad==entidad&&p.Referencia==referencia))throw new ReglaThException("Esta autorización ya fue registrada para el colaborador.");
  db.ThPrestamos.Add(new(){EmpleadoId=x.EmpleadoId,Tipo=x.Tipo,Entidad=entidad,Referencia=referencia,MontoTotal=x.MontoTotal,Cuotas=x.Cuotas,ValorCuota=x.ValorCuota,InicioDescuento=x.InicioDescuento,Frecuencia=x.Frecuencia,ConceptoId=x.ConceptoId,Observaciones=x.Observaciones,RegistradoPorId=nav.UsuarioId,Fecha=RelojTh.Ahora});
  await db.SaveChangesAsync();await tx.CommitAsync();
 }
 public async Task EstadoPrestamo(int id,string version,bool aprobar)
 {
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
  var p=await db.ThPrestamos.Include(p=>p.Abonos).SingleOrDefaultAsync(p=>p.Id==id)??throw new ReglaThException("Obligación no encontrada.");th.Version(p,version);
  if(aprobar){if(p.Estado!=EstadoNovedad.Pendiente)throw new ReglaThException("La obligación ya fue procesada.");await th.ExigirEmpleado(p.EmpleadoId);p.Estado=EstadoNovedad.Aprobada;}
  else{if(p.Abonos.Any(a=>!a.Anulado))throw new ReglaThException("Anula primero los abonos registrados para anular la obligación.");p.Estado=EstadoNovedad.Anulada;}
  await db.SaveChangesAsync();await PrestamosNomina.Sincronizar(db,p.EmpleadoId,nav.UsuarioId);await tx.CommitAsync();
 }
 public async Task Abonar(int id,ThAbonoPrestamo x)
 {
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
  var p=await db.ThPrestamos.Include(p=>p.Abonos).SingleOrDefaultAsync(p=>p.Id==id&&p.Estado==EstadoNovedad.Aprobada)??throw new ReglaThException("Selecciona una obligación aprobada.");
  Fecha(x.FechaPago);
  if(x.FechaPago>RelojTh.Hoy||x.FechaPago<p.InicioDescuento||x.Valor<=0||decimal.Round(x.Valor,0)!=x.Valor||x.Valor>p.Saldo||string.IsNullOrWhiteSpace(x.Referencia))throw new ReglaThException("Revisa la fecha, la referencia y el valor del abono. No puede superar el saldo, tener centavos ni registrarse en una fecha futura.");
  if(p.Abonos.Any(a=>!a.Anulado&&a.Referencia==x.Referencia.Trim()))throw new ReglaThException("Ya existe un abono con esta referencia.");
  db.ThAbonosPrestamo.Add(new(){PrestamoId=id,FechaPago=x.FechaPago,Valor=x.Valor,Referencia=x.Referencia.Trim(),Observacion=x.Observacion,RegistradoPorId=nav.UsuarioId});
  await db.SaveChangesAsync();await PrestamosNomina.Sincronizar(db,p.EmpleadoId,nav.UsuarioId);await tx.CommitAsync();
 }
 public async Task AnularAbono(int id,string version)
 {
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
  var a=await db.ThAbonosPrestamo.Include(a=>a.Prestamo).SingleOrDefaultAsync(a=>a.Id==id&&!a.Anulado)??throw new ReglaThException("Abono no encontrado.");th.Version(a,version);
  if(a.DeNomina)throw new ReglaThException("Este abono viene de Nómina. Para retirarlo, reversa allá la liquidación que lo descontó.");
  a.Anulado=true;await db.SaveChangesAsync();await PrestamosNomina.Sincronizar(db,a.Prestamo.EmpleadoId,nav.UsuarioId);await tx.CommitAsync();
 }
 public async Task<CertificadoEntrada> Borrador(int empleadoId,string tipo,int? solicitudId=null,bool? incluirSalario=null)
 {
  if(!TiposCertificado.Todos.Contains(tipo))tipo="Otro certificado o carta";
  var e=await db.ThEmpleados.AsNoTracking().Include(e=>e.TipoIdentificacion).Include(e=>e.Cargo).SingleOrDefaultAsync(e=>e.Id==empleadoId)??throw new ReglaThException("Colaborador no encontrado.");
  // El contrato activo manda sobre uno finalizado más reciente.
  var c=await db.ThContratos.AsNoTracking().Where(c=>c.EmpleadoId==e.Id&&c.Estado!=EstadoContrato.Anulado).OrderBy(c=>c.Estado).ThenByDescending(c=>c.Inicio).FirstOrDefaultAsync();
  var v=tipo=="Certificado de vacaciones"?await db.ThVacaciones.AsNoTracking().Where(v=>v.EmpleadoId==e.Id&&v.Estado==EstadoNovedad.Aprobada).OrderByDescending(v=>v.Inicio).FirstOrDefaultAsync():null;
  // El código del prestador empieza con el código DANE del municipio de la institución.
  var prestador=await db.Instituciones.AsNoTracking().OrderBy(i=>i.Id).Select(i=>i.CodigoPrestador).FirstOrDefaultAsync();
  var municipio=prestador?.Length>=5?prestador[..5]:"";
  var ciudad=await db.Database.SqlQuery<string>($"SELECT Nombre Value FROM dbo.NmMunicipio WHERE Codigo={municipio}").FirstOrDefaultAsync();
  // El certificado laboral lleva el salario solo si quien lo emite lo decide; el de ingresos siempre.
  var conSalario=tipo=="Certificado de ingresos"||tipo=="Certificado laboral"&&incluirSalario==true;
  if(conSalario&&!await nav.PuedeAsync("th.salarios"))throw new ReglaThException("Tu rol no puede consultar los salarios de los colaboradores. Emite el certificado sin salario o solicita el permiso.");
  var salario=conSalario?await db.Set<ThSalario>().AsNoTracking().Where(s=>s.EmpleadoId==e.Id&&(s.VigenteDesde==null||s.VigenteDesde<=RelojTh.Hoy)).Select(s=>s.SalarioBase).SingleOrDefaultAsync():null;
  return new(){EmpleadoId=e.Id,Tipo=tipo,Titulo=tipo,Contenido=RedaccionCertificado.Borrador(tipo,e,c,v,ciudad,RelojTh.Hoy,conSalario,salario),Aviso=RedaccionCertificado.Aviso(e,c,RelojTh.Hoy),IncluirSalario=incluirSalario,SolicitudId=solicitudId};
 }
 public async Task<ThCertificado> Emitir(CertificadoEntrada x)
 {
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
  var firmante=await FirmanteSesion();
  var cargo=firmante.Cargo;
  if(firmante.CargoId==null) cargo=await db.ThCargos.AsNoTracking().Where(c=>c.Id==x.CargoFirmanteId&&c.Activo).Select(c=>c.Nombre).SingleOrDefaultAsync();
  if(string.IsNullOrWhiteSpace(cargo))throw new ReglaThException("Selecciona un cargo activo del sistema para el firmante.");
  x.Firmante=firmante.Nombre;x.CargoFirmante=cargo;
  if(!await db.ThEmpleados.AnyAsync(e=>e.Id==x.EmpleadoId))throw new ReglaThException("Selecciona un colaborador registrado.");
  if(!TiposCertificado.Todos.Contains(x.Tipo)||string.IsNullOrWhiteSpace(x.Titulo)||string.IsNullOrWhiteSpace(x.Contenido)||string.IsNullOrWhiteSpace(x.Firmante)||string.IsNullOrWhiteSpace(x.CargoFirmante)||x.Contenido.Contains("[Completa aquí"))throw new ReglaThException("Revisa el tipo, el contenido definitivo y los datos de quien firma. Completa los textos pendientes del borrador.");
  ThSolicitudDocumento? solicitud=null;
  if(x.SolicitudId.HasValue){solicitud=await db.ThSolicitudes.SingleOrDefaultAsync(s=>s.Id==x.SolicitudId&&s.EmpleadoId==x.EmpleadoId&&s.Estado=="Pendiente")??throw new ReglaThException("La solicitud ya fue atendida o pertenece a otro colaborador.");}
  var institucion=await db.Instituciones.AsNoTracking().OrderBy(i=>i.Id).FirstAsync();
  var certificado=new ThCertificado{EmpleadoId=x.EmpleadoId,Numero="CERT-"+RelojTh.Hoy.Year+"-"+Guid.NewGuid().ToString("N")[..16].ToUpperInvariant(),Tipo=x.Tipo,Titulo=x.Titulo.Trim(),Destinatario=x.Destinatario,Contenido=x.Contenido.Trim(),Firmante=x.Firmante.Trim(),CargoFirmante=x.CargoFirmante.Trim(),InstitucionJson=JsonSerializer.Serialize(institucion),Fecha=RelojTh.Ahora,EmitidoPorId=nav.UsuarioId,SolicitudId=x.SolicitudId};
  certificado.FirmaImagen=firmante.FirmaImagen?.ToArray();certificado.FirmaTipo=firmante.FirmaTipo;
  db.ThCertificados.Add(certificado);
  if(solicitud!=null){solicitud.Estado="Atendida";solicitud.Respuesta=solicitud.TicketId==null?"Documento emitido. Disponible en Mis certificados y cartas del portal.":"Documento emitido. Descárgalo en este ticket, en «Documentos entregados», o en Mis certificados y cartas del portal.";}
  if(solicitud!=null)await Sigav.Services.Tickets.SincronizacionSolicitudTh.Responder(db,solicitud,nav.UsuarioId);
  await db.SaveChangesAsync();await tx.CommitAsync();return certificado;
 }
 public static CertificadoImpresion Impresion(ThCertificado c)=>new(){Certificado=c,Institucion=JsonSerializer.Deserialize<Institucion>(c.InstitucionJson)??new()};
}
