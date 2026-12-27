using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.Configuracion.Models;
using Sigav.Areas.Tickets.Models;
using Sigav.Data;
using Sigav.Security;
using Sigav.Services;
using Sigav.Services.Tickets;
using Sigav.Models.Navegacion;
namespace Sigav.Areas.Configuracion.Controllers;
[Area("Configuracion"),Modulo("cfg.tickets")]
public partial class MesaServicioController(SigavSeguridadContext db,NavegacionService nav):Controller
{
    [HttpGet] public async Task<IActionResult> Index()=>View(new MesaServicioVista(await db.TkAreas.AsNoTracking().OrderBy(x=>x.Nombre).ToListAsync(),await db.TkCategorias.AsNoTracking().Include(x=>x.Area).OrderBy(x=>x.Area.Nombre).ThenBy(x=>x.Nombre).ToListAsync(),await db.TkPrioridades.AsNoTracking().OrderBy(x=>x.Nivel).ToListAsync(),await db.TkSlas.AsNoTracking().Include(x=>x.Area).Include(x=>x.Prioridad).OrderBy(x=>x.Area.Nombre).ThenBy(x=>x.Prioridad.Nivel).ToListAsync(),await db.TkAgentes.AsNoTracking().Include(x=>x.Usuario).Include(x=>x.Area).OrderBy(x=>x.Area.Nombre).ThenBy(x=>x.Usuario.nombre).ToListAsync(),await db.Usuarios.AsNoTracking().Where(x=>x.estado&&x.Rol.estado).OrderBy(x=>x.nombre).Select(x=>new Sigav.Models.Usuario{idCliente=x.idCliente,nombre=x.nombre,usuario=x.usuario}).ToListAsync(),await nav.PuedeAsync("cfg.tickets",AccionPermiso.Editar),await nav.PuedeAsync("cfg.tickets",AccionPermiso.Crear)&&await nav.PuedeAsync("cfg.tickets",AccionPermiso.Editar)));
    private async Task Nuevo(int id){if(id==0&&!await nav.PuedeAsync("cfg.tickets",AccionPermiso.Crear))throw new TicketException(403,"No tienes permiso de creación.");}
    [HttpGet,Permiso(AccionPermiso.Editar)] public async Task<IActionResult> Dependencias()
    {
        ViewBag.Dependencias=await db.Dependencias.AsNoTracking().Include(d=>d.Sede).Where(d=>d.Activa&&d.Sede.Activa).OrderBy(d=>d.Nombre).ToListAsync();
        return View(await db.TkAreas.AsNoTracking().OrderBy(a=>a.Nombre).ToListAsync());
    }
    [HttpPost,Permiso(AccionPermiso.Editar)] public Task<IActionResult> Dependencia(int id,int? dependenciaId,byte[] version)=>Guardar(async()=>{
        var area=await db.TkAreas.SingleOrDefaultAsync(a=>a.Id==id)??throw new TicketException(404,"Área no encontrada.");Version(area,version);
        if(dependenciaId!=null&&!await db.Dependencias.AnyAsync(d=>d.Id==dependenciaId&&d.Activa&&d.Sede.Activa))throw new TicketException(400,"Selecciona una dependencia activa.");
        if(area.Codigo is "TH" or "SIS"&&dependenciaId==null)throw new TicketException(400,"Talento Humano y Sistemas requieren una dependencia de atención.");
        area.DependenciaId=dependenciaId;
    });
    private void Version<T>(T x,byte[] version)where T:class{if(version is not{Length:8})throw new TicketException(400,"Recarga la configuración antes de editar.");if(db.Entry(x).Property("Version").CurrentValue is byte[] actual&&!actual.SequenceEqual(version))throw new TicketException(409,"La configuración cambió. Recarga la página.");db.Entry(x).Property("Version").OriginalValue=version;}
    private async Task<IActionResult> Guardar(Func<Task> operacion)
    {
        if(!ModelState.IsValid){TempData["Error"]=string.Join(" ",ModelState.Values.SelectMany(x=>x.Errors).Select(x=>x.ErrorMessage));return RedirectToAction(nameof(Index));}
        try{await operacion();await db.SaveChangesAsync();TempData["Mensaje"]="Configuración actualizada.";}
        catch(TicketException e)when(e.Status==400){TempData["Error"]=e.Message;}
        catch(DbUpdateConcurrencyException){return Conflict("Otro usuario cambió la configuración. Recarga antes de continuar.");}
        catch(DbUpdateException e)when(e.InnerException is Microsoft.Data.SqlClient.SqlException{Number:2601 or 2627}){TempData["Error"]="La configuración ya existe. Edita el registro existente.";}
        return RedirectToAction(nameof(Index));
    }
    [HttpPost,Permiso(AccionPermiso.Editar)] public Task<IActionResult> Area(TkArea entrada)=>Guardar(async()=>{
        await Nuevo(entrada.Id);var x=entrada.Id==0?new TkArea():await db.TkAreas.SingleOrDefaultAsync(x=>x.Id==entrada.Id)??throw new TicketException(404,"Área no encontrada.");
        if(entrada.Id>0)Version(x,entrada.Version);else db.TkAreas.Add(x);
        if(entrada.Id>0&&x.Codigo!=entrada.Codigo.Trim())throw new TicketException(400,"El código del área es estable.");
        x.Codigo=entrada.Codigo.Trim();x.Nombre=entrada.Nombre.Trim();x.Activa=entrada.Activa;
    });
    [HttpPost,Permiso(AccionPermiso.Editar)] public Task<IActionResult> Categoria(TkCategoria entrada)=>Guardar(async()=>{
        await Nuevo(entrada.Id);if(!await db.TkAreas.AnyAsync(x=>x.Id==entrada.AreaId))throw new TicketException(400,"Área no válida.");
        var x=entrada.Id==0?new TkCategoria{AreaId=entrada.AreaId}:await db.TkCategorias.SingleOrDefaultAsync(x=>x.Id==entrada.Id)??throw new TicketException(404,"Categoría no encontrada.");
        if(entrada.Id>0){Version(x,entrada.Version);if(x.AreaId!=entrada.AreaId)throw new TicketException(400,"La categoría conserva su área de origen.");}else db.TkCategorias.Add(x);
        x.Nombre=entrada.Nombre.Trim();x.Ayuda=entrada.Ayuda?.Trim();x.Activa=entrada.Activa;
    });
    [HttpPost,Permiso(AccionPermiso.Editar)] public Task<IActionResult> Prioridad(TkPrioridad entrada)=>Guardar(async()=>{
        await Nuevo(entrada.Id);var x=entrada.Id==0?new TkPrioridad():await db.TkPrioridades.SingleOrDefaultAsync(x=>x.Id==entrada.Id)??throw new TicketException(404,"Prioridad no encontrada.");
        if(entrada.Id>0)Version(x,entrada.Version);else db.TkPrioridades.Add(x);x.Nombre=entrada.Nombre.Trim();x.Nivel=entrada.Nivel;x.Activa=entrada.Activa;
    });
    [HttpPost,Permiso(AccionPermiso.Editar)] public Task<IActionResult> Sla(TkSla entrada)=>Guardar(async()=>{
        await Nuevo(entrada.Id);if(entrada.ResolucionHoras<entrada.RespuestaHoras)throw new TicketException(400,"El plazo de resolución no puede ser menor al de respuesta.");
        if(!await db.TkAreas.AnyAsync(x=>x.Id==entrada.AreaId)||!await db.TkPrioridades.AnyAsync(x=>x.Id==entrada.PrioridadId))throw new TicketException(400,"Área o prioridad no válida.");
        var x=entrada.Id==0?new TkSla():await db.TkSlas.SingleOrDefaultAsync(x=>x.Id==entrada.Id)??throw new TicketException(404,"Acuerdo no encontrado.");
        if(entrada.Id>0){Version(x,entrada.Version);if(x.AreaId!=entrada.AreaId||x.PrioridadId!=entrada.PrioridadId)throw new TicketException(400,"El acuerdo conserva su área y prioridad. Crea otro acuerdo para una combinación diferente.");}else db.TkSlas.Add(x);x.AreaId=entrada.AreaId;x.PrioridadId=entrada.PrioridadId;x.RespuestaHoras=entrada.RespuestaHoras;x.ResolucionHoras=entrada.ResolucionHoras;
    });
    [HttpPost,Permiso(AccionPermiso.Editar)] public Task<IActionResult> Agente(TkAgente entrada)=>Guardar(async()=>{
        await Nuevo(entrada.Id);if(!await db.TkAreas.AnyAsync(x=>x.Id==entrada.AreaId)||!await db.Usuarios.AnyAsync(x=>x.idCliente==entrada.UsuarioId&&x.estado&&x.Rol.estado))throw new TicketException(400,"Selecciona un usuario y área disponibles.");
        var x=entrada.Id==0?new TkAgente():await db.TkAgentes.SingleOrDefaultAsync(x=>x.Id==entrada.Id)??throw new TicketException(404,"Agente no encontrado.");
        if(entrada.Id>0){Version(x,entrada.Version);if(x.AreaId!=entrada.AreaId||x.UsuarioId!=entrada.UsuarioId)throw new TicketException(400,"La membresía conserva su usuario y área. Agrega otra membresía para cambiar el ámbito.");}else db.TkAgentes.Add(x);x.AreaId=entrada.AreaId;x.UsuarioId=entrada.UsuarioId;x.Coordina=false;x.Activo=entrada.Activo;
    });
}
