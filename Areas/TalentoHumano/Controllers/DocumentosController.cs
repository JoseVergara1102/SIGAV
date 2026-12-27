using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services;
using Sigav.Services.TalentoHumano;
namespace Sigav.Areas.TalentoHumano.Controllers;
[Modulo("th.documentos")]
public class DocumentosController(SigavSeguridadContext db,NavegacionService nav,TalentoHumanoService th,ArchivoThService archivos,ILogger<DocumentosController> logger):ThController(db,nav,th,logger)
{
 [HttpGet]public async Task<IActionResult>Index(int? empleadoId)
 {
  await Opciones();ViewBag.EmpleadoId=empleadoId;ViewBag.Solicitudes=await Db.ThSolicitudes.AsNoTracking().Include(s=>s.Empleado).Include(s=>s.Ticket).Where(s=>s.Estado=="Pendiente"&&(empleadoId==null||s.EmpleadoId==empleadoId)).OrderBy(s=>s.Fecha).Take(100).ToListAsync();
  ViewBag.TicketsArea=await HttpContext.RequestServices.GetRequiredService<Sigav.Services.Tickets.TicketsService>().PendientesArea("TH",empleadoId:empleadoId);
  ViewBag.Respuestas=await Db.ThDocumentos.AsNoTracking().Where(d=>d.EmpleadoId!=null&&d.Estado==EstadoDocumento.Aprobado).Select(d=>new{d.Id,d.EmpleadoId,d.Titulo}).ToListAsync();
  return View(await Db.ThDocumentos.AsNoTracking().Include(d=>d.Empleado).Where(d=>d.EmpleadoId!=null&&(empleadoId==null||d.EmpleadoId==empleadoId)).OrderByDescending(d=>d.Fecha).Take(300).ToListAsync());
 }
 [HttpGet,Permiso(AccionPermiso.Crear)]public async Task<IActionResult>Cargar(int? empleadoId){var id=await ColaboradorInicial(empleadoId);await Opciones();return View(new DocumentoCarga{EmpleadoId=id==0?null:id});}
 [HttpPost,Permiso(AccionPermiso.Crear),RequestSizeLimit(11*1024*1024)]public async Task<IActionResult>Cargar(DocumentoCarga x)
 {
  ThDocumento? documento=null;
  if(ModelState.IsValid)try{
   if(x.EmpleadoId==null)throw new ReglaThException("Selecciona un colaborador.");await Th.ExigirEmpleado(x.EmpleadoId.Value);
   documento=await archivos.Guardar(x.Archivo!,x.Titulo,x.Categoria,Nav.UsuarioId,x.EmpleadoId,null);
   await using var tx=await Db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
   var existente=await Db.ThDocumentos.AsNoTracking().FirstOrDefaultAsync(d=>d.EmpleadoId==x.EmpleadoId&&d.Categoria==documento.Categoria&&d.Sha256==documento.Sha256&&(d.Estado==EstadoDocumento.Pendiente||d.Estado==EstadoDocumento.Aprobado));
   if(existente!=null){archivos.Descartar(documento);documento=null;await tx.CommitAsync();TempData["Mensaje"]=$"Este archivo ya está en el expediente como «{existente.Titulo}». Se conservó el documento y su estado de revisión.";return RedirectToAction(nameof(Index),new{empleadoId=x.EmpleadoId});}
   Db.ThDocumentos.Add(documento);await Db.SaveChangesAsync();await tx.CommitAsync();TempData["Mensaje"]="Documento cargado. Está pendiente de revisión.";return RedirectToAction(nameof(Index),new{empleadoId=x.EmpleadoId});
  }catch(Exception ex)when(Controlado(ex)){if(documento!=null)archivos.Descartar(documento);Error(ex);}await Opciones();return View(x);
 }
 [HttpGet]public async Task<IActionResult>Descargar(int id)
 {
  var d=await Db.ThDocumentos.AsNoTracking().SingleOrDefaultAsync(d=>d.Id==id&&d.EmpleadoId!=null&&d.Estado!=EstadoDocumento.Anulado);if(d==null)return NotFound();
  Response.Headers.CacheControl="private, no-store";Response.Headers["X-Content-Type-Options"]="nosniff";return PhysicalFile(archivos.Ruta(d),d.TipoContenido,d.NombreOriginal);
 }
 [HttpPost,Permiso(AccionPermiso.Aprobar)]public Task<IActionResult>Revisar(int id,EstadoDocumento estado,string? comentario,string version)=>Ejecutar(async()=>{
  if(estado is not EstadoDocumento.Aprobado and not EstadoDocumento.Rechazado||comentario?.Length>500)throw new ReglaThException("Selecciona aprobado o rechazado y un comentario de hasta 500 caracteres.");
  var d=await Db.ThDocumentos.SingleOrDefaultAsync(d=>d.Id==id&&d.EmpleadoId!=null&&d.Estado!=EstadoDocumento.Anulado)??throw new ReglaThException("Documento no encontrado.");Th.Version(d,version);d.Estado=estado;d.Revision=comentario;await Db.SaveChangesAsync();},"Revisión del documento guardada.");
 [HttpPost,Permiso(AccionPermiso.Anular)]public Task<IActionResult>Anular(int id,string version)=>Ejecutar(async()=>{var d=await Db.ThDocumentos.SingleOrDefaultAsync(d=>d.Id==id&&d.EmpleadoId!=null)??throw new ReglaThException("Documento no encontrado.");Th.Version(d,version);d.Estado=EstadoDocumento.Anulado;await Db.SaveChangesAsync();},"Documento anulado; se conserva su trazabilidad.");
 [HttpPost,Permiso(AccionPermiso.Aprobar)]public Task<IActionResult>ResponderSolicitud(int id,int? documentoId,string? respuesta,string version)=>Ejecutar(async()=>{
  if(respuesta?.Length>500)throw new ReglaThException("La respuesta admite hasta 500 caracteres.");
  await using var tx=Db.Database.CurrentTransaction==null?await Db.Database.BeginTransactionAsync():null;
  var s=await Db.ThSolicitudes.SingleOrDefaultAsync(s=>s.Id==id&&s.Estado=="Pendiente")??throw new ReglaThException("La solicitud ya fue atendida o no existe.");Th.Version(s,version);
  if(documentoId!=null&&!await Db.ThDocumentos.AnyAsync(d=>d.Id==documentoId&&d.EmpleadoId==s.EmpleadoId&&d.Estado==EstadoDocumento.Aprobado))throw new ReglaThException("Selecciona un documento aprobado del mismo colaborador.");
  if(documentoId==null&&string.IsNullOrWhiteSpace(respuesta))throw new ReglaThException("Adjunta una respuesta o un documento.");
  s.DocumentoId=documentoId;s.Respuesta=respuesta;s.Estado=documentoId==null?"Rechazada":"Atendida";await Sigav.Services.Tickets.SincronizacionSolicitudTh.Responder(Db,s,Nav.UsuarioId);await Db.SaveChangesAsync();if(tx!=null)await tx.CommitAsync();},"Solicitud respondida y ticket actualizado.");
}
