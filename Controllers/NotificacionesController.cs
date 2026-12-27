using Microsoft.AspNetCore.Mvc;
using Sigav.Security;
using Sigav.Services;
namespace Sigav.Controllers;
[AccesoSesion,ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public class NotificacionesController(NotificacionesService notificaciones):Controller
{
 // Entrar a una notificación la marca como leída y lleva a su registro.
 [HttpGet]public async Task<IActionResult> Abrir(string? clave)
 {
  var destino=clave==null?null:await notificaciones.Abrir(clave);
  if(destino==null){TempData["Error"]="La notificación ya no está vigente: el registro cambió o fue atendido.";return RedirectToAction("Panel","Home");}
  return LocalRedirect(Url.IsLocalUrl(destino)?destino:"/Home/Panel");
 }
 [HttpPost,ValidateAntiForgeryToken]public async Task<IActionResult> MarcarLeida(string? clave,string? returnUrl)
 {
  if(clave==null||!await notificaciones.MarcarLeida(clave))return BadRequest("La notificación no está disponible para tu cuenta.");
  if(Request.Headers["X-Requested-With"]=="XMLHttpRequest"){ViewData["NotificationReturnUrl"]=Url.IsLocalUrl(returnUrl)?returnUrl:"/";var lista=await notificaciones.Pendientes();return PartialView("~/Views/Shared/_NotificacionesPendientes.cshtml",new Sigav.Models.Navegacion.EntornoVista{TotalNotificacionesPendientes=lista.Count,NotificacionesPendientes=lista.Take(12).ToList()});}
  if(Request.Headers.Accept.ToString().Contains("application/json"))return Json(new{total=(await notificaciones.Pendientes()).Count});
  return LocalRedirect(Url.IsLocalUrl(returnUrl)?returnUrl!:"/");
 }
}