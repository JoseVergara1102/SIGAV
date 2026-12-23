using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.Configuracion.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services.TalentoHumano;
namespace Sigav.Areas.Configuracion.Controllers;

[Area("Configuracion"), Modulo("cfg.correo-th"), ResponseCache(NoStore=true, Location=ResponseCacheLocation.None)]
public class CorreoTalentoController(SigavSeguridadContext db, CorreoTalentoService correo, ILogger<CorreoTalentoController> logger) : Controller
{
 [HttpGet] public async Task<IActionResult> Index()
 {
  var x = await db.CorreoTalento.AsNoTracking().SingleOrDefaultAsync();
  return View(x == null ? new CorreoTalentoEntrada() : new CorreoTalentoEntrada { Activo=x.Activo,Servidor=x.Servidor,Puerto=x.Puerto,Seguridad=x.Seguridad,Remitente=x.Remitente,NombreRemitente=x.NombreRemitente,Usuario=x.Usuario,Version=Convert.ToBase64String(x.Version),TieneClave=!string.IsNullOrEmpty(x.ClaveProtegida) });
 }
 [HttpPost, Permiso(AccionPermiso.Editar)] public async Task<IActionResult> Index(CorreoTalentoEntrada entrada)
 {
  var clave = entrada.Clave;
  entrada.Clave = null;
  // Nunca devolver la contraseña al HTML, tampoco cuando falla otra validación.
  ModelState.Remove(nameof(entrada.Clave));
  if (clave?.Length > 500) ModelState.AddModelError("", "La contraseña excede el tamaño permitido.");
  var actual = await db.CorreoTalento.SingleOrDefaultAsync();
  entrada.TieneClave = !string.IsNullOrEmpty(actual?.ClaveProtegida);
  if (string.IsNullOrEmpty(clave) && !entrada.TieneClave) ModelState.AddModelError("", "Escribe la contraseña o clave de aplicación de la cuenta de correo.");
  if (!ModelState.IsValid) return View(entrada);
  var version = Array.Empty<byte>();
  try { version = Convert.FromBase64String(entrada.Version??""); } catch (FormatException) { }
  if ((actual != null && !version.SequenceEqual(actual.Version)) || (actual == null && !string.IsNullOrEmpty(entrada.Version)))
  { ModelState.AddModelError("", "La configuración cambió. Recarga la página antes de guardar."); return View(entrada); }
  var nuevo = actual == null;
  actual ??= new CorreoTalentoConfiguracion();
  string Datos(CorreoTalentoConfiguracion x) => JsonSerializer.Serialize(new { x.Activo,x.Servidor,x.Puerto,x.Seguridad,x.Remitente,x.NombreRemitente,x.Usuario });
  var antes = nuevo ? null : Datos(actual);
  actual.Activo=entrada.Activo;actual.Servidor=entrada.Servidor.Trim();actual.Puerto=entrada.Puerto;actual.Seguridad=entrada.Seguridad;
  actual.Remitente=entrada.Remitente.Trim();actual.NombreRemitente=entrada.NombreRemitente.Trim();actual.Usuario=entrada.Usuario.Trim();
  if (!string.IsNullOrEmpty(clave)) actual.ClaveProtegida=correo.Proteger(clave);
  if (nuevo) db.CorreoTalento.Add(actual);
  db.Auditoria.Add(new RegistroAuditoria { Fecha=RelojTh.Ahora,Usuario=User.Identity?.Name??"Sistema",Entidad="CorreoTalento",Operacion=nuevo?"Added":"Modified",Registro="correo-talento-humano",Antes=antes,Despues=Datos(actual),Ip=HttpContext.Connection.RemoteIpAddress?.ToString() });
  try { await db.SaveChangesAsync(); }
  catch (Exception ex) when (ErroresDatos.EsError(ex))
  { logger.LogError(ex,"No fue posible guardar la configuración de correo de Talento Humano."); ModelState.AddModelError("", "No se pudo guardar la configuración. Recarga la página y vuelve a intentarlo."); return View(entrada); }
  TempData["Mensaje"]="Correo de Talento Humano configurado. Puedes enviar los certificados desde Talento Humano / Certificados y cartas.";
  return RedirectToAction(nameof(Index));
 }
 [HttpPost, Permiso(AccionPermiso.Editar)] public async Task<IActionResult> Probar()
 {
  try { await correo.Probar(HttpContext.RequestAborted); TempData["Mensaje"]="Conexión y autenticación correctas con la cuenta guardada. No se enviaron correos."; }
  catch(ReglaThException ex) { TempData["Error"]=ex.Message; }
  catch(Exception ex) when(ErroresDatos.EsError(ex)) { logger.LogError(ex,"No se pudo comprobar la configuración del correo."); TempData["Error"]="No se pudo consultar la configuración de correo. Intenta nuevamente."; }
  return RedirectToAction(nameof(Index));
 }
}
