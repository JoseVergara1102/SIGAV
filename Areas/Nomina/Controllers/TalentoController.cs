using Microsoft.AspNetCore.Mvc;
using Sigav.Data;
using Sigav.Areas.Nomina.Models;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services.Nomina;

namespace Sigav.Areas.Nomina.Controllers;

[Area("Nomina"), Modulo("nom.talento")]
public class TalentoController(IntegracionTalentoService servicio, ILogger<TalentoController> logger) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string? q, int pagina = 1, int? empleadoId = null)
    {
        q = q?.Trim();
        if (q?.Length > 150 || pagina > 100000 || empleadoId <= 0) return BadRequest();
        var vista = new IntegracionTalentoVista { Q = q, Pagina = Math.Max(1, pagina), EmpleadoId = empleadoId };
        try { vista.Datos = await servicio.Consultar(q, vista.Pagina, empleadoId); }
        catch (ReglaNominaException ex) { vista.Error = ex.Message; }
        catch (Exception ex) when (ErroresDatos.EsError(ex))
        {
            logger.LogError(ex, "Error consultando integración de Talento Humano.");
            vista.Error = "No fue posible consultar Talento Humano. Verifica que la integración esté instalada y las bases estén disponibles.";
            Response.StatusCode = 503;
        }
        return View(vista);
    }

    [HttpPost, Permiso(AccionPermiso.Crear)]
    public async Task<IActionResult> Incorporar(int? empleadoId)
    {
        if (empleadoId <= 0) return BadRequest();
        try
        {
            var fila = (await servicio.Incorporar(empleadoId)).Tables[0].Rows[0];
            TempData["Mensaje"] = "Los colaboradores y contratos utilizan el maestro compartido de Nómina.";
        }
        catch (ReglaNominaException ex) { TempData["Error"] = ex.Message; }
        catch (Exception ex) when (ErroresDatos.EsError(ex))
        {
            logger.LogError(ex, "Error incorporando datos de Talento Humano.");
            TempData["Error"] = "No fue posible incorporar la información. Consulta nuevamente e intenta otra vez.";
        }
        return RedirectToAction(nameof(Index), new { empleadoId });
    }
}
