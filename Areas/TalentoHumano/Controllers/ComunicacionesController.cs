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

[Modulo("th.comunicaciones")]
public class ComunicacionesController(SigavSeguridadContext db, NavegacionService nav, TalentoHumanoService th, ComunicacionesTalentoService comunicaciones, ILogger<ComunicacionesController> logger) : ThController(db, nav, th, logger)
{
 [HttpGet] public async Task<IActionResult> Index(string? tipo, string? estado, int pagina = 1)
 {
  var consulta = Db.ThComunicaciones.AsNoTracking().Where(c => (tipo == null || c.Tipo == tipo) && (estado == null || c.Estado == estado));
  var total = await consulta.CountAsync(); pagina = Math.Clamp(pagina, 1, Math.Max(1, (total + 19) / 20));
  return View(new ComunicacionLista { Comunicaciones = await consulta.Include(c => c.Destinos).OrderByDescending(c => c.Creada).Skip((pagina - 1) * 20).Take(20).ToListAsync(), Tipo = tipo, Estado = estado, Pagina = pagina, Total = total });
 }
 private async Task Dependencias() => ViewBag.Dependencias = new SelectList(await Db.Dependencias.AsNoTracking().Where(d => d.Activa).OrderBy(d => d.Nombre).Select(d => new { d.Id, Nombre = d.Sede.Nombre + " · " + d.Nombre }).ToListAsync(), "Id", "Nombre");
 [HttpGet] public async Task<IActionResult> VistaPrevia(int? empleadoId,bool grupo=false,int? dependenciaId=null)
 {
  if(!await Nav.PuedeAsync("th.comunicaciones",AccionPermiso.Crear)&&!await Nav.PuedeAsync("th.comunicaciones",AccionPermiso.Editar))return Forbid();
  var consulta=Db.ThEmpleados.AsNoTracking();
  consulta=grupo?consulta.Where(e=>e.Activo&&(dependenciaId==null||e.DependenciaId==dependenciaId)):consulta.Where(e=>e.Id==empleadoId);
  var filas=await consulta.OrderBy(e=>e.Id).Select(e=>new{e.Id,e.Nombres,e.Apellidos,e.Email}).Take(501).ToListAsync();
  if(filas.Count==0)return Json(new{total=0,nombre="",correo="",listo=false,mensaje="Selecciona un colaborador o un grupo con destinatarios."});
  var invalidos=filas.Count(e=>!CorreoValido(e.Email));var primero=filas[0];
  return Json(new{total=filas.Count,nombre=(primero.Nombres+" "+primero.Apellidos).Trim(),correo=primero.Email,listo=invalidos==0&&filas.Count<=500,mensaje=filas.Count>500?"Selecciona una dependencia de hasta 500 colaboradores.":invalidos>0?$"Hay {invalidos} colaboradores sin correo válido. Actualiza sus fichas antes de guardar.":grupo?$"{filas.Count} destinatarios. Vista previa del primer colaborador; cada persona recibe su propio saludo.":"El nombre y el correo se cargaron desde la ficha del colaborador."});
 }
 private static bool CorreoValido(string? email){try{CorreoTalentoService.Direccion(email);return true;}catch(ReglaThException){return false;}}
 [HttpGet, Permiso(AccionPermiso.Crear)] public async Task<IActionResult> Crear(string tipo = "comunicados", int? empleadoId = null)
 {
  var plantilla = PlantillasComunicacionTh.Todas.SingleOrDefault(p => p.Codigo == tipo);
  if (plantilla == null) return BadRequest();
  await Dependencias();
  return View(new ComunicacionEntrada { Tipo = tipo, EmpleadoId = empleadoId, Asunto = plantilla.Asunto, Cuerpo = plantilla.Cuerpo });
 }
 [HttpPost, Permiso(AccionPermiso.Crear), RequestSizeLimit(11 * 1024 * 1024)] public async Task<IActionResult> Crear(ComunicacionEntrada x)
 {
  if (ModelState.IsValid)
   try { var id = await comunicaciones.Crear(x, Nav.UsuarioId, HttpContext.RequestAborted); TempData["Mensaje"] = "Borrador guardado. Revisa el contenido, el adjunto y los destinatarios antes de autorizar el envío."; return RedirectToAction(nameof(Detalle), new { id }); }
   catch (Exception ex) when (Controlado(ex)) { Error(ex); }
  await Dependencias(); return View(x);
 }
 [HttpGet, Permiso(AccionPermiso.Editar)] public async Task<IActionResult> Editar(Guid id)
 {
  var c = await Db.ThComunicaciones.AsNoTracking().Include(c=>c.Destinos).SingleOrDefaultAsync(c => c.Id == id && c.Estado == "Borrador");
  ViewBag.EmpleadoId=c?.Destinos.OrderBy(d=>d.Id).Select(d=>(int?)d.EmpleadoId).FirstOrDefault();
  return c == null ? NotFound() : View(new ComunicacionEdicion { Id = c.Id, Version = Convert.ToBase64String(c.Version), Asunto = c.Asunto, Cuerpo = c.Cuerpo,Periodo=PlantillasComunicacionTh.LeerPeriodo(c.Cuerpo) });
 }
 [HttpPost, Permiso(AccionPermiso.Editar)] public async Task<IActionResult> Editar(ComunicacionEdicion x)
 {
  if (ModelState.IsValid)
   try { await comunicaciones.Editar(x, HttpContext.RequestAborted); TempData["Mensaje"] = "Borrador actualizado."; return RedirectToAction(nameof(Detalle), new { id = x.Id }); }
   catch (Exception ex) when (Controlado(ex)) { Error(ex); }
  ViewBag.EmpleadoId=await Db.ThComunicaciones.AsNoTracking().Where(c=>c.Id==x.Id).SelectMany(c=>c.Destinos).OrderBy(d=>d.Id).Select(d=>(int?)d.EmpleadoId).FirstOrDefaultAsync();
  return View(x);
 }
 [HttpGet] public async Task<IActionResult> Detalle(Guid id)
 {
  var c = await Db.ThComunicaciones.AsNoTracking().Include(c => c.Destinos).ThenInclude(d => d.Empleado).SingleOrDefaultAsync(c => c.Id == id);
  return c == null ? NotFound() : View(c);
 }
 [HttpGet] public async Task<IActionResult> Adjunto(Guid id)
 {
  var c = await Db.ThComunicaciones.AsNoTracking().SingleOrDefaultAsync(c => c.Id == id);
  if (c?.ClaveArchivo == null) return NotFound();
  Response.Headers["X-Content-Type-Options"] = "nosniff";
  return File(await comunicaciones.Adjunto(c, HttpContext.RequestAborted), c.TipoAdjunto!, c.NombreAdjunto!);
 }
 [HttpPost, Permiso(AccionPermiso.Aprobar)] public async Task<IActionResult> Enviar(Guid id, string version, DateTime? programada)
 {
  if (!ModelState.IsValid) { TempData["Error"] = "Revisa la fecha de programación."; return RedirectToAction(nameof(Detalle), new { id }); }
  try
  {
   var fecha = programada.HasValue ? new DateTimeOffset(DateTime.SpecifyKind(programada.Value, DateTimeKind.Unspecified), TimeSpan.FromHours(-5)) : RelojTh.Ahora;
   await comunicaciones.Programar(id, version, fecha, Nav.UsuarioId, HttpContext.RequestAborted);
   // El trabajador procesa también las solicitudes inmediatas, fuera de la petición HTTP.
   TempData["Mensaje"] = programada.HasValue ? "Comunicación autorizada y programada en hora de Colombia." : "Comunicación autorizada. El envío comenzará en los próximos segundos; consulta el historial.";
  }
  catch (Exception ex) when (Controlado(ex)) { Error(ex); TempData["Error"] = ViewData["Error"]; }
  return RedirectToAction(nameof(Detalle), new { id });
 }
 [HttpPost, Permiso(AccionPermiso.Anular)] public Task<IActionResult> Anular(Guid id, string version) => Ejecutar(() => comunicaciones.Anular(id, version, HttpContext.RequestAborted), "Comunicación anulada.", nameof(Detalle), new { id });
}
