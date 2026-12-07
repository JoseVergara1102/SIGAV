using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Data;
using Sigav.Security;
using Sigav.Models.Navegacion;
using Sigav.Areas.Calidad.Models;
namespace Sigav.Areas.Calidad.Controllers;
[Area("Calidad"),Modulo("cal.configuracion")]
public class ConfiguracionController(SigavSeguridadContext db):Controller
{
    [HttpGet] public async Task<IActionResult> Index()=>View(await db.CalConfiguraciones.AsNoTracking().SingleAsync());
    [HttpPost,Permiso(AccionPermiso.Editar)] public async Task<IActionResult> Index(CalConfiguracion entrada)
    {
        if(entrada.Version==null||entrada.Version.Length!=8)ModelState.AddModelError("","Recarga la página para obtener la versión vigente.");
        if(!ModelState.IsValid)return View(entrada);
        var config=await db.CalConfiguraciones.SingleAsync();db.Entry(config).Property(x=>x.Version).OriginalValue=entrada.Version!;
        config.DiasAlerta=entrada.DiasAlerta;config.DiasPqrsf=entrada.DiasPqrsf;config.MaxArchivoMb=entrada.MaxArchivoMb;config.ExigirCompromisosCerrados=entrada.ExigirCompromisosCerrados;
        try{await db.SaveChangesAsync();}catch(DbUpdateConcurrencyException){return Conflict("La configuración cambió. Recarga antes de guardar.");}
        TempData["Mensaje"]="Configuración de calidad actualizada.";return RedirectToAction(nameof(Index));
    }
}
