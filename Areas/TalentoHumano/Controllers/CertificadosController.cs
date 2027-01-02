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
[Modulo("th.certificados")]
public class CertificadosController(SigavSeguridadContext db,NavegacionService nav,TalentoHumanoService th,GestionLaboralService gestion,EnvioCertificadoService envios,ILogger<CertificadosController> logger):ThController(db,nav,th,logger)
{
 private async Task Firmante(CertificadoEntrada x)
 {
  var firma=await gestion.FirmanteSesion();x.Firmante=firma.Nombre;
  x.CargoFirmante=firma.Cargo??"";
  if(firma.CargoId.HasValue)x.CargoFirmanteId=firma.CargoId;
  ViewBag.CargoFijo=firma.CargoId.HasValue;
  ViewBag.CargosFirmante=new SelectList(await Db.ThCargos.AsNoTracking().Where(c=>c.Activo).OrderBy(c=>c.Nombre).ToListAsync(),"Id","Nombre");
  ViewBag.FirmaFirmante=FirmasUsuario.DataUrl(firma.FirmaImagen,firma.FirmaTipo);
  ModelState.Remove(nameof(x.Firmante));ModelState.Remove(nameof(x.CargoFirmante));
 }
 [HttpGet]public async Task<IActionResult> Index(int? empleadoId){ViewBag.EmpleadoId=empleadoId;ViewBag.Solicitudes=await Db.ThSolicitudes.AsNoTracking().Include(s=>s.Empleado).Where(s=>s.Estado=="Pendiente").OrderBy(s=>s.Fecha).Take(100).ToListAsync();return View(await Db.ThCertificados.AsNoTracking().Include(c=>c.Empleado).Where(c=>empleadoId==null||c.EmpleadoId==empleadoId).OrderByDescending(c=>c.Fecha).Take(500).ToListAsync());}
 [HttpGet,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Registrar(int? empleadoId,string tipo="Certificado laboral",int? solicitudId=null,bool? salario=null)
 {
  if(solicitudId.HasValue){var s=await Db.ThSolicitudes.AsNoTracking().SingleOrDefaultAsync(s=>s.Id==solicitudId&&s.Estado=="Pendiente");if(s==null)return NotFound();ViewBag.DetalleSolicitud=s.Detalle;empleadoId=s.EmpleadoId;tipo=TiposCertificado.Todos.Contains(s.Tipo)?s.Tipo:"Otro certificado o carta";}
  // El certificado laboral se prepara cuando quien emite responde si lleva el salario.
  if(empleadoId>0&&tipo=="Certificado laboral"&&salario==null){ViewBag.PreguntarSalario=true;return View(new CertificadoEntrada{EmpleadoId=empleadoId.Value,Tipo=tipo,SolicitudId=solicitudId});}
  try{var x=empleadoId.HasValue?await gestion.Borrador(empleadoId.Value,tipo,solicitudId,salario):new CertificadoEntrada{Tipo=tipo};await Firmante(x);return View(x);}catch(ReglaThException ex){Error(ex);var x=new CertificadoEntrada();await Firmante(x);return View(x);}
 }
 [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Registrar(CertificadoEntrada x)
 {
  // Emitir es una aprobación institucional, además del registro del documento.
  if(!await Nav.PuedeAsync("th.certificados",AccionPermiso.Aprobar))return Forbid();
  if(ModelState.IsValid)try{var c=await gestion.Emitir(x);TempData["Mensaje"]=$"Documento {c.Numero} emitido y disponible en el portal del colaborador.";return RedirectToAction(nameof(Index));}catch(Exception ex)when(Controlado(ex)){Error(ex);}await Firmante(x);return View(x);
 }
 [HttpGet,Permiso(AccionPermiso.Imprimir)]public async Task<IActionResult> Imprimir(int id){var c=await Db.ThCertificados.AsNoTracking().SingleOrDefaultAsync(c=>c.Id==id&&!c.Anulado);if(c==null)return NotFound();return View("~/Areas/TalentoHumano/Views/Certificados/Imprimir.cshtml",GestionLaboralService.Impresion(c));}
 [HttpGet,Permiso(AccionPermiso.Aprobar)]public async Task<IActionResult> Enviar(int id)
 {
  if(!await Nav.PuedeAsync("th.certificados",AccionPermiso.Imprimir))return Forbid();
  var c=await Db.ThCertificados.AsNoTracking().Include(c=>c.Empleado).SingleOrDefaultAsync(c=>c.Id==id);
  if(c==null)return NotFound();
  var activo=await Db.CorreoTalento.AsNoTracking().AnyAsync(x=>x.Activo&&x.ClaveProtegida!="");
  return View(new CertificadoCorreoVista{Certificado=c,Destinatario=c.Empleado.Email?.Trim(),CorreoActivo=activo,Envios=await Db.CertificadoEnvios.AsNoTracking().Where(e=>e.CertificadoId==id).OrderByDescending(e=>e.Fecha).Take(50).ToListAsync()});
 }
 [HttpPost,Permiso(AccionPermiso.Aprobar)]public async Task<IActionResult> Enviar(int id,Guid solicitud,string version,string destinatario)
 {
  if(!await Nav.PuedeAsync("th.certificados",AccionPermiso.Imprimir))return Forbid();
  if(!ModelState.IsValid)return BadRequest();
  try{await envios.Enviar(ControllerContext,id,solicitud,version,destinatario,Nav.UsuarioId,HttpContext.RequestAborted);TempData["Mensaje"]="El servidor de correo aceptó el certificado para su envío al colaborador.";}
  catch(Exception ex)when(Controlado(ex)){TempData["Error"]=ex is ReglaThException?ex.Message:"No se pudo completar el envío. Revisa su estado en el historial antes de reenviar.";}
  return RedirectToAction(nameof(Enviar),new{id});
 }
 [HttpPost,Permiso(AccionPermiso.Anular)]public Task<IActionResult> Anular(int id,string version)=>Ejecutar(async()=>{var c=await Db.ThCertificados.SingleOrDefaultAsync(c=>c.Id==id&&!c.Anulado)??throw new ReglaThException("Documento no encontrado o ya anulado.");Th.Version(c,version);c.Anulado=true;await Db.SaveChangesAsync();},"Documento anulado. Ya no está disponible para impresión.");
}
