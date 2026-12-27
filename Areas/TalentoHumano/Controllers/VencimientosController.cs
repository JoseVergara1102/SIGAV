using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services;
using Sigav.Services.TalentoHumano;
namespace Sigav.Areas.TalentoHumano.Controllers;
[Modulo("th.vencimientos")]
public class VencimientosController(SigavSeguridadContext db,NavegacionService nav,TalentoHumanoService th,ILogger<VencimientosController> logger):ThController(db,nav,th,logger)
{
 [HttpGet]public Task<IActionResult>Index()=>Lista(false);
 [HttpGet]public Task<IActionResult> Detalle(int id)=>DetalleRegistro(id,false);
 [HttpGet,Modulo("th.capacitaciones")]public Task<IActionResult> DetalleCurso(int id)=>DetalleRegistro(id,true);
 private async Task<IActionResult> DetalleRegistro(int id,bool curso){var v=await Db.ThVencimientos.AsNoTracking().Include(v=>v.Empleado).SingleOrDefaultAsync(v=>v.Id==id&&(!curso||v.Tipo==TipoVencimiento.CursoNormativo));if(v==null)return NotFound();await HttpContext.RequestServices.GetRequiredService<NotificacionesService>().MarcarRegistroTalento(v.Tipo==TipoVencimiento.CursoNormativo?"th.capacitaciones":"th.vencimientos",id);ViewBag.SoloCursos=curso;return View("Detalle",v);}
 [HttpGet,Modulo("th.capacitaciones")]public Task<IActionResult>Cursos()=>Lista(true);
 private async Task<IActionResult>Lista(bool cursos){ViewBag.SoloCursos=cursos;return View("Index",await Db.ThVencimientos.AsNoTracking().Include(v=>v.Empleado).Where(v=>!cursos||v.Tipo==TipoVencimiento.CursoNormativo).OrderBy(v=>v.FechaVencimiento).Take(500).ToListAsync());}
 [HttpGet,Permiso(AccionPermiso.Crear)]public async Task<IActionResult>Registrar(int? empleadoId){var id=await ColaboradorInicial(empleadoId);await Opciones();return View("Editar",new ThVencimiento{EmpleadoId=id==0?null:id,FechaVencimiento=RelojTh.Hoy.AddDays(30)});}
 [HttpGet,Modulo("th.capacitaciones"),Permiso(AccionPermiso.Crear)]public async Task<IActionResult>RegistrarCurso(int? empleadoId){var id=await ColaboradorInicial(empleadoId);ViewBag.SoloCursos=true;await Opciones();return View("Editar",new ThVencimiento{EmpleadoId=id==0?null:id,Tipo=TipoVencimiento.CursoNormativo,FechaVencimiento=RelojTh.Hoy.AddDays(30)});}
 [HttpGet,Modulo("th.capacitaciones"),Permiso(AccionPermiso.Editar)]public async Task<IActionResult>EditarCurso(int id){var v=await Db.ThVencimientos.AsNoTracking().SingleOrDefaultAsync(v=>v.Id==id&&v.Tipo==TipoVencimiento.CursoNormativo);if(v==null)return NotFound();await HttpContext.RequestServices.GetRequiredService<NotificacionesService>().MarcarRegistroTalento("th.capacitaciones",id);ViewBag.SoloCursos=true;await Opciones();return View("Editar",v);}
 [HttpGet,Permiso(AccionPermiso.Editar)]public async Task<IActionResult>Editar(int id){var v=await Db.ThVencimientos.AsNoTracking().SingleOrDefaultAsync(v=>v.Id==id);if(v==null)return NotFound();await HttpContext.RequestServices.GetRequiredService<NotificacionesService>().MarcarRegistroTalento(v.Tipo==TipoVencimiento.CursoNormativo?"th.capacitaciones":"th.vencimientos",id);await Opciones();return View(v);}
 [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult>Registrar([Bind("EmpleadoId,Tipo,Nombre,FechaVencimiento,DiasAnticipacion,Observacion,Activo")]ThVencimiento x)=>Guardar(x,false);
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult>Editar([Bind("Id,Version,EmpleadoId,Tipo,Nombre,FechaVencimiento,DiasAnticipacion,Observacion,Activo")]ThVencimiento x)=>Guardar(x,true);
 [HttpPost,Modulo("th.capacitaciones"),Permiso(AccionPermiso.Crear)]public Task<IActionResult>RegistrarCurso([Bind("EmpleadoId,Tipo,Nombre,FechaVencimiento,DiasAnticipacion,Observacion,Activo")]ThVencimiento x)=>Guardar(x,false,true);
 [HttpPost,Modulo("th.capacitaciones"),Permiso(AccionPermiso.Editar)]public Task<IActionResult>EditarCurso([Bind("Id,Version,EmpleadoId,Tipo,Nombre,FechaVencimiento,DiasAnticipacion,Observacion,Activo")]ThVencimiento x)=>Guardar(x,true,true);
 private async Task<IActionResult>Guardar(ThVencimiento x,bool editar,bool cursos=false){ViewBag.SoloCursos=cursos;if(!editar)x.Id=0;if(ModelState.IsValid)try{await Th.GuardarVencimiento(x,editar,cursos);TempData["Mensaje"]="Vencimiento guardado correctamente.";return RedirectToAction(cursos?nameof(Cursos):nameof(Index));}catch(Exception ex)when(Controlado(ex)){Error(ex);}await Opciones();return View("Editar",x);}
 private async Task<ReporteInstitucional>Datos(bool cursos){var r=await Th.Reporte(cursos?"Cursos normativos":"Pólizas y cursos normativos");r.Columnas=["Tipo","Nombre","Colaborador","Vencimiento","Alerta anticipada (días)","Estado"];r.Filas=(await Db.ThVencimientos.AsNoTracking().Include(v=>v.Empleado).Where(v=>!cursos||v.Tipo==TipoVencimiento.CursoNormativo).OrderBy(v=>v.FechaVencimiento).Take(10001).ToListAsync()).Select(v=>new List<string>{v.Tipo.Texto(),v.Nombre,v.Empleado?.NombreCompleto??"Institucional",v.FechaVencimiento.ToString("yyyy-MM-dd"),v.DiasAnticipacion.ToString(),v.Activo?"Activo":"Inactivo"}).ToList();return r;}
 [HttpGet,Permiso(AccionPermiso.Imprimir)]public async Task<IActionResult>Reporte()=>Imprimir(await Datos(false));
 [HttpGet,Permiso(AccionPermiso.Exportar)]public async Task<IActionResult>Exportar()=>await Excel(await Datos(false),"Vencimientos");
 [HttpGet,Modulo("th.capacitaciones"),Permiso(AccionPermiso.Imprimir)]public async Task<IActionResult>ReporteCursos()=>Imprimir(await Datos(true));
 [HttpGet,Modulo("th.capacitaciones"),Permiso(AccionPermiso.Exportar)]public async Task<IActionResult>ExportarCursos()=>await Excel(await Datos(true),"Cursos-normativos");
}

