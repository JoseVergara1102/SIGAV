using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.Tickets.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services;
using Sigav.Services.Tickets;
namespace Sigav.Areas.Configuracion.Controllers;

[Area("Configuracion"),Modulo("cfg.ticketroles")]
public class AccesosTicketsController(SigavSeguridadContext db,NavegacionService nav):Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int? rolId)
    {
        var roles=await db.Roles.AsNoTracking().OrderBy(r=>r.nombre).ToListAsync();
        var id=rolId??roles.FirstOrDefault()?.idRol;
        if(id==null||!roles.Any(r=>r.idRol==id))return NotFound();
        var politica=await db.TkPoliticasRol.AsNoTracking().SingleOrDefaultAsync(p=>p.RolId==id);
        var areas=await db.TkAreas.AsNoTracking().OrderBy(a=>a.Nombre).ToListAsync();
        var accesos=await db.TkRolesAreas.AsNoTracking().Where(a=>a.RolId==id).ToListAsync();
        var entrada=new AccesoRolEntrada{RolId=id.Value,Version=politica?.Version??[],AdministradorGlobal=politica?.AdministradorGlobal??false,
            Areas=areas.Select(a=>{var x=accesos.SingleOrDefault(x=>x.AreaId==a.Id);return new AccesoAreaEntrada{AreaId=a.Id,Perfil=x?.Perfil??PerfilesTicket.Ninguno,PuedeCrear=x?.PuedeCrear??false,PuedeAsignar=x?.PuedeAsignar??false,PuedeTransferir=x?.PuedeTransferir??false,VerInternos=x?.VerInternos??false,VerIndicadores=x?.VerIndicadores??false,Exportar=x?.Exportar??false,Cancelar=x?.Cancelar??false};}).ToList()};
        var anteriores=await db.TkAgentes.AsNoTracking().Where(a=>a.Usuario.idRol==id&&a.Activo).Select(a=>a.Area.Nombre).Distinct().OrderBy(a=>a).ToListAsync();
        return View(new AccesoRolVista(entrada,roles,areas,!await RolProtegido.Bloqueado(db,User,id.Value)&&await nav.PuedeAsync("cfg.ticketroles",AccionPermiso.Editar),politica?.RevisarMigracion??false,await db.Usuarios.CountAsync(u=>u.idRol==id),anteriores));
    }
    [HttpPost,Permiso(AccionPermiso.Editar)]
    public async Task<IActionResult> Guardar(AccesoRolEntrada entrada)
    {
        if(await RolProtegido.Bloqueado(db,User,entrada.RolId))return Forbid();
        if(!ModelState.IsValid)return BadRequest(new ValidationProblemDetails(ModelState));
        await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        if(!await db.Roles.AnyAsync(r=>r.idRol==entrada.RolId))return NotFound();
        var ids=await db.TkAreas.Select(a=>a.Id).OrderBy(a=>a).ToArrayAsync();
        if(!ids.SequenceEqual(entrada.Areas.Select(a=>a.AreaId).OrderBy(a=>a)))throw new TicketException(400,"La matriz debe incluir cada área una sola vez. Recarga la página.");
        foreach(var a in entrada.Areas)
        {
            var atiende=PerfilesTicket.Atiende(a.Perfil);var administra=a.Perfil==PerfilesTicket.Administrador;
            if(!PerfilesTicket.Todos.Contains(a.Perfil)||a.Perfil==PerfilesTicket.Ninguno&&(a.PuedeCrear||a.PuedeAsignar||a.PuedeTransferir||a.VerInternos||a.VerIndicadores||a.Exportar||a.Cancelar)||a.PuedeAsignar&&!administra||a.PuedeTransferir&&(!administra||!a.PuedeAsignar)||a.VerInternos&&!atiende||a.VerIndicadores&&!PerfilesTicket.ConsultaArea(a.Perfil)||a.Exportar&&!a.VerIndicadores||a.Cancelar&&!atiende)
                throw new TicketException(400,"Los permisos no corresponden al perfil seleccionado. Revisa asignación, transferencia, notas internas e indicadores.");
        }
        var politica=await db.TkPoliticasRol.SingleOrDefaultAsync(p=>p.RolId==entrada.RolId);
        if(politica!=null&&!politica.Version.SequenceEqual(entrada.Version)||politica==null&&entrada.Version.Length!=0)throw new TicketException(409,"Otro administrador modificó esta matriz. Recarga antes de guardar.");
        if(politica==null){politica=new TkPoliticaRol{RolId=entrada.RolId};db.TkPoliticasRol.Add(politica);}

        politica.AdministradorGlobal=entrada.AdministradorGlobal;politica.Configurado=true;politica.RevisarMigracion=false;
        // Forzar una actualización del agregado aun cuando solo cambien sus áreas.
        if(db.Entry(politica).State!=EntityState.Added)db.Entry(politica).Property(p=>p.Configurado).IsModified=true;
        var registros=await db.TkRolesAreas.Where(a=>a.RolId==entrada.RolId).ToListAsync();
        foreach(var a in entrada.Areas)
        {
            var x=registros.SingleOrDefault(x=>x.AreaId==a.AreaId);if(x==null){x=new TkRolArea{RolId=entrada.RolId,AreaId=a.AreaId};db.TkRolesAreas.Add(x);}
            x.Perfil=a.Perfil;x.PuedeCrear=a.PuedeCrear;x.PuedeAsignar=a.PuedeAsignar;x.PuedeTransferir=a.PuedeTransferir;x.VerInternos=a.VerInternos;x.VerIndicadores=a.VerIndicadores;x.Exportar=a.Exportar;x.Cancelar=a.Cancelar;
        }
        await Sincronizar(entrada);
        try{await db.SaveChangesAsync();await tx.CommitAsync();}
        catch(DbUpdateConcurrencyException){throw new TicketException(409,"La matriz cambió. Recarga la página.");}
        nav.Invalidar();TempData["Mensaje"]="Accesos de tickets actualizados para todos los usuarios del rol.";
        return RedirectToAction(nameof(Index),new{rolId=entrada.RolId});
    }
    private async Task Sincronizar(AccesoRolEntrada e)
    {
        var global=e.AdministradorGlobal;var activo=global||e.Areas.Any(a=>a.Perfil!=PerfilesTicket.Ninguno);
        var consulta=global||e.Areas.Any(a=>PerfilesTicket.ConsultaArea(a.Perfil));var atiende=global||e.Areas.Any(a=>PerfilesTicket.Atiende(a.Perfil));
        var indicadores=global||e.Areas.Any(a=>a.VerIndicadores);var exporta=global||e.Areas.Any(a=>a.Exportar);
        var modulos=await db.Modulos.Where(m=>new[]{"tk","tk.dashboard","tk.mis","tk.bandeja","tk.indicadores","tk.global"}.Contains(m.Codigo)).ToListAsync();
        var permisos=await db.Permisos.Where(p=>p.RolId==e.RolId).ToListAsync();
        foreach(var m in modulos)
        {
            var p=permisos.SingleOrDefault(p=>p.ModuloId==m.Id);if(p==null){p=new PermisoRol{RolId=e.RolId,ModuloId=m.Id};db.Permisos.Add(p);}
            p.Consultar=m.Codigo switch{"tk.bandeja"=>consulta,"tk.indicadores"=>indicadores,"tk.global"=>global,_=>activo};
            p.Crear=m.Codigo=="tk.mis"&&(global||e.Areas.Any(a=>a.PuedeCrear));
            p.Editar=m.Codigo=="tk.mis"?activo:m.Codigo=="tk.bandeja"&&atiende;
            p.Anular=m.Codigo=="tk.mis"?activo:m.Codigo=="tk.bandeja"&&(global||e.Areas.Any(a=>a.Cancelar));
            p.Exportar=m.Codigo=="tk.indicadores"&&exporta;p.Eliminar=false;p.Aprobar=false;p.Imprimir=false;
        }
    }
}
