using Microsoft.AspNetCore.Mvc;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services.Calidad;
using Sigav.Services.TalentoHumano;
namespace Sigav.Areas.Calidad.Controllers;
[Area("Calidad"),Modulo("cal.documentacion"),ServiceFilter(typeof(PdfInstitucionalFilter)),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public class DocumentacionController(TalentoHumanoService th):Controller
{
 [HttpGet]public IActionResult Index(string? buscar,string? grupo)
 {if(!ModelState.IsValid)return BadRequest();try{return View(DocumentacionCalidad.Consultar(buscar,grupo));}catch(ArgumentException e){return BadRequest(e.Message);}}
 [HttpGet]public IActionResult Tema(string id)
 {if(!ModelState.IsValid||id?.Length>50)return BadRequest();var t=DocumentacionCalidad.Temas().SingleOrDefault(t=>t.Id==id);return t==null?NotFound():View(t);}
 [HttpGet,Permiso(AccionPermiso.Imprimir)]public async Task<IActionResult> Imprimir(string? buscar,string? grupo,string? tema)
 {
  if(!ModelState.IsValid)return BadRequest();
  try{var m=DocumentacionCalidad.Consultar(buscar,grupo,tema);m.Reporte=await th.Reporte("Manual de Calidad","Documentación funcional y de operación");return View(m);}catch(ArgumentException e){return BadRequest(e.Message);}
 }
}
