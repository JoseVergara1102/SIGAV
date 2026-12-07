using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Services.TalentoHumano;
namespace Sigav.Services;
public class NotificacionesService(SigavSeguridadContext db,NavegacionService nav,TalentoHumanoService th)
{
 private static string Clave(string texto)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(texto)));
 public async Task<List<NotificacionPendienteVista>> Pendientes()
 {
  var usuario=nav.UsuarioId;
  var leidas=(await db.Database.SqlQuery<string>($"SELECT Clave AS [Value] FROM dbo.NavNotificacionesLeidas WHERE UsuarioId={usuario}").ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase);
  var lista=new List<NotificacionPendienteVista>();
  var recepciones=await db.Set<AfAceptacionMovimiento>().AsNoTracking().Where(a=>a.UsuarioDestinatarioId==usuario&&a.Estado=="Pendiente").Select(a=>new{a.Id,a.Movimiento.Equipo.Codigo}).ToListAsync();
  foreach(var a in recepciones)lista.Add(new(Clave($"aceptacion:{a.Id}"),"Confirmar entrega · "+a.Codigo,"Revisa el equipo y confirma conformidad u observaciones.",$"/ActivoFijo/ControlSistemas/Aceptacion/{a.Id}","Activo fijo"));
  if(await nav.PuedeAsync("af.sistemas.control")){
   var revisa=await nav.PuedeAsync("af.sistemas.revision",AccionPermiso.Aprobar);
   var entregas=await db.Set<AfRevisionOrden>().AsNoTracking().Where(r=>!db.Set<AfRevisionOrden>().Any(s=>s.OrdenId==r.OrdenId&&s.Id>r.Id)&&(revisa&&r.Estado=="Pendiente"&&r.EntregadoPorId!=usuario||r.Estado=="Devuelta"&&r.EntregadoPorId==usuario)).Select(r=>new{r.Id,r.OrdenId,r.Estado,r.Observacion}).ToListAsync();
   foreach(var r in entregas)lista.Add(new(Clave($"revision:{r.Id}:{r.Estado}"),$"MT-{r.OrdenId:D6} · "+(r.Estado=="Devuelta"?"Informe devuelto":"Entrega por revisar"),r.Estado=="Devuelta"?r.Observacion:"Revisa el informe y las evidencias del auxiliar.",$"/ActivoFijo/ControlSistemas/Orden/{r.OrdenId}","Mantenimiento"));
  }
  if(await nav.PuedeAsync("af.sistemas.mantenimientos")){
   var ordenes=await db.AfMantenimientos.IgnoreQueryFilters().AsNoTracking().Where(o=>!o.Eliminado&&o.Equipo.Especialidad==EspecialidadAf.Sistemas&&o.UsuarioTecnicoId==usuario&&(o.Estado==EstadoMantenimientoAf.Programado||o.Estado==EstadoMantenimientoAf.EnCurso)).OrderBy(o=>o.Programada).Select(o=>new{o.Id,o.Programada,Equipo=o.Equipo.Nombre,o.RecepcionTecnico,AsignacionId=db.AfMovimientos.Where(m=>m.OrdenId==o.Id&&m.Motivo.StartsWith("Delegación de MT-")).Max(m=>(int?)m.Id)}).ToListAsync();
   foreach(var o in ordenes)lista.Add(new(Clave($"mantenimiento:{o.Id}:{o.Programada:yyyyMMdd}"+(o.AsignacionId.HasValue?$":asignacion:{o.AsignacionId}":"")),$"Orden MT-{o.Id:D6} · {o.Equipo}",$"{o.Programada:dd/MM/yyyy} · "+(o.RecepcionTecnico.HasValue?"Recepción confirmada":"Nueva asignación pendiente de recibir"),$"/ActivoFijo/Mantenimientos/Detalle/{o.Id}","Mantenimiento"));
  }
  var alertas=new List<Sigav.Areas.TalentoHumano.Models.AlertaTh>();
  if(await nav.PuedeAsync("th.alertas"))alertas=await th.Alertas();
  else if(await nav.PuedeAsync("th.portal")){var empleado=await th.MiEmpleado();if(empleado!=null)alertas=await th.Alertas(empleado.Id);}
  foreach(var a in alertas)lista.Add(new(Clave($"th:{a.Tipo}:{a.Destino}:{a.Fecha:yyyyMMdd}:{a.Estado}"),a.Tipo+" · "+a.Titulo,a.Detalle+$" · {a.Fecha:dd/MM/yyyy} · "+a.Estado,a.Destino,"Talento Humano"));
  foreach(var a in await db.Avisos.AsNoTracking().Where(a=>a.Activo&&a.Titulo!="Una plataforma para todos los procesos").OrderByDescending(a=>a.Fecha).ToListAsync())
   lista.Add(new(Clave($"aviso:{a.Id}:{a.Fecha:O}:{a.Titulo}:{a.Contenido}"),a.Titulo,a.Contenido+" · "+a.Fecha.ToString("dd/MM/yyyy"),"","Institucional"));
  return lista.Where(a=>!leidas.Contains(a.Clave)).DistinctBy(a=>a.Clave).ToList();
 }
 public async Task<bool> MarcarLeida(string clave)
 {
  if(clave.Length!=64||!clave.All(Uri.IsHexDigit))return false;
  var pendientes=await Pendientes();
  if(!pendientes.Any(a=>a.Clave==clave)){
   return await db.Database.SqlQuery<int>($"SELECT COUNT(*) AS [Value] FROM dbo.NavNotificacionesLeidas WHERE UsuarioId={nav.UsuarioId} AND Clave={clave}").SingleAsync()>0;
  }
  await db.Database.ExecuteSqlInterpolatedAsync($"EXEC dbo.usp_NavNotificacion_MarcarLeida @UsuarioId={nav.UsuarioId},@Clave={clave}");
  return true;
 }
}
