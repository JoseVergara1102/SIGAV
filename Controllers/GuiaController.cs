using Microsoft.AspNetCore.Mvc;
using Sigav.Security;
using Sigav.Services;
namespace Sigav.Controllers;
[AccesoSesion,ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public class GuiaController(NavegacionService nav):Controller
{
 [HttpGet]public async Task<IActionResult> Index(string? q,string? grupo)
 {
  if(q?.Length>120||grupo?.Length>80)return BadRequest();var modulos=(await nav.EntornoAsync()).Disponibles;
  ViewBag.Q=q;ViewBag.Area=grupo;ViewBag.Areas=modulos.Select(m=>m.Area??"Inicio").Distinct().Order().ToList();
  var resultado=modulos.Select(m=>new GuiaModuloInstitucional(m,GuiaInstitucional.Describir(m)));
  if(!string.IsNullOrWhiteSpace(grupo))resultado=resultado.Where(g=>(g.Modulo.Area??"Inicio")==grupo);
  if(!string.IsNullOrWhiteSpace(q)){var texto=Sigav.Services.ActivoFijo.DocumentacionSistemas.Normalizar(q);resultado=resultado.Where(g=>Sigav.Services.ActivoFijo.DocumentacionSistemas.Normalizar(g.Guia.Titulo+" "+g.Guia.Objetivo+" "+string.Join(" ",g.Guia.Pasos)).Contains(texto));}
  return View(resultado.OrderBy(g=>g.Modulo.Area).ThenBy(g=>g.Modulo.Orden).ToList());
 }
}
