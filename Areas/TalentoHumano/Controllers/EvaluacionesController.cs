using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services;
using Sigav.Services.TalentoHumano;
namespace Sigav.Areas.TalentoHumano.Controllers;
[Modulo("th.evaluaciones")]
public class EvaluacionesController(SigavSeguridadContext db,NavegacionService nav,TalentoHumanoService th,ILogger<EvaluacionesController> logger):ThController(db,nav,th,logger)
{
 [HttpGet]public async Task<IActionResult>Index()=>View(await Db.ThEvaluaciones.AsNoTracking().OrderByDescending(e=>e.Id).Take(200).ToListAsync());
 [HttpGet,Permiso(AccionPermiso.Crear)]public IActionResult Registrar()=>View(new EvaluacionEntrada{Inicio=RelojTh.Hoy,Fin=RelojTh.Hoy.AddDays(30)});
 [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult>Registrar(EvaluacionEntrada x)
 {
  if(ModelState.IsValid)try{
   var preguntas=x.Preguntas.Split('\n',StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries);
   if(x.Inicio.Year<1900||x.Fin<x.Inicio||preguntas.Length is <1 or >30||preguntas.Any(p=>p.Length>250))throw new ReglaThException("Revisa las fechas e ingresa de 1 a 30 preguntas de hasta 250 caracteres.");
   var e=new ThEvaluacion{Titulo=x.Titulo,Descripcion=x.Descripcion,Tipo=x.Tipo,Inicio=x.Inicio,Fin=x.Fin};Db.ThEvaluaciones.Add(e);
   Db.ThPreguntas.AddRange(preguntas.Select((text,i)=>new ThPregunta{Evaluacion=e,Texto=text,Orden=i+1}));await Db.SaveChangesAsync();TempData["Mensaje"]="Evaluación creada en borrador. Asigna participantes antes de publicarla.";return RedirectToAction(nameof(Detalle),new{id=e.Id});
  }catch(Exception ex)when(Controlado(ex)){Error(ex);}return View(x);
 }
 private async Task<EvaluacionDetalle?>Datos(int id)
 {
  var e=await Db.ThEvaluaciones.AsNoTracking().SingleOrDefaultAsync(e=>e.Id==id);if(e==null)return null;
  return new(){Evaluacion=e,Preguntas=await Db.ThPreguntas.AsNoTracking().Where(p=>p.EvaluacionId==id).OrderBy(p=>p.Orden).ToListAsync(),Asignaciones=await Db.ThAsignacionesEvaluacion.AsNoTracking().Include(a=>a.Empleado).Include(a=>a.Evaluador).Where(a=>a.EvaluacionId==id).ToListAsync(),Respuestas=await Db.ThRespuestas.AsNoTracking().Where(r=>r.Asignacion.EvaluacionId==id).ToListAsync()};
 }
 [HttpGet]public async Task<IActionResult>Detalle(int id){var model=await Datos(id);if(model==null)return NotFound();await Opciones();return View(model);}
 [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult>Asignar(int id,int[] empleados,int? evaluadorId)=>Ejecutar(async()=>{
  await using var tx=await Db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);var e=await Db.ThEvaluaciones.SingleOrDefaultAsync(e=>e.Id==id&&e.Estado==EstadoProceso.Borrador)??throw new ReglaThException("Solo puedes asignar participantes mientras está en borrador.");
  var ids=empleados.Distinct().ToList();if(ids.Count is <1 or >200)throw new ReglaThException("Selecciona entre 1 y 200 colaboradores.");
  var people=await Db.ThEmpleados.Where(p=>ids.Contains(p.Id)&&p.Activo).ToListAsync();if(people.Count!=ids.Count)throw new ReglaThException("La selección contiene colaboradores inactivos o inexistentes.");
  if(await Db.ThAsignacionesEvaluacion.AnyAsync(a=>a.EvaluacionId==id&&ids.Contains(a.EmpleadoId)))throw new ReglaThException("Uno de los colaboradores ya está asignado.");
  if(evaluadorId.HasValue&&!await Db.Usuarios.AnyAsync(u=>u.idCliente==evaluadorId&&u.estado&&u.Rol.estado))throw new ReglaThException("Selecciona un evaluador activo.");
  foreach(var p in people){var user=e.Tipo==TipoEvaluacion.ClimaLaboral?p.UsuarioId:evaluadorId??p.UsuarioId;if(user==null||!await Db.Usuarios.AnyAsync(u=>u.idCliente==user&&u.estado&&u.Rol.estado))throw new ReglaThException("Todos los participantes de clima y autoevaluación requieren cuenta activa vinculada.");Db.ThAsignacionesEvaluacion.Add(new(){EvaluacionId=id,EmpleadoId=p.Id,EvaluadorId=user.Value});}
  await Db.SaveChangesAsync();await tx.CommitAsync();},"Participantes asignados.","Detalle",new{id});
 [HttpPost,Permiso(AccionPermiso.Aprobar)]public Task<IActionResult>Publicar(int id,string version)=>Ejecutar(async()=>{
  var e=await Db.ThEvaluaciones.SingleOrDefaultAsync(e=>e.Id==id)??throw new ReglaThException("Evaluación no encontrada.");Th.Version(e,version);
  if(e.Estado!=EstadoProceso.Borrador||e.Fin<RelojTh.Hoy||!await Db.ThPreguntas.AnyAsync(p=>p.EvaluacionId==id)||!await Db.ThAsignacionesEvaluacion.AnyAsync(a=>a.EvaluacionId==id))throw new ReglaThException("Agrega preguntas y participantes y verifica el período antes de publicar.");e.Estado=EstadoProceso.Abierto;await Db.SaveChangesAsync();},"Evaluación publicada en el portal.","Detalle",new{id});
 [HttpPost,Permiso(AccionPermiso.Aprobar)]public Task<IActionResult>Cerrar(int id,string version)=>Ejecutar(async()=>{var e=await Db.ThEvaluaciones.SingleOrDefaultAsync(e=>e.Id==id&&e.Estado==EstadoProceso.Abierto)??throw new ReglaThException("La evaluación no está abierta.");Th.Version(e,version);e.Estado=EstadoProceso.Cerrado;await Db.SaveChangesAsync();},"Evaluación cerrada.","Detalle",new{id});
 private async Task<ReporteInstitucional>Informe(int id)
 {
  var d=await Datos(id)??throw new ReglaThException("Evaluación no encontrada.");var r=await Th.Reporte(d.Evaluacion.Titulo,$"{d.Evaluacion.Tipo} · {d.Evaluacion.Inicio:dd/MM/yyyy} a {d.Evaluacion.Fin:dd/MM/yyyy} · {d.Asignaciones.Count(a=>a.Completada!=null)}/{d.Asignaciones.Count} respuestas");
  r.Columnas=["Pregunta","Cantidad respuestas","Puntaje promedio (1–5)"];r.Filas=d.Preguntas.Select(p=>{var answers=d.Respuestas.Where(a=>a.PreguntaId==p.Id).ToList();return new List<string>{p.Texto,answers.Count.ToString(),answers.Count>0?answers.Average(a=>a.Puntaje).ToString("0.00",System.Globalization.CultureInfo.InvariantCulture):"Sin respuestas"};}).ToList();
  if(d.Evaluacion.Tipo==TipoEvaluacion.Desempeno)foreach(var a in d.Asignaciones.Where(a=>a.Completada!=null)){var scores=d.Respuestas.Where(x=>x.AsignacionId==a.Id).ToList();r.Parrafos.Add(a.Empleado.NombreCompleto+" · Promedio: "+(scores.Count>0?scores.Average(x=>x.Puntaje).ToString("0.00"):"Sin respuestas"));}
  r.Nota="Escala de 1 a 5, promedio simple de las preguntas respondidas. Las preguntas y participantes se conservan sin modificaciones desde la publicación. Los resultados de clima se presentan consolidados, sin mostrar elecciones individuales.";return r;
 }
 [HttpGet,Permiso(AccionPermiso.Imprimir)]public async Task<IActionResult>Reporte(int id)=>Imprimir(await Informe(id));
 [HttpGet,Permiso(AccionPermiso.Exportar)]public async Task<IActionResult>Exportar(int id)=>await Excel(await Informe(id),"Evaluacion");
}
