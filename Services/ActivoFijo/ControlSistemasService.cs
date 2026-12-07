using Microsoft.EntityFrameworkCore;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Services.TalentoHumano;
using Sigav.Services.Tickets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
namespace Sigav.Services.ActivoFijo;

public class ControlSistemasService(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,ArchivoActivoService archivos,TicketsService tickets)
{
 public async Task Exigir(string codigo,AccionPermiso accion=AccionPermiso.Consultar)
 {if(nav.UsuarioId<=0||!await nav.PuedeAsync(codigo,accion))throw new ReglaThException("Tu perfil no tiene permiso para esta operación.");}
 public async Task<AfEquipo> Equipo(int id)
 {var e=await af.Equipo(id,false);if(e.Especialidad!=EspecialidadAf.Sistemas)throw new ReglaThException("Selecciona un equipo de Sistemas.");return e;}
 private static string Texto(string? texto,int max=2000)
 {if(string.IsNullOrWhiteSpace(texto)||texto.Trim().Length>max)throw new ReglaThException($"Completa el texto requerido con un máximo de {max} caracteres.");return texto.Trim();}
 public static string Hash(string texto)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(texto)));
 public static async Task RegistrarEntrega(SigavSeguridadContext db,AfMantenimiento orden,int usuario,string? correccion=null)
 {
  var evidencias=await db.Set<AfEvidenciaOrden>().AsNoTracking().Where(e=>e.OrdenId==orden.Id&&!e.Adjunto.Anulado).Select(e=>new{e.Id,e.Fase,e.Adjunto.Nombre,e.Adjunto.Sha256}).ToListAsync();
  db.Set<AfRevisionOrden>().Add(new(){Orden=orden,Entregada=ActivoFijoService.Ahora,EntregadoPorId=usuario,InformeJson=JsonSerializer.Serialize(new{orden.Diagnostico,orden.Trabajo,orden.Pruebas,orden.Repuestos,orden.Costo,orden.Cierre,Correccion=correccion,Evidencias=evidencias})});
 }
 public async Task<ControlSistemasVista> Consultar()
 {
  await Exigir("af.sistemas.control");var supervisor=await nav.PuedeAsync("af.sistemas.revision",AccionPermiso.Aprobar);
  var q=db.Set<AfRevisionOrden>().AsNoTracking().Where(x=>x.Orden.Equipo.Especialidad==EspecialidadAf.Sistemas&&(supervisor||x.EntregadoPorId==nav.UsuarioId));
  var m=new ControlSistemasVista{Supervisa=supervisor,Entregadas=await q.CountAsync(x=>x.Estado=="Pendiente"),Aprobadas=await q.CountAsync(x=>x.Estado=="Aprobada"),Devueltas=await q.CountAsync(x=>x.Estado=="Devuelta"),Revisiones=await q.Include(x=>x.Orden).ThenInclude(x=>x.Equipo).OrderByDescending(x=>x.Id).Take(50).ToListAsync()};
  var desde=ActivoFijoService.Hoy.AddDays(-89);
  var ordenes=await db.AfMantenimientos.AsNoTracking().Where(o=>o.Equipo.Especialidad==EspecialidadAf.Sistemas&&(supervisor||o.UsuarioTecnicoId==nav.UsuarioId)&&o.Cierre>=desde&&o.Cierre<=ActivoFijoService.Hoy&&o.Estado==EstadoMantenimientoAf.Finalizado).ToListAsync();
  m.Finalizadas=ordenes.Count;m.ConFechaCierre=ordenes.Count(o=>o.Cierre.HasValue);m.Puntuales=ordenes.Count(o=>o.Cierre<=o.Programada);
  var ids=ordenes.Select(o=>o.Id).ToArray();
  var altas=await db.AfMantenimientos.AsNoTracking().Where(o=>ids.Contains(o.Id)).Select(o=>new{o.Id,o.RecepcionTecnico,Primera=db.AfMovimientos.Where(v=>v.OrdenId==o.Id&&(v.Motivo.StartsWith("Delegación de MT-")||v.Motivo.StartsWith("Programación de MT-"))).Max(v=>(DateTimeOffset?)v.Fecha),Inicio=db.AfMovimientos.Where(v=>v.OrdenId==o.Id&&v.Motivo.StartsWith("Inicio de orden MT-")).Max(v=>(DateTimeOffset?)v.Fecha),Entrega=db.Set<AfRevisionOrden>().Where(r=>r.OrdenId==o.Id).Min(r=>(DateTimeOffset?)r.Entregada)}).ToListAsync();
  var horas=altas.Where(x=>x.Primera.HasValue&&x.RecepcionTecnico>=x.Primera).Select(x=>(decimal)(x.RecepcionTecnico!.Value-x.Primera!.Value).TotalHours).ToList();
  var ejecucion=altas.Where(x=>x.Inicio.HasValue&&x.Entrega>=x.Inicio).Select(x=>(decimal)(x.Entrega!.Value-x.Inicio!.Value).TotalHours).ToList();
  m.MuestrasRecepcion=horas.Count;m.HorasRecepcionPromedio=horas.Count==0?null:horas.Average();
  m.MuestrasEjecucion=ejecucion.Count;m.HorasEjecucionPromedio=ejecucion.Count==0?null:ejecucion.Average();
  if(await nav.PuedeAsync("af.sistemas.renovacion"))m.Renovaciones=await db.Set<AfPropuestaRenovacion>().AsNoTracking().Include(x=>x.Equipo).OrderByDescending(x=>x.Id).Take(50).ToListAsync();
  if(await nav.PuedeAsync("af.sistemas.verificacion"))m.Software=await db.Set<AfVerificacionSoftware>().AsNoTracking().Include(x=>x.Equipo).OrderByDescending(x=>x.Fecha).Take(50).ToListAsync();
  if(await nav.PuedeAsync("af.sistemas.cierres"))m.Cierres=await db.Set<AfCierreAnual>().AsNoTracking().OrderByDescending(x=>x.Anio).Select(x=>new AfCierreAnual{Id=x.Id,EquipoId=x.EquipoId,Equipo=new AfEquipo{Codigo=x.Equipo.Codigo,Nombre=x.Equipo.Nombre},Anio=x.Anio,Fecha=x.Fecha,Sha256=x.Sha256,Observacion=x.Observacion}).Take(50).ToListAsync();
  return m;
 }
 public async Task Revisar(int id,string version,bool aprobar,string observacion)
 {
  await Exigir("af.sistemas.revision",AccionPermiso.Aprobar);observacion=Texto(observacion);
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
  var r=await db.Set<AfRevisionOrden>().Include(x=>x.Orden).SingleOrDefaultAsync(x=>x.Id==id)??throw new ReglaThException("Entrega no encontrada.");await Equipo(r.Orden.EquipoId);
  if(r.Estado!="Pendiente"||r.EntregadoPorId==nav.UsuarioId)throw new ReglaThException("Solo otra cuenta autorizada revisa una entrega pendiente.");
  if(aprobar){var evidencias=await db.Set<AfEvidenciaOrden>().Include(e=>e.Adjunto).Where(e=>e.OrdenId==r.OrdenId&&!e.Adjunto.Anulado).ToListAsync();if(!evidencias.Any(e=>e.Fase is "Despues" or "Informe"))throw new ReglaThException("La aprobación requiere evidencia de Después o Informe.");foreach(var e in evidencias){var bytes=await File.ReadAllBytesAsync(archivos.Ruta(e.Adjunto));if(Convert.ToHexString(SHA256.HashData(bytes))!=e.Adjunto.Sha256)throw new ReglaThException("Una evidencia no coincide con su huella de integridad.");}}
  af.Version(r,version);r.Estado=aprobar?"Aprobada":"Devuelta";r.Observacion=observacion;r.Revisada=ActivoFijoService.Ahora;r.RevisadoPorId=nav.UsuarioId;
  await db.SaveChangesAsync();await tx.CommitAsync();
 }
 public async Task Reentregar(OrdenCierre x,string correccion)
 {
  await Exigir("af.sistemas.mantenimientos",AccionPermiso.Editar);ActivoFijoService.Validar(x);correccion=Texto(correccion);
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
  var o=await db.AfMantenimientos.SingleOrDefaultAsync(o=>o.Id==x.Id&&o.Estado==EstadoMantenimientoAf.Finalizado&&o.UsuarioTecnicoId==nav.UsuarioId)??throw new ReglaThException("Solo el técnico asignado corrige una entrega finalizada.");await Equipo(o.EquipoId);
  var ultima=await db.Set<AfRevisionOrden>().Where(r=>r.OrdenId==o.Id).OrderByDescending(r=>r.Id).FirstOrDefaultAsync();
  if(ultima?.Estado!="Devuelta")throw new ReglaThException("El coordinador debe devolver la entrega antes de corregirla.");
  var consumo=await db.AfMovimientosRepuesto.Where(m=>m.OrdenId==o.Id&&m.Tipo==TipoMovimientoRepuestoAf.Salida).SumAsync(m=>(decimal?)(m.Cantidad*m.CostoUnitario))??0;
  if(decimal.Round(x.Costo,2)!=x.Costo||x.Costo<decimal.Round(consumo,2))throw new ReglaThException("Revisa el costo y los repuestos aplicados.");
  af.Version(o,x.Version);o.Diagnostico=x.Diagnostico.Trim();o.Trabajo=x.Trabajo.Trim();o.Pruebas=x.Pruebas.Trim();o.Repuestos=x.Repuestos;o.Costo=x.Costo;
  await RegistrarEntrega(db,o,nav.UsuarioId,correccion);await db.SaveChangesAsync();await tx.CommitAsync();
 }
 public async Task<List<AfEvidenciaOrden>> Evidencias(int ordenId)
 {
  await Exigir("af.sistemas.mantenimientos");var o=await db.AfMantenimientos.AsNoTracking().SingleOrDefaultAsync(o=>o.Id==ordenId)??throw new ReglaThException("Orden no encontrada.");await Equipo(o.EquipoId);
  return await db.Set<AfEvidenciaOrden>().AsNoTracking().Include(x=>x.Adjunto).Where(x=>x.OrdenId==ordenId&&!x.Adjunto.Anulado).OrderBy(x=>x.Id).ToListAsync();
 }
 public async Task Adjuntar(int ordenId,string version,string fase,IFormFile archivo)
 {
  await Exigir("af.sistemas.mantenimientos",AccionPermiso.Editar);
  if(fase is not ("Antes" or "Despues" or "Informe"))throw new ReglaThException("Selecciona Antes, Después o Informe.");
  AfAdjunto? a=null;
  try{
   await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
   var o=await db.AfMantenimientos.SingleOrDefaultAsync(o=>o.Id==ordenId)??throw new ReglaThException("Orden no encontrada.");await Equipo(o.EquipoId);
   if(o.UsuarioTecnicoId!=nav.UsuarioId&&!await nav.PuedeAsync("af.sistemas.revision",AccionPermiso.Aprobar))throw new ReglaThException("Solo el técnico asignado o el coordinador adjuntan evidencias.");
   var ultima=await db.Set<AfRevisionOrden>().Where(x=>x.OrdenId==ordenId).OrderByDescending(x=>x.Id).FirstOrDefaultAsync();
   if(ultima?.Estado is "Aprobada" or "Pendiente")throw new ReglaThException("Las evidencias están en revisión o aprobadas. Solicita devolución antes de agregar otras.");
   af.Version(o,version);db.Entry(o).Property(x=>x.Descripcion).IsModified=true;
   a=await archivos.Guardar(archivo,o.EquipoId,CategoriaAdjuntoAf.Mantenimiento,nav.UsuarioId);
   db.Set<AfEvidenciaOrden>().Add(new(){Orden=o,Adjunto=a,Fase=fase});await db.SaveChangesAsync();await tx.CommitAsync();
  }catch{if(a!=null)archivos.Descartar(a);throw;}
 }
 public async Task<int> CerrarAnio(int equipoId,int anio,string observacion,Func<Task<string>> render)
 {
  await Exigir("af.sistemas.cierres",AccionPermiso.Aprobar);observacion=Texto(observacion);
  if(anio<1900||anio>=ActivoFijoService.Hoy.Year)throw new ReglaThException("Solo se cierran años anteriores al actual.");
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);await Equipo(equipoId);
  if(await db.Set<AfCierreAnual>().AnyAsync(c=>c.EquipoId==equipoId&&c.Anio==anio))throw new ReglaThException("Este año ya tiene un cierre aprobado. Consulta su copia conservada.");
  if(!await nav.PuedeAsync("af.sistemas.movimientos")||!await nav.PuedeAsync("af.sistemas.mantenimientos")||!await nav.PuedeAsync("af.sistemas.documentos"))throw new ReglaThException("El cierre requiere consultar movimientos, mantenimiento y documentos.");
  var desde=new DateOnly(anio,1,1);var hasta=desde.AddYears(1);
  if(await db.AfMantenimientos.AnyAsync(o=>o.EquipoId==equipoId&&o.Programada<hasta&&o.Estado!=EstadoMantenimientoAf.Cancelado&&(o.Estado!=EstadoMantenimientoAf.Finalizado||db.Set<AfRevisionOrden>().Any(r=>r.OrdenId==o.Id)&&!db.Set<AfRevisionOrden>().Any(r=>r.OrdenId==o.Id&&r.Estado=="Aprobada"))))throw new ReglaThException("Revisa órdenes pendientes y entregas sin aprobar antes del cierre anual.");
  var html=await render();html=html.Replace("</article>","<p><strong>Observaciones del cierre:</strong> "+System.Net.WebUtility.HtmlEncode(observacion)+"</p></article>");var c=new AfCierreAnual{EquipoId=equipoId,Anio=anio,Fecha=ActivoFijoService.Ahora,UsuarioId=nav.UsuarioId,Observacion=observacion,Html=html,Sha256=Hash(html)};db.Set<AfCierreAnual>().Add(c);await db.SaveChangesAsync();await tx.CommitAsync();return c.Id;
 }
 public async Task<AfAceptacionMovimiento> Aceptacion(int id)
 {
  return await db.Set<AfAceptacionMovimiento>().AsNoTracking().SingleOrDefaultAsync(a=>a.Id==id&&a.UsuarioDestinatarioId==nav.UsuarioId)??throw new ReglaThException("Aceptación no disponible para tu cuenta.");
 }
 public async Task ResponderAceptacion(int id,string version,bool aceptar,string observacion)
 {
  observacion=Texto(observacion);var a=await db.Set<AfAceptacionMovimiento>().SingleOrDefaultAsync(a=>a.Id==id&&a.UsuarioDestinatarioId==nav.UsuarioId&&a.Estado=="Pendiente")??throw new ReglaThException("Solo el destinatario puede responder una entrega pendiente.");
  af.Version(a,version);a.Estado=aceptar?"Aceptada":"Rechazada";a.Observacion=observacion;a.RespondidoPorId=nav.UsuarioId;a.Respondida=ActivoFijoService.Ahora;await db.SaveChangesAsync();
 }
 public async Task<int> VincularTicket(int ticketId,int equipoId,int? ordenId)
 {
  await Exigir("af.sistemas.inventario");await Exigir("af.sistemas.mantenimientos",AccionPermiso.Crear);
  try{await tickets.Obtener(ticketId);}catch(TicketException){throw new ReglaThException("No tienes acceso a ese ticket.");}
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);await Equipo(equipoId);
  if(ordenId.HasValue&&!await db.AfMantenimientos.AnyAsync(o=>o.Id==ordenId&&o.EquipoId==equipoId))throw new ReglaThException("La orden debe pertenecer al mismo equipo.");
  if(await db.Set<AfVinculoTicket>().AnyAsync(v=>v.TicketId==ticketId))throw new ReglaThException("El ticket ya está vinculado. Consulta su relación existente.");
  var v=new AfVinculoTicket{TicketId=ticketId,EquipoId=equipoId,OrdenId=ordenId,UsuarioId=nav.UsuarioId,Fecha=ActivoFijoService.Ahora};db.Set<AfVinculoTicket>().Add(v);await db.SaveChangesAsync();await tx.CommitAsync();return v.Id;
 }
 public async Task CrearOrdenTicket(int id,string version,int colaboradorId,DateOnly fecha,string descripcion)
 {
  await Exigir("af.sistemas.mantenimientos",AccionPermiso.Crear);descripcion=Texto(descripcion);
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
  var v=await db.Set<AfVinculoTicket>().SingleOrDefaultAsync(v=>v.Id==id)??throw new ReglaThException("Vínculo no encontrado.");await Equipo(v.EquipoId);
  try{await tickets.Obtener(v.TicketId);}catch(TicketException){throw new ReglaThException("No tienes acceso a ese ticket.");}
  if(v.OrdenId!=null)throw new ReglaThException("Este ticket ya tiene orden.");
  var tecnico=await db.ThEmpleados.AsNoTracking().SingleOrDefaultAsync(e=>e.Id==colaboradorId&&e.Activo&&e.UsuarioId!=null&&e.Usuario!.estado&&e.Usuario.Rol.estado&&(e.Usuario.Rol.nombre=="Auxiliar de Sistemas"||e.Usuario.Rol.nombre=="Sistemas"))??throw new ReglaThException("Selecciona un auxiliar activo con cuenta vinculada.");
  if(tecnico.UsuarioId!=nav.UsuarioId&&!await nav.PuedeAsync("af.sistemas.delegacion",AccionPermiso.Crear))throw new ReglaThException("Solo el coordinador delega en otra cuenta.");
  if(fecha<ActivoFijoService.Hoy||fecha.Year>2100)throw new ReglaThException("Selecciona una fecha vigente hasta el año 2100.");
  af.Version(v,version);v.Orden=new(){EquipoId=v.EquipoId,Tipo=TipoMantenimientoAf.Correctivo,Programada=fecha,Descripcion=descripcion,Tecnico=tecnico.NombreCompleto[..Math.Min(150,tecnico.NombreCompleto.Length)],UsuarioTecnicoId=tecnico.UsuarioId,RegistradoPorId=nav.UsuarioId,Comprobaciones=[new(){Actividad="Verificar falla reportada y resultado de la solución"}]};await db.SaveChangesAsync();await tx.CommitAsync();
 }
 public async Task<AfVinculoTicket?> VinculoParaTicket(int ticketId)
 {
  if(!await nav.PuedeAsync("af.sistemas.inventario"))return null;
  await tickets.Obtener(ticketId);return await db.Set<AfVinculoTicket>().AsNoTracking().Include(v=>v.Equipo).Include(v=>v.Orden).SingleOrDefaultAsync(v=>v.TicketId==ticketId);
 }
 public async Task Proponer(int equipoId,int anio,string reemplazo,string prioridad,decimal presupuesto,string justificacion)
 {
  await Exigir("af.sistemas.renovacion",AccionPermiso.Crear);await Equipo(equipoId);
  reemplazo=Texto(reemplazo,200);justificacion=Texto(justificacion);
  if(anio<ActivoFijoService.Hoy.Year||anio>2100||presupuesto<=0||presupuesto>999999999999m||decimal.Round(presupuesto,2)!=presupuesto||prioridad is not ("Alta" or "Media" or "Baja"))throw new ReglaThException("Revisa año, prioridad y presupuesto válido con dos decimales.");
  if(await db.Set<AfPropuestaRenovacion>().AnyAsync(p=>p.EquipoId==equipoId&&p.Anio==anio&&p.Estado=="Pendiente"))throw new ReglaThException("Ya existe una propuesta pendiente para este equipo y año.");
  db.Set<AfPropuestaRenovacion>().Add(new(){EquipoId=equipoId,Anio=anio,Reemplazo=reemplazo,Prioridad=prioridad,Presupuesto=presupuesto,Justificacion=justificacion,Fecha=ActivoFijoService.Ahora,SolicitanteId=nav.UsuarioId});await db.SaveChangesAsync();
 }
 public async Task DecidirRenovacion(int id,string version,bool aprobar,string observacion)
 {
  await Exigir("af.sistemas.renovacion",AccionPermiso.Aprobar);observacion=Texto(observacion);
  var p=await db.Set<AfPropuestaRenovacion>().SingleOrDefaultAsync(p=>p.Id==id&&p.Estado=="Pendiente")??throw new ReglaThException("Propuesta no disponible.");await Equipo(p.EquipoId);
  if(p.SolicitanteId==nav.UsuarioId)throw new ReglaThException("Otra cuenta autorizada debe decidir la propuesta.");
  af.Version(p,version);p.Estado=aprobar?"Aprobada":"Rechazada";p.Decision=ActivoFijoService.Ahora;p.AprobadorId=nav.UsuarioId;p.Observacion=observacion;await db.SaveChangesAsync();
 }
 public async Task VerificarSoftware(AfVerificacionSoftware x)
 {
  await Exigir("af.sistemas.verificacion",AccionPermiso.Crear);await Equipo(x.EquipoId);
  x.VersionSistema=Texto(x.VersionSistema,200);x.Antivirus=Texto(x.Antivirus,200);x.Observacion=Texto(x.Observacion);x.Aplicaciones=Texto(x.Aplicaciones);
  if(x.FechaFirmas.Year<1900||x.FechaFirmas>ActivoFijoService.Hoy)throw new ReglaThException("La fecha de firmas debe ser válida y no futura.");
  x.Id=0;x.UsuarioId=nav.UsuarioId;x.Fecha=ActivoFijoService.Ahora;db.Set<AfVerificacionSoftware>().Add(x);await db.SaveChangesAsync();
 }
}
