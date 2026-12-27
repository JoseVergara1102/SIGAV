using Microsoft.EntityFrameworkCore;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Services.TalentoHumano;
using Sigav.Services.Tickets;
namespace Sigav.Services.ActivoFijo;
public partial class ActivoFijoService
{
 public async Task RevalidarDisponibilidad(AfEquipo equipo)=>equipo.Estado=await RetornoSeguro(equipo,equipo.Estado);
 private async Task<EstadoEquipo> RetornoSeguro(AfEquipo e,EstadoEquipo propuesto)
 {
  if(propuesto is not EstadoEquipo.Disponible and not EstadoEquipo.Asignado)return propuesto;
  try{await ValidarLiberacion(e);return propuesto;}catch(ReglaThException){return EstadoEquipo.FueraServicio;}
 }
 private async Task ValidarLiberacion(AfEquipo e)
 {
  await SinSalidaExterna(e.Id);if(e.Especialidad==EspecialidadAf.Sistemas)return;
  if(await db.AfEventos.AnyAsync(v=>v.EquipoId==e.Id&&v.Inmoviliza&&v.Estado!=EstadoEventoAf.Cerrado))throw new ReglaThException("El activo tiene un evento de seguridad con inmovilización pendiente de resolver.");
  var controles=await db.AfControles.Where(c=>c.EquipoId==e.Id&&!c.Anulado).GroupBy(c=>c.Tipo).Select(g=>g.OrderByDescending(c=>c.Fecha).ThenByDescending(c=>c.Id).First()).ToListAsync();
  if(controles.Any(c=>c.Resultado==ResultadoControlAf.NoConforme))throw new ReglaThException("Existe un control no conforme sin un control posterior conforme del mismo tipo.");
  if(e.RequiereCalibracion&&!controles.Any(c=>c.Tipo==TipoControlAf.Calibracion&&c.Resultado==ResultadoControlAf.Conforme&&c.ProximaFecha>=Hoy))throw new ReglaThException("El activo requiere una calibración documentada conforme y vigente antes de declararlo operativo.");
 }
 public async Task RegistrarControl(AfControlTecnico x,int? ticketId=null)
 {
  Validar(x);if(x.Fecha.Year<1900||x.Fecha>Hoy||x.ProximaFecha<=x.Fecha||x.ProximaFecha?.Year>2100)throw new ReglaThException("Revisa la fecha del control y su próxima vigencia.");
  if(x.Tipo==TipoControlAf.Calibracion&&(string.IsNullOrWhiteSpace(x.Certificado)||string.IsNullOrWhiteSpace(x.Laboratorio)))throw new ReglaThException("Para calibración registra la referencia del certificado y el laboratorio.");
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);var e=await Equipo(x.EquipoId);if(e.RequiereCalibracion&&x.Tipo==TipoControlAf.Calibracion&&x.ProximaFecha==null)throw new ReglaThException("Indica la próxima fecha para controlar la vigencia de calibración.");
  var c=new AfControlTecnico{EquipoId=e.Id,Tipo=x.Tipo,Resultado=x.Resultado,Fecha=x.Fecha,ProximaFecha=x.ProximaFecha,Responsable=x.Responsable.Trim(),Laboratorio=N(x.Laboratorio),Certificado=N(x.Certificado),Hallazgos=x.Hallazgos.Trim(),Medicion=N(x.Medicion),UsuarioId=UsuarioId,Registrado=Ahora};db.AfControles.Add(c);
  var antes=FotoEstado(e);if(c.Resultado==ResultadoControlAf.NoConforme&&e.Estado!=EstadoEquipo.EnMantenimiento)e.Estado=EstadoEquipo.FueraServicio;Movimiento(e,TipoMovimientoAf.Mantenimiento,$"Control {c.Tipo}: {c.Resultado}; fecha {c.Fecha:dd/MM/yyyy}.",antes);if(ticketId.HasValue)await SincronizacionGestion.RegistroTecnico(db,ticketId.Value,e,UsuarioId,$"Control técnico registrado en el activo: {TextosAf.Control(c.Tipo)}, resultado {TextosAf.Resultado(c.Resultado).ToLowerInvariant()}.");await db.SaveChangesAsync();await tx.CommitAsync();
 }
 public async Task RegistrarEvento(AfEventoSeguridad x,int? ticketId=null)
 {
  x.Codigo="TV-"+Guid.NewGuid().ToString("N")[..12].ToUpperInvariant();Validar(x);if(x.Fecha.Year<1900||x.Fecha>Hoy||x.FechaLimite?.Year>2100||x.FechaLimite<x.Fecha)throw new ReglaThException("Revisa la fecha del evento y su fecha de seguimiento.");
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);var e=await Equipo(x.EquipoId);var antes=FotoEstado(e);
  db.AfEventos.Add(new(){Codigo=x.Codigo,EquipoId=e.Id,Tipo=x.Tipo,Fecha=x.Fecha,FechaLimite=x.FechaLimite,Descripcion=x.Descripcion.Trim(),MedidasInmediatas=x.MedidasInmediatas.Trim(),Responsable=x.Responsable.Trim(),Inmoviliza=x.Inmoviliza,UsuarioId=UsuarioId});
  if(x.Inmoviliza&&e.Estado!=EstadoEquipo.EnMantenimiento)e.Estado=EstadoEquipo.FueraServicio;Movimiento(e,TipoMovimientoAf.Disponibilidad,$"Evento de seguridad {x.Codigo}; inmovilización: {(x.Inmoviliza?"sí":"no")}.",antes);if(ticketId.HasValue)await SincronizacionGestion.RegistroTecnico(db,ticketId.Value,e,UsuarioId,$"Seguimiento de tecnovigilancia {x.Codigo} abierto"+(x.Inmoviliza?"; el activo queda fuera de uso hasta resolverlo.":"."));await db.SaveChangesAsync();await tx.CommitAsync();
 }
 public async Task GestionarEvento(int id,string version,string analisis,string accion,string? referencia,DateOnly? reporte,bool cerrar)
 {
  if(string.IsNullOrWhiteSpace(analisis)||analisis.Length>3000||string.IsNullOrWhiteSpace(accion)||accion.Length>3000||referencia?.Length>100||reporte>Hoy||reporte?.Year<1900||reporte.HasValue!=!string.IsNullOrWhiteSpace(referencia))throw new ReglaThException("Completa análisis y acciones; si hubo reporte externo indica tanto fecha como referencia.");
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);var e=await db.AfEventos.SingleOrDefaultAsync(e=>e.Id==id&&e.Estado!=EstadoEventoAf.Cerrado)??throw new ReglaThException("Evento no disponible.");Version(e,version);e.Analisis=analisis.Trim();e.AccionCorrectiva=accion.Trim();e.ReferenciaExterna=N(referencia);e.FechaReporte=reporte;e.Estado=cerrar?EstadoEventoAf.Cerrado:EstadoEventoAf.EnInvestigacion;if(cerrar)e.Cierre=Ahora;
  var equipo=await Equipo(e.EquipoId);Movimiento(equipo,TipoMovimientoAf.Actualizacion,$"Evento {e.Codigo}: {e.Estado}.",FotoEstado(equipo));await db.SaveChangesAsync();await tx.CommitAsync();
 }
 public async Task MovimientoRepuesto(int id,string version,TipoMovimientoRepuestoAf tipo,decimal cantidad,decimal costo,int? ordenId,string motivo)
 {
  if(!Enum.IsDefined(tipo)||cantidad<=0||cantidad>1000000||decimal.Round(cantidad,2)!=cantidad||costo<0||costo>999999999999||decimal.Round(costo,2)!=costo||string.IsNullOrWhiteSpace(motivo)||motivo.Length>1000)throw new ReglaThException("Usa cantidades positivas y costos no negativos con dos decimales; indica el motivo.");
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);var r=await db.AfRepuestos.SingleOrDefaultAsync(r=>r.Id==id&&r.Activo)??throw new ReglaThException("Repuesto no disponible.");Version(r,version);
  if(tipo==TipoMovimientoRepuestoAf.Salida){var o=await db.AfMantenimientos.SingleOrDefaultAsync(o=>o.Id==ordenId&&o.Estado==EstadoMantenimientoAf.EnCurso)??throw new ReglaThException("Asocia la salida a una orden de esta área que esté en curso.");if(r.Existencia<cantidad)throw new ReglaThException("Existencias insuficientes.");costo=r.CostoPromedio;r.Existencia-=cantidad;ordenId=o.Id;}
  else{if(r.Existencia+cantidad>1000000000)throw new ReglaThException("La existencia excede el límite del almacén.");r.CostoPromedio=decimal.Round((r.Existencia*r.CostoPromedio+cantidad*costo)/(r.Existencia+cantidad),2);r.Existencia+=cantidad;ordenId=null;}
  db.AfMovimientosRepuesto.Add(new(){RepuestoId=r.Id,OrdenId=ordenId,Tipo=tipo,Cantidad=cantidad,CostoUnitario=costo,Motivo=motivo.Trim(),UsuarioId=UsuarioId,Fecha=Ahora});await db.SaveChangesAsync();await tx.CommitAsync();
 }
}
