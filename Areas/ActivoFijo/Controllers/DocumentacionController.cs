using Microsoft.AspNetCore.Mvc;
using Sigav.Security;
using Sigav.Models.Navegacion;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Services.ActivoFijo;
namespace Sigav.Areas.ActivoFijo.Controllers;
[Area("ActivoFijo"),Modulo("af.sistemas.documentacion"),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public class DocumentacionController:Controller
{
 [HttpGet]public IActionResult Index(string? q)
 {
  q=string.IsNullOrWhiteSpace(q)?null:q.Trim();if(q?.Length>120)q=q[..120];
  var temas=DocumentacionSistemas.Temas();
  var palabras=DocumentacionSistemas.Normalizar(q??"").Split(' ',StringSplitOptions.RemoveEmptyEntries);
  return View(new DocumentacionModulo{Q=q,Total=temas.Count,Temas=temas.Where(t=>palabras.All(p=>DocumentacionSistemas.Normalizar(t.Titulo+" "+t.Descripcion+" "+string.Join(" ",t.Pasos)+" "+t.Resultado+" "+t.Nota+" "+t.Detalle.Preparacion+" "+t.Detalle.Datos+" "+t.Detalle.Ejemplo+" "+t.Detalle.Verificacion+" "+t.Detalle.Errores).Contains(p))).ToList()});
 }
}