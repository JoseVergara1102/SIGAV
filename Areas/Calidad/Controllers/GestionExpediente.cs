using Microsoft.AspNetCore.Mvc;
using Sigav.Areas.Calidad.Models;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services.TalentoHumano;
namespace Sigav.Areas.Calidad.Controllers;
public abstract partial class GestionCalidadController
{
 [HttpGet,Permiso(AccionPermiso.Exportar),ServiceFilter(typeof(PdfInstitucionalFilter))]
 public async Task<IActionResult> Expediente(int id)
 {
  var result=await Detalle(id);if(result is not ViewResult{Model:CalDetalle detalle})return result;
  var reporte=await HttpContext.RequestServices.GetRequiredService<TalentoHumanoService>().Reporte("Expediente de Calidad",detalle.Registro.Codigo+" · "+detalle.Registro.Titulo);
  return View(Carpeta+"Expediente.cshtml",new CalExpedienteVista(detalle,(List<CalVinculoVista>)ViewBag.Vinculos,reporte));
 }
}
