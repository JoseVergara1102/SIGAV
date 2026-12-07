using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.Configuracion.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
namespace Sigav.Areas.Configuracion.Controllers;
[Area("Configuracion")]
public abstract class OrganizacionController(SigavSeguridadContext db,bool sedes):Controller
{
    private const string Carpeta="~/Areas/Configuracion/Views/Organizacion/";
    [HttpGet] public async Task<IActionResult> Index()
    {
        var filas=sedes?await db.Sedes.AsNoTracking().OrderBy(x=>x.Nombre).Select(x=>new OrganizacionEntrada{Id=x.Id,Codigo=x.Codigo,Nombre=x.Nombre,Activa=x.Activa,Version=x.Version}).ToListAsync():await db.Dependencias.AsNoTracking().OrderBy(x=>x.Nombre).Select(x=>new OrganizacionEntrada{Id=x.Id,Codigo=x.Codigo,Nombre=x.Nombre,SedeId=x.SedeId,Activa=x.Activa,Version=x.Version}).ToListAsync();
        return View(Carpeta+"Index.cshtml",new OrganizacionLista(sedes,filas,await db.Sedes.AsNoTracking().OrderBy(x=>x.Nombre).ToListAsync()));
    }
    private async Task Opciones(){ViewBag.EsSede=sedes;ViewBag.Sedes=await db.Sedes.AsNoTracking().OrderBy(x=>x.Nombre).ToListAsync();}
    [HttpGet,Permiso(AccionPermiso.Crear)] public async Task<IActionResult> Registrar(){await Opciones();return View(Carpeta+"Editar.cshtml",new OrganizacionEntrada());}
    [HttpGet,Permiso(AccionPermiso.Editar)] public async Task<IActionResult> Editar(int id)
    {
        var x=sedes?await db.Sedes.AsNoTracking().Where(x=>x.Id==id).Select(x=>new OrganizacionEntrada{Id=x.Id,Codigo=x.Codigo,Nombre=x.Nombre,Activa=x.Activa,Version=x.Version}).SingleOrDefaultAsync():await db.Dependencias.AsNoTracking().Where(x=>x.Id==id).Select(x=>new OrganizacionEntrada{Id=x.Id,Codigo=x.Codigo,Nombre=x.Nombre,SedeId=x.SedeId,Activa=x.Activa,Version=x.Version}).SingleOrDefaultAsync();
        if(x==null)return NotFound();await Opciones();return View(Carpeta+"Editar.cshtml",x);
    }
    [HttpPost,Permiso(AccionPermiso.Crear)] public Task<IActionResult> Registrar(OrganizacionEntrada entrada)=>Guardar(entrada,false);
    [HttpPost,Permiso(AccionPermiso.Editar)] public Task<IActionResult> Editar(OrganizacionEntrada entrada)=>Guardar(entrada,true);
    private async Task<IActionResult> Guardar(OrganizacionEntrada e,bool editar)
    {
        if(!editar)e.Id=0;if(editar&&e.Version is not{Length:8})ModelState.AddModelError("","Recarga el registro antes de editar.");
        if(!sedes&&!await db.Sedes.AnyAsync(x=>x.Id==e.SedeId&&x.Activa))ModelState.AddModelError("SedeId","Selecciona una sede activa.");
        var duplicado=sedes?await db.Sedes.AnyAsync(x=>x.Codigo==e.Codigo&&x.Id!=e.Id):await db.Dependencias.AnyAsync(x=>x.SedeId==e.SedeId&&x.Codigo==e.Codigo&&x.Id!=e.Id);if(duplicado)ModelState.AddModelError("Codigo","El código ya existe.");
        if(!ModelState.IsValid){await Opciones();return View(Carpeta+"Editar.cshtml",e);}
        if(sedes){var x=editar?await db.Sedes.SingleOrDefaultAsync(x=>x.Id==e.Id):new Sede();if(x==null)return NotFound();if(editar){if(!x.Version.SequenceEqual(e.Version))return Conflict("El registro cambió. Recarga la página.");db.Entry(x).Property(p=>p.Version).OriginalValue=e.Version;}else db.Sedes.Add(x);x.Codigo=e.Codigo.Trim();x.Nombre=e.Nombre.Trim();x.Activa=e.Activa;}
        else{var x=editar?await db.Dependencias.SingleOrDefaultAsync(x=>x.Id==e.Id):new Dependencia();if(x==null)return NotFound();if(editar){if(!x.Version.SequenceEqual(e.Version))return Conflict("El registro cambió. Recarga la página.");db.Entry(x).Property(p=>p.Version).OriginalValue=e.Version;}else db.Dependencias.Add(x);x.Codigo=e.Codigo.Trim();x.Nombre=e.Nombre.Trim();x.Activa=e.Activa;x.SedeId=e.SedeId!.Value;}
        try{await db.SaveChangesAsync();}catch(DbUpdateConcurrencyException){return Conflict("Otro usuario modificó el registro. Recarga antes de editar.");}catch(DbUpdateException ex)when(ex.InnerException is Microsoft.Data.SqlClient.SqlException{Number:2601 or 2627}){ModelState.AddModelError("Codigo","El código ya existe.");await Opciones();return View(Carpeta+"Editar.cshtml",e);}
        TempData["Mensaje"]="Organización actualizada.";return RedirectToAction(nameof(Index));
    }
}
[Modulo("cfg.sedes")]public class SedesController(SigavSeguridadContext db):OrganizacionController(db,true);
[Modulo("cfg.dependencias")]public class DependenciasController(SigavSeguridadContext db):OrganizacionController(db,false);
