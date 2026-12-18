using Microsoft.AspNetCore.Mvc;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services;
using Sigav.Services.TalentoHumano;
namespace Sigav.Areas.TalentoHumano.Controllers;
[Modulo("th.documentacion")]
public class DocumentacionController(SigavSeguridadContext db,NavegacionService nav,TalentoHumanoService th,ILogger<DocumentacionController> logger):ThController(db,nav,th,logger)
{
 [HttpGet]public IActionResult Index(string? q,string? grupo,bool colaborador=false)
 {if(!ModelState.IsValid)return BadRequest();return View(DocumentacionTalentoHumano.Consultar(q,grupo,colaborador));}
 [HttpGet]public IActionResult Tema(string id)
 {if(!ModelState.IsValid||string.IsNullOrWhiteSpace(id)||id.Length>80)return BadRequest();var tema=DocumentacionTalentoHumano.Temas().SingleOrDefault(t=>t.Id==id);return tema==null?NotFound():View(tema);}
 [HttpGet,Permiso(AccionPermiso.Imprimir)]public async Task<IActionResult> Imprimir(string? q,string? grupo,bool colaborador=false,string? tema=null)
 {
  if(!ModelState.IsValid)return BadRequest();var m=DocumentacionTalentoHumano.Consultar(q,grupo,colaborador,tema);
  ViewBag.Reporte=await Th.Reporte("Manual de Talento Humano",$"Versión {ManualTalentoHumanoVista.Version} · {m.Temas.Count} temas");return View(m);
 }
}
