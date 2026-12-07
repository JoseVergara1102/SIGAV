using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Data;
using Sigav.Services;
using Sigav.Services.ActivoFijo;
using Sigav.Services.TalentoHumano;
using Sigav.Areas.TalentoHumano.Models;
namespace Sigav.Areas.ActivoFijo.Controllers;
[Area("ActivoFijo"),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None),ServiceFilter(typeof(ThExceptionFilter)),ServiceFilter(typeof(PdfInstitucionalFilter))]
public abstract class AfController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService reportero,ILogger logger):Controller
{
 protected SigavSeguridadContext Db=>db;protected NavegacionService Nav=>nav;protected ActivoFijoService Af=>af;
 protected bool Controlado(Exception ex)=>ex is ReglaThException or IOException or UnauthorizedAccessException||ErroresDatos.EsError(ex);
 protected void Error(Exception ex){if(ex is not ReglaThException)logger.LogError(ex,"Error en Activo Fijo.");var mensaje=ex is ReglaThException?ex.Message:ex is DbUpdateConcurrencyException?"El registro cambió en otra sesión. Recarga la página.":"No se pudo guardar. Revisa los datos y las referencias duplicadas.";ViewData["Error"]=mensaje;ModelState.AddModelError("",mensaje);}
 protected async Task<IActionResult> Ejecutar(Func<Task> accion,string mensaje,string destino="Index",object? valores=null){try{await accion();TempData["Mensaje"]=mensaje;}catch(Exception ex)when(Controlado(ex)){Error(ex);TempData["Error"]=ViewData["Error"];}return RedirectToAction(destino,valores);}
 protected async Task Opciones()
 {
  ViewBag.Categorias=new SelectList(await db.AfCategorias.AsNoTracking().Where(c=>c.Activa).OrderBy(c=>c.Nombre).ToListAsync(),"Id","Nombre");
  ViewBag.Proveedores=new SelectList(await db.AfProveedores.AsNoTracking().Where(p=>p.Activo).OrderBy(p=>p.Nombre).ToListAsync(),"Id","Nombre");
  ViewBag.Ubicaciones=new SelectList(await db.AfUbicaciones.AsNoTracking().Where(u=>u.Activa&&u.Dependencia.Activa&&u.Dependencia.Sede.Activa).Select(u=>new{u.Id,Nombre=u.Dependencia.Sede.Nombre+" · "+u.Dependencia.Nombre+" · "+u.Nombre}).OrderBy(u=>u.Nombre).ToListAsync(),"Id","Nombre");
 }
 protected Task<ReporteInstitucional> Reporte(string titulo,string? subtitulo=null)=>reportero.Reporte(titulo,subtitulo);
 protected IActionResult Imprimir(ReporteInstitucional reporte)=>View("~/Views/Shared/Reportes/Tabla.cshtml",reporte);
 protected async Task<IActionResult> Excel(ReporteInstitucional reporte,string nombre){var excel=HttpContext.RequestServices.GetRequiredService<ExcelThService>();return File(await excel.Crear(reporte),"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",nombre+".xlsx");}
}
