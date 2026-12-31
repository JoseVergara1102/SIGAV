using Microsoft.AspNetCore.Authorization;
using Sigav.Security;
using Sigav.Models.Navegacion;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Data;
using Sigav.Models;
namespace Sigav.Areas.Configuracion.Controllers;
[Area("Configuracion"), Modulo("cfg.roles")]
public class RolesController(SigavSeguridadContext db, ILogger<RolesController> logger, Sigav.Services.AccesosUsuarioService accesos) : Controller
{
    [HttpGet, Permiso(AccionPermiso.Consultar)]
    public async Task<IActionResult> Index()
    {
        try { return View(await db.Roles.AsNoTracking().OrderBy(r => r.nombre).ToListAsync()); }
        catch (Exception ex) when (ErroresDatos.EsError(ex)) { ErrorDatos(ex); return View(new List<Rol>()); }
    }
    [HttpGet, Permiso(AccionPermiso.Crear)] public IActionResult Registrar() => View(new Rol());
    [HttpPost, Permiso(AccionPermiso.Crear)]
    public async Task<IActionResult> Registrar([Bind("nombre,estado")] Rol registro)
    {
        registro.nombre = registro.nombre?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(registro.nombre)) ModelState.AddModelError(nameof(registro.nombre), "El nombre es obligatorio.");
        try
        {
            if (ModelState.IsValid && await db.Roles.AnyAsync(r => r.nombre == registro.nombre))
                ModelState.AddModelError(nameof(registro.nombre), "Ya existe un rol con ese nombre.");
            if (ModelState.IsValid)
            {
                await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
                var nuevo = new Rol { nombre = registro.nombre, estado = registro.estado };
                db.Roles.Add(nuevo);
                await db.SaveChangesAsync();
                await accesos.Aplicar(nuevo.idRol);
                await tx.CommitAsync();
                TempData["Mensaje"] = "Rol registrado con los accesos básicos de Usuario. Puedes agregar sus permisos específicos.";
                return RedirectToAction(nameof(Index));
            }
            ViewData["Error"] = "No se pudo registrar el rol. Revisa los campos indicados.";
        }
        catch (Exception ex) when (ErroresDatos.EsError(ex) || ex is Sigav.Services.TalentoHumano.ReglaThException) { ErrorDatos(ex); }
        return View(registro);
    }
    [HttpGet, Authorize(Roles="Administrador")]
    public async Task<IActionResult> Editar(int id)
    {
        var rol=await db.Roles.AsNoTracking().SingleOrDefaultAsync(r=>r.idRol==id);
        return rol==null?NotFound():View(rol);
    }
    [HttpPost, Authorize(Roles="Administrador"),Permiso(AccionPermiso.Editar)]
    public async Task<IActionResult> Editar([Bind("idRol,nombre,estado")] Rol entrada,string nombreOriginal,bool estadoOriginal)
    {
        await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var rol=await db.Roles.SingleOrDefaultAsync(r=>r.idRol==entrada.idRol);if(rol==null)return NotFound();
        entrada.nombre=entrada.nombre?.Trim()??"";
        if(rol.nombre!=nombreOriginal||rol.estado!=estadoOriginal)ModelState.AddModelError("","El rol cambió. Recarga la página.");
        if(rol.nombre=="Administrador"&&(entrada.nombre!=rol.nombre||!entrada.estado))ModelState.AddModelError("","El rol Administrador debe conservar su nombre y permanecer activo para mantener la administración del sistema.");
        if(rol.nombre==RolUnico.Director&&(entrada.nombre!=rol.nombre||!entrada.estado))ModelState.AddModelError("","El rol Director de Proyecto recibe los indicadores de Sistemas: conserva su nombre y permanece activo.");
        if(await db.Roles.AnyAsync(r=>r.idRol!=entrada.idRol&&r.nombre==entrada.nombre))ModelState.AddModelError("nombre","Ya existe un rol con ese nombre.");
        if(!ModelState.IsValid)return View(entrada);
        try{rol.nombre=entrada.nombre;rol.estado=entrada.estado;await db.SaveChangesAsync();await tx.CommitAsync();TempData["Mensaje"]="Rol actualizado.";return RedirectToAction(nameof(Index));}
        catch(Exception ex)when(ErroresDatos.EsError(ex)){ErrorDatos(ex);return View(entrada);}
    }
    [HttpGet, Elimina, Authorize(Roles="Administrador")]
    public async Task<IActionResult> Eliminar(int id)
    {
        var rol=await db.Roles.AsNoTracking().SingleOrDefaultAsync(r=>r.idRol==id);if(rol==null)return NotFound();
        ViewBag.Usuarios=await db.Usuarios.CountAsync(u=>u.idRol==id);
        ViewBag.Roles=await db.Roles.AsNoTracking().Where(r=>r.idRol!=id&&r.estado&&r.nombre!="Administrador"&&r.nombre!=RolUnico.Director).OrderBy(r=>r.nombre).ToListAsync();return View(rol);
    }
    [HttpPost, ActionName("Eliminar"), Authorize(Roles="Administrador"),Permiso(AccionPermiso.Eliminar)]
    public async Task<IActionResult> EliminarConfirmado(int id,string nombreOriginal,int? reemplazoId)
    {
        await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var rol=await db.Roles.SingleOrDefaultAsync(r=>r.idRol==id);if(rol==null)return NotFound();
        if(rol.nombre=="Administrador"){TempData["Error"]="El rol Administrador es necesario para administrar el sistema y no se puede eliminar.";return RedirectToAction(nameof(Index));}
        if(rol.nombre==RolUnico.Director){TempData["Error"]="El rol Director de Proyecto recibe los indicadores de Sistemas y no se puede eliminar.";return RedirectToAction(nameof(Index));}
        if(rol.nombre!=nombreOriginal){TempData["Error"]="El rol cambió. Revisa el registro antes de eliminarlo.";return RedirectToAction(nameof(Eliminar),new{id});}
        var usuarios=await db.Usuarios.Where(u=>u.idRol==id).ToListAsync();
        if(usuarios.Count>0){if(!await db.Roles.AnyAsync(r=>r.idRol==reemplazoId&&r.idRol!=id&&r.estado&&r.nombre!="Administrador"&&r.nombre!=RolUnico.Director)){TempData["Error"]="Selecciona el rol activo que recibirán los usuarios antes de eliminar este rol.";return RedirectToAction(nameof(Eliminar),new{id});}foreach(var u in usuarios)u.idRol=reemplazoId!.Value;}
        db.Permisos.RemoveRange(await db.Permisos.Where(p=>p.RolId==id).ToListAsync());db.TkRolesAreas.RemoveRange(await db.TkRolesAreas.Where(p=>p.RolId==id).ToListAsync());db.TkPoliticasRol.RemoveRange(await db.TkPoliticasRol.Where(p=>p.RolId==id).ToListAsync());db.Roles.Remove(rol);
        try{await db.SaveChangesAsync();await tx.CommitAsync();TempData["Mensaje"]="Rol eliminado. Los usuarios se conservaron con el rol seleccionado.";}
        catch(Exception ex)when(ErroresDatos.EsError(ex)){logger.LogError(ex,"Eliminar rol");TempData["Error"]="No se pudo eliminar el rol. Revisa sus relaciones.";}
        return RedirectToAction(nameof(Index));
    }
    private void ErrorDatos(Exception ex)
    {
        logger.LogError(ex, "Error de base de datos en roles.");
        ViewData["Error"] = "No se pudo completar la operación con la base de datos. Inténtalo nuevamente; verifica que el rol no esté repetido.";
    }
}


