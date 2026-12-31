using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.Nomina.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services.TalentoHumano;

namespace Sigav.Areas.Nomina.Controllers;

/// <summary>Horas extras del cuadro de turnos: cada una se paga en la nómina del periodo o queda como compensatorio.</summary>
[Area("Nomina"),Modulo("nom.horas-extras"),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public class HorasExtrasController(SigavNominaContext db,TurnosService turnos,ILogger<HorasExtrasController> logger):Controller
{
    [HttpGet]public async Task<IActionResult> Index(int? periodoId)
    {
        var periodos=await db.Periodos.AsNoTracking().OrderByDescending(p=>p.Inicio).ThenByDescending(p=>p.Id).Take(60).ToListAsync();var hoy=DateOnly.FromDateTime(DateTime.Today);
        var periodo=periodoId.HasValue?periodos.FirstOrDefault(p=>p.Id==periodoId):periodos.FirstOrDefault(p=>p.Inicio<=hoy&&p.Fin>=hoy)??periodos.FirstOrDefault(p=>p.Estado=="Abierto")??periodos.FirstOrDefault();
        if(periodo==null)return periodoId.HasValue?NotFound():View(new HorasExtrasVista(periodos,null,null));
        try{return View(new HorasExtrasVista(periodos,periodo,await turnos.Extras(periodo)));}
        catch(ReglaThException ex){return View(new HorasExtrasVista(periodos,periodo,null,ex.Message));}
    }
    /// <summary>«accion» trae la decisión para las personas marcadas, o «decisión:id» cuando se decide desde una sola fila.</summary>
    [HttpPost,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Decidir(int periodoId,string accion,string? huella,List<int> empleados)
    {
        var periodo=await db.Periodos.AsNoTracking().SingleOrDefaultAsync(p=>p.Id==periodoId);if(periodo==null)return NotFound();
        var partes=(accion??"").Split(':');if(partes.Length==2&&int.TryParse(partes[1],out var uno))empleados=[uno];
        try{TempData["Mensaje"]=await turnos.DecidirExtras(periodo,partes[0],empleados,huella);}
        catch(ReglaThException ex){TempData["Error"]=ex.Message;}
        catch(Exception ex)when(ErroresDatos.EsError(ex)){logger.LogError(ex,"Error decidiendo horas extras.");TempData["Error"]="No fue posible guardar la decisión. Vuelve a intentarlo.";}
        return RedirectToAction(nameof(Index),new{periodoId});
    }
}
