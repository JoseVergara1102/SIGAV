using Microsoft.AspNetCore.Mvc;
using Sigav.Security;
using Sigav.Services;
namespace Sigav.Areas.ActivoFijo.Controllers;
[Area("ActivoFijo"), Modulo("af.dashboard")]
public class PanelController(NavegacionService nav) : Controller
{
    [HttpGet] public async Task<IActionResult> Index() => View(await nav.EntornoAsync());
}

