using Microsoft.EntityFrameworkCore;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Data;
namespace Sigav.Services.ActivoFijo;
public class RevisionTecnologicaService(SigavSeguridadContext db,NavegacionService nav)
{
 public async Task<RevisionTecnologica> Consultar(string? q,int? ubicacionId,int pagina=1)
 {
  if(!await nav.PuedeAsync("af.sistemas.inventario"))throw new Sigav.Services.TalentoHumano.ReglaThException("Tu rol requiere consultar el inventario para acceder a la revisión tecnológica.");
  q=string.IsNullOrWhiteSpace(q)?null:q.Trim();if(q?.Length>100)throw new Sigav.Services.TalentoHumano.ReglaThException("La búsqueda admite hasta 100 caracteres.");
  var hoy=ActivoFijoService.Hoy;var desde=hoy.AddDays(-89);var inicio=Sigav.Services.TalentoHumano.RelojTh.Inicio(desde);var fin=Sigav.Services.TalentoHumano.RelojTh.Inicio(hoy.AddDays(1));
  var m=new RevisionTecnologica{Corte=hoy,Q=q,UbicacionId=ubicacionId,Pagina=Math.Clamp(pagina,1,100000),CostosVisibles=await nav.PuedeAsync("af.sistemas.mantenimientos"),FallasVisibles=await nav.PuedeAsync("af.sistemas.incidencias")};
  var query=db.AfEquipos.AsNoTracking().Include(e=>e.Ubicacion).ThenInclude(u=>u.Dependencia).ThenInclude(d=>d.Sede).Where(e=>e.Activo&&e.Estado!=EstadoEquipo.Baja&&(ubicacionId==null||e.UbicacionId==ubicacionId)&&(q==null||e.Codigo.Contains(q)||e.Nombre.Contains(q)||e.Serie!=null&&e.Serie.Contains(q)));
  m.Total=await query.CountAsync();var equipos=await query.OrderBy(e=>e.Estado==EstadoEquipo.FueraServicio?0:1).ThenBy(e=>e.Condicion==CondicionEquipo.Malo?0:e.Condicion==CondicionEquipo.Regular?1:2).ThenBy(e=>e.Criticidad==CriticidadEquipo.Alta?0:e.Criticidad==CriticidadEquipo.Media?1:2).ThenBy(e=>e.PuestaServicio??e.FechaCompra??DateOnly.MaxValue).ThenBy(e=>e.Id).Skip((m.Pagina-1)*15).Take(15).ToListAsync();
  var ids=equipos.Select(e=>e.Id).ToList();var fallas=new Dictionary<int,int>();var costos=new Dictionary<int,decimal>();var ordenes=new Dictionary<int,int>();
  if(m.FallasVisibles)fallas=await db.AfIncidencias.Where(i=>ids.Contains(i.EquipoId)&&i.Fecha>=inicio&&i.Fecha<fin).GroupBy(i=>i.EquipoId).Select(g=>new{Id=g.Key,Total=g.Count()}).ToDictionaryAsync(g=>g.Id,g=>g.Total);
  if(m.CostosVisibles){var gastos=await db.AfMantenimientos.Where(o=>ids.Contains(o.EquipoId)&&o.Estado==EstadoMantenimientoAf.Finalizado&&o.Cierre>=desde&&o.Cierre<=hoy).GroupBy(o=>o.EquipoId).Select(g=>new{Id=g.Key,Costo=g.Sum(o=>o.Costo),Total=g.Count()}).ToListAsync();costos=gastos.ToDictionary(g=>g.Id,g=>g.Costo);ordenes=gastos.ToDictionary(g=>g.Id,g=>g.Total);}
  foreach(var e in equipos)
  {
   var fecha=e.PuestaServicio??e.FechaCompra;int? meses=fecha==null?null:Math.Max(0,(hoy.Year-fecha.Value.Year)*12+hoy.Month-fecha.Value.Month-(hoy.Day<fecha.Value.Day?1:0));
   var f=new FilaRevisionTecnologica{Equipo=e,MesesServicio=meses,VidaUtilCumplida=meses>=e.VidaUtilMeses,Incidencias90Dias=fallas.GetValueOrDefault(e.Id),Costo90Dias=costos.GetValueOrDefault(e.Id),Mantenimientos90Dias=ordenes.GetValueOrDefault(e.Id)};
   if(e.Estado==EstadoEquipo.FueraServicio)f.Motivos.Add("Fuera de servicio");if(e.Condicion is CondicionEquipo.Regular or CondicionEquipo.Malo)f.Motivos.Add("Condición física: "+e.Condicion);
   if(f.VidaUtilCumplida)f.Motivos.Add("Vida útil registrada cumplida");if(f.Incidencias90Dias>=3)f.Motivos.Add("3 o más incidencias en 90 días");
   if(e.Costo>0&&f.Costo90Dias>=e.Costo*.4m)f.Motivos.Add("Mantenimiento en 90 días ≥ 40 % del costo registrado");
   m.Filas.Add(f);
  }
  return m;
 }
}
