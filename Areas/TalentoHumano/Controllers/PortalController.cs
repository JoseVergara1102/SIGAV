using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services;
using Sigav.Services.TalentoHumano;
namespace Sigav.Areas.TalentoHumano.Controllers;
[Modulo("th.portal")]
public class PortalController(SigavSeguridadContext db,NavegacionService nav,TalentoHumanoService th,PortalThService portal,ArchivoThService archivos,ILogger<PortalController> logger):ThController(db,nav,th,logger)
{
 [HttpGet]public async Task<IActionResult>Index()=>View(await portal.Inicio());
 [HttpGet]public async Task<IActionResult> MiFicha(){var e=await Th.ExigirMiEmpleado();var ficha=await HttpContext.RequestServices.GetRequiredService<TalentoIntegralService>().Ficha(e.Id,true);var avisos=HttpContext.RequestServices.GetRequiredService<NotificacionesService>();foreach(var modulo in new[]{"th.contratos","th.empleados","th.vencimientos","th.capacitaciones","th.habilitacion"})await avisos.MarcarRegistroTalento(modulo,empleadoId:e.Id);return View("~/Areas/TalentoHumano/Views/Ficha/Index.cshtml",ficha);}
 [HttpGet]public async Task<IActionResult> Foto(){var e=await Th.ExigirMiEmpleado();var foto=await Db.Set<ThPerfilColaborador>().Where(p=>p.EmpleadoId==e.Id).Select(p=>p.FotoId).SingleOrDefaultAsync();if(!foto.HasValue)return NotFound();var f=await Db.ThDocumentos.AsNoTracking().SingleOrDefaultAsync(d=>d.Id==foto&&d.EmpleadoId==e.Id&&d.Estado==EstadoDocumento.Aprobado);if(f==null||f.TipoContenido is not ("image/png" or "image/jpeg"))return NotFound();return PhysicalFile(archivos.Ruta(f),f.TipoContenido);}
 [HttpGet,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> SolicitarVacaciones(){var e=await Th.ExigirMiEmpleado();if(e.FechaIngreso is not {} ingreso){TempData["Error"]="Completa la fecha de ingreso del colaborador antes de solicitar vacaciones.";return RedirectToAction("Index");}ViewBag.Portal=true;return View("~/Areas/TalentoHumano/Views/Vacaciones/Registrar.cshtml",await HttpContext.RequestServices.GetRequiredService<GestionLaboralService>().Proponer(new ThVacacion{EmpleadoId=e.Id,CausacionInicio=ingreso,CausacionFin=RelojTh.Hoy,Inicio=RelojTh.Hoy.AddDays(7)}));}
 [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> SolicitarVacaciones([Bind("CausacionInicio,CausacionFin,Inicio,Fin,Reintegro,SabadoLaboral,Observaciones")]ThVacacion x)
 {var e=await Th.ExigirMiEmpleado();x.EmpleadoId=e.Id;ModelState.Remove(nameof(x.EmpleadoId));ModelState.Remove(nameof(x.DiasHabiles));if(ModelState.IsValid)try{await HttpContext.RequestServices.GetRequiredService<GestionLaboralService>().GuardarVacacion(x);TempData["Mensaje"]="Solicitud de vacaciones recibida. Talento Humano verificará la causación, los días y la disponibilidad antes de aprobar.";return RedirectToAction(nameof(MiGestion));}catch(Exception ex)when(Controlado(ex)){Error(ex);}ViewBag.Portal=true;return View("~/Areas/TalentoHumano/Views/Vacaciones/Registrar.cshtml",x);}
 [HttpGet]public async Task<IActionResult> MisActivos(){var e=await Th.ExigirMiEmpleado();return View(await Db.AfEquipos.AsNoTracking().Include(a=>a.Ubicacion).Where(a=>a.ResponsableId==e.Id&&a.Estado!=Sigav.Areas.ActivoFijo.Models.EstadoEquipo.Baja).OrderBy(a=>a.Codigo).ToListAsync());}
 [HttpGet]public async Task<IActionResult> Material(int id)
 {var e=await Th.ExigirMiEmpleado();var f=await Db.Set<ThEvidenciaIntegral>().AsNoTracking().SingleOrDefaultAsync(f=>f.Id==id&&f.Gestion.Proceso=="formacion"&&f.Gestion.EmpleadoId==e.Id&&(f.Gestion.Estado==EstadoGestionTh.Aprobado||f.Gestion.Estado==EstadoGestionTh.Finalizado));if(f==null)return NotFound();await HttpContext.RequestServices.GetRequiredService<TalentoIntegralService>().Auditar("ThEvidenciaIntegral","Descarga",$"portal:{e.Id}/evidencia:{id}");Response.Headers["X-Content-Type-Options"]="nosniff";return PhysicalFile(archivos.Ruta(new(){ClaveArchivo=f.ClaveArchivo}),f.TipoContenido,f.NombreOriginal);}
 [HttpGet]public async Task<IActionResult> MiGestion()
 {
  var e=await Th.MiEmpleado();if(e==null){TempData["Error"]="Tu cuenta necesita una ficha activa de colaborador vinculada.";return RedirectToAction(nameof(Index));}
  ViewBag.Empleado=e;
  return View(new GestionPersonalVista{
   Vacaciones=await Db.ThVacaciones.AsNoTracking().Where(v=>v.EmpleadoId==e.Id).OrderByDescending(v=>v.Inicio).Take(100).ToListAsync(),
   Prestamos=await Db.ThPrestamos.AsNoTracking().Include(p=>p.Abonos).Where(p=>p.EmpleadoId==e.Id).OrderByDescending(p=>p.Fecha).Take(100).ToListAsync(),
   Certificados=await Db.ThCertificados.AsNoTracking().Where(c=>c.EmpleadoId==e.Id&&!c.Anulado).OrderByDescending(c=>c.Fecha).Take(100).ToListAsync()});
 }
 [HttpGet,Permiso(AccionPermiso.Imprimir)]public async Task<IActionResult> Certificado(int id)
 {
  var e=await Th.MiEmpleado();if(e==null)return NotFound();
  var c=await Db.ThCertificados.AsNoTracking().SingleOrDefaultAsync(c=>c.Id==id&&c.EmpleadoId==e.Id&&!c.Anulado);if(c==null)return NotFound();
  return View("~/Areas/TalentoHumano/Views/Certificados/Imprimir.cshtml",GestionLaboralService.Impresion(c));
 }
 [HttpGet,Permiso(AccionPermiso.Imprimir)]public async Task<IActionResult> AvisoVacaciones(int id)
 {
  var e=await Th.MiEmpleado();if(e==null)return NotFound();
  var v=await Db.ThVacaciones.AsNoTracking().SingleOrDefaultAsync(v=>v.Id==id&&v.EmpleadoId==e.Id&&v.Estado==EstadoNovedad.Aprobada);if(v==null)return NotFound();
  var r=await Th.Reporte("Comunicación de vacaciones",$"Registro VAC-{v.Id:D6}");r.Parrafos=[$"Colaborador: {e.NombreCompleto}. Identificación: {e.NumeroIdentificacion}.",$"Vacaciones aprobadas del {v.Inicio:dd/MM/yyyy} al {v.Fin:dd/MM/yyyy}. Días hábiles: {v.DiasHabiles:0.##}.",$"Período causado: {v.CausacionInicio:dd/MM/yyyy} a {v.CausacionFin:dd/MM/yyyy}. Reintegro: {v.Reintegro:dd/MM/yyyy}."];return Imprimir(r);
 }
 [HttpGet,Permiso(AccionPermiso.Crear)]public async Task<IActionResult>Cargar(){var e=await Th.MiEmpleado();if(e==null){TempData["Error"]="Tu cuenta necesita una ficha activa de colaborador vinculada.";return RedirectToAction(nameof(Index));}ViewBag.Portal=true;return View("~/Areas/TalentoHumano/Views/Documentos/Cargar.cshtml",new DocumentoCarga{EmpleadoId=e.Id});}
 [HttpPost,Permiso(AccionPermiso.Crear),RequestSizeLimit(11*1024*1024)]public async Task<IActionResult>Cargar(DocumentoCarga x)
 {
  ViewBag.Portal=true;ThDocumento? file=null;
  if(ModelState.IsValid)try{var e=await Th.ExigirMiEmpleado();x.EmpleadoId=e.Id;if(await Db.ThDocumentos.CountAsync(d=>d.EmpleadoId==e.Id&&d.Estado!=EstadoDocumento.Anulado)>=200)throw new ReglaThException("Has alcanzado 200 documentos activos. Contacta a Talento Humano para revisar tu archivo.");file=await archivos.Guardar(x.Archivo!,x.Titulo,x.Categoria,Nav.UsuarioId,e.Id,null);Db.ThDocumentos.Add(file);await Db.SaveChangesAsync();TempData["Mensaje"]="Archivo recibido. Talento Humano revisará el documento.";return RedirectToAction(nameof(Index));}catch(Exception ex)when(Controlado(ex)){if(file!=null)archivos.Descartar(file);Error(ex);}return View("~/Areas/TalentoHumano/Views/Documentos/Cargar.cshtml",x);
 }
 [HttpGet]public async Task<IActionResult>DescargarDocumento(int id)
 {
  var empleado=await Th.MiEmpleado();if(empleado==null)return NotFound();
  var d=await Db.ThDocumentos.AsNoTracking().SingleOrDefaultAsync(d=>d.Id==id&&d.EmpleadoId==empleado.Id&&d.Estado!=EstadoDocumento.Anulado&&(d.Estado==EstadoDocumento.Aprobado||d.SubidoPorId==Nav.UsuarioId));if(d==null)return NotFound();
  Response.Headers.CacheControl="private, no-store";Response.Headers["X-Content-Type-Options"]="nosniff";return PhysicalFile(archivos.Ruta(d),d.TipoContenido,d.NombreOriginal);
 }
 [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult>SolicitarDocumento(string tipo,string? detalle)=>Ejecutar(async()=>{
  var e=await Th.ExigirMiEmpleado();if(string.IsNullOrWhiteSpace(tipo)||tipo.Length>100||detalle?.Length>500)throw new ReglaThException("Ingresa un tipo de documento y una descripción de hasta 500 caracteres.");
  if(await Db.ThSolicitudes.CountAsync(s=>s.EmpleadoId==e.Id&&s.Estado=="Pendiente")>=20)throw new ReglaThException("Ya tienes 20 solicitudes pendientes. Espera su atención antes de registrar otra.");
  try{await HttpContext.RequestServices.GetRequiredService<Sigav.Services.Tickets.TicketsService>().SolicitarDesdePortal(tipo.Trim(),detalle);}catch(Sigav.Services.Tickets.TicketException ex){throw new ReglaThException(ex.Message);}},"Solicitud enviada a Talento Humano y registrada en Mis solicitudes de tickets.");
 [HttpGet,Permiso(AccionPermiso.Crear)]public async Task<IActionResult>SolicitarAusencia(){try{var e=await Th.ExigirMiEmpleado();await Opciones();ViewBag.Portal=true;return View("~/Areas/TalentoHumano/Views/Ausentismo/Registrar.cshtml",new AusenciaEntrada{EmpleadoId=e.Id,Inicio=RelojTh.Hoy.ToDateTime(new TimeOnly(7,0)),Fin=RelojTh.Hoy.ToDateTime(new TimeOnly(15,0)),Horas=8});}catch(ReglaThException ex){TempData["Error"]=ex.Message;return RedirectToAction(nameof(Index));}}
 [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult>SolicitarAusencia(AusenciaEntrada x)
 {
  var e=await Th.MiEmpleado();if(e==null)return Forbid();x.EmpleadoId=e.Id;ModelState.Remove(nameof(x.EmpleadoId));
  if(ModelState.IsValid)try
  {
   // Con acceso a la ticketera la novedad queda radicada como caso; sin él se conserva el registro directo.
   var tickets=HttpContext.RequestServices.GetRequiredService<Sigav.Services.Tickets.TicketsService>();
   if(await tickets.RecibeNovedades())try{await tickets.ReportarNovedadPortal(x,e.Id);}catch(Sigav.Services.Tickets.TicketException ex){throw new ReglaThException(ex.Message);}
   else await Th.GuardarAusencia(x,e.Id);
   TempData["Mensaje"]="Novedad enviada para revisión.";return RedirectToAction(nameof(Index));
  }catch(Exception ex)when(Controlado(ex)){Error(ex);}await Opciones();ViewBag.Portal=true;return View("~/Areas/TalentoHumano/Views/Ausentismo/Registrar.cshtml",x);
 }
 [HttpGet,Permiso(AccionPermiso.Crear)]public async Task<IActionResult>Responder(int id){try{return View(await portal.Evaluacion(id));}catch(ReglaThException){return NotFound();}}
 [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult>Responder(ResponderEvaluacion x)
 {
  if(ModelState.IsValid)try{await portal.Responder(x);TempData["Mensaje"]="Respuesta guardada correctamente.";return RedirectToAction(nameof(Index));}catch(Exception ex)when(Controlado(ex)){Error(ex);}
  try{var m=await portal.Evaluacion(x.AsignacionId);x.Asignacion=m.Asignacion;x.Preguntas=m.Preguntas;if(!x.Respuestas.Select(r=>r.PreguntaId).Order().SequenceEqual(m.Respuestas.Select(r=>r.PreguntaId).Order()))x.Respuestas=m.Respuestas;return View(x);}catch(ReglaThException){return NotFound();}
 }
 [HttpGet]public async Task<IActionResult>Induccion(int id){try{return View(await portal.Induccion(id));}catch(ReglaThException){return NotFound();}}
 [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult>CompletarPaso(int asignacionId,int pasoId,string? respuesta,bool leido)=>Ejecutar(async()=>{if(respuesta?.Length>100)throw new ReglaThException("La respuesta admite hasta 100 caracteres.");await portal.CompletarPaso(asignacionId,pasoId,respuesta,leido);},"Paso completado.","Induccion",new{id=asignacionId});
 [HttpGet,Permiso(AccionPermiso.Imprimir)]public async Task<IActionResult>Constancia()
 {
  var e=await Th.MiEmpleado();if(e==null)return NotFound();var hoy=RelojTh.Hoy;
  var c=await Db.ThContratos.AsNoTracking().Where(c=>c.EmpleadoId==e.Id&&c.Estado==EstadoContrato.Activo&&c.Inicio<=hoy&&(c.Fin==null||c.Fin>=hoy)).OrderByDescending(c=>c.Inicio).FirstOrDefaultAsync();
  if(c==null){TempData["Error"]="No tienes un contrato vigente registrado para generar la constancia. Puedes solicitar el documento a Talento Humano.";return RedirectToAction(nameof(Index));}
  var r=await Th.Reporte("Constancia de vinculación");r.Parrafos=[$"Se deja constancia de que {e.NombreCompleto}, identificado(a) con {e.TipoIdentificacion.codigo} {e.NumeroIdentificacion}, se encuentra registrado(a) en esta institución en el cargo de {e.Cargo?.Nombre??"pendiente de asignación"}.",$"Contrato número {c.Numero}, tipo {c.Tipo.Texto()}, con fecha de inicio {c.Inicio:dd/MM/yyyy}"+(c.Fin.HasValue?$" y finalización {c.Fin:dd/MM/yyyy}.":" y sin fecha final registrada."),$"Se expide a solicitud del colaborador el {RelojTh.Hoy:dd/MM/yyyy}."];
  r.Nota="Generado con los datos vigentes del sistema. Para obtener una constancia firmada, utiliza la solicitud de documentos del portal.";return Imprimir(r);
 }
 [HttpGet,Permiso(AccionPermiso.Imprimir)]public async Task<IActionResult>ConstanciaInduccion(int id)
 {
  InduccionColaborador model;try{model=await portal.Induccion(id);}catch(ReglaThException){return NotFound();}
  if(model.Asignacion.Completada==null||model.Completados.Count!=model.Pasos.Count)return NotFound();var e=await Th.ExigirMiEmpleado();var r=await Th.Reporte("Constancia de finalización de inducción");r.Parrafos=[$"{e.NombreCompleto}, identificación {e.TipoIdentificacion.codigo} {e.NumeroIdentificacion}, completó la ruta «{model.Asignacion.Ruta.Titulo}».",$"Finalización registrada el {RelojTh.Fecha(model.Asignacion.Completada.Value)}. Pasos completados: {model.Pasos.Count}."];r.Nota="Constancia generada a partir del progreso registrado en el portal institucional.";return Imprimir(r);
 }
 /// <summary>Calendario mensual propio. Nunca incluye valores salariales.</summary>
 [HttpGet]public async Task<IActionResult>Calendario([FromServices]TurnosService turnos,DateOnly? fecha)
 {
  var e=await Th.MiEmpleado();if(e==null)return NotFound();var f=fecha??RelojTh.Hoy;if(f.Year is <2000 or >2099)return BadRequest();
  var cuadro=await turnos.Cuadro(RangoTurnos.Crear("mes",f),empleadoId:e.Id);return View("~/Areas/TalentoHumano/Views/Turnos/Colaborador.cshtml",new CalendarioTurnos{Cuadro=cuadro,Fila=cuadro.Filas[0],Portal=true});
 }
 [HttpGet,Permiso(AccionPermiso.Imprimir)]public async Task<IActionResult>MisTurnos(DateOnly? mes)
 {
  var e=await Th.MiEmpleado();if(e==null)return NotFound();var m=mes??RelojTh.Hoy;var inicio=RelojTh.Inicio(new DateOnly(m.Year,m.Month,1));var fin=inicio.AddMonths(1);var rows=await Db.ThTurnos.AsNoTracking().Where(t=>t.EmpleadoId==e.Id&&!t.Anulado&&t.Inicio<fin&&t.Fin>inicio).OrderBy(t=>t.Inicio).ToListAsync();var r=await Th.Reporte("Programación individual de turnos",e.NombreCompleto+" · "+e.NumeroIdentificacion+" · "+inicio.ToString("yyyy-MM"));r.Columnas=["Tipo","Inicio","Fin","Descanso (min)"];r.Filas=rows.Select(t=>new List<string>{t.Tipo,RelojTh.Fecha(t.Inicio),RelojTh.Fecha(t.Fin),t.DescansoMinutos.ToString()}).ToList();return Imprimir(r);
 }
}

