using Microsoft.AspNetCore.Mvc;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services;
using Sigav.Services.ActivoFijo;
using Sigav.Services.TalentoHumano;
namespace Sigav.Areas.TalentoHumano.Controllers;

/// <summary>Reportes de indicadores que Sistemas envía a Dirección de Proyectos. Solo se ven los meses enviados.</summary>
[Modulo("th.direccion.indicadores")]
public class DireccionProyectosController(SigavSeguridadContext db,NavegacionService nav,TalentoHumanoService th,ILogger<DireccionProyectosController> log,IndicadoresSistemasService indicadores):ThController(db,nav,th,log)
{
 private const string Vistas="~/Areas/ActivoFijo/Views/Indicadores/";
 private async Task<TableroIndicadoresVista?> Enviado(int? anio,int? mes)
 {
  if(anio is not(>=2020 and <=2099)||mes is not(>=1 and <=12))return null;
  var x=await indicadores.Leer(anio.Value,mes,true);return x.Bloqueado(mes.Value)?x:null;
 }
 [HttpGet]public async Task<IActionResult> Index(int? anio,int? mes)
 {
  if(mes==null)return View(await indicadores.Entregas());
  var x=await Enviado(anio,mes);if(x!=null)return View("Reporte",x);
  TempData["Error"]??="Ese mes no está en los reportes enviados.";return RedirectToAction(nameof(Index));
 }
 [HttpPost,Permiso(AccionPermiso.Aprobar)]public Task<IActionResult> Recibir(int anio,int mes,string? nota)=>Ejecutar(()=>indicadores.Presentar("Recibir",anio,mes,nota),"Reporte recibido.",nameof(Index),new{anio,mes});
 [HttpPost,Permiso(AccionPermiso.Aprobar)]public async Task<IActionResult> Devolver(int anio,int mes,string? nota)
 {
  try{await indicadores.Presentar("Devolver",anio,mes,nota);TempData["Mensaje"]="Reporte devuelto a Sistemas para corregir.";return RedirectToAction(nameof(Index));}
  catch(Exception ex)when(Controlado(ex)){Error(ex);TempData["Error"]=ViewData["Error"];return RedirectToAction(nameof(Index),new{anio,mes});}
 }
 [HttpGet]public Task<IActionResult> Presentacion(int? anio,int? mes)=>Hoja("Presentacion",anio,mes);
 [HttpGet,Permiso(AccionPermiso.Imprimir)]public Task<IActionResult> Informe(int? anio,int? mes)=>Hoja("Informe",anio,mes);
 private async Task<IActionResult> Hoja(string vista,int? anio,int? mes){var x=await Enviado(anio,mes);if(x==null)return NotFound();x.Reporte=await Th.Reporte("Tablero de indicadores");return View(Vistas+vista+".cshtml",x);}
}
