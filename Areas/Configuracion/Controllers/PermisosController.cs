using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.Configuracion.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services;
namespace Sigav.Areas.Configuracion.Controllers;
[Area("Configuracion"), Modulo("cfg.permisos")]
public class PermisosController(SigavSeguridadContext db, NavegacionService nav, ILogger<PermisosController> logger) : Controller
{
    [HttpGet, Permiso(AccionPermiso.Consultar)]
    public async Task<IActionResult> Index(int? rolId)
    {
        var model = new PermisosLista();
        try
        {
            model.Roles=await db.Roles.AsNoTracking().OrderBy(r=>r.nombre).ToListAsync();
            model.RolId=rolId ?? model.Roles.FirstOrDefault()?.idRol ?? 0;
            model.Modulos=await db.Modulos.AsNoTracking().OrderBy(m=>m.Codigo).ToListAsync();
            model.Permisos=await db.Permisos.AsNoTracking().Where(p=>p.RolId==model.RolId).ToDictionaryAsync(p=>p.ModuloId);
        }
        catch(Exception ex) when(ErroresDatos.EsError(ex)) { Error(ex); }
        return View(model);
    }
    private async Task Etiquetas(int rolId,int moduloId)
    {
        ViewBag.Rol=await db.Roles.Where(r=>r.idRol==rolId).Select(r=>r.nombre).SingleOrDefaultAsync();
        ViewBag.Modulo=await db.Modulos.Where(m=>m.Id==moduloId).Select(m=>m.Nombre).SingleOrDefaultAsync();
    }
    [HttpPost, Permiso(AccionPermiso.Editar)]
    public async Task<IActionResult> GuardarAccesos(AccesosRolEdicion x)
    {
        try
        {
            if(await RolProtegido.Bloqueado(db,User,x.RolId))return Forbid();
            await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            if(!ModelState.IsValid || !await db.Roles.AnyAsync(r=>r.idRol==x.RolId))return BadRequest();
            var modulos=await db.Modulos.AsNoTracking().ToListAsync();
            var rolAdministrador=await db.Roles.AnyAsync(r=>r.idRol==x.RolId&&r.nombre=="Administrador");
            if(!rolAdministrador&&x.Modulos.Any(e=>e.Habilitado&&modulos.Any(m=>m.Id==e.ModuloId&&AccesoModulosReservados.Reservado(m,modulos))))
            {TempData["Error"]=AccesoModulosReservados.Mensaje;return RedirectToAction(nameof(Index),new{rolId=x.RolId});}
            if(x.Modulos.Count!=modulos.Count || x.Modulos.Select(m=>m.ModuloId).Distinct().Count()!=modulos.Count || x.Modulos.Any(m=>!modulos.Any(d=>d.Id==m.ModuloId)))return BadRequest();
            var entradas=x.Modulos.ToDictionary(m=>m.ModuloId);
            // Un submódulo habilitado también necesita sus grupos en el menú.
            foreach(var entrada in x.Modulos.Where(m=>m.Habilitado).ToList())
            {
                var actual=modulos.Single(m=>m.Id==entrada.ModuloId);
                var vistos=new HashSet<int>{actual.Id};
                while(actual.PadreId is int padre && vistos.Add(padre))
                {
                    entradas[padre].Habilitado=true;
                    actual=modulos.Single(m=>m.Id==padre);
                }
            }
            var propioRol=await db.Usuarios.Where(u=>u.idCliente==nav.UsuarioId).Select(u=>u.idRol).SingleAsync();
            if(propioRol==x.RolId && modulos.Any(m=>m.Codigo=="cfg.permisos"&&!entradas[m.Id].Habilitado))
            {TempData["Error"]="No puedes retirar a tu propio rol el acceso a la administración de permisos.";return RedirectToAction(nameof(Index),new{rolId=x.RolId});}
            var permisos=await db.Permisos.Where(p=>p.RolId==x.RolId).ToDictionaryAsync(p=>p.ModuloId);
            foreach(var entrada in x.Modulos)
            {
                permisos.TryGetValue(entrada.ModuloId,out var p);
                if(p!=null)
                {
                    if(!CatalogoModulosController.TryVersion(entrada.Version,out var version))throw new DbUpdateConcurrencyException();
                    if(!p.Version.SequenceEqual(version))throw new DbUpdateConcurrencyException();
                    db.Entry(p).Property(v=>v.Version).OriginalValue=version;
                }
                else
                {
                    if(!string.IsNullOrEmpty(entrada.Version))throw new DbUpdateConcurrencyException();
                    if(!entrada.Habilitado)continue;
                    p=new PermisoRol{RolId=x.RolId,ModuloId=entrada.ModuloId};db.Permisos.Add(p);
                }
                p.Consultar=entrada.Habilitado;
                if(!p.Consultar)p.Crear=p.Editar=p.Eliminar=p.Aprobar=p.Anular=p.Exportar=p.Imprimir=false;
            }
            await db.SaveChangesAsync();await tx.CommitAsync();
            TempData["Mensaje"]="Módulos y submódulos del rol actualizados. Los cambios aplican desde la siguiente solicitud.";
        }
        catch(DbUpdateConcurrencyException){TempData["Error"]="Los permisos cambiaron en otra sesión. Recarga la página.";}
        catch(Exception ex)when(ErroresDatos.EsError(ex)){Error(ex);TempData["Error"]=ViewData["Error"];}
        return RedirectToAction(nameof(Index),new{rolId=x.RolId});
    }
    [HttpGet, Permiso(AccionPermiso.Editar)]
    public async Task<IActionResult> Editar(int rolId,int moduloId)
    {
        if(await RolProtegido.Bloqueado(db,User,rolId))return Forbid();
        await Etiquetas(rolId,moduloId);
        if (ViewBag.Rol==null || ViewBag.Modulo==null) return NotFound();
        var p=await db.Permisos.AsNoTracking().SingleOrDefaultAsync(p=>p.RolId==rolId && p.ModuloId==moduloId);
        return View(new PermisoEdicion { RolId=rolId,ModuloId=moduloId,Version=p==null?"":Convert.ToBase64String(p.Version),
            Consultar=p?.Consultar??false,Crear=p?.Crear??false,Editar=p?.Editar??false,Eliminar=p?.Eliminar??false,
            Aprobar=p?.Aprobar??false,Anular=p?.Anular??false,Exportar=p?.Exportar??false,Imprimir=p?.Imprimir??false });
    }
    [HttpPost, Permiso(AccionPermiso.Editar)]
    public async Task<IActionResult> Editar(PermisoEdicion x)
    {
        try
        {
            if(await RolProtegido.Bloqueado(db,User,x.RolId))return Forbid();
            await Etiquetas(x.RolId,x.ModuloId);
            if(ViewBag.Rol==null || ViewBag.Modulo==null) return NotFound();
            if(!x.Consultar && (x.Crear||x.Editar||x.Eliminar||x.Aprobar||x.Anular||x.Exportar||x.Imprimir)) ModelState.AddModelError("", "Habilita Consultar antes de asignar otras acciones.");
            var code=await db.Modulos.Where(m=>m.Id==x.ModuloId).Select(m=>m.Codigo).SingleAsync();
            var catalogo=await db.Modulos.AsNoTracking().ToListAsync();
            if((x.Consultar||x.Crear||x.Editar||x.Eliminar||x.Aprobar||x.Anular||x.Exportar||x.Imprimir)&&AccesoModulosReservados.Reservado(catalogo.Single(m=>m.Id==x.ModuloId),catalogo)&&ViewBag.Rol!="Administrador")
                ModelState.AddModelError("",AccesoModulosReservados.Mensaje);
            var ownRole=await db.Usuarios.Where(u=>u.idCliente==nav.UsuarioId).Select(u=>u.idRol).SingleAsync();
            if(ownRole==x.RolId && code=="cfg.permisos" && (!x.Consultar||!x.Editar)) ModelState.AddModelError("", "No puedes retirar a tu propio rol el acceso a la administración de permisos.");
            var p=await db.Permisos.SingleOrDefaultAsync(p=>p.RolId==x.RolId && p.ModuloId==x.ModuloId);
            if(p!=null)
            {
                if(!CatalogoModulosController.TryVersion(x.Version,out var version)) ModelState.AddModelError("", "Recarga el formulario antes de guardar.");
                else db.Entry(p).Property(v=>v.Version).OriginalValue=version;
            }
            if(ModelState.IsValid)
            {
                if(p==null) { p=new PermisoRol { RolId=x.RolId,ModuloId=x.ModuloId }; db.Permisos.Add(p); }
                p.Consultar=x.Consultar;p.Crear=x.Crear;p.Editar=x.Editar;p.Eliminar=x.Eliminar;p.Aprobar=x.Aprobar;p.Anular=x.Anular;p.Exportar=x.Exportar;p.Imprimir=x.Imprimir;
                await db.SaveChangesAsync(); TempData["Mensaje"]="Permisos actualizados. Los cambios aplican desde la siguiente solicitud.";
                return RedirectToAction(nameof(Index),new { rolId=x.RolId });
            }
        }
        catch(DbUpdateConcurrencyException) { ViewData["Error"]="Los permisos cambiaron en otra sesión. Recarga la página."; }
        catch(Exception ex) when(ErroresDatos.EsError(ex)) { Error(ex); }
        return View(x);
    }
    private void Error(Exception ex) { logger.LogError(ex,"Error administrando permisos."); ViewData["Error"]="No se pudieron guardar o consultar los permisos. Inténtalo nuevamente."; }
}
