using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Data;
using Sigav.Models;
namespace Sigav.Controllers;
[Sigav.Security.AccesoSesion]
public class CuentaController(SigavSeguridadContext db, ILogger<CuentaController> logger) : Controller
{
    // Hash de comparación para que un usuario inexistente también ejecute BCrypt.
    private static readonly string HashFicticio = BCrypt.Net.BCrypt.HashPassword(Guid.NewGuid().ToString());
    [AllowAnonymous, HttpGet]
    public async Task<IActionResult> Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true) return HttpContext.Items["Sigav.DebeCambiarClave"] is true?RedirectToAction(nameof(CambiarClave)):RedirectToAction("Index", "Home");
        await CargarInstitucion();
        return View(new LoginModelo { ReturnUrl = returnUrl });
    }
    private async Task CargarInstitucion()
    {
        try { ViewData["InstitucionLogin"]=await db.Instituciones.AsNoTracking().OrderBy(i=>i.Id).FirstOrDefaultAsync(); }
        catch(Exception ex)when(ErroresDatos.EsError(ex)){logger.LogWarning(ex,"No fue posible cargar la identidad institucional del login.");}
    }
    [AllowAnonymous, HttpPost]
    public async Task<IActionResult> Login(LoginModelo modelo)
    {
        if (ModelState.IsValid && Encoding.UTF8.GetByteCount(modelo.pass) <= 72)
        {
            try
            {
                var usuario = await db.Usuarios.AsNoTracking().Include(u => u.Rol)
                    .SingleOrDefaultAsync(u => u.usuario == modelo.usuario);
                var valida = BCrypt.Net.BCrypt.Verify(modelo.pass, usuario?.pass ?? HashFicticio);
                if (valida && usuario is { estado: true, Rol.estado: true })
                {
                    var identidad = new ClaimsIdentity(new[] {
                        new Claim(ClaimTypes.NameIdentifier, usuario.idCliente.ToString()),
                        new Claim(ClaimTypes.Name, usuario.usuario),
                        new Claim(ClaimTypes.Role, usuario.Rol.nombre),
                        new Claim("credencial", Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(usuario.pass))))
                    }, CookieAuthenticationDefaults.AuthenticationScheme);
                    await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
                        new ClaimsPrincipal(identidad));
                    if(usuario.DebeCambiarClave)return RedirectToAction(nameof(CambiarClave));
                    return Url.IsLocalUrl(modelo.ReturnUrl) ? LocalRedirect(modelo.ReturnUrl!) : RedirectToAction("Index", "Home");
                }
                ModelState.AddModelError("", "Usuario o contraseña incorrectos, o cuenta inactiva.");
            }
            catch (Exception ex) when (ErroresDatos.EsError(ex))
            {
                logger.LogError(ex, "Error de base de datos al iniciar sesión.");
                ModelState.AddModelError("", "No fue posible iniciar sesión. Revisa la conexión con la base de datos e inténtalo nuevamente.");
            }
        }
        else if (ModelState.IsValid) ModelState.AddModelError("", "Usuario o contraseña incorrectos, o cuenta inactiva.");
        modelo.pass = "";
        ModelState.SetModelValue(nameof(modelo.pass), null, "");
        await CargarInstitucion();
        return View(modelo);
    }
    [HttpPost]
    public async Task<IActionResult> Salir()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }
    [HttpGet]
    public async Task<IActionResult> Perfil()
    {
        var id = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        return View(await db.Usuarios.AsNoTracking().Include(u => u.Rol).Include(u => u.TipoIdentificacion).SingleAsync(u => u.idCliente == id));
    }
    [HttpGet]
    public async Task<IActionResult> CambiarClave(){ViewBag.MinimoClave=await db.ParametrosSistema.Select(p=>p.LongitudMinimaClave).SingleAsync();ViewBag.Obligatorio=HttpContext.Items["Sigav.DebeCambiarClave"] is true;return View(new CambioClaveModelo());}
    [HttpPost]
    public async Task<IActionResult> CambiarClave(CambioClaveModelo modelo)
    {
        try
        {
            if (ModelState.IsValid)
            {
                var id = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
                var usuario = await db.Usuarios.SingleAsync(u => u.idCliente == id);
                if (!BCrypt.Net.BCrypt.Verify(modelo.Actual, usuario.pass)) ModelState.AddModelError(nameof(modelo.Actual), "La contraseña actual no es correcta.");
                else if(modelo.Nueva==modelo.Actual||modelo.Nueva==usuario.numeroIdentificacion||modelo.Nueva==usuario.usuario)ModelState.AddModelError(nameof(modelo.Nueva),"Elige una contraseña diferente a la actual, tu identificación y tu nombre de usuario.");
                else if(modelo.Nueva.Length<await db.ParametrosSistema.Select(p=>p.LongitudMinimaClave).SingleAsync())ModelState.AddModelError(nameof(modelo.Nueva),"La nueva contraseña no cumple la longitud mínima configurada.");
                else
                {
                    usuario.pass = BCrypt.Net.BCrypt.HashPassword(modelo.Nueva);
                    usuario.DebeCambiarClave=false;
                    db.Auditoria.Add(new Sigav.Models.Navegacion.RegistroAuditoria { Fecha=DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(-5)),Usuario=usuario.usuario,Entidad="Cuenta",Operacion="CambioClave",Registro=usuario.idCliente.ToString() });
                    await db.SaveChangesAsync();
                    await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                    TempData["Mensaje"] = "Contraseña actualizada. Inicia sesión nuevamente.";
                    return RedirectToAction(nameof(Login));
                }
            }
        }
        catch(Exception ex) when(ErroresDatos.EsError(ex)) { logger.LogError(ex,"Error cambiando contraseña.");ModelState.AddModelError("","No se pudo cambiar la contraseña. Inténtalo nuevamente."); }
        foreach(var key in new[] { "Actual", "Nueva", "Confirmacion" }) ModelState.SetModelValue(key,null,"");
        modelo.Actual="";modelo.Nueva="";modelo.Confirmacion="";
        ViewBag.MinimoClave=await db.ParametrosSistema.Select(p=>p.LongitudMinimaClave).SingleAsync();ViewBag.Obligatorio=HttpContext.Items["Sigav.DebeCambiarClave"] is true;
        return View(modelo);
    }
    [AllowAnonymous, HttpGet]
    public IActionResult AccesoDenegado() { Response.StatusCode = 403; return View(); }
}
