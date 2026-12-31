using Microsoft.AspNetCore.Authorization;
using Sigav.Security;
using Sigav.Models.Navegacion;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Sigav.Data;
using Sigav.Models;
using Sigav.Services.TalentoHumano;
namespace Sigav.Areas.Configuracion.Controllers;
[Area("Configuracion"), Modulo("cfg.usuarios")]
public class UsuariosController(SigavSeguridadContext db, ILogger<UsuariosController> logger) : Controller
{
    // Editan e inhabilitan cuentas; las de Administrador solo las gestiona otro Administrador.
    public const string RolesGestion="Administrador,Coordinador de Sistemas";
    private async Task<bool> CuentaReservada(int rolId)=>!User.IsInRole("Administrador")&&await db.Roles.AnyAsync(r=>r.idRol==rolId&&r.nombre=="Administrador");
    [HttpGet, Permiso(AccionPermiso.Consultar)]
    public async Task<IActionResult> Index(string? q,bool? activo,int pagina=1)
    {
        try {
            q=q?.Trim();if(q?.Length>150)return BadRequest();pagina=Math.Clamp(pagina,1,100000);
            var consulta=db.Usuarios.AsNoTracking().Include(u=>u.Rol).Include(u=>u.TipoIdentificacion).Where(u=>(activo==null||u.estado==activo)&&(q==null||q==""||u.usuario.Contains(q)||u.nombre!=null&&u.nombre.Contains(q)||u.numeroIdentificacion.Contains(q)));
            ViewBag.Q=q;ViewBag.Activo=activo;ViewBag.Pagina=pagina;ViewBag.Total=await consulta.CountAsync();ViewBag.AdministradoresActivos=await db.Usuarios.CountAsync(u=>u.estado&&u.Rol.nombre=="Administrador");ViewBag.SinCuenta=await db.ThEmpleados.CountAsync(e=>e.Activo&&e.UsuarioId==null);
            var filas=await consulta.OrderBy(u=>u.usuario).ThenBy(u=>u.idCliente).Skip((pagina-1)*15).Take(15).ToListAsync();ViewBag.Versiones=filas.ToDictionary(u=>u.idCliente,VersionUsuario);return View(filas);
        }
        catch (Exception ex) when (ErroresDatos.EsError(ex))
        {
            logger.LogError(ex, "Error al consultar usuarios.");
            ViewData["Error"] = "No se pudieron consultar los usuarios. Inténtalo nuevamente.";
            return View(new List<Usuario>());
        }
    }
    private async Task CargarOpciones()
    {
        var administrador=User.IsInRole("Administrador");
        ViewBag.Roles = new SelectList(await db.Roles.AsNoTracking().Where(r => r.estado&&(administrador||r.nombre!="Administrador")).OrderBy(r => r.nombre).ToListAsync(), "idRol", "nombre");
        ViewBag.AdministradoresActivos=await db.Usuarios.CountAsync(u=>u.estado&&u.Rol.nombre=="Administrador");
        ViewBag.Tipos = new SelectList(await db.TiposIdentificacion.AsNoTracking().Where(t => t.estado).OrderBy(t => t.codigo)
            .Select(t => new { t.idTipoIdentificacion, nombre = t.codigo + " - " + t.nombre }).ToListAsync(), "idTipoIdentificacion", "nombre");
    }
    [HttpGet, Permiso(AccionPermiso.Crear)]
    public async Task<IActionResult> Registrar()
    {
        try { await CargarOpciones(); }
        catch (Exception ex) when (ErroresDatos.EsError(ex)) { ErrorDatos(ex); }
        return View(new UsuarioRegistro());
    }
    [HttpPost, Permiso(AccionPermiso.Crear),RequestSizeLimit(2*1024*1024)]
    public async Task<IActionResult> Registrar(UsuarioRegistro registro)
    {
        try
        {
            await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            if (ModelState.IsValid)
            {
                if (await db.Usuarios.AnyAsync(u => u.usuario == registro.usuario))
                    ModelState.AddModelError(nameof(registro.usuario), "Ya existe un usuario con ese nombre.");
                if (await db.Usuarios.AnyAsync(u => u.idTipoIdentificacion == registro.idTipoIdentificacion && u.numeroIdentificacion == registro.numeroIdentificacion))
                    ModelState.AddModelError(nameof(registro.numeroIdentificacion), "Ya existe un usuario con esa identificación.");
                if (!await db.Roles.AnyAsync(r => r.idRol == registro.idRol && r.estado))
                    ModelState.AddModelError(nameof(registro.idRol), "Selecciona un rol activo y válido.");
                if (!await db.TiposIdentificacion.AnyAsync(t => t.idTipoIdentificacion == registro.idTipoIdentificacion && t.estado))
                    ModelState.AddModelError(nameof(registro.idTipoIdentificacion), "Selecciona un tipo de identificación activo y válido.");
                await ValidarAdministrador(registro.idRol,registro.estado);
                if (ModelState.IsValid)
                {
                    var firma=await FirmasUsuario.Leer(registro.Firma);
                    db.Usuarios.Add(new Usuario {
                        usuario = registro.usuario, nombre = registro.nombre, numeroIdentificacion = registro.numeroIdentificacion,
                        idTipoIdentificacion = registro.idTipoIdentificacion, idRol = registro.idRol,
                        pass = BCrypt.Net.BCrypt.HashPassword(registro.pass), estado = registro.estado,
                        fechaRegistro = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(-5)),
                        FirmaImagen=firma?.Imagen,FirmaTipo=firma?.Tipo
                    });
                    await db.SaveChangesAsync();
                    await tx.CommitAsync();
                    TempData["Mensaje"] = "Usuario registrado correctamente.";
                    return RedirectToAction(nameof(Index));
                }
            }
            ViewData["Error"] = "No se pudo registrar el usuario. Revisa los campos indicados.";
        }
        catch (ReglaThException ex) { ModelState.AddModelError(nameof(registro.Firma),ex.Message); }
        catch (Exception ex) when (ErroresDatos.EsError(ex)) { ErrorDatos(ex); }
        registro.pass = ""; ModelState.SetModelValue(nameof(registro.pass), null, "");
        try { await CargarOpciones(); }
        catch (Exception ex) when (ErroresDatos.EsError(ex)) { ErrorDatos(ex); }
        return View(registro);
    }
    private async Task ValidarAdministrador(int rolId,bool activo,int excluir=0)
    {
        if(await RolUnico.Ocupado(db,rolId,excluir) is {} ocupado){ModelState.AddModelError(nameof(UsuarioRegistro.idRol),ocupado);return;}
        if(!await db.Roles.AnyAsync(r=>r.idRol==rolId&&r.nombre=="Administrador"))return;
        if(!User.IsInRole("Administrador")){ModelState.AddModelError(nameof(UsuarioRegistro.idRol),"Solo un administrador puede asignar el rol Administrador.");return;}
        if(activo&&await db.Usuarios.CountAsync(u=>u.idCliente!=excluir&&u.estado&&u.Rol.nombre=="Administrador")>=5)
            ModelState.AddModelError(nameof(UsuarioRegistro.estado),"Solo se permiten 5 usuarios activos con rol Administrador. Desactiva uno antes de activar o crear otro.");
    }
    [HttpPost,Authorize(Roles=RolesGestion),Permiso(AccionPermiso.Editar)]
    public async Task<IActionResult> Estado(int id,string version,bool habilitar)
    {
        try{
            await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            var u=await db.Usuarios.SingleOrDefaultAsync(u=>u.idCliente==id);if(u==null)return NotFound();if(await CuentaReservada(u.idRol))return Forbid();
            if(version!=VersionUsuario(u))throw new ReglaThException("El usuario cambió. Recarga la lista antes de modificar su estado.");
            if(!habilitar&&User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value==id.ToString())throw new ReglaThException("No puedes inhabilitar tu propia cuenta.");
            if(habilitar){await ValidarAdministrador(u.idRol,true,u.idCliente);if(!ModelState.IsValid)throw new ReglaThException("No se puede habilitar la cuenta: revisa el límite de administradores activos.");if(!await db.Roles.AnyAsync(r=>r.idRol==u.idRol&&r.estado))throw new ReglaThException("El rol de la cuenta está inactivo.");}
            u.estado=habilitar;await db.SaveChangesAsync();await tx.CommitAsync();TempData["Mensaje"]=habilitar?"Usuario habilitado.":"Usuario inhabilitado. No podrá iniciar sesión y sus sesiones existentes dejarán de ser válidas.";
        }catch(ReglaThException ex){TempData["Error"]=ex.Message;}catch(Exception ex)when(ErroresDatos.EsError(ex)){ErrorDatos(ex);TempData["Error"]=ViewData["Error"];}
        return RedirectToAction(nameof(Index));
    }
    private static string VersionUsuario(Usuario u)=>Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(System.Text.Json.JsonSerializer.Serialize(new{u.idCliente,u.usuario,u.nombre,u.idTipoIdentificacion,u.numeroIdentificacion,u.idRol,u.estado,Firma=u.FirmaImagen==null?null:Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(u.FirmaImagen))}))));
    [HttpGet,Authorize(Roles=RolesGestion),Permiso(AccionPermiso.Editar)]
    public async Task<IActionResult> Editar(int id)
    {
        var u=await db.Usuarios.AsNoTracking().SingleOrDefaultAsync(u=>u.idCliente==id);if(u==null)return NotFound();if(await CuentaReservada(u.idRol))return Forbid();
        ViewBag.FirmaActual=FirmasUsuario.DataUrl(u.FirmaImagen,u.FirmaTipo);
        await CargarOpciones();
        return View(new UsuarioEdicion{idCliente=u.idCliente,usuario=u.usuario,nombre=u.nombre,idTipoIdentificacion=u.idTipoIdentificacion,numeroIdentificacion=u.numeroIdentificacion,idRol=u.idRol,estado=u.estado,Version=VersionUsuario(u)});
    }
    [HttpPost,Authorize(Roles=RolesGestion),Permiso(AccionPermiso.Editar),RequestSizeLimit(2*1024*1024)]
    public async Task<IActionResult> Editar(UsuarioEdicion x)
    {
        try
        {
            await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            var u=await db.Usuarios.SingleOrDefaultAsync(u=>u.idCliente==x.idCliente);if(u==null)return NotFound();if(await CuentaReservada(u.idRol))return Forbid();
            ViewBag.FirmaActual=FirmasUsuario.DataUrl(u.FirmaImagen,u.FirmaTipo);
            if(x.Version!=VersionUsuario(u))ModelState.AddModelError("","El usuario cambió en otra sesión. Recarga la página antes de guardar.");
            if(await db.Usuarios.AnyAsync(u=>u.idCliente!=x.idCliente&&u.usuario==x.usuario))ModelState.AddModelError(nameof(x.usuario),"Ya existe un usuario con ese nombre.");
            if(await db.Usuarios.AnyAsync(u=>u.idCliente!=x.idCliente&&u.idTipoIdentificacion==x.idTipoIdentificacion&&u.numeroIdentificacion==x.numeroIdentificacion))ModelState.AddModelError(nameof(x.numeroIdentificacion),"Ya existe un usuario con esa identificación.");
            if(!await db.Roles.AnyAsync(r=>r.idRol==x.idRol&&r.estado))ModelState.AddModelError(nameof(x.idRol),"Selecciona un rol activo y válido.");
            if(!await db.TiposIdentificacion.AnyAsync(t=>t.idTipoIdentificacion==x.idTipoIdentificacion&&t.estado))ModelState.AddModelError(nameof(x.idTipoIdentificacion),"Selecciona un tipo de identificación activo y válido.");
            await ValidarAdministrador(x.idRol,x.estado,x.idCliente);
            if(await db.ThEmpleados.AnyAsync(e=>e.UsuarioId==u.idCliente&&(e.TipoIdentificacionId!=x.idTipoIdentificacion||e.NumeroIdentificacion!=x.numeroIdentificacion)))ModelState.AddModelError(nameof(x.numeroIdentificacion),"La identificación debe coincidir con la ficha del colaborador vinculada.");
            if(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value==u.idCliente.ToString()&&(!x.estado||x.idRol!=u.idRol))ModelState.AddModelError("","No puedes desactivar tu propia cuenta ni cambiar tu propio rol.");
            if(ModelState.IsValid)
            {
                var firma=await FirmasUsuario.Leer(x.Firma);
                if(firma.HasValue){u.FirmaImagen=firma.Value.Imagen;u.FirmaTipo=firma.Value.Tipo;}
                u.usuario=x.usuario;u.nombre=x.nombre;u.idTipoIdentificacion=x.idTipoIdentificacion;u.numeroIdentificacion=x.numeroIdentificacion;u.idRol=x.idRol;u.estado=x.estado;
                await db.SaveChangesAsync();await tx.CommitAsync();TempData["Mensaje"]="Usuario actualizado correctamente.";return RedirectToAction(nameof(Index));
            }
        }
        catch(ReglaThException ex){ModelState.AddModelError(nameof(x.Firma),ex.Message);}
        catch(Exception ex)when(ErroresDatos.EsError(ex)){ErrorDatos(ex);}
        await CargarOpciones();return View(x);
    }
    [HttpGet,Authorize(Roles="Administrador"),Permiso(AccionPermiso.Eliminar)]
    public async Task<IActionResult> Eliminar(int id)
    {
        var u=await db.Usuarios.AsNoTracking().Include(u=>u.Rol).SingleOrDefaultAsync(u=>u.idCliente==id);if(u==null)return NotFound();ViewBag.Version=VersionUsuario(u);return View(u);
    }
    [HttpPost,ActionName("Eliminar"),Authorize(Roles="Administrador"),Permiso(AccionPermiso.Eliminar)]
    public async Task<IActionResult> EliminarConfirmado(int id,string version)
    {
        try
        {
            await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            var u=await db.Usuarios.SingleOrDefaultAsync(u=>u.idCliente==id);if(u==null)return NotFound();
            if(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value==id.ToString()){TempData["Error"]="No puedes eliminar tu propia cuenta.";return RedirectToAction(nameof(Index));}
            if(version!=VersionUsuario(u)){TempData["Error"]="El usuario cambió en otra sesión. Revisa sus datos antes de eliminarlo.";return RedirectToAction(nameof(Index));}
            if(await db.AfSalidas.AnyAsync(s=>s.UsuarioId==id||s.UsuarioRetornoId==id)||await db.AfControles.AnyAsync(e=>e.UsuarioId==id)||await db.AfEventos.AnyAsync(e=>e.UsuarioId==id)||await db.AfMovimientosRepuesto.AnyAsync(e=>e.UsuarioId==id)||await db.AfCapacitacionesTecnicas.AnyAsync(e=>e.UsuarioId==id)||await db.AfComprobaciones.AnyAsync(e=>e.UsuarioId==id)||await db.AfMovimientos.AnyAsync(e=>e.UsuarioId==id)||await db.AfMantenimientos.AnyAsync(e=>e.RegistradoPorId==id)||await db.AfIncidencias.AnyAsync(e=>e.UsuarioId==id)||await db.AfInventarios.AnyAsync(e=>e.UsuarioId==id)||await db.AfConteos.AnyAsync(e=>e.UsuarioId==id)||await db.AfBajas.AnyAsync(e=>e.SolicitanteId==id||e.AprobadorId==id)||await db.AfAdjuntos.AnyAsync(e=>e.UsuarioId==id)||await db.AfImportaciones.AnyAsync(e=>e.UsuarioId==id)||await db.ThEmpleados.AnyAsync(e=>e.UsuarioId==id)||await db.ThImportaciones.AnyAsync(e=>e.UsuarioId==id)||await db.ThMovimientosCandidato.AnyAsync(e=>e.UsuarioId==id)||await db.ThDocumentos.AnyAsync(e=>e.SubidoPorId==id)||await db.ThAusencias.AnyAsync(e=>e.RegistradoPorId==id)||await db.ThAsignacionesEvaluacion.AnyAsync(e=>e.EvaluadorId==id)||await db.ThVacaciones.AnyAsync(e=>e.RegistradoPorId==id)||await db.ThPrestamos.AnyAsync(e=>e.RegistradoPorId==id)||await db.ThAbonosPrestamo.AnyAsync(e=>e.RegistradoPorId==id)||await db.ThCertificados.AnyAsync(e=>e.EmitidoPorId==id))
            {TempData["Error"]="El usuario está vinculado a registros institucionales. Desactívalo desde Editar para conservar su historial.";return RedirectToAction(nameof(Index));}
            db.Favoritos.RemoveRange(await db.Favoritos.Where(f=>f.UsuarioId==id).ToListAsync());
            db.UsuarioSedes.RemoveRange(await db.UsuarioSedes.Where(s=>s.UsuarioId==id).ToListAsync());
            db.Usuarios.Remove(u);await db.SaveChangesAsync();await tx.CommitAsync();TempData["Mensaje"]="Usuario eliminado correctamente.";
        }
        catch(Exception ex)when(ErroresDatos.EsError(ex)){ErrorDatos(ex);TempData["Error"]=ViewData["Error"];}
        return RedirectToAction(nameof(Index));
    }
    private void ErrorDatos(Exception ex)
    {
        logger.LogError(ex, "Error de base de datos en usuarios.");
        ViewData["Error"] = "No se pudo completar la operación con la base de datos. Inténtalo nuevamente; verifica que el usuario y la identificación no estén repetidos.";
    }
}



