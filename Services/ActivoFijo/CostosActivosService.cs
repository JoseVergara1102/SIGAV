using Microsoft.EntityFrameworkCore;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Data;
using Sigav.Services.TalentoHumano;
namespace Sigav.Services.ActivoFijo;
public class CostosActivosService(SigavSeguridadContext db,NavegacionService nav)
{
 public async Task<CostosActivos> Consultar(DateOnly? corte=null,int? ubicacionId=null,int? categoriaId=null,int? responsableId=null)
 {
  if(!await nav.PuedeAsync("af.sistemas.inventario")||!await nav.PuedeAsync("af.sistemas.mantenimientos"))throw new ReglaThException("Requieres consultar inventario y mantenimientos para analizar costos.");
  var fecha=corte??ActivoFijoService.Hoy;if(fecha.Year<1900||fecha>ActivoFijoService.Hoy)throw new ReglaThException("Selecciona un corte entre 1900 y la fecha actual.");
  var equipos=db.AfEquipos.AsNoTracking().Where(e=>e.Activo&&e.Estado!=EstadoEquipo.Baja&&(ubicacionId==null||e.UbicacionId==ubicacionId)&&(categoriaId==null||e.CategoriaId==categoriaId)&&(responsableId==null||e.ResponsableId==responsableId));
  if(await equipos.CountAsync()>10000)throw new ReglaThException("Aplica filtros para analizar hasta 10000 activos.");
  var ordenes=db.AfMantenimientos.Where(o=>o.Estado==EstadoMantenimientoAf.Finalizado&&o.Cierre!=null&&o.Cierre<=fecha);
  var filas=await equipos.Select(e=>new{e.Id,e.Codigo,e.Nombre,Categoria=e.Categoria.Nombre,Ubicacion=e.Ubicacion.Dependencia.Sede.Nombre+" · "+e.Ubicacion.Dependencia.Nombre+" · "+e.Ubicacion.Nombre,Responsable=e.ResponsableId==null?e.ResponsableGenerico??"Sin responsable":e.Responsable!.Nombres+" "+e.Responsable.Apellidos,e.Costo,Mantenimiento=ordenes.Where(o=>o.EquipoId==e.Id).Sum(o=>(decimal?)o.Costo)??0,Ordenes=ordenes.Count(o=>o.EquipoId==e.Id)}).ToListAsync();
  return new(){Corte=fecha,UbicacionId=ubicacionId,CategoriaId=categoriaId,ResponsableId=responsableId,Filas=filas.Select(e=>new CostoActivoFila(e.Id,e.Codigo,e.Nombre,e.Categoria,e.Ubicacion,e.Responsable,e.Costo,e.Mantenimiento,e.Ordenes)).OrderByDescending(e=>e.Total).ThenBy(e=>e.Codigo).ToList()};
 }
}