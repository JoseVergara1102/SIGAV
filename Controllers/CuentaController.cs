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
[Sigav.Security.AccesoSesion,ResponseCache(Duration=0,Location=ResponseCacheLocation.None,NoStore=true)]
public class CuentaController(SigavSeguridadContext db, Sigav.Services.NavegacionService nav, Sigav.Services.NotificacionesService notificaciones, ILogger<CuentaController> logger) : Controller
{
    // Hash de comparación para que un usuario inexistente también ejecute BCrypt.
    private static readonly string HashFicticio = BCrypt.Net.BCrypt.HashPassword(Guid.NewGuid().ToString());
    [AllowAnonymous, HttpGet]
    public async Task<IActionResult> Login()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            if (HttpContext.Items["Sigav.DebeCambiarClave"] is true) return RedirectToAction(nameof(CambiarClave));
            return InicioAutenticado(User.FindFirstValue(ClaimTypes.Role));
        }
        await CargarInstitucion();
        return View(new LoginModelo());
    }
    private IActionResult InicioAutenticado(string? rol)=>Sigav.Security.FlujoInicio.EsUsuario(rol)
        ?RedirectToAction("Abrir","Home",new{area="",modulo="tk"})
        :RedirectToAction(nameof(SeleccionarModulo));
    [HttpGet]
    public async Task<IActionResult> SeleccionarModulo()
    {
        var rol=User.FindFirstValue(ClaimTypes.Role);
        if(Sigav.Security.FlujoInicio.EsUsuario(rol))return InicioAutenticado(rol);
        var modelo=new SeleccionModuloModelo{Rol=rol??"",NombreUsuario=User.Identity?.Name??""};
        try
        {
            var entorno=await nav.EntornoAsync();
            modelo.NombreUsuario=entorno.NombreUsuario??modelo.NombreUsuario;
            modelo.Institucion=entorno.Institucion;
            modelo.Modulos=await nav.ModulosIngresoAsync();
            modelo.UltimoModulo=nav.UltimoModulo;
            modelo.Favoritos=entorno.Favoritos.Take(6).Select(m=>new AccesoFavorito(entorno.Etiqueta(m),m)).ToList();
            modelo.Avisos=entorno.Avisos.Take(2).ToList();
        }
        catch(Exception ex)when(ErroresDatos.EsError(ex))
        {
            logger.LogError(ex,"No fue posible cargar los módulos autorizados de la sesión.");
            modelo.Error="No fue posible consultar tus módulos. Inténtalo nuevamente.";Response.StatusCode=503;
        }
        ViewData["InstitucionLogin"]=modelo.Institucion;
        return View("~/Views/Home/Modulos.cshtml",modelo);
    }
    private async Task CargarInstitucion()
    {
        try { ViewData["InstitucionLogin"]=await db.Instituciones.AsNoTracking().OrderBy(i=>i.Id).FirstOrDefaultAsync(); }
        catch(Exception ex)when(ErroresDatos.EsError(ex)){logger.LogWarning(ex,"No fue posible cargar la identidad institucional del login.");}
    }
    [AllowAnonymous, HttpPost]
    public async Task<IActionResult> Login(LoginModelo modelo)
    {
        // La selección previa del módulo y el retorno de enlaces antiguos no determinan el destino de la sesión.
        modelo.Modulo="";modelo.ReturnUrl=null;ModelState.Remove(nameof(modelo.Modulo));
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
                        // Identifica este inicio de sesión: el recordatorio de notificaciones sale una vez por ingreso.
                        new Claim("ingreso", Guid.NewGuid().ToString("N")),
                        new Claim("credencial", Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(usuario.pass))))
                    }, CookieAuthenticationDefaults.AuthenticationScheme);
                    await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
                        new ClaimsPrincipal(identidad));
                    if(usuario.DebeCambiarClave)return RedirectToAction(nameof(CambiarClave));
                    return InicioAutenticado(usuario.Rol.nombre);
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
        var modelo = new PerfilModelo { Cuenta = await db.Usuarios.AsNoTracking().Include(u => u.Rol).Include(u => u.TipoIdentificacion).SingleAsync(u => u.idCliente == id) };
        // Los datos de la cuenta se muestran aunque falle alguna consulta complementaria.
        try
        {
            modelo.Colaborador = await db.ThEmpleados.AsNoTracking().Include(e => e.Cargo).Include(e => e.Dependencia).ThenInclude(d => d!.Sede).FirstOrDefaultAsync(e => e.UsuarioId == id);
            if (modelo.Colaborador is { } persona)
            {
                modelo.Contrato = await db.ThContratos.AsNoTracking().Where(c => c.EmpleadoId == persona.Id && c.Estado == Sigav.Areas.TalentoHumano.Models.EstadoContrato.Activo).OrderByDescending(c => c.Inicio).FirstOrDefaultAsync();
                modelo.Equipos = await db.AfEquipos.IgnoreQueryFilters().AsNoTracking().Where(e => e.ResponsableId == persona.Id && e.Activo && e.Estado != Sigav.Areas.ActivoFijo.Models.EstadoEquipo.Baja).OrderBy(e => e.Codigo).Take(10).ToListAsync();
            }
            modelo.Sedes = await db.UsuarioSedes.AsNoTracking().Where(s => s.UsuarioId == id && s.Sede.Activa).OrderBy(s => s.Sede.Nombre).Select(s => s.Sede.Nombre).ToListAsync();
            modelo.Modulos = await nav.ModulosIngresoAsync();
            var abiertos = db.TkTickets.AsNoTracking().Where(t => t.Estado != Sigav.Areas.Tickets.Models.EstadosTicket.Resuelto && t.Estado != Sigav.Areas.Tickets.Models.EstadosTicket.Cerrado && t.Estado != Sigav.Areas.Tickets.Models.EstadosTicket.Cancelado);
            modelo.TicketsTotal = await db.TkTickets.CountAsync(t => t.SolicitanteId == id);
            modelo.TicketsAbiertos = await abiertos.CountAsync(t => t.SolicitanteId == id);
            if (await nav.PuedeAsync("tk.bandeja")) modelo.TicketsAsignados = await abiertos.CountAsync(t => t.AsignadoId == id);
            if (await nav.PuedeAsync("af.sistemas.mantenimientos") || await nav.PuedeAsync("af.mantenimiento.mantenimientos") || await nav.PuedeAsync("af.biomedica.mantenimientos")) modelo.OrdenesPendientes = await db.AfMantenimientos.CountAsync(o => o.UsuarioTecnicoId == id && (o.Estado == Sigav.Areas.ActivoFijo.Models.EstadoMantenimientoAf.Programado || o.Estado == Sigav.Areas.ActivoFijo.Models.EstadoMantenimientoAf.EnCurso));
            modelo.PortalDisponible = modelo.Colaborador != null && await nav.PuedeAsync("th.portal");
            modelo.Notificaciones = (await notificaciones.Pendientes()).Count;
            modelo.Actividad = await db.Auditoria.AsNoTracking().Where(a => a.Usuario == modelo.Cuenta.usuario).OrderByDescending(a => a.Id).Take(6).ToListAsync();
        }
        catch (Exception ex) when (ErroresDatos.EsError(ex)) { logger.LogError(ex, "No fue posible completar el perfil."); modelo.Error = "Parte de la información no pudo consultarse. Inténtalo nuevamente."; }
        return View(modelo);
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
