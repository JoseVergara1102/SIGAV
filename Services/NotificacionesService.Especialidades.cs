using Microsoft.EntityFrameworkCore;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Models.Navegacion;
using Sigav.Services.ActivoFijo;
using Sigav.Services.Tickets;
namespace Sigav.Services;
public partial class NotificacionesService
{
 // Órdenes propias de Mantenimiento y Biomédica, y vencimientos técnicos para quien coordina cada área.
 private async Task<List<NotificacionPendienteVista>> AvisosEspecialidades()
 {
  var lista=new List<NotificacionPendienteVista>();var usuario=nav.UsuarioId;var hoy=ActivoFijoService.Hoy;
  foreach(var especialidad in new[]{EspecialidadAf.Mantenimiento,EspecialidadAf.Biomedica})
  {
   var prefijo=SincronizacionGestion.Prefijo(SincronizacionGestion.Codigo(especialidad))!;var sufijo=especialidad.ToString();var area=especialidad==EspecialidadAf.Biomedica?"Biomédica":"Mantenimiento";
   if(await nav.PuedeAsync(prefijo+".mantenimientos"))
   {
    var ordenes=await db.AfMantenimientos.IgnoreQueryFilters().AsNoTracking().Where(o=>!o.Eliminado&&o.Equipo.Especialidad==especialidad&&o.UsuarioTecnicoId==usuario&&(o.Estado==EstadoMantenimientoAf.Programado||o.Estado==EstadoMantenimientoAf.EnCurso)).OrderBy(o=>o.Programada).Select(o=>new{o.Id,o.Programada,Equipo=o.Equipo.Nombre,o.RecepcionTecnico,AsignacionId=db.AfMovimientos.Where(m=>m.OrdenId==o.Id&&m.Motivo.StartsWith("Delegación de MT-")).Max(m=>(int?)m.Id),Desde=db.AfMovimientos.Where(m=>m.OrdenId==o.Id&&(m.Motivo.StartsWith("Delegación de MT-")||m.Motivo.StartsWith("Programación de MT-"))).Max(m=>(DateTimeOffset?)m.Fecha)}).ToListAsync();
    foreach(var o in ordenes)lista.Add(new(Clave($"mantenimiento:{o.Id}:{o.Programada:yyyyMMdd}"+(o.AsignacionId.HasValue?$":asignacion:{o.AsignacionId}":"")),$"Orden MT-{o.Id:D6} · {o.Equipo}",$"{o.Programada:dd/MM/yyyy} · "+(o.RecepcionTecnico.HasValue?"Recepción confirmada":"Nueva asignación pendiente de recibir"),$"/ActivoFijo/Mantenimientos{sufijo}/Detalle/{o.Id}",area,o.Desde));
   }
   void Agregar(string tipo,List<(int Id,DateOnly Fecha)> filas,string titulo,string detalle,string destino)
   {
    if(filas.Count==0)return;
    // La clave cambia cuando aparece un vencimiento nuevo; así el aviso vuelve a mostrarse aunque el anterior esté leído.
    lista.Add(new(Clave($"{prefijo}:{tipo}:{string.Join(',',filas.Select(f=>f.Id).Order())}"),$"{area} · {titulo}: {filas.Count}",detalle+$" Desde el {filas.Min(f=>f.Fecha):dd/MM/yyyy}.",destino,area,Sigav.Services.TalentoHumano.RelojTh.Inicio(filas.Min(f=>f.Fecha))));
   }
   if(await nav.PuedeAsync(prefijo+".controles",AccionPermiso.Anular))
   {
    var controles=await db.AfControles.IgnoreQueryFilters().AsNoTracking().Where(c=>c.Equipo.Especialidad==especialidad&&!c.Anulado&&c.Equipo.Activo&&c.Equipo.Estado!=EstadoEquipo.Baja&&c.ProximaFecha<hoy&&!db.AfControles.Any(n=>n.EquipoId==c.EquipoId&&n.Tipo==c.Tipo&&!n.Anulado&&(n.Fecha>c.Fecha||n.Fecha==c.Fecha&&n.Id>c.Id))).Select(c=>new{c.Id,Fecha=c.ProximaFecha!.Value}).ToListAsync();
    Agregar("controles",controles.Select(c=>(c.Id,c.Fecha)).ToList(),"controles técnicos vencidos","Programa la calibración, inspección o ronda pendiente.",$"/ActivoFijo/Controles{sufijo}?vigencia=vencidos");
   }
   if(await nav.PuedeAsync(prefijo+".contratos",AccionPermiso.Editar))
   {
    var contratos=await db.AfContratosServicio.IgnoreQueryFilters().AsNoTracking().Where(c=>c.Especialidad==especialidad&&c.Activo&&c.Fin<hoy).Select(c=>new{c.Id,c.Fin}).ToListAsync();
    Agregar("contratos",contratos.Select(c=>(c.Id,c.Fin)).ToList(),"contratos de servicio vencidos","Renueva la cobertura o desactiva el contrato.",$"/ActivoFijo/Contratos{sufijo}");
   }
   if(especialidad==EspecialidadAf.Biomedica&&await nav.PuedeAsync(prefijo+".tecnovigilancia",AccionPermiso.Aprobar))
   {
    var eventos=await db.AfEventos.IgnoreQueryFilters().AsNoTracking().Where(e=>e.Equipo.Especialidad==especialidad&&e.Estado!=EstadoEventoAf.Cerrado&&e.FechaLimite<hoy).Select(e=>new{e.Id,Fecha=e.FechaLimite!.Value}).ToListAsync();
    Agregar("eventos",eventos.Select(e=>(e.Id,e.Fecha)).ToList(),"seguimientos de tecnovigilancia vencidos","Actualiza el análisis y las acciones del evento.","/ActivoFijo/EventosBiomedica");
   }
  }
  return lista;
 }
}
