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
[Modulo("th.habilitacion")]
public class HabilitacionController(SigavSeguridadContext db,NavegacionService nav,TalentoHumanoService th,TalentoIntegralService integral,ILogger<HabilitacionController> logger):ThController(db,nav,th,logger)
{
 [HttpGet]public async Task<IActionResult> Index(string? q,int pagina=1)=>View(await integral.Matriz(q,pagina));
 [HttpGet]public async Task<IActionResult> Colaborador(int id){var matriz=await integral.Matriz(null,1,id);if(matriz.Filas.Count==0)return NotFound();await HttpContext.RequestServices.GetRequiredService<NotificacionesService>().MarcarRegistroTalento("th.habilitacion",empleadoId:id);return View("Index",matriz);}
 [HttpGet]public async Task<IActionResult> Requisitos()=>View(await Db.Set<ThRequisitoPersonal>().AsNoTracking().Include(r=>r.Cargo).Include(r=>r.Dependencia).OrderBy(r=>r.Nombre).ToListAsync());
 private async Task Combos(){ViewBag.Cargos=new SelectList(await Db.ThCargos.AsNoTracking().Where(c=>c.Activo).OrderBy(c=>c.Nombre).ToListAsync(),"Id","Nombre");ViewBag.Dependencias=new SelectList(await Db.Dependencias.AsNoTracking().Where(d=>d.Activa).OrderBy(d=>d.Nombre).ToListAsync(),"Id","Nombre");}
 [HttpGet,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Nuevo(){await Combos();return View("Editar",new ThRequisitoPersonal());}
 [HttpGet,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Editar(int id){var r=await Db.Set<ThRequisitoPersonal>().AsNoTracking().SingleOrDefaultAsync(r=>r.Id==id);if(r==null)return NotFound();await Combos();return View(r);}
 [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Nuevo([Bind("Codigo,Nombre,Descripcion,Categoria,CargoId,DependenciaId,Profesion,Fuente,RequiereVencimiento,DiasAlerta,Activo")]ThRequisitoPersonal x,string? version){x.Id=0;return Guardar(x,version);}
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Editar([Bind("Id,Codigo,Nombre,Descripcion,Categoria,CargoId,DependenciaId,Profesion,Fuente,RequiereVencimiento,DiasAlerta,Activo")]ThRequisitoPersonal x,string? version)=>Guardar(x,version);
 private async Task<IActionResult> Guardar(ThRequisitoPersonal x,string? version){if(ModelState.IsValid)try{await integral.GuardarRequisito(x,version);TempData["Mensaje"]="Requisito y aplicabilidad guardados.";return RedirectToAction(nameof(Requisitos));}catch(Exception ex)when(Controlado(ex)){Error(ex);}await Combos();ViewBag.Version=version;return View("Editar",x);}
 [HttpGet,Permiso(AccionPermiso.Aprobar)]public async Task<IActionResult> Verificar(int empleadoId,int requisitoId){await PrepararVerificacion(empleadoId,requisitoId);return View(new VerificacionPersonalEntrada{EmpleadoId=empleadoId,RequisitoId=requisitoId});}
 private async Task PrepararVerificacion(int empleadoId,int requisitoId){ViewBag.Colaborador=await Db.ThEmpleados.AsNoTracking().Where(e=>e.Id==empleadoId).Select(e=>e.Nombres+" "+e.Apellidos).SingleOrDefaultAsync()??throw new ReglaThException("Colaborador no encontrado.");ViewBag.Requisito=await Db.Set<ThRequisitoPersonal>().AsNoTracking().SingleOrDefaultAsync(r=>r.Id==requisitoId)??throw new ReglaThException("Requisito no encontrado.");ViewBag.Documentos=new SelectList(await Db.ThDocumentos.AsNoTracking().Where(d=>d.EmpleadoId==empleadoId&&d.Estado==EstadoDocumento.Aprobado).Select(d=>new{d.Id,d.Titulo}).ToListAsync(),"Id","Titulo");ViewBag.Historial=await Db.Set<ThVerificacionPersonal>().AsNoTracking().Where(v=>v.EmpleadoId==empleadoId&&v.RequisitoId==requisitoId).OrderByDescending(v=>v.Registrado).Take(30).ToListAsync();}
 [HttpPost,Permiso(AccionPermiso.Aprobar)]public async Task<IActionResult> Verificar(VerificacionPersonalEntrada x){if(ModelState.IsValid)try{await integral.Verificar(x);TempData["Mensaje"]="Verificación registrada; el historial anterior se conserva.";return RedirectToAction(nameof(Index));}catch(Exception ex)when(Controlado(ex)){Error(ex);}await PrepararVerificacion(x.EmpleadoId,x.RequisitoId);return View(x);}
 [HttpGet,Permiso(AccionPermiso.Exportar)]public async Task<IActionResult> Exportar(string? q,int pagina=1){var m=await integral.Matriz(q,pagina);var r=await Th.Reporte("Matriz de requisitos de Talento Humano",$"Página {m.Pagina} de {m.Paginas}; corte {RelojTh.Hoy:dd/MM/yyyy}");r.Columnas=["Colaborador","Identificación","Cargo","Requisito","Estado","Verificación","Vencimiento","Referencia"];
  r.Filas=m.Filas.SelectMany(f=>f.Celdas.Select(c=>new List<string>{f.Empleado.NombreCompleto,f.Empleado.NumeroIdentificacion,f.Empleado.Cargo?.Nombre??"",c.Requisito.Nombre,c.Estado,c.Verificacion?.Verificada.ToString("yyyy-MM-dd")??"",c.Verificacion?.Vencimiento?.ToString("yyyy-MM-dd")??"",c.Verificacion?.Referencia??""})).ToList();await integral.Auditar("ThMatrizPersonal","Exportacion","pagina:"+m.Pagina);return await Excel(r,"Matriz-TalentoHumano");}
}
