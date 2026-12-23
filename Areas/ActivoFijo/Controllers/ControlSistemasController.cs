using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Data;
using Sigav.Security;
using Sigav.Models.Navegacion;
using Sigav.Services;
using Sigav.Services.ActivoFijo;
using Sigav.Services.TalentoHumano;
using Sigav.Services.Tickets;
using System.Text.RegularExpressions;
namespace Sigav.Areas.ActivoFijo.Controllers;

[Modulo("af.sistemas.control")]
public class ControlSistemasController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,ControlSistemasService control,HojaVidaService hojas,ArchivoActivoService archivos,ILogger<ControlSistemasController> log):AfController(db,nav,af,r,log)
{
 private Task<IActionResult> EjecutarValidado(Func<Task> accion,string mensaje,string destino="Index",object? valores=null)
 {if(!ModelState.IsValid)return Task.FromResult<IActionResult>(BadRequest(new ValidationProblemDetails(ModelState)));return Ejecutar(accion,mensaje,destino,valores);}
 [HttpGet]public async Task<IActionResult> Index(){ViewBag.TicketsArea=await HttpContext.RequestServices.GetRequiredService<TicketsService>().PendientesArea("SIS");return View(await control.Consultar());}
 [HttpGet,Modulo("af.sistemas.mantenimientos")]public async Task<IActionResult> Orden(int id)
 {
  var o=await Db.AfMantenimientos.AsNoTracking().Include(o=>o.Equipo).SingleOrDefaultAsync(o=>o.Id==id);if(o==null)return NotFound();await control.Equipo(o.EquipoId);
  return View(new ControlOrdenVista{Orden=o,Evidencias=await control.Evidencias(id),Revisiones=await Db.Set<AfRevisionOrden>().AsNoTracking().Where(v=>v.OrdenId==id).OrderByDescending(v=>v.Id).ToListAsync(),Supervisa=await Nav.PuedeAsync("af.sistemas.revision",AccionPermiso.Aprobar)});
 }
 [HttpPost,Modulo("af.sistemas.mantenimientos"),Permiso(AccionPermiso.Editar),RequestSizeLimit(11*1024*1024)]public Task<IActionResult> Evidencia(int id,string version,string fase,IFormFile? archivo)=>EjecutarValidado(async()=>{if(archivo==null)throw new ReglaThException("Selecciona una evidencia.");await control.Adjuntar(id,version,fase,archivo);},"Evidencia asociada a la orden.",nameof(Orden),new{id});
 [HttpGet,Modulo("af.sistemas.mantenimientos")]public async Task<IActionResult> Archivo(int ordenId,int id)
 {
  var evidencia=(await control.Evidencias(ordenId)).SingleOrDefault(e=>e.Id==id);if(evidencia==null)return NotFound();
  var bytes=await System.IO.File.ReadAllBytesAsync(archivos.Ruta(evidencia.Adjunto));
  if(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes))!=evidencia.Adjunto.Sha256)return StatusCode(409,"La evidencia no coincide con su huella registrada.");
  Response.Headers["X-Content-Type-Options"]="nosniff";return File(bytes,evidencia.Adjunto.TipoContenido,evidencia.Adjunto.Nombre);
 }
 [HttpPost,Modulo("af.sistemas.revision"),Permiso(AccionPermiso.Aprobar)]public Task<IActionResult> Revisar(int id,string version,bool aprobar,string observacion,int ordenId)=>EjecutarValidado(()=>control.Revisar(id,version,aprobar,observacion),"Decisión de revisión registrada.",nameof(Orden),new{id=ordenId});
 [HttpPost,Modulo("af.sistemas.mantenimientos"),Permiso(AccionPermiso.Editar)]public Task<IActionResult> Reentregar(OrdenCierre x,string correccion)=>EjecutarValidado(async()=>{if(!ModelState.IsValid)throw new ReglaThException("Completa el informe corregido.");await control.Reentregar(x,correccion);},"Informe corregido enviado a revisión.",nameof(Orden),new{id=x.Id});
 [HttpGet,Modulo("af.sistemas.inventario")]public async Task<IActionResult> Equipo(int id)
 {
  var e=await control.Equipo(id);var m=new ControlEquipoVista{Equipo=e};
  m.Aceptaciones=await Db.Set<AfAceptacionMovimiento>().AsNoTracking().Where(a=>a.Movimiento.EquipoId==id).OrderByDescending(a=>a.Id).ToListAsync();
  if(await Nav.PuedeAsync("af.sistemas.cierres"))m.Cierres=await Db.Set<AfCierreAnual>().AsNoTracking().Where(c=>c.EquipoId==id).OrderByDescending(c=>c.Anio).Select(c=>new AfCierreAnual{Id=c.Id,Anio=c.Anio,Fecha=c.Fecha,Observacion=c.Observacion,Sha256=c.Sha256}).ToListAsync();
  if(await Nav.PuedeAsync("af.sistemas.verificacion"))m.Software=await Db.Set<AfVerificacionSoftware>().AsNoTracking().Where(v=>v.EquipoId==id).OrderByDescending(v=>v.Fecha).ToListAsync();
  var permitidos=await HttpContext.RequestServices.GetRequiredService<TicketsService>().Consulta();
  m.Tickets=await Db.Set<AfVinculoTicket>().AsNoTracking().Include(v=>v.Ticket).Include(v=>v.Orden).Where(v=>v.EquipoId==id&&permitidos.Any(t=>t.Id==v.TicketId)).ToListAsync();
  return View(m);
 }
 [HttpPost,Modulo("af.sistemas.cierres"),Permiso(AccionPermiso.Aprobar)]public async Task<IActionResult> CerrarAnio(int equipoId,int anio,string observacion)
 {
  if(!ModelState.IsValid)return BadRequest(new ValidationProblemDetails(ModelState));
  try{
   var id=await control.CerrarAnio(equipoId,anio,observacion,async()=>{
    var d=await hojas.Consultar(equipoId,anio);var reporte=await Reporte("Hoja de vida · Cierre anual aprobado",d.Equipo.Codigo+" · "+d.EtiquetaPeriodo);
    var modelo=new HojaVidaAf{Detalle=d,Institucion=reporte.Institucion,Titulo=reporte.Titulo,Subtitulo=reporte.Subtitulo,Fecha=reporte.Fecha,Usuario=reporte.Usuario};
    var motor=HttpContext.RequestServices.GetRequiredService<IRazorViewEngine>();var vista=motor.GetView(null,"~/Areas/ActivoFijo/Views/Equipos/Hoja.cshtml",true);if(!vista.Success)throw new ReglaThException("No se encontró el formato de cierre.");
    using var salida=new StringWriter();var datos=new ViewDataDictionary(ViewData){Model=modelo};
    await vista.View.RenderAsync(new ViewContext(ControllerContext,vista.View,datos,TempData,salida,new HtmlHelperOptions()));
    var html=salida.ToString();html=Regex.Replace(html,@"<script\b[^>]*>.*?</script>","",RegexOptions.Singleline|RegexOptions.IgnoreCase);html=Regex.Replace(html,@"<div class=""report-tools"">.*?</div>","",RegexOptions.Singleline);
    var env=HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>();var css=await System.IO.File.ReadAllTextAsync(Path.Combine(env.WebRootPath,"css","reportes.css"));
    var logo=modelo.Institucion.Logo;
    if(!string.IsNullOrWhiteSpace(logo)&&(logo.StartsWith("~/",StringComparison.Ordinal)||logo.StartsWith("/",StringComparison.Ordinal)))
    {
     var raiz=Path.GetFullPath(env.WebRootPath)+Path.DirectorySeparatorChar;
     var ruta=Path.GetFullPath(Path.Combine(raiz,logo.TrimStart('~','/').Replace('/',Path.DirectorySeparatorChar)));
     if(ruta.StartsWith(raiz,StringComparison.OrdinalIgnoreCase)&&System.IO.File.Exists(ruta)&&new FileInfo(ruta).Length<=5*1024*1024)
     {
      var tipo=Path.GetExtension(ruta).ToLowerInvariant() switch{".png"=>"image/png",".jpg" or ".jpeg"=>"image/jpeg",".svg"=>"image/svg+xml",_=>null};
      if(tipo!=null)html=html.Replace(System.Net.WebUtility.HtmlEncode(Url.Content(logo)),"data:"+tipo+";base64,"+Convert.ToBase64String(await System.IO.File.ReadAllBytesAsync(ruta)));
     }
    }
    return Regex.Replace(html,@"<link\b[^>]*href=""[^""]*reportes\.css[^""]*""[^>]*>",_=>"<style>"+css+"</style>",RegexOptions.IgnoreCase);
   });return RedirectToAction(nameof(Cierre),new{id});
  }catch(Exception ex)when(Controlado(ex)){Error(ex);TempData["Error"]=ViewData["Error"];return RedirectToAction(nameof(Equipo),new{id=equipoId});}
 }
 [HttpGet,Modulo("af.sistemas.cierres")]public async Task<IActionResult> Cierre(int id)
 {
  var c=await Db.Set<AfCierreAnual>().AsNoTracking().SingleOrDefaultAsync(c=>c.Id==id);if(c==null)return NotFound();await control.Equipo(c.EquipoId);
  if(ControlSistemasService.Hash(c.Html)!=c.Sha256)return StatusCode(409,"El cierre no coincide con su huella aprobada.");
  Response.Headers["Content-Security-Policy"]="sandbox allow-modals; default-src 'none'; style-src 'unsafe-inline'; img-src data:;";
  return Content(c.Html,"text/html; charset=utf-8");
 }
 [HttpGet,AccesoSesion]public async Task<IActionResult> Aceptacion(int id)=>View(await control.Aceptacion(id));
 [HttpPost,AccesoSesion]public Task<IActionResult> ResponderAceptacion(int id,string version,bool aceptar,string observacion)=>EjecutarValidado(()=>control.ResponderAceptacion(id,version,aceptar,observacion),"Respuesta de entrega registrada.",nameof(Aceptacion),new{id});
 [HttpGet,Modulo("af.sistemas.mantenimientos")]public async Task<IActionResult> Ticket(int ticketId)
 {
  try{await HttpContext.RequestServices.GetRequiredService<TicketsService>().Obtener(ticketId);}catch(TicketException){return NotFound();}
  var v=await Db.Set<AfVinculoTicket>().AsNoTracking().Include(v=>v.Equipo).Include(v=>v.Orden).SingleOrDefaultAsync(v=>v.TicketId==ticketId);
  ViewBag.TicketId=ticketId;
  ViewBag.Tecnicos=new SelectList(await Db.ThEmpleados.AsNoTracking().Where(e=>e.Activo&&e.UsuarioId!=null&&e.Usuario!.estado&&e.Usuario.Rol.estado&&(e.Usuario.Rol.nombre=="Auxiliar de Sistemas"||e.Usuario.Rol.nombre=="Sistemas")&&(e.UsuarioId==Nav.UsuarioId||Db.Permisos.Any(p=>p.RolId==Db.Usuarios.Where(u=>u.idCliente==Nav.UsuarioId).Select(u=>u.idRol).FirstOrDefault()&&p.Modulo.Codigo=="af.sistemas.delegacion"&&p.Crear&&p.Consultar))).Select(e=>new{e.Id,Nombre=e.Nombres+" "+e.Apellidos}).ToListAsync(),"Id","Nombre");
  return View(v);
 }
 [HttpPost,Modulo("af.sistemas.mantenimientos"),Permiso(AccionPermiso.Crear)]public Task<IActionResult> Vincular(int ticketId,int equipoId,int? ordenId)=>EjecutarValidado(async()=>{await control.VincularTicket(ticketId,equipoId,ordenId);},"Ticket vinculado al equipo.",nameof(Ticket),new{ticketId});
 [HttpPost,Modulo("af.sistemas.mantenimientos"),Permiso(AccionPermiso.Crear)]public Task<IActionResult> OrdenTicket(int id,string version,int colaboradorId,DateOnly fecha,string descripcion,int ticketId)=>EjecutarValidado(()=>control.CrearOrdenTicket(id,version,colaboradorId,fecha,descripcion),"Orden correctiva vinculada al ticket.",nameof(Ticket),new{ticketId});
 [HttpPost,Modulo("af.sistemas.renovacion"),Permiso(AccionPermiso.Crear)]public Task<IActionResult> Proponer(int equipoId,int anio,string reemplazo,string prioridad,decimal presupuesto,string justificacion)=>EjecutarValidado(()=>control.Proponer(equipoId,anio,reemplazo,prioridad,presupuesto,justificacion),"Propuesta de renovación registrada.");
 [HttpPost,Modulo("af.sistemas.renovacion"),Permiso(AccionPermiso.Aprobar)]public Task<IActionResult> DecidirRenovacion(int id,string version,bool aprobar,string observacion)=>EjecutarValidado(()=>control.DecidirRenovacion(id,version,aprobar,observacion),"Decisión de renovación registrada.");
 [HttpPost,Modulo("af.sistemas.verificacion"),Permiso(AccionPermiso.Crear)]public Task<IActionResult> Software([Bind("EquipoId,VersionSistema,Antivirus,FechaFirmas,AntivirusActualizado,ParchesPendientes,Aplicaciones,Observacion")]AfVerificacionSoftware x)=>EjecutarValidado(async()=>{if(!ModelState.IsValid)throw new ReglaThException("Revisa las longitudes y datos de verificación.");await control.VerificarSoftware(x);},"Verificación de software registrada con fecha y responsable.");
 [HttpGet,Modulo("af.sistemas.inventario")]public async Task<IActionResult> Escanear(string? codigo)
 {
  if(!string.IsNullOrWhiteSpace(codigo)){var e=await Db.AfEquipos.AsNoTracking().SingleOrDefaultAsync(e=>e.Especialidad==EspecialidadAf.Sistemas&&e.Codigo==codigo.Trim());if(e!=null)return RedirectToAction("Detalle","Equipos",new{id=e.Id});ViewData["Error"]="No se encontró un equipo con ese código.";}
  return View();
 }
}
