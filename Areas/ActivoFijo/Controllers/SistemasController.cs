using Microsoft.AspNetCore.Mvc;
using Sigav.Data;
using Sigav.Security;
using Sigav.Services;
using Sigav.Services.ActivoFijo;
using Sigav.Services.TalentoHumano;
namespace Sigav.Areas.ActivoFijo.Controllers;

[Modulo("af.sistemas")]
public class SistemasController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService reportero,PanelSistemasService panel,ILogger<SistemasController> logger):AfController(db,nav,af,reportero,logger)
{
 [HttpGet]public async Task<IActionResult> Index(){if(ContextoAf.Resolver(HttpContext) is null or Sigav.Areas.ActivoFijo.Models.EspecialidadAf.Sistemas)ViewBag.TicketsArea=await HttpContext.RequestServices.GetRequiredService<Sigav.Services.Tickets.TicketsService>().PendientesArea("SIS");return View(await panel.Consultar());}
}
