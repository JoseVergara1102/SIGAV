using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services;
using SigavCCV.Models;
using System.Diagnostics;
namespace SigavCCV.Controllers;
[Modulo("inicio.panel")]
public class HomeController(NavegacionService nav,ILogger<HomeController> logger) : Controller
{
    [AllowAnonymous, HttpGet]
    public IActionResult Index()=>RedirectToAction("Login","Cuenta");

    [HttpGet]
    public async Task<IActionResult> Panel()
    {
        try { return View("Index", await nav.PanelAsync()); }
        catch(Exception ex) when(ErroresDatos.EsError(ex)) { logger.LogError(ex,"Error cargando panel.");ViewData["Error"]="No se pudo cargar toda la información del panel.";return View("Index", new DashboardModelo()); }
    }
    [HttpGet, AccesoSesion]
    public async Task<IActionResult> Abrir(string modulo)
    {
        if(FlujoInicio.EsUsuario(User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value))modulo="tk";
        if(string.IsNullOrWhiteSpace(modulo)||modulo.Length>80)return NotFound();
        if(!(await nav.CatalogoAsync()).Any(m=>m.PadreId==null&&m.Codigo==modulo)||Sigav.Models.ModulosSigav.Buscar(modulo)?.Disponible==false)return NotFound();
        if(!(await nav.ModulosIngresoAsync()).Any(m=>m.Codigo==modulo))return Forbid();
        var entorno = await nav.EntornoAsync();
        var destino = entorno.Menu.FirstOrDefault(n => n.Modulo.Codigo == modulo)?.Destino;
        if (destino == null) return Forbid();
        nav.GuardarModuloSeleccionado(modulo);
        return RedirectToAction(destino.Accion, destino.Controlador, new { area = destino.Area ?? "" });
    }
    [HttpGet,Modulo("inicio.dashboard")]
    public async Task<IActionResult> Dashboard()
    {
        try { return View(await nav.DashboardAsync()); }
        catch(Exception ex) when(ErroresDatos.EsError(ex)) { logger.LogError(ex,"Error cargando dashboard general.");ViewData["Error"]="No se pudieron cargar los indicadores del dashboard.";return View(new DashboardModelo()); }
    }
    public IActionResult Privacy() => RedirectToAction(nameof(Index));
    [AllowAnonymous,ResponseCache(Duration=0,Location=ResponseCacheLocation.None,NoStore=true)]
    public IActionResult Error()
    {
        var fallo=HttpContext.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerPathFeature>();
        return View(new ErrorViewModel { RequestId=Activity.Current?.Id??HttpContext.TraceIdentifier,Ruta=fallo!=null&&HttpMethods.IsGet(Request.Method)?Request.PathBase+fallo.Path+Request.QueryString:null });
    }
}
