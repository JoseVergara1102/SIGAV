using Microsoft.AspNetCore.Mvc;
using Sigav.Areas.Nomina.Models;
using Sigav.Data;
using Sigav.Security;
using Sigav.Services.Nomina;
namespace Sigav.Areas.Nomina.Controllers;

[Area("Nomina"),Modulo("nom.produccion"),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public class ProduccionController(PreparacionNominaService preparacion,ILogger<ProduccionController> logger):Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int? empresaId,int? anio)
    {
        if(!ModelState.IsValid||anio is <2000 or >2200)return BadRequest();
        try{return View(await preparacion.Consultar(empresaId,anio??DateTime.Today.Year));}
        catch(ReglaNominaException){return NotFound();}
        catch(Exception ex)when(ErroresDatos.EsError(ex)){logger.LogError(ex,"No fue posible evaluar la preparación de Nómina.");ViewData["Error"]="No se pudieron consultar los datos. No es posible confirmar la preparación del módulo.";return View(new PreparacionNominaVista{Anio=anio??DateTime.Today.Year,ConsultaDisponible=false});}
    }
}
