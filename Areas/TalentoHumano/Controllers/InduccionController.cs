using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services;
using Sigav.Services.TalentoHumano;
namespace Sigav.Areas.TalentoHumano.Controllers;
[Modulo("th.induccion")]
public class InduccionController(SigavSeguridadContext db,NavegacionService nav,TalentoHumanoService th,ILogger<InduccionController> logger):ThController(db,nav,th,logger)
{
 private async Task<ReporteInstitucional>Informe(int id){var ruta=await Db.ThRutas.AsNoTracking().SingleOrDefaultAsync(r=>r.Id==id)??throw new ReglaThException("Ruta no encontrada.");var total=await Db.ThPasos.CountAsync(p=>p.RutaId==id);var asignaciones=await Db.ThAsignacionesInduccion.AsNoTracking().Include(a=>a.Empleado).Where(a=>a.RutaId==id).ToListAsync();var progreso=await Db.ThProgresos.Where(p=>p.Asignacion.RutaId==id).GroupBy(p=>p.AsignacionId).Select(g=>new{Id=g.Key,Total=g.Count()}).ToDictionaryAsync(x=>x.Id,x=>x.Total);var r=await Th.Reporte("Seguimiento de inducción",ruta.Titulo);r.Columnas=["Colaborador","Identificación","Asignación","Fecha límite","Pasos completados","Estado"];r.Filas=asignaciones.Select(a=>new List<string>{a.Empleado.NombreCompleto,a.Empleado.NumeroIdentificacion,RelojTh.Fecha(a.Fecha),a.Limite?.ToString("yyyy-MM-dd")??"",progreso.GetValueOrDefault(a.Id)+" / "+total,a.Completada.HasValue?"Completada el "+RelojTh.Fecha(a.Completada.Value):"En progreso"}).ToList();return r;}
 [HttpGet,Permiso(AccionPermiso.Imprimir)]public async Task<IActionResult>Reporte(int id)=>Imprimir(await Informe(id));
 [HttpGet,Permiso(AccionPermiso.Exportar)]public async Task<IActionResult>Exportar(int id)=>await Excel(await Informe(id),"Seguimiento-induccion");
 [HttpGet]public async Task<IActionResult>Index()=>View(await Db.ThRutas.AsNoTracking().OrderByDescending(r=>r.Id).Take(200).ToListAsync());
 [HttpGet,Permiso(AccionPermiso.Crear)]public IActionResult Registrar()=>View(new ThRutaInduccion());
 [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult>Registrar([Bind("Titulo,Descripcion")]ThRutaInduccion x){if(ModelState.IsValid)try{Db.ThRutas.Add(new(){Titulo=x.Titulo,Descripcion=x.Descripcion});await Db.SaveChangesAsync();TempData["Mensaje"]="Ruta creada. Agrega sus pasos y publícala.";return RedirectToAction(nameof(Index));}catch(Exception ex)when(Controlado(ex)){Error(ex);}return View(x);}
 [HttpGet]public async Task<IActionResult>Detalle(int id){var r=await Db.ThRutas.AsNoTracking().SingleOrDefaultAsync(r=>r.Id==id);if(r==null)return NotFound();await Opciones();return View(new InduccionDetalle{Ruta=r,Pasos=await Db.ThPasos.AsNoTracking().Where(p=>p.RutaId==id).OrderBy(p=>p.Orden).ToListAsync(),Asignaciones=await Db.ThAsignacionesInduccion.AsNoTracking().Include(a=>a.Empleado).Where(a=>a.RutaId==id).ToListAsync()});}
 [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult>AgregarPaso(PasoEntrada x)=>Ejecutar(async()=>{
  if(!ModelState.IsValid)throw new ReglaThException("Completa el título y contenido del paso dentro de los límites indicados.");
  await using var tx=await Db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
  var ruta=await Db.ThRutas.SingleOrDefaultAsync(r=>r.Id==x.RutaId)??throw new ReglaThException("Ruta no encontrada.");
  if(ruta.Activa||await Db.ThAsignacionesInduccion.AnyAsync(a=>a.RutaId==ruta.Id))throw new ReglaThException("La ruta publicada es inmutable. Crea una nueva versión para cambiar el contenido.");
  if(!string.IsNullOrEmpty(x.RecursoUrl)&&(!Uri.TryCreate(x.RecursoUrl,UriKind.Absolute,out var url)||url.Scheme!="https"))throw new ReglaThException("El enlace de recurso debe usar HTTPS.");
  if(string.IsNullOrWhiteSpace(x.Pregunta)!=string.IsNullOrWhiteSpace(x.Respuesta))throw new ReglaThException("Completa tanto la pregunta como su respuesta de verificación, o deja ambas vacías.");
  var max=await Db.ThPasos.Where(p=>p.RutaId==ruta.Id).Select(p=>(int?)p.Orden).MaxAsync()??0;if(max>=50)throw new ReglaThException("Una ruta admite hasta 50 pasos.");
  Db.ThPasos.Add(new(){RutaId=ruta.Id,Titulo=x.Titulo,Contenido=x.Contenido,RecursoUrl=x.RecursoUrl,Pregunta=x.Pregunta,RespuestaHash=string.IsNullOrWhiteSpace(x.Respuesta)?null:RelojTh.Hash(RelojTh.Normalizar(x.Respuesta)),Orden=max+1});await Db.SaveChangesAsync();await tx.CommitAsync();},"Paso agregado.","Detalle",new{id=x.RutaId});
 [HttpPost,Permiso(AccionPermiso.Aprobar)]public Task<IActionResult>Publicar(int id,string version)=>Ejecutar(async()=>{var r=await Db.ThRutas.SingleOrDefaultAsync(r=>r.Id==id)??throw new ReglaThException("Ruta no encontrada.");Th.Version(r,version);if(!await Db.ThPasos.AnyAsync(p=>p.RutaId==id))throw new ReglaThException("Agrega al menos un paso antes de publicar.");r.Activa=true;await Db.SaveChangesAsync();},"Ruta publicada.","Detalle",new{id});
 [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult>Asignar(int id,int[] empleados,DateOnly? limite)=>Ejecutar(async()=>{
  await using var tx=await Db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);if(!await Db.ThRutas.AnyAsync(r=>r.Id==id&&r.Activa))throw new ReglaThException("Publica primero la ruta.");
  var ids=empleados.Distinct().ToList();var people=await Db.ThEmpleados.Include(e=>e.Usuario).Where(e=>ids.Contains(e.Id)&&e.Activo&&e.UsuarioId!=null&&e.Usuario!.estado&&e.Usuario.Rol.estado).ToListAsync();if(ids.Count is <1 or >200||people.Count!=ids.Count)throw new ReglaThException("Selecciona hasta 200 colaboradores con cuenta vinculada activa.");
  if(await Db.ThAsignacionesInduccion.AnyAsync(a=>a.RutaId==id&&ids.Contains(a.EmpleadoId)))throw new ReglaThException("Alguno de los colaboradores ya tiene esta ruta asignada.");
  if(limite<RelojTh.Hoy)throw new ReglaThException("La fecha límite no puede ser anterior a hoy.");Db.ThAsignacionesInduccion.AddRange(ids.Select(e=>new ThAsignacionInduccion{RutaId=id,EmpleadoId=e,Fecha=RelojTh.Ahora,Limite=limite}));await Db.SaveChangesAsync();await tx.CommitAsync();},"Ruta asignada a los colaboradores.","Detalle",new{id});
}
