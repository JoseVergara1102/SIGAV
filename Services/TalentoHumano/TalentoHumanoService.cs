using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
namespace Sigav.Services.TalentoHumano;
public class TalentoHumanoService(SigavSeguridadContext db,NavegacionService nav)
{
 private readonly Dictionary<int,Task<List<AlertaTh>>> alertasSolicitud=[];
 public int UsuarioId=>nav.UsuarioId;
 public Task<ThEmpleado?> MiEmpleado()=>db.ThEmpleados.AsNoTracking().Include(e=>e.Cargo).Include(e=>e.TipoIdentificacion).Include(e=>e.Dependencia).ThenInclude(d=>d!.Sede).SingleOrDefaultAsync(e=>e.UsuarioId==UsuarioId&&e.Activo);
 public async Task<ThEmpleado> ExigirMiEmpleado()=>await MiEmpleado()??throw new ReglaThException("Tu cuenta aún no tiene una ficha de colaborador activa vinculada. Contacta a Talento Humano.");
 public async Task ExigirEmpleado(int id){if(!await db.ThEmpleados.AnyAsync(e=>e.Id==id&&e.Activo))throw new ReglaThException("Selecciona un colaborador activo.");}
 public void Version<T>(T entity,byte[]? version) where T:class {if(version?.Length!=8)throw new ReglaThException("Recarga el formulario antes de guardar.");db.Entry(entity).Property("Version").OriginalValue=version;}
 public void Version<T>(T entity,string? version) where T:class {if(!RelojTh.Version(version,out var bytes))throw new ReglaThException("Recarga el formulario antes de guardar.");Version(entity,bytes);}
 public async Task GuardarEmpleado(ThEmpleado x,bool editar,(byte[] Imagen,string Tipo)? firma=null)
 {
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
  var e=editar?await db.ThEmpleados.SingleOrDefaultAsync(e=>e.Id==x.Id)??throw new ReglaThException("No se encontró el colaborador."):new ThEmpleado{FechaRegistro=RelojTh.Ahora};
  if(editar){Version(e,x.Version);x.NumeroIdentificacion=e.NumeroIdentificacion;}
  x.NumeroIdentificacion=x.NumeroIdentificacion.Trim();
  if(x.FechaIngreso?.Year<1900||x.FechaIngreso?.Year>2100||x.FechaNacimiento?.Year<1900||x.FechaNacimiento>RelojTh.Hoy||x.FechaNacimiento>x.FechaIngreso)throw new ReglaThException("Revisa las fechas de nacimiento e ingreso.");
  if((x.CargoId.HasValue&&!await db.ThCargos.AnyAsync(c=>c.Id==x.CargoId&&c.Activo))||!await db.TiposIdentificacion.AnyAsync(t=>t.idTipoIdentificacion==x.TipoIdentificacionId&&t.estado))throw new ReglaThException("Selecciona un cargo activo o déjalo pendiente, y verifica el tipo de identificación.");
  if(x.DependenciaId!=null&&!await db.Dependencias.AnyAsync(d=>d.Id==x.DependenciaId&&d.Activa&&d.Sede.Activa))throw new ReglaThException("Selecciona una dependencia y sede activas.");
  if(await db.ThEmpleados.AnyAsync(e=>e.Id!=(editar?x.Id:0)&&e.TipoIdentificacionId==x.TipoIdentificacionId&&e.NumeroIdentificacion==x.NumeroIdentificacion))throw new ReglaThException("Ya existe un colaborador con esa identificación.");
  if(x.UsuarioId!=null)
  {
   if(!await db.Usuarios.AnyAsync(u=>u.idCliente==x.UsuarioId&&u.estado&&u.Rol.estado&&u.idTipoIdentificacion==x.TipoIdentificacionId&&u.numeroIdentificacion==x.NumeroIdentificacion))throw new ReglaThException("La cuenta vinculada debe estar activa y tener la misma identificación del colaborador.");
   if(await db.ThEmpleados.AnyAsync(e=>e.Id!=(editar?x.Id:0)&&e.UsuarioId==x.UsuarioId))throw new ReglaThException("Esa cuenta ya está vinculada a otro colaborador.");
  }
  e.UsuarioId=x.UsuarioId;e.TipoIdentificacionId=x.TipoIdentificacionId;e.NumeroIdentificacion=x.NumeroIdentificacion.Trim();e.Nombres=x.Nombres.Trim();e.Apellidos=x.Apellidos.Trim();e.FechaNacimiento=x.FechaNacimiento;e.FechaIngreso=x.FechaIngreso;e.Email=x.Email;e.Telefono=x.Telefono;e.Direccion=x.Direccion;e.CargoId=x.CargoId;e.DependenciaId=x.DependenciaId;e.Activo=x.Activo;if(firma.HasValue){e.FirmaImagen=firma.Value.Imagen.ToArray();e.FirmaTipo=firma.Value.Tipo;}
  if(!editar)db.ThEmpleados.Add(e);await db.SaveChangesAsync();await tx.CommitAsync();x.Id=e.Id;
 }
 public async Task GuardarContrato(ThContrato x,bool editar)
 {
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);await ExigirEmpleado(x.EmpleadoId);
  x.Numero=editar?(await db.ThContratos.Where(c=>c.Id==x.Id).Select(c=>c.Numero).SingleOrDefaultAsync()??throw new ReglaThException("Contrato no encontrado.")):await db.ThEmpleados.Where(e=>e.Id==x.EmpleadoId).Select(e=>e.NumeroIdentificacion).SingleAsync();
  if(x.Inicio.Year<1900||x.Inicio.Year>2100||x.Fin<x.Inicio||(x.Tipo==TipoContrato.Fijo&&x.Fin==null))throw new ReglaThException("Revisa las fechas. Un contrato fijo requiere fecha final.");
  if(await db.ThContratos.AnyAsync(c=>c.Id!=(editar?x.Id:0)&&c.EmpleadoId==x.EmpleadoId&&c.Estado==EstadoContrato.Activo&&(x.Fin==null||c.Inicio<=x.Fin)&&(c.Fin==null||c.Fin>=x.Inicio)))throw new ReglaThException("El colaborador tiene otro contrato activo que se superpone con estas fechas.");
  if(await db.ThContratos.AnyAsync(c=>c.Id!=(editar?x.Id:0)&&c.Numero==x.Numero))throw new ReglaThException("El número de contrato ya está registrado.");
  var c=editar?await db.ThContratos.SingleOrDefaultAsync(c=>c.Id==x.Id):new ThContrato();if(c==null||c.Estado==EstadoContrato.Anulado)throw new ReglaThException("El contrato no está disponible para edición.");if(editar)Version(c,x.Version);
  c.EmpleadoId=x.EmpleadoId;c.Numero=x.Numero.Trim();c.Tipo=x.Tipo;c.Inicio=x.Inicio;c.Fin=x.Fin;c.Objeto=x.Objeto;if(!editar)db.ThContratos.Add(c);await db.SaveChangesAsync();await tx.CommitAsync();
 }
 public async Task GuardarVencimiento(ThVencimiento x,bool editar,bool soloCursos=false)
 {
  if(soloCursos)x.Tipo=TipoVencimiento.CursoNormativo;
  if(x.FechaVencimiento.Year<1900||x.FechaVencimiento.Year>2200)throw new ReglaThException("Ingresa una fecha de vencimiento válida.");
  if(x.Tipo==TipoVencimiento.CursoNormativo&&x.EmpleadoId==null)throw new ReglaThException("Asigna el curso a un colaborador.");if(x.EmpleadoId.HasValue)await ExigirEmpleado(x.EmpleadoId.Value);
  var v=editar?await db.ThVencimientos.SingleOrDefaultAsync(v=>v.Id==x.Id):new ThVencimiento();if(v==null||(soloCursos&&editar&&v.Tipo!=TipoVencimiento.CursoNormativo))throw new ReglaThException("No se encontró el vencimiento.");if(editar)Version(v,x.Version);
  v.EmpleadoId=x.EmpleadoId;v.Nombre=x.Nombre.Trim();v.Tipo=x.Tipo;v.FechaVencimiento=x.FechaVencimiento;v.DiasAnticipacion=x.DiasAnticipacion;v.Observacion=x.Observacion;v.Activo=x.Activo;
  if(!editar)db.ThVencimientos.Add(v);await db.SaveChangesAsync();
 }
 public async Task ValidarAusencia(int empleadoId,int motivoId,DateTimeOffset inicio,DateTimeOffset fin,decimal horas,int excluir=0)
 {
  await ExigirEmpleado(empleadoId);if(!await db.ThMotivos.AnyAsync(m=>m.Id==motivoId&&m.Activo))throw new ReglaThException("Selecciona un motivo activo.");
  if(inicio.Year<1900||fin<=inicio||fin.Year>2100||horas<=0||horas>10000||decimal.Round(horas,2)!=horas||horas>(decimal)(fin-inicio).TotalHours)throw new ReglaThException("Las horas deben ser positivas, tener hasta dos decimales y no superar la duración de la novedad; revisa las fechas.");
  if(await db.ThAusencias.AnyAsync(a=>a.Id!=excluir&&a.EmpleadoId==empleadoId&&a.Estado!=EstadoNovedad.Anulada&&a.Inicio<fin&&a.Fin>inicio))throw new ReglaThException("La novedad se superpone con otro registro del colaborador.");
 }
 /// <summary>Valida y agrega la novedad al contexto. Quien llama abre la transacción serializable y guarda.</summary>
 public async Task<ThAusencia> PrepararAusencia(AusenciaEntrada x)
 {
  if(x.Observacion?.Length>500)throw new ReglaThException("La observación admite hasta 500 caracteres.");
  var inicio=RelojTh.Local(x.Inicio);var fin=RelojTh.Local(x.Fin);await ValidarAusencia(x.EmpleadoId,x.MotivoId,inicio,fin,x.Horas);
  var a=new ThAusencia{EmpleadoId=x.EmpleadoId,MotivoId=x.MotivoId,Inicio=inicio,Fin=fin,Horas=x.Horas,Observacion=x.Observacion,Estado=EstadoNovedad.Pendiente,RegistradoPorId=UsuarioId};
  db.ThAusencias.Add(a);return a;
 }
 public async Task GuardarAusencia(AusenciaEntrada x,int? empleadoForzado=null)
 {
  if(empleadoForzado.HasValue)x.EmpleadoId=empleadoForzado.Value;
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);await PrepararAusencia(x);await db.SaveChangesAsync();await tx.CommitAsync();
 }
 /// <summary>Única decisión sobre novedades: la usan Novedades y Ausentismo, y actualiza el ticket de origen.</summary>
 public async Task EstadoAusencia(int id,string version,bool aprobar)
 {
  await using var tx=db.Database.CurrentTransaction==null?await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable):null;
  await Sigav.Services.Tickets.ControlDependenciasTicket.Bloquear(db);
  var a=await db.ThAusencias.SingleOrDefaultAsync(a=>a.Id==id)??throw new ReglaThException("Novedad no encontrada.");Version(a,version);
  if(aprobar){if(a.Estado!=EstadoNovedad.Pendiente)throw new ReglaThException("La novedad ya fue procesada.");await ExigirEmpleado(a.EmpleadoId);a.Estado=EstadoNovedad.Aprobada;}
  else{if(a.Estado==EstadoNovedad.Anulada)throw new ReglaThException("La novedad ya está anulada.");a.Estado=EstadoNovedad.Anulada;}
  await Sigav.Services.Tickets.SincronizacionGestion.DesdeLaboral(db,id,null,aprobar,UsuarioId);
  await db.SaveChangesAsync();if(tx!=null)await tx.CommitAsync();
 }
 public async Task GuardarTurno(TurnoEntrada x,bool editar)
 {
  var inicio=RelojTh.Local(x.Inicio);var fin=RelojTh.Local(x.Fin);await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);await ExigirEmpleado(x.EmpleadoId);

  if(inicio.Year<1900||fin<=inicio||(fin-inicio).TotalHours>36||x.DescansoMinutos<0||x.DescansoMinutos>=(fin-inicio).TotalMinutes)throw new ReglaThException("Revisa inicio, fin y descanso. Un turno debe tener entre 1 minuto y 36 horas y descanso inferior a su duración.");
  if(await db.ThTurnos.AnyAsync(t=>t.Id!=(editar?x.Id:0)&&t.EmpleadoId==x.EmpleadoId&&!t.Anulado&&t.Inicio<fin&&t.Fin>inicio))throw new ReglaThException("El turno se superpone con otro del colaborador.");
  if(await db.ThAusencias.AnyAsync(a=>a.EmpleadoId==x.EmpleadoId&&a.Estado==EstadoNovedad.Aprobada&&a.Inicio<fin&&a.Fin>inicio))throw new ReglaThException("El colaborador tiene una ausencia aprobada durante el turno.");
  var diaInicio=DateOnly.FromDateTime(inicio.DateTime);var diaFin=DateOnly.FromDateTime(fin.AddTicks(-1).DateTime);
  if(await db.ThVacaciones.AnyAsync(v=>v.EmpleadoId==x.EmpleadoId&&v.Estado==EstadoNovedad.Aprobada&&v.Inicio<=diaFin&&v.Fin>=diaInicio))throw new ReglaThException("El colaborador tiene vacaciones aprobadas durante el turno.");
  var t=editar?await db.ThTurnos.SingleOrDefaultAsync(t=>t.Id==x.Id):new ThTurno();if(t==null||t.Anulado)throw new ReglaThException("El turno no se puede editar.");if(editar)Version(t,x.Version);
  t.EmpleadoId=x.EmpleadoId;t.Inicio=inicio;t.Fin=fin;t.DescansoMinutos=x.DescansoMinutos;t.Tipo=x.Tipo;t.Nota=x.Nota;
  // Varios grupos pueden tener un turno con el mismo nombre: se respeta el elegido y, si solo hay uno, se toma ese.
  var tipos=await db.Set<ThTipoTurno>().Where(p=>p.Nombre==x.Tipo).Select(p=>p.Id).ToListAsync();t.TipoTurnoId=x.TipoTurnoId is int elegido&&tipos.Contains(elegido)?elegido:tipos.Count==1?tipos[0]:null;
  if(!editar)db.ThTurnos.Add(t);await db.SaveChangesAsync();await tx.CommitAsync();
 }
 public async Task<IndicadoresAusentismo> Indicadores(DateOnly mes)
 {
  mes=new DateOnly(mes.Year,mes.Month,1);var inicio=RelojTh.Inicio(mes);var fin=inicio.AddMonths(1);
  var novedades=await db.ThAusencias.AsNoTracking().Include(a=>a.Empleado).Include(a=>a.Motivo).Where(a=>a.Estado==EstadoNovedad.Aprobada&&a.Inicio<fin&&a.Fin>inicio).ToListAsync();
  var turnos=await db.ThTurnos.AsNoTracking().Where(t=>!t.Anulado&&t.Inicio<fin&&t.Fin>inicio).ToListAsync();
  static decimal Fraccion(DateTimeOffset a,DateTimeOffset b,DateTimeOffset i,DateTimeOffset f)=>(decimal)((b<f?b:f)-(a>i?a:i)).TotalMinutes/(decimal)(b-a).TotalMinutes;
  var horas=novedades.ToDictionary(a=>a.Id,a=>decimal.Round(a.Horas*Fraccion(a.Inicio,a.Fin,inicio,fin),4));
  return new IndicadoresAusentismo{Mes=mes,Filas=novedades,Novedades=novedades.Count,EmpleadosAfectados=novedades.Select(a=>a.EmpleadoId).Distinct().Count(),HorasAusentes=decimal.Round(horas.Values.Sum(),2),
   HorasProgramadas=decimal.Round(turnos.Sum(t=>((decimal)(t.Fin-t.Inicio).TotalMinutes-t.DescansoMinutos)/60*Fraccion(t.Inicio,t.Fin,inicio,fin)),2),PorMotivo=novedades.GroupBy(a=>a.Motivo.Nombre).ToDictionary(g=>g.Key,g=>decimal.Round(g.Sum(a=>horas[a.Id]),2))};
 }
 public Task<List<AlertaTh>> Alertas(int? empleadoId=null){var key=empleadoId??0;if(!alertasSolicitud.TryGetValue(key,out var tarea)){tarea=CargarAlertas(empleadoId);alertasSolicitud[key]=tarea;}return tarea;}
 private async Task<List<AlertaTh>> CargarAlertas(int? empleadoId)
 {
  var hoy=RelojTh.Hoy;var config=await db.ThConfiguracion.AsNoTracking().OrderBy(p=>p.Id).FirstOrDefaultAsync()??new ThParametros();var result=new List<AlertaTh>();
  var contratos=await db.ThContratos.AsNoTracking().Include(c=>c.Empleado).Where(c=>c.Estado==EstadoContrato.Activo&&c.Fin!=null&&c.Empleado.Activo&&(empleadoId==null||c.EmpleadoId==empleadoId)).ToListAsync();
  foreach(var c in contratos.Where(c=>c.Fin<=hoy.AddDays(config.DiasContratos)))result.Add(new("Contrato",c.Numero,c.Empleado.NombreCompleto,c.Fin!.Value,empleadoId==null?$"/TalentoHumano/Contratos/Detalle/{c.Id}":"/TalentoHumano/Portal/MiFicha#contratos",c.EmpleadoId){Modulo="th.contratos",RegistroId=c.Id,Desde=c.Fin.Value.AddDays(-config.DiasContratos)});
  var vencimientos=await db.ThVencimientos.AsNoTracking().Include(v=>v.Empleado).Where(v=>v.Activo&&(v.EmpleadoId==null||v.Empleado!.Activo)&&(empleadoId==null||v.EmpleadoId==empleadoId)).ToListAsync();
  foreach(var v in vencimientos.Where(v=>v.FechaVencimiento<=hoy.AddDays(v.DiasAnticipacion)))result.Add(new(v.Tipo==TipoVencimiento.Poliza?"Póliza":"Curso normativo",v.Nombre,v.Empleado?.NombreCompleto??"Institucional",v.FechaVencimiento,empleadoId==null?$"/TalentoHumano/Vencimientos/{(v.Tipo==TipoVencimiento.CursoNormativo?"DetalleCurso":"Detalle")}/{v.Id}":"/TalentoHumano/Portal/MiFicha#vigencias",v.EmpleadoId){Modulo=v.Tipo==TipoVencimiento.CursoNormativo?"th.capacitaciones":"th.vencimientos",RegistroId=v.Id,Desde=v.FechaVencimiento.AddDays(-v.DiasAnticipacion)});
  var empleados=await db.ThEmpleados.AsNoTracking().Where(e=>e.Activo&&e.FechaNacimiento!=null&&(empleadoId==null||e.Id==empleadoId)).ToListAsync();
  foreach(var e in empleados){var f=e.FechaNacimiento!.Value;var cumple=new DateOnly(hoy.Year,f.Month,Math.Min(f.Day,DateTime.DaysInMonth(hoy.Year,f.Month)));if(cumple<hoy)cumple=new DateOnly(hoy.Year+1,f.Month,Math.Min(f.Day,DateTime.DaysInMonth(hoy.Year+1,f.Month)));if(cumple<=hoy.AddDays(config.DiasCumpleanos))result.Add(new("Cumpleaños",e.NombreCompleto,"Cumpleaños próximo",cumple,empleadoId==null?$"/TalentoHumano/Ficha/Index/{e.Id}":"/TalentoHumano/Portal/MiFicha#datos",e.Id){Modulo="th.empleados",RegistroId=e.Id,Desde=cumple.AddDays(-config.DiasCumpleanos)});}
  await AgregarAlertasRequisitos(result,empleadoId);
  return result.OrderBy(a=>a.Fecha).ThenBy(a=>a.Tipo).ToList();
 }
 private async Task AgregarAlertasRequisitos(List<AlertaTh> result,int? empleadoId)
 {
  if(empleadoId.HasValue){var propio=await MiEmpleado();if(propio?.Id!=empleadoId.Value&&!await nav.PuedeAsync("th.habilitacion"))return;}
  else if(!await nav.PuedeAsync("th.habilitacion"))return;
  var reglas=await db.Set<ThRequisitoPersonal>().AsNoTracking().Where(r=>r.Activo).ToListAsync();if(reglas.Count==0)return;
  var empleados=await db.ThEmpleados.AsNoTracking().Where(e=>e.Activo&&(!empleadoId.HasValue||e.Id==empleadoId)).Select(e=>new ThEmpleado{Id=e.Id,Nombres=e.Nombres,Apellidos=e.Apellidos,CargoId=e.CargoId,DependenciaId=e.DependenciaId}).ToListAsync();var ids=empleados.Select(e=>e.Id).ToArray();
  var perfiles=await db.Set<ThPerfilColaborador>().AsNoTracking().Where(p=>ids.Contains(p.EmpleadoId)).Select(p=>new ThPerfilColaborador{EmpleadoId=p.EmpleadoId,Profesion=p.Profesion}).ToListAsync();await TalentoIntegralService.CompletarProfesion(db,perfiles,empleadoId);
  var versiones=await db.Set<ThVerificacionPersonal>().AsNoTracking().Include(v=>v.Documento).Where(v=>ids.Contains(v.EmpleadoId)).OrderByDescending(v=>v.Registrado).ThenByDescending(v=>v.Id).ToListAsync();
  var actuales=versiones.GroupBy(v=>(v.EmpleadoId,v.RequisitoId)).ToDictionary(g=>g.Key,g=>g.First());
  foreach(var e in empleados)foreach(var requisito in reglas.Where(r=>TalentoIntegralService.Aplica(r,e,perfiles.FirstOrDefault(p=>p.EmpleadoId==e.Id))))
  {
   actuales.TryGetValue((e.Id,requisito.Id),out var v);var estado=TalentoIntegralService.EstadoCumplimiento(requisito,v,RelojTh.Hoy);if(estado=="Cumple")continue;
   result.Add(new("Requisito · "+estado,requisito.Nombre,e.NombreCompleto,v?.Vencimiento??RelojTh.Hoy,empleadoId.HasValue?"/TalentoHumano/Portal/MiFicha#cumplimiento":$"/TalentoHumano/Habilitacion/Colaborador/{e.Id}#requisito-{e.Id}-{requisito.Id}",e.Id){Modulo="th.habilitacion",RegistroId=requisito.Id,Desde=v?.Vencimiento?.AddDays(-requisito.DiasAlerta)});
  }
 }
 public async Task<ReporteInstitucional> Reporte(string titulo,string? subtitulo=null)
 {
  return new ReporteInstitucional{Titulo=titulo,Subtitulo=subtitulo,Institucion=await db.Instituciones.AsNoTracking().OrderBy(i=>i.Id).FirstAsync(),Fecha=RelojTh.Ahora,Usuario=(await db.Usuarios.AsNoTracking().Where(u=>u.idCliente==UsuarioId).Select(u=>u.usuario).SingleOrDefaultAsync())??"Sistema"};
 }
}
