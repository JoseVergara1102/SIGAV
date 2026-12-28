using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services;
using Sigav.Services.TalentoHumano;
namespace Sigav.Areas.TalentoHumano.Controllers;
[Modulo("th.empleados")]
public class FichaController(SigavSeguridadContext db,NavegacionService nav,TalentoHumanoService th,TalentoIntegralService integral,ILogger<FichaController> logger):ThController(db,nav,th,logger)
{
 [HttpGet]public async Task<IActionResult> Index(int id){var ficha=await integral.Ficha(id);await HttpContext.RequestServices.GetRequiredService<NotificacionesService>().MarcarRegistroTalento("th.empleados",id);return View(ficha);}
 [HttpGet,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Perfil(int id)
 {var m=await integral.Ficha(id);await Combos(id);ViewBag.Nomina=m.Nomina;ViewBag.Persona=m.Persona;return View(m.Perfil);}
 private async Task Combos(int id)
 {ViewBag.Colaborador=await Db.ThEmpleados.AsNoTracking().Where(e=>e.Id==id).Select(e=>e.Nombres+" "+e.Apellidos).SingleAsync();ViewBag.Jefes=new SelectList(await Db.ThEmpleados.AsNoTracking().Where(e=>e.Id!=id&&e.Activo).OrderBy(e=>e.Apellidos).Select(e=>new{e.Id,Nombre=e.Nombres+" "+e.Apellidos}).ToListAsync(),"Id","Nombre");ViewBag.Fotos=new SelectList(await Db.ThDocumentos.AsNoTracking().Where(d=>d.EmpleadoId==id&&d.Estado==EstadoDocumento.Aprobado&&(d.TipoContenido=="image/png"||d.TipoContenido=="image/jpeg")).Select(d=>new{d.Id,d.Titulo}).ToListAsync(),"Id","Titulo");}
 [HttpPost,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Perfil([Bind("EmpleadoId,Profesion,Especialidad,CentroCostos,TipoVinculacion,JefeId,ContactoEmergencia,TelefonoEmergencia,ParentescoEmergencia,Eps,Arl,Afp,CajaCompensacion,FotoId")]ThPerfilColaborador x,string? version)
 {if(ModelState.IsValid)try{await integral.GuardarPerfil(x,version);TempData["Mensaje"]="Perfil ampliado actualizado.";return RedirectToAction(nameof(Index),new{id=x.EmpleadoId});}catch(Exception ex)when(Controlado(ex)){Error(ex);}await Combos(x.EmpleadoId);var ficha=await integral.Ficha(x.EmpleadoId);ViewBag.Nomina=ficha.Nomina;ViewBag.Persona=ficha.Persona;ViewBag.Version=version;return View(x);}
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Trayectoria([Bind("EmpleadoId,Tipo,Titulo,Institucion,Inicio,Fin,Detalle")]ThTrayectoriaColaborador x)=>Ejecutar(async()=>{if(!ModelState.IsValid)throw new ReglaThException("Revisa los datos de trayectoria.");await integral.Trayectoria(x);},"Registro incorporado a la trayectoria.",nameof(Index),new{id=x.EmpleadoId});
 [HttpGet,Modulo("th.organigrama")]public async Task<IActionResult> Organigrama(){await integral.Exigir("th.organigrama");var empleados=await Db.ThEmpleados.AsNoTracking().Include(e=>e.Cargo).Include(e=>e.Dependencia).Where(e=>e.Activo).OrderBy(e=>e.Apellidos).Take(5001).ToListAsync();if(empleados.Count>5000)throw new ReglaThException("Filtra la estructura institucional antes de consultar más de cinco mil colaboradores.");var perfiles=await Db.Set<ThPerfilColaborador>().AsNoTracking().Include(p=>p.Jefe).ToListAsync();await TalentoIntegralService.CompletarProfesion(Db,perfiles);ViewBag.Perfiles=perfiles;await integral.Auditar("ThOrganigrama","Consulta","estructura");return View(empleados);}
 [HttpGet]public async Task<IActionResult> Foto(int id){var m=await integral.Ficha(id);if(!m.Perfil.FotoId.HasValue)return NotFound();var f=await Db.ThDocumentos.AsNoTracking().SingleOrDefaultAsync(d=>d.Id==m.Perfil.FotoId&&d.EmpleadoId==id&&d.Estado==EstadoDocumento.Aprobado);if(f==null||f.TipoContenido is not ("image/png" or "image/jpeg"))return NotFound();return PhysicalFile(HttpContext.RequestServices.GetRequiredService<ArchivoThService>().Ruta(f),f.TipoContenido);}
}
