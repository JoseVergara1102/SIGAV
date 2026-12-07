using Microsoft.AspNetCore.Authorization;
using Sigav.Security;
using Sigav.Models.Navegacion;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Data;
using Sigav.Models;
namespace Sigav.Areas.Configuracion.Controllers;
[Area("Configuracion"), Modulo("cfg.tipos")]
public class TiposIdentificacionController(SigavSeguridadContext db, ILogger<TiposIdentificacionController> logger) : Controller
{
    [HttpGet, Permiso(AccionPermiso.Consultar)]
    public async Task<IActionResult> Index()
    {
        try { return View(await db.TiposIdentificacion.AsNoTracking().OrderBy(t => t.codigo).ToListAsync()); }
        catch (Exception ex) when (ErroresDatos.EsError(ex)) { ErrorDatos(ex); return View(new List<TipoIdentificacion>()); }
    }
    [HttpGet, Permiso(AccionPermiso.Crear)] public IActionResult Registrar() => View(new TipoIdentificacion());
    [HttpPost, Permiso(AccionPermiso.Crear)]
    public async Task<IActionResult> Registrar([Bind("codigo,nombre,estado")] TipoIdentificacion registro)
    {
        registro.codigo = registro.codigo?.Trim().ToUpperInvariant() ?? "";
        registro.nombre = registro.nombre?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(registro.nombre)) ModelState.AddModelError(nameof(registro.nombre), "El nombre es obligatorio.");
        try
        {
            if (ModelState.IsValid)
            {
                if (await db.TiposIdentificacion.AnyAsync(t => t.codigo == registro.codigo)) ModelState.AddModelError(nameof(registro.codigo), "Ya existe un tipo con ese código.");
                if (await db.TiposIdentificacion.AnyAsync(t => t.nombre == registro.nombre)) ModelState.AddModelError(nameof(registro.nombre), "Ya existe un tipo con ese nombre.");
                if (ModelState.IsValid)
                {
                    db.TiposIdentificacion.Add(new TipoIdentificacion { codigo = registro.codigo, nombre = registro.nombre, estado = registro.estado });
                    await db.SaveChangesAsync();
                    TempData["Mensaje"] = "Tipo de identificación registrado correctamente.";
                    return RedirectToAction(nameof(Index));
                }
            }
            ViewData["Error"] = "No se pudo registrar el tipo de identificación. Revisa los campos indicados.";
        }
        catch (Exception ex) when (ErroresDatos.EsError(ex)) { ErrorDatos(ex); }
        return View(registro);
    }
    private void ErrorDatos(Exception ex)
    {
        logger.LogError(ex, "Error de base de datos en tipos de identificación.");
        ViewData["Error"] = "No se pudo completar la operación con la base de datos. Inténtalo nuevamente; verifica que el tipo no esté repetido.";
    }
}


