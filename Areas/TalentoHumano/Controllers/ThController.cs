using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Services;
using Sigav.Services.TalentoHumano;
namespace Sigav.Areas.TalentoHumano.Controllers;
[Area("TalentoHumano"),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None),ServiceFilter(typeof(ThExceptionFilter)),ServiceFilter(typeof(PdfInstitucionalFilter))]
public abstract class ThController(SigavSeguridadContext db,NavegacionService nav,TalentoHumanoService th,ILogger logger):Controller
{
 protected SigavSeguridadContext Db=>db;protected NavegacionService Nav=>nav;protected TalentoHumanoService Th=>th;
 protected bool Controlado(Exception ex)=>ex is ReglaThException or IOException or UnauthorizedAccessException||ErroresDatos.EsError(ex);
 protected void Error(Exception ex)
 {
  var message=ex is ReglaThException?ex.Message:ex is DbUpdateConcurrencyException?"El registro cambió en otra sesión. Recarga la página.":"No se pudo completar la operación. Verifica los datos y vuelve a intentarlo.";
  if(ex is not ReglaThException)logger.LogError(ex,"Error en Talento Humano.");ViewData["Error"]=message;ModelState.AddModelError("",message);
 }
 protected async Task<IActionResult> Ejecutar(Func<Task> accion,string mensaje,string destino="Index",object? valores=null)
 {
  try{await accion();TempData["Mensaje"]=mensaje;}catch(Exception ex)when(Controlado(ex)){Error(ex);TempData["Error"]=ViewData["Error"];}
  return RedirectToAction(destino,valores);
 }
 protected async Task Opciones()
 {
  ViewBag.Motivos=new SelectList(await db.ThMotivos.AsNoTracking().Where(m=>m.Activo).OrderBy(m=>m.Nombre).ToListAsync(),"Id","Nombre");
 }
 protected async Task<int> ColaboradorInicial(int? empleadoId)
 {
  if(!empleadoId.HasValue)return 0;
  await th.ExigirEmpleado(empleadoId.Value);
  return empleadoId.Value;
 }
 protected IActionResult Imprimir(ReporteInstitucional reporte){Response.Headers.CacheControl="private, no-store";return View("~/Views/Shared/Reportes/Tabla.cshtml",reporte);}
 protected async Task<IActionResult> Excel(ReporteInstitucional reporte,string nombre,bool plantilla=false)
 {
  Response.Headers.CacheControl="private, no-store";var excel=HttpContext.RequestServices.GetRequiredService<ExcelThService>();return File(await excel.Crear(reporte,plantilla),"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",nombre+".xlsx");
 }
}
