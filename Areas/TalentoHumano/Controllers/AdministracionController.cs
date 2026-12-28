using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Data;
using Sigav.Security;
using Sigav.Models.Navegacion;
using Sigav.Services;
using Sigav.Services.TalentoHumano;
namespace Sigav.Areas.TalentoHumano.Controllers;
[Authorize(Roles="Administrador"),Modulo("th.administracion")]
public class AdministracionController(SigavSeguridadContext db,NavegacionService nav,TalentoHumanoService th,AdministracionThService admin,ILogger<AdministracionController> log):ThController(db,nav,th,log)
{
 [HttpGet]public async Task<IActionResult> Index(string tipo="ThEmpleado",string? q=null,int pagina=1)=>View(await admin.Lista(tipo,q,pagina));
 [HttpGet]public async Task<IActionResult> Editar(string tipo,string id)=>View(await admin.Ficha(tipo,id));
 [HttpPost,Permiso(AccionPermiso.Editar),RequestSizeLimit(13*1024*1024)]public async Task<IActionResult> Editar(string tipo,string id,string huella,Dictionary<string,string> valores,IFormFile? archivo,IFormFile? firma,string? respuestaInduccion)
 {
  try{await admin.Guardar(tipo,id,huella,valores,archivo,firma,respuestaInduccion);TempData["Mensaje"]="Registro actualizado. Su código se conserva.";return RedirectToAction(nameof(Editar),new{tipo,id});}
  catch(Exception ex)when(Controlado(ex)){Error(ex);Db.ChangeTracker.Clear();var ficha=await admin.Ficha(tipo,id);foreach(var valor in valores){var i=ficha.Campos.FindIndex(c=>c.Nombre==valor.Key);if(i>=0)ficha.Campos[i]=ficha.Campos[i] with{Valor=valor.Value};}return View(ficha);}
 }
 [HttpGet,Elimina]public async Task<IActionResult> Eliminar(string tipo,string id,string? volver=null){ViewBag.Volver=Url.IsLocalUrl(volver)?volver:null;return View(await admin.Ficha(tipo,id,true));}
 [HttpPost,ActionName("Eliminar"),Permiso(AccionPermiso.Eliminar)]public async Task<IActionResult> Confirmar(string tipo,string id,string huella,string confirmacion,int? reemplazoId,string? volver=null)
 {
  try{await admin.Eliminar(tipo,id,huella,confirmacion,reemplazoId);TempData["Mensaje"]="Registro eliminado. La auditoría se conserva.";}catch(Exception ex)when(Controlado(ex)){Error(ex);TempData["Error"]=ViewData["Error"];}
  return Url.IsLocalUrl(volver)?LocalRedirect(volver):RedirectToAction(nameof(Index),new{tipo});
 }
 [HttpGet]public async Task<IActionResult> BuscarRelacion(string tipo,string id,string campo,string? q,int pagina=1,int? tipoIdentificacionId=null,string? numeroIdentificacion=null)=>Json(await admin.BuscarRelacion(tipo,id,campo,q,pagina,tipoIdentificacionId,numeroIdentificacion));
 [HttpGet]public async Task<IActionResult> BuscarReemplazo(string tipo,string? q,int pagina=1){if(tipo is not "Sede" and not "Dependencia")return BadRequest();return Json(await admin.Lista(tipo,q,pagina,await Db.ParametrosSistema.Select(p=>p.ResultadosBusqueda).SingleAsync()));}
}
