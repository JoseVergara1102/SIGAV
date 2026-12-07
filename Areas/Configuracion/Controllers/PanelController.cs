using Microsoft.AspNetCore.Mvc;
using Sigav.Security;
using Sigav.Services;
namespace Sigav.Areas.Configuracion.Controllers;
[Area("Configuracion"),Modulo("cfg.dashboard")]
public class PanelController(NavegacionService nav):Controller
{
    [HttpGet] public async Task<IActionResult> Index()=>View(await nav.EntornoAsync());
}
