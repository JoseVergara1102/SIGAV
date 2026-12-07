using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.Configuracion.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services;
namespace Sigav.Areas.Configuracion.Controllers;
public abstract class CatalogoModulosController(SigavSeguridadContext db, NavegacionService nav, IActionDescriptorCollectionProvider rutas, ILogger logger) : Controller
{
    protected abstract bool Submodulos { get; }
    private string Carpeta => "~/Areas/Configuracion/Views/Modulos/";
    [HttpGet, Permiso(AccionPermiso.Consultar)]
    public async Task<IActionResult> Index()
    {
        var model = new ModulosLista { Submodulos = Submodulos };
        try { model.Modulos = await db.Modulos.AsNoTracking().OrderBy(m => m.PadreId).ThenBy(m => m.Orden).ThenBy(m => m.Nombre).ToListAsync(); }
        catch (Exception ex) when (ErroresDatos.EsError(ex)) { Error(ex); }
        return View(Carpeta + "Index.cshtml", model);
    }
    private async Task Opciones(int id)
    {
        ViewBag.Padres = new SelectList(await db.Modulos.AsNoTracking().Where(m => m.Id != id).OrderBy(m => m.Nombre).ToListAsync(), "Id", "Nombre");
        ViewBag.Iconos = IconosCatalogo.Nombres;
        ViewBag.Submodulos = Submodulos;
    }
    [HttpGet, Permiso(AccionPermiso.Crear)]
    public async Task<IActionResult> Registrar()
    {
        try { await Opciones(0); } catch (Exception ex) when (ErroresDatos.EsError(ex)) { Error(ex); }
        return View(Carpeta + "Editar.cshtml", new ModuloEdicion());
    }
    [HttpGet, Permiso(AccionPermiso.Editar)]
    public async Task<IActionResult> Editar(int id)
    {
        var m = await db.Modulos.AsNoTracking().SingleOrDefaultAsync(m => m.Id == id);
        if (m == null) return NotFound();
        await Opciones(id);
        return View(Carpeta + "Editar.cshtml", new ModuloEdicion { Id=m.Id,Codigo=m.Codigo,Nombre=m.Nombre,Descripcion=m.Descripcion,
            Icono=m.Icono,PadreId=m.PadreId,Orden=m.Orden,Activo=m.Activo,Visible=m.Visible,Implementado=m.Implementado,
            Area=m.Area,Controlador=m.Controlador,Accion=m.Accion,Version=Convert.ToBase64String(m.Version) });
    }
    [HttpPost, Permiso(AccionPermiso.Crear)]
    public Task<IActionResult> Registrar(ModuloEdicion modelo) => Guardar(modelo, false);
    [HttpPost, Permiso(AccionPermiso.Editar)]
    public Task<IActionResult> Editar(ModuloEdicion modelo) => Guardar(modelo, true);
    private async Task<IActionResult> Guardar(ModuloEdicion x, bool editar)
    {
        if (!editar) x.Id=0;
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            var all = await db.Modulos.AsNoTracking().ToListAsync();
            var actual = editar ? await db.Modulos.SingleOrDefaultAsync(m => m.Id == x.Id) : new Modulo();
            if (actual == null) return NotFound();
            if (editar && x.Codigo != actual.Codigo) ModelState.AddModelError(nameof(x.Codigo), "El código es estable y no se puede cambiar.");
            if (!editar && all.Any(m => m.Codigo == x.Codigo)) ModelState.AddModelError(nameof(x.Codigo), "Ya existe ese código.");
            if (!IconosCatalogo.Nombres.Contains(x.Icono)) ModelState.AddModelError(nameof(x.Icono), "Selecciona un icono del catálogo.");
            if (Submodulos && x.PadreId == null) ModelState.AddModelError(nameof(x.PadreId), "Selecciona el módulo padre.");
            if (x.PadreId != null && all.All(m => m.Id != x.PadreId)) ModelState.AddModelError(nameof(x.PadreId), "El padre no existe.");
            var visitados = new HashSet<int> { editar ? actual.Id : -1 }; var padre = x.PadreId;
            while (padre != null)
            {
                if (!visitados.Add(padre.Value)) { ModelState.AddModelError(nameof(x.PadreId), "La jerarquía no puede contener ciclos."); break; }
                padre = all.FirstOrDefault(m => m.Id == padre)?.PadreId;
            }
            if (string.IsNullOrEmpty(x.Controlador) != string.IsNullOrEmpty(x.Accion)) ModelState.AddModelError("Controlador", "Define controlador y acción juntos, o déjalos vacíos para un grupo.");
            if (!string.IsNullOrEmpty(x.Controlador))
            {
                var valida = rutas.ActionDescriptors.Items.OfType<ControllerActionDescriptor>().Any(a =>
                    string.Equals((a.RouteValues.TryGetValue("area",out var area) ? area : null) ?? "", x.Area ?? "", StringComparison.OrdinalIgnoreCase)
                    && string.Equals(a.ControllerName,x.Controlador,StringComparison.OrdinalIgnoreCase)
                    && string.Equals(a.ActionName,x.Accion,StringComparison.OrdinalIgnoreCase) && a.ControllerName != "Cuenta"
                    && !a.EndpointMetadata.OfType<Microsoft.AspNetCore.Authorization.IAllowAnonymous>().Any()
                    && (a.ActionConstraints?.OfType<Microsoft.AspNetCore.Mvc.ActionConstraints.HttpMethodActionConstraint>().All(c => c.HttpMethods.Contains("GET")) ?? true));
                if (!valida) ModelState.AddModelError("Controlador", "La ruta debe corresponder a una acción GET existente y protegida.");
            }
            // Mantiene operativas las rutas de recuperación de la administración.
            var esenciales = new[] { "inicio", "inicio.panel", "cfg", "cfg.modulos", "cfg.permisos" };
            if (editar)
            {
                var simulado = all.First(m => m.Id == x.Id);
                simulado.PadreId=x.PadreId; simulado.Activo=x.Activo; simulado.Implementado=x.Implementado;
                foreach (var esencial in all.Where(m => esenciales.Contains(m.Codigo)))
                {
                    var current=esencial; var seen=new HashSet<int>();
                    while (current != null && seen.Add(current.Id))
                    {
                        if (!current.Activo || !current.Implementado) { ModelState.AddModelError("Activo", "Este cambio dejaría inaccesible la administración esencial."); break; }
                        current=all.FirstOrDefault(m => m.Id == current.PadreId);
                    }
                }
            }
            if (ModelState.IsValid)
            {
                if (editar)
                {
                    if (!TryVersion(x.Version,out var version)) ModelState.AddModelError("", "Recarga el formulario antes de guardar.");
                    else db.Entry(actual).Property(m => m.Version).OriginalValue=version;
                }
                if (ModelState.IsValid)
                {
                    actual.Codigo=x.Codigo; actual.Nombre=x.Nombre.Trim(); actual.Descripcion=x.Descripcion; actual.Icono=x.Icono;
                    actual.PadreId=x.PadreId; actual.Orden=x.Orden; actual.Activo=x.Activo; actual.Visible=x.Visible;
                    actual.Implementado=x.Implementado; actual.Area=x.Area; actual.Controlador=x.Controlador; actual.Accion=x.Accion;
                    if (!editar) db.Modulos.Add(actual);
                    await db.SaveChangesAsync(); await tx.CommitAsync(); nav.Invalidar();
                    TempData["Mensaje"] = editar ? "Módulo actualizado correctamente." : "Módulo creado. Asigna sus permisos para que aparezca en el menú.";
                    return RedirectToAction(nameof(Index));
                }
            }
            ViewData["Error"] = "No se pudo guardar. Revisa los campos indicados.";
        }
        catch (DbUpdateConcurrencyException) { ViewData["Error"] = "Otro usuario modificó este registro. Recarga la página antes de guardar."; }
        catch (Exception ex) when (ErroresDatos.EsError(ex)) { Error(ex); }
        try { await Opciones(x.Id); } catch (Exception ex) when (ErroresDatos.EsError(ex)) { Error(ex); }
        return View(Carpeta + "Editar.cshtml", x);
    }
    internal static bool TryVersion(string? text, out byte[] bytes) { bytes=[]; if(string.IsNullOrEmpty(text)) return false; try { bytes=Convert.FromBase64String(text); return bytes.Length==8; } catch(FormatException) { return false; } }
    private void Error(Exception ex) { logger.LogError(ex,"Error administrando módulos."); ViewData["Error"]="No se pudo completar la operación. Revisa la conexión o si el código está repetido."; }
}
[Area("Configuracion"), Modulo("cfg.modulos")]
public class ModulosController(SigavSeguridadContext db,NavegacionService nav,IActionDescriptorCollectionProvider rutas,ILogger<ModulosController> logger) : CatalogoModulosController(db,nav,rutas,logger) { protected override bool Submodulos => false; }
[Area("Configuracion"), Modulo("cfg.submodulos")]
public class SubmodulosController(SigavSeguridadContext db,NavegacionService nav,IActionDescriptorCollectionProvider rutas,ILogger<SubmodulosController> logger) : CatalogoModulosController(db,nav,rutas,logger) { protected override bool Submodulos => true; }

