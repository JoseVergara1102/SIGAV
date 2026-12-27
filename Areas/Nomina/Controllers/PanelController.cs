using Microsoft.AspNetCore.Mvc;
using Sigav.Security;
using Sigav.Services.Nomina;
using Sigav.Areas.Nomina.Models;
using Sigav.Data;

namespace Sigav.Areas.Nomina.Controllers;

[Area("Nomina"), Modulo("nom.panel")]
public class PanelController(NominaService nomina,ILogger<PanelController> logger) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        try{return View(await nomina.Inicio());}
        catch(Exception ex)when(ErroresDatos.EsError(ex)){logger.LogError(ex,"No fue posible cargar el inicio de Nómina.");ViewData["Error"]="No fue posible consultar los datos de Nómina. Verifica que la base esté preparada.";return View(new InicioNominaVista{Instalada=false});}
    }
}
