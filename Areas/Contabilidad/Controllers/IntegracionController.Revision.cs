using Microsoft.AspNetCore.Mvc;
using Sigav.Areas.Contabilidad.Models;
using Sigav.Models.Navegacion;
using Sigav.Security;
namespace Sigav.Areas.Contabilidad.Controllers;
public partial class IntegracionController
{
 [HttpGet]public async Task<IActionResult> Validacion(string? origen=null,string? q=null,string? estado=null,DateOnly? desde=null,DateOnly? hasta=null,int pagina=1)
 {
  if(!ModelState.IsValid||q?.Length>150)return BadRequest("Revisa los filtros enviados.");pagina=Math.Max(1,pagina);
  return View(new ListaCn{Titulo="Validación entre módulos",Seccion="INTEGRACIÓN",Descripcion="Revisa documentos, asientos reales y datos financieros de activos antes de contabilizar.",Tipo=origen,Q=q,Estado=estado,Desde=desde,Hasta=hasta,Pagina=pagina,Datos=await S.ValidarIntegracion(origen,q,estado,desde,hasta,pagina)});
 }
 [HttpGet,Permiso(AccionPermiso.Exportar)]public async Task<IActionResult> ExportarValidacion(string? origen=null,string? q=null,string? estado=null,DateOnly? desde=null,DateOnly? hasta=null)=>Csv((await S.ValidarIntegracion(origen,q,estado,desde,hasta,1,true)).Tables[0],"validacion-modulos");
 [HttpGet]public async Task<IActionResult> Centros(string? origen=null,string? q=null,int pagina=1)
 {
  if(!ModelState.IsValid||q?.Length>150)return BadRequest("Revisa los filtros enviados.");pagina=Math.Max(1,pagina);
  return View(new ListaCn{Titulo="Equivalencias de centros",Seccion="INTEGRACIÓN",Descripcion="Relaciona los centros de los módulos con los centros contables. Se conserva la información de origen.",Tipo=origen,Q=q,Pagina=pagina,Datos=await S.CentrosOrigen(origen,q,pagina)});
 }
 [HttpPost,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> GuardarCentro(string origen,string clave,int? centroId,string? version)
 {
  if(!ModelState.IsValid)return BadRequest("Revisa el centro seleccionado.");
  if(await Intentar(async()=>await S.CentroOrigen(origen,clave,centroId,version)))Mensaje("Equivalencia guardada. Busca nuevamente los hechos para actualizar los pendientes; los comprobantes contabilizados se conservan.");else ErrorAccion();
  return RedirectToAction(nameof(Centros),new{origen});
 }
}
