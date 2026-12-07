using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services;
using Sigav.Services.TalentoHumano;
namespace Sigav.Areas.TalentoHumano.Controllers;
[Modulo("th.elecciones")]
public class EleccionesController(SigavSeguridadContext db,NavegacionService nav,TalentoHumanoService th,ILogger<EleccionesController> logger):ThController(db,nav,th,logger)
{
 [HttpGet]public async Task<IActionResult>Index()=>View(await Db.ThElecciones.AsNoTracking().OrderByDescending(e=>e.Id).Take(200).ToListAsync());
 [HttpGet,Permiso(AccionPermiso.Crear)]public IActionResult Registrar()=>View(new ThEleccion{Inicio=RelojTh.Hoy,Fin=RelojTh.Hoy.AddDays(7)});
 [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult>Registrar([Bind("Titulo,Descripcion,Inicio,Fin,PermitirAutovoto")]ThEleccion x){if(ModelState.IsValid)try{if(x.Inicio.Year<1900||x.Fin<x.Inicio)throw new ReglaThException("Revisa el período de votación.");var e=new ThEleccion{Titulo=x.Titulo,Descripcion=x.Descripcion,Inicio=x.Inicio,Fin=x.Fin,PermitirAutovoto=x.PermitirAutovoto};Db.ThElecciones.Add(e);await Db.SaveChangesAsync();TempData["Mensaje"]="Elección creada. Agrega candidatos antes de publicar.";return RedirectToAction(nameof(Detalle),new{id=e.Id});}catch(Exception ex)when(Controlado(ex)){Error(ex);}return View(x);}
 private async Task<EleccionDetalle?>Datos(int id)
 {
  var e=await Db.ThElecciones.AsNoTracking().SingleOrDefaultAsync(e=>e.Id==id);if(e==null)return null;var result=new EleccionDetalle{Eleccion=e,Candidatos=await Db.ThPostulaciones.AsNoTracking().Include(p=>p.Empleado).ThenInclude(e=>e.Cargo).Where(p=>p.EleccionId==id).OrderBy(p=>p.Empleado.Nombres).ToListAsync()};
  if(e.Estado==EstadoProceso.Cerrado)result.Resultados=await Db.ThVotos.AsNoTracking().Where(v=>v.EleccionId==id).GroupBy(v=>v.CandidatoId).Select(g=>new{Id=g.Key,Cantidad=g.Count()}).ToDictionaryAsync(x=>x.Id,x=>x.Cantidad);return result;
 }
 [HttpGet]public async Task<IActionResult>Detalle(int id){var d=await Datos(id);if(d==null)return NotFound();await Opciones();return View(d);}
 [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult>Postular(int id,int empleadoId,string? presentacion)=>Ejecutar(async()=>{
  await using var tx=await Db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);await Th.ExigirEmpleado(empleadoId);if(presentacion?.Length>500)throw new ReglaThException("La presentación admite hasta 500 caracteres.");
  if(!await Db.ThElecciones.AnyAsync(e=>e.Id==id&&e.Estado==EstadoProceso.Borrador))throw new ReglaThException("Solo se agregan candidatos en borrador.");if(await Db.ThPostulaciones.AnyAsync(p=>p.EleccionId==id&&p.EmpleadoId==empleadoId))throw new ReglaThException("El colaborador ya está postulado.");Db.ThPostulaciones.Add(new(){EleccionId=id,EmpleadoId=empleadoId,Presentacion=presentacion});await Db.SaveChangesAsync();await tx.CommitAsync();},"Candidato postulado.","Detalle",new{id});
 [HttpPost,Permiso(AccionPermiso.Aprobar)]public Task<IActionResult>Publicar(int id,string version)=>Ejecutar(async()=>{
  var e=await Db.ThElecciones.SingleOrDefaultAsync(e=>e.Id==id)??throw new ReglaThException("Elección no encontrada.");Th.Version(e,version);if(e.Estado!=EstadoProceso.Borrador||e.Fin<RelojTh.Hoy||await Db.ThPostulaciones.CountAsync(p=>p.EleccionId==id&&p.Empleado.Activo)<2)throw new ReglaThException("Registra al menos dos candidatos activos y revisa las fechas antes de publicar.");e.Estado=EstadoProceso.Abierto;await Db.SaveChangesAsync();},"Elección publicada en el portal.","Detalle",new{id});
 [HttpPost,Permiso(AccionPermiso.Aprobar)]public Task<IActionResult>Cerrar(int id,string version)=>Ejecutar(async()=>{var e=await Db.ThElecciones.SingleOrDefaultAsync(e=>e.Id==id&&e.Estado==EstadoProceso.Abierto)??throw new ReglaThException("La elección no está abierta.");Th.Version(e,version);e.Estado=EstadoProceso.Cerrado;await Db.SaveChangesAsync();},"Elección cerrada. Los resultados ya están disponibles.","Detalle",new{id});
 [HttpGet,Modulo("th.votacion")]public async Task<IActionResult>Portal(){var e=await Th.MiEmpleado();ViewBag.SinFicha=e==null;return View(e==null?new List<ThEleccion>():await Db.ThElecciones.AsNoTracking().Where(e=>e.Estado!=EstadoProceso.Borrador).OrderByDescending(e=>e.Id).Take(100).ToListAsync());}
 [HttpGet,Modulo("th.votacion")]public async Task<IActionResult>Participar(int id)
 {
  var e=await Th.MiEmpleado();if(e==null)return NotFound();var d=await Datos(id);if(d==null||d.Eleccion.Estado==EstadoProceso.Borrador)return NotFound();d.MiEmpleadoId=e.Id;d.YaVoto=await Db.ThVotos.AnyAsync(v=>v.EleccionId==id&&v.VotanteId==e.Id);return View(d);
 }
 [HttpPost,Modulo("th.votacion"),Permiso(AccionPermiso.Crear)]public Task<IActionResult>Votar(int id,int candidatoId)=>Ejecutar(async()=>{
  var empleado=await Th.ExigirMiEmpleado();await using var tx=await Db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);var e=await Db.ThElecciones.SingleOrDefaultAsync(e=>e.Id==id&&e.Estado==EstadoProceso.Abierto&&e.Inicio<=RelojTh.Hoy&&e.Fin>=RelojTh.Hoy)??throw new ReglaThException("La elección no está abierta dentro del período habilitado.");
  var c=await Db.ThPostulaciones.AsNoTracking().SingleOrDefaultAsync(p=>p.Id==candidatoId&&p.EleccionId==id&&p.Empleado.Activo)??throw new ReglaThException("El candidato no pertenece a esta elección o está inactivo.");if(!e.PermitirAutovoto&&c.EmpleadoId==empleado.Id)throw new ReglaThException("Esta elección no permite votar por ti mismo.");
  if(await Db.ThVotos.AnyAsync(v=>v.EleccionId==id&&v.VotanteId==empleado.Id))throw new ReglaThException("Ya registraste tu voto en esta elección.");Db.ThVotos.Add(new(){EleccionId=id,CandidatoId=candidatoId,VotanteId=empleado.Id,Fecha=RelojTh.Ahora});
  Db.Auditoria.Add(new RegistroAuditoria{Fecha=RelojTh.Ahora,Usuario=User.Identity?.Name??"",Entidad="Votacion",Operacion="Participacion",Registro=id.ToString()});await Db.SaveChangesAsync();await tx.CommitAsync();},"Voto registrado correctamente.","Participar",new{id});
 private async Task<ReporteInstitucional>Informe(int id)
 {
  var d=await Datos(id)??throw new ReglaThException("Elección no encontrada.");if(d.Eleccion.Estado!=EstadoProceso.Cerrado)throw new ReglaThException("Los resultados se publican después del cierre.");
  var r=await Th.Reporte("Resultado de votación interna",d.Eleccion.Titulo);r.Columnas=["Colaborador","Cargo","Votos"];r.Filas=d.Candidatos.OrderByDescending(c=>d.Resultados.GetValueOrDefault(c.Id)).ThenBy(c=>c.Empleado.Nombres).Select(c=>new List<string>{c.Empleado.NombreCompleto,c.Empleado.Cargo?.Nombre??"Cargo pendiente",d.Resultados.GetValueOrDefault(c.Id).ToString()}).ToList();r.Nota="Un voto por colaborador y elección. Los resultados no muestran quién votó por cada candidato. En caso de empate se requiere aplicar el criterio definido por la institución.";return r;
 }
 [HttpGet,Permiso(AccionPermiso.Imprimir)]public async Task<IActionResult>Reporte(int id){try{return Imprimir(await Informe(id));}catch(ReglaThException ex){TempData["Error"]=ex.Message;return RedirectToAction(nameof(Detalle),new{id});}}
 [HttpGet,Permiso(AccionPermiso.Exportar)]public async Task<IActionResult>Exportar(int id){try{return await Excel(await Informe(id),"Resultados-votacion");}catch(ReglaThException ex){TempData["Error"]=ex.Message;return RedirectToAction(nameof(Detalle),new{id});}}
}
