using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        if(User.IsInRole("Usuario")&&await nav.PuedeAsync("th.portal"))return RedirectToAction("Index","Portal",new{area="TalentoHumano"});
        try { return View(await nav.PanelAsync()); }
        catch(Exception ex) when(ErroresDatos.EsError(ex)) { logger.LogError(ex,"Error cargando panel.");ViewData["Error"]="No se pudo cargar toda la información del panel.";return View(new DashboardModelo()); }
    }
    [HttpGet,Modulo("inicio.dashboard")]
    public async Task<IActionResult> Dashboard()
    {
        try { return View(await nav.DashboardAsync()); }
        catch(Exception ex) when(ErroresDatos.EsError(ex)) { logger.LogError(ex,"Error cargando dashboard general.");ViewData["Error"]="No se pudieron cargar los indicadores del dashboard.";return View(new DashboardModelo()); }
    }
    public IActionResult Privacy() => RedirectToAction(nameof(Index));
    [AllowAnonymous,ResponseCache(Duration=0,Location=ResponseCacheLocation.None,NoStore=true)]
    public IActionResult Error() => View(new ErrorViewModel { RequestId=Activity.Current?.Id??HttpContext.TraceIdentifier });
}
