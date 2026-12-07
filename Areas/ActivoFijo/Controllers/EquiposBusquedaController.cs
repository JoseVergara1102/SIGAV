using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Data;
using Sigav.Security;
using Sigav.Services;
using Sigav.Areas.ActivoFijo.Models;
namespace Sigav.Areas.ActivoFijo.Controllers;
[Area("ActivoFijo"),AccesoSesion,ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public class EquiposBusquedaController(SigavSeguridadContext db,NavegacionService nav):Controller
{
 [HttpGet]public async Task<IActionResult> Buscar(string modulo,string? q,int pagina=1)
 {
  var permitidos=new[]{"af.sistemas.gestion","af.sistemas.salidas","af.sistemas.inventario","af.sistemas.movimientos","af.sistemas.mantenimientos","af.sistemas.incidencias","af.sistemas.licencias","af.sistemas.conteos","af.sistemas.documentos","af.sistemas.bajas","af.sistemas.etiquetas"};
  if(!permitidos.Concat(permitidos.Select(c=>c.Replace("af.sistemas.","af.mantenimiento."))).Concat(permitidos.Select(c=>c.Replace("af.sistemas.","af.biomedica."))).Concat(new[]{"af.mantenimiento.controles","af.biomedica.controles","af.biomedica.tecnovigilancia","af.mantenimiento.repuestos","af.biomedica.repuestos","af.mantenimiento.contratos","af.biomedica.contratos","af.mantenimiento.capacitaciones","af.biomedica.capacitaciones"}).Contains(modulo)||!await nav.PuedeAsync(modulo))return Forbid();
  q=q?.Trim()??"";if(q.Length>100||pagina<1||pagina>10000)return BadRequest();
  var c=db.AfEquipos.AsNoTracking().Where(e=>e.Activo&&e.Estado!=EstadoEquipo.Baja&&(q==""||e.Codigo.Contains(q)||e.Nombre.Contains(q)||e.Serie!=null&&e.Serie.Contains(q)||e.Hostname!=null&&e.Hostname.Contains(q)));
  var tamano=(await HttpContext.RequestServices.GetRequiredService<ConfiguracionBusqueda>().Obtener()).Resultados;
  return Json(new{total=await c.CountAsync(),pagina,tamano,filas=await c.OrderBy(e=>e.Codigo).ThenBy(e=>e.Id).Skip((pagina-1)*tamano).Take(tamano).Select(e=>new{e.Id,texto=e.Codigo+" · "+e.Nombre,serie=e.Serie??"Sin serie",ubicacion=e.Ubicacion.Nombre}).ToListAsync()});
 }
}
