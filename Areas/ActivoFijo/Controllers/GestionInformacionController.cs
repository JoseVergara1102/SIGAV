using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services;
using Sigav.Services.ActivoFijo;
using Sigav.Services.TalentoHumano;
namespace Sigav.Areas.ActivoFijo.Controllers;

[Modulo("af.sistemas.gestion")]
public class GestionInformacionController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,ILogger<GestionInformacionController> log,GestionInformacionService gestion,ArchivoActivoService archivos,Sigav.Services.Tickets.TicketsService tickets):AfController(db,nav,af,r,log)
{
 private static DateOnly? MesValido(int? anio,int? mes){var hoy=ActivoFijoService.Hoy;var a=anio??hoy.Year;var m=mes??hoy.Month;return a is >=2000 and <=2099&&m is >=1 and <=12?new DateOnly(a,m,1):null;}
 [HttpGet]public async Task<IActionResult> Index(int? anio,int? mes)
 {
  var f=MesValido(anio,mes);if(f==null)return BadRequest("Selecciona un mes y año válidos.");var inicio=f.Value;var fin=inicio.AddMonths(1);var hoy=ActivoFijoService.Hoy;
  var q=Db.AfGestionesInformacion.AsNoTracking();var abiertos=q.Where(g=>g.Estado==EstadoGi.Programado||g.Estado==EstadoGi.EnCurso);
  return View(new PanelGi{Mes=inicio,Pendientes=await abiertos.GroupBy(g=>g.Proceso).Select(g=>new{Proceso=g.Key,Total=g.Count()}).ToDictionaryAsync(g=>g.Proceso,g=>g.Total),Programados=await abiertos.CountAsync(g=>g.Estado==EstadoGi.Programado),EnCurso=await abiertos.CountAsync(g=>g.Estado==EstadoGi.EnCurso),Vencidos=await abiertos.CountAsync(g=>g.Limite<hoy),FinalizadosMes=await q.CountAsync(g=>g.Estado==EstadoGi.Finalizado&&g.Ejecutada>=inicio&&g.Ejecutada<fin),Prioridades=await abiertos.OrderBy(g=>g.Limite).ThenBy(g=>g.Id).Take(10).ToListAsync()});
 }
 [HttpGet]public IActionResult Procedimiento(ProcesoGi proceso){if(!Enum.IsDefined(proceso))return BadRequest();return View(ProcedimientosGi.Obtener(proceso));}
 [HttpGet]public async Task<IActionResult> Agenda(int? anio,int? mes,ProcesoGi? proceso)
 {
  var f=MesValido(anio,mes);if(f==null||proceso.HasValue&&!Enum.IsDefined(proceso.Value))return BadRequest();
  var inicio=f.Value.AddDays(-((int)f.Value.DayOfWeek+6)%7);var fin=inicio.AddDays(42);
  var consulta=Db.AfGestionesInformacion.AsNoTracking().Where(g=>g.Limite>=inicio&&g.Limite<fin&&(proceso==null||g.Proceso==proceso));
  return View(new AgendaGi{Mes=f.Value,Inicio=inicio,Fin=fin,Proceso=proceso,Total=await consulta.CountAsync(),Filas=await consulta.OrderBy(g=>g.Limite).ThenBy(g=>g.Id).Take(1000).ToListAsync()});
 }
 [HttpGet]public async Task<IActionResult> Registros(ProcesoGi? proceso,EstadoGi? estado,int? anio,int? mes,string? q,bool vencidos=false,int pagina=1)
 {
  var a=anio??ActivoFijoService.Hoy.Year;if(a is <2000 or >2099||mes is <1 or >12||proceso.HasValue&&!Enum.IsDefined(proceso.Value)||estado.HasValue&&!Enum.IsDefined(estado.Value))return BadRequest();
  q=q?.Trim();if(q?.Length>150)return BadRequest();pagina=Math.Clamp(pagina,1,100000);
  var inicio=new DateOnly(a,mes??1,1);var fin=mes.HasValue?inicio.AddMonths(1):inicio.AddYears(1);
  var consulta=Db.AfGestionesInformacion.AsNoTracking().Where(g=>(proceso==null||g.Proceso==proceso)&&(estado==null||g.Estado==estado)&&(q==null||q==""||g.Titulo.Contains(q)||g.Responsable.Contains(q)||g.Unidad.Contains(q)));
  consulta=vencidos?consulta.Where(g=>g.Limite<ActivoFijoService.Hoy&&(g.Estado==EstadoGi.Programado||g.Estado==EstadoGi.EnCurso)):consulta.Where(g=>g.Limite>=inicio&&g.Limite<fin);
  return View(new ListaGi{Proceso=proceso,Estado=estado,Anio=a,Mes=mes,Q=q,Vencidos=vencidos,Pagina=pagina,Total=await consulta.CountAsync(),Filas=await consulta.OrderBy(g=>g.Limite).ThenBy(g=>g.Id).Skip((pagina-1)*15).Take(15).ToListAsync()});
 }
 [HttpGet,Permiso(AccionPermiso.Crear)]public IActionResult Registrar(ProcesoGi proceso=ProcesoGi.Planeacion,DateOnly? fecha=null)
 {
  if(!Enum.IsDefined(proceso)||fecha.HasValue&&fecha.Value.Year is <2000 or >2099)return BadRequest();var dia=fecha??ActivoFijoService.Hoy;return View("Editar",new GestionGiEntrada{Proceso=proceso,Fecha=dia,Limite=dia,Responsable=User.Identity?.Name??"",Unidad="Gestión de la Información"});
 }
 [HttpGet,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Editar(int id){var g=await gestion.Obtener(id);if(g.Estado is EstadoGi.Finalizado or EstadoGi.Anulado)return RedirectToAction(nameof(Detalle),new{id});return View(GestionInformacionService.Entrada(g));}
 [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Registrar(GestionGiEntrada x){x.Id=0;return Guardar(x);}
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Editar(GestionGiEntrada x)=>Guardar(x);
 private async Task<IActionResult> Guardar(GestionGiEntrada x)
 {
  if(!Enum.IsDefined(x.Proceso))return BadRequest();
  if(ModelState.IsValid)try{var id=await gestion.Guardar(x);TempData["Mensaje"]="Actividad y formulario del procedimiento guardados.";return RedirectToAction(nameof(Detalle),new{id});}catch(Exception ex)when(Controlado(ex)){Error(ex);}
  return View("Editar",x);
 }
 [HttpGet]public async Task<IActionResult> Detalle(int id)=>View(await gestion.Obtener(id));
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Seguimiento(int id,string version,string nota)=>Ejecutar(()=>gestion.Seguir(id,version,nota),"Seguimiento incorporado al historial.",nameof(Detalle),new{id});
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Iniciar(int id,string version)=>Ejecutar(()=>gestion.Cambiar(id,version,EstadoGi.EnCurso,null),"Actividad iniciada.",nameof(Detalle),new{id});
 [HttpPost,Permiso(AccionPermiso.Aprobar)]public Task<IActionResult> Finalizar(int id,string version,string resultado)=>Ejecutar(()=>gestion.Cambiar(id,version,EstadoGi.Finalizado,resultado),"Actividad finalizada con resultado y evidencias.",nameof(Detalle),new{id});
 [HttpPost,Permiso(AccionPermiso.Anular)]public Task<IActionResult> Anular(int id,string version,string resultado)=>Ejecutar(()=>gestion.Cambiar(id,version,EstadoGi.Anulado,resultado),"Actividad anulada; historial conservado.",nameof(Detalle),new{id});
 [HttpPost,Permiso(AccionPermiso.Editar),RequestSizeLimit(11*1024*1024)]public async Task<IActionResult> Adjuntar(int id,string version,IFormFile? archivo)
 {
  AfAdjunto? guardado=null;
  try{if(archivo==null)throw new ReglaThException("Selecciona el documento de evidencia.");var g=await gestion.Obtener(id);if(g.Estado is EstadoGi.Finalizado or EstadoGi.Anulado)throw new ReglaThException("El registro está cerrado.");guardado=await archivos.Guardar(archivo,0,CategoriaAdjuntoAf.Otro,Nav.UsuarioId);await gestion.Adjuntar(id,version,guardado);TempData["Mensaje"]="Evidencia almacenada en el archivo privado.";}
  catch(Exception ex)when(Controlado(ex)){if(guardado!=null)archivos.Descartar(guardado);Error(ex);TempData["Error"]=ViewData["Error"];}
  return RedirectToAction(nameof(Detalle),new{id});
 }
 [HttpGet]public async Task<IActionResult> Descargar(int id)
 {
  var a=await Db.AfEvidenciasGi.AsNoTracking().SingleOrDefaultAsync(a=>a.Id==id);if(a==null)return NotFound();Response.Headers["X-Content-Type-Options"]="nosniff";return PhysicalFile(archivos.Ruta(new(){Clave=a.Clave}),a.TipoContenido,a.Nombre);
 }
 [HttpGet,Permiso(AccionPermiso.Imprimir)]public async Task<IActionResult> Acta(int id)
 {
  var g=await gestion.Obtener(id);var p=ProcedimientosGi.Obtener(g.Proceso);var reporte=await Reporte("Registro de Gestión de la Información",$"GI-{g.Id:D6} · {p.Codigo} · {p.Nombre}");
  reporte.Parrafos=[$"Actividad: {g.Titulo}. Estado: {ProcedimientosGi.Estado(g.Estado)}.",$"Responsable: {g.Responsable}. Unidad: {g.Unidad}. Solicitante: {g.Solicitante}.",$"Inicio previsto: {g.Fecha:dd/MM/yyyy}. Límite: {g.Limite:dd/MM/yyyy}. Próxima ejecución sugerida: {g.ProximaFecha:dd/MM/yyyy}.",g.Descripcion];
  foreach(var c in p.Campos)reporte.Parrafos.Add(c.Nombre+": "+g.Datos.GetValueOrDefault(c.Clave));
  reporte.Parrafos.Add("Resultado: "+g.Resultado);reporte.Parrafos.Add($"Cierre: {g.Cierre:dd/MM/yyyy HH:mm}. Registrado por: {g.Usuario.nombre??g.Usuario.usuario}. Cerrado por: {g.CerradoPor?.nombre??g.CerradoPor?.usuario}.");
  reporte.Columnas=["Fecha","Acción","Responsable del registro","Seguimiento"];reporte.Filas=g.Seguimientos.OrderBy(s=>s.Id).Select(s=>new List<string>{RelojTh.Fecha(s.Fecha),s.Accion,s.Usuario.nombre??s.Usuario.usuario,s.Nota}).ToList();
  foreach(var a in g.Evidencias)reporte.Parrafos.Add($"Evidencia: {a.Nombre} · SHA-256: {a.Sha256}");return Imprimir(reporte);
 }
 [HttpGet,Permiso(AccionPermiso.Imprimir)]public Task<IActionResult> Informe(int? anio,int? mes)=>InformeMensual(anio,mes,false);
 [HttpGet,Permiso(AccionPermiso.Imprimir)]public async Task<IActionResult> PlanAnual(int? anio)
 {
  var a=anio??ActivoFijoService.Hoy.Year;if(a is <2000 or >2099)return BadRequest();var inicio=new DateOnly(a,1,1);var fin=inicio.AddYears(1);
  var filas=await Db.AfGestionesInformacion.AsNoTracking().Where(g=>g.Limite>=inicio&&g.Limite<fin).OrderBy(g=>g.Limite).ThenBy(g=>g.Id).ToListAsync();
  var reporte=await Reporte("Plan de trabajo anual · Gestión de la Información",a.ToString());reporte.Parrafos=[$"Responsables de la unidad: Coordinador de Sistemas y Coordinador de Archivos. Corte de consulta: {RelojTh.Fecha(ActivoFijoService.Ahora)}.","Incluye las actividades de los ocho procedimientos cuya fecha límite está dentro del año seleccionado. Las aprobaciones, recursos y metas se documentan en el procedimiento de Planeación."];
  reporte.Columnas=["Código","Procedimiento","Actividad / alcance","Unidad","Responsable","Inicio","Límite","Estado"];
  reporte.Filas=filas.Select(g=>new List<string>{$"GI-{g.Id:D6}",ProcedimientosGi.Obtener(g.Proceso).Nombre,g.Titulo+". "+g.Descripcion,g.Unidad,g.Responsable,g.Fecha.ToString("dd/MM/yyyy"),g.Limite.ToString("dd/MM/yyyy"),ProcedimientosGi.Estado(g.Estado)}).ToList();return Imprimir(reporte);
 }
 [HttpGet,Permiso(AccionPermiso.Exportar)]public Task<IActionResult> Exportar(int? anio,int? mes)=>InformeMensual(anio,mes,true);
 private async Task<IActionResult> InformeMensual(int? anio,int? mes,bool excel)
 {
  var f=MesValido(anio,mes);if(f==null)return BadRequest();var inicio=f.Value;var fin=inicio.AddMonths(1);var reporte=await Reporte("Informe mensual · Gestión de la Información",inicio.ToString("MMMM yyyy",System.Globalization.CultureInfo.GetCultureInfo("es-CO")));
  reporte.Parrafos=[$"Destinatarios: Direccionamiento / Administración y Garantía de la Calidad. Corte de consulta: {RelojTh.Fecha(ActivoFijoService.Ahora)}.","Las actividades del plan se agrupan por fecha límite. Su cumplimiento refleja el estado al momento de consultar, incluyendo cierres posteriores al período. Las ejecuciones se agrupan por fecha real registrada. Los anulados se excluyen del denominador."];
  reporte.Columnas=["Procedimiento / indicador","Programados en el período","Finalizados de esa programación","Cumplimiento","Ejecuciones del mes"];
  foreach(var p in ProcedimientosGi.Todos){var q=Db.AfGestionesInformacion.Where(g=>g.Proceso==p.Id&&g.Estado!=EstadoGi.Anulado);var previstos=q.Where(g=>g.Limite>=inicio&&g.Limite<fin);var total=await previstos.CountAsync();var finalizados=await previstos.CountAsync(g=>g.Estado==EstadoGi.Finalizado);var ejecutados=await q.CountAsync(g=>g.Estado==EstadoGi.Finalizado&&g.Ejecutada>=inicio&&g.Ejecutada<fin);reporte.Filas.Add([p.Nombre,total.ToString(),finalizados.ToString(),total==0?"Sin programación":$"{finalizados*100m/total:N1} %",ejecutados.ToString()]);}
  var copias=await Db.AfGestionesInformacion.AsNoTracking().Where(g=>g.Proceso==ProcesoGi.Respaldos&&g.Estado==EstadoGi.Finalizado&&g.Ejecutada>=inicio&&g.Ejecutada<fin).Select(g=>g.DatosJson).ToListAsync();
  var resultados=copias.Select(c=>System.Text.Json.JsonSerializer.Deserialize<Dictionary<string,string>>(c)!.GetValueOrDefault("resultadoCopia")).ToList();
  reporte.Parrafos.Add($"Respaldos documentados por fecha real de ejecución: {resultados.Count(r=>r=="Exitosa")} exitosos, {resultados.Count(r=>r=="Fallida")} fallidos y {resultados.Count(r=>r=="Parcial")} parciales. Un registro finalizado no implica una copia exitosa.");
  if(await Nav.PuedeAsync("tk.bandeja")){
   var desde=new DateTimeOffset(inicio.ToDateTime(TimeOnly.MinValue),TimeSpan.FromHours(-5));var hasta=new DateTimeOffset(fin.ToDateTime(TimeOnly.MinValue),TimeSpan.FromHours(-5));var ahora=DateTimeOffset.UtcNow;
   var casos=(await tickets.Consulta(bandeja:true)).Where(t=>t.Area.Codigo=="SIS"&&t.Creado>=desde&&t.Creado<hasta&&t.Estado!="Cancelado");
   var n=await casos.CountAsync();var resueltos=await casos.CountAsync(t=>t.Estado=="Resuelto"||t.Estado=="Cerrado");var evaluables=casos.Where(t=>t.PrimeraRespuesta!=null||t.VenceRespuesta<=ahora);var baseRespuesta=await evaluables.CountAsync();var oportunos=await evaluables.CountAsync(t=>t.PrimeraRespuesta!=null&&t.PrimeraRespuesta<=t.VenceRespuesta);
   reporte.Parrafos.Add($"Mesa de ayuda institucional / Sistemas: {n} tickets radicados en el mes (sin cancelados), {resueltos} resueltos o cerrados al consultar. Alcance: áreas y casos autorizados para el usuario del informe.");
   reporte.Parrafos.Add($"Oportunidad de primera respuesta: {oportunos} de {baseRespuesta} casos evaluables ({(baseRespuesta==0?"sin casos evaluables":$"{oportunos*100m/baseRespuesta:N1} %")}). Se evalúan los tickets del mes con respuesta registrada o plazo de respuesta vencido; se cumple cuando la primera respuesta ocurrió dentro del plazo de servicio.");
  }
  if(await Nav.PuedeAsync("af.sistemas.mantenimientos")){var ordenes=Db.AfMantenimientos.Where(o=>o.Programada>=inicio&&o.Programada<fin&&o.Estado!=EstadoMantenimientoAf.Cancelado);var n=await ordenes.CountAsync();var completadas=await ordenes.CountAsync(o=>o.Estado==EstadoMantenimientoAf.Finalizado);reporte.Filas.Add(["Cronograma de mantenimiento de equipos",n.ToString(),completadas.ToString(),n==0?"Sin programación":$"{completadas*100m/n:N1} %","Ver órdenes y soportes de mantenimiento"]);}
  if(await Nav.PuedeAsync("af.sistemas.incidencias")){var d=inicio.ToDateTime(TimeOnly.MinValue);var h=fin.ToDateTime(TimeOnly.MinValue);var desde=new DateTimeOffset(d,TimeSpan.FromHours(-5));var hasta=new DateTimeOffset(h,TimeSpan.FromHours(-5));var soporte=await Db.AfIncidencias.CountAsync(i=>i.Fecha>=desde&&i.Fecha<hasta);reporte.Parrafos.Add($"Soportes técnicos registrados en Incidencias de Activo Fijo durante el mes: {soporte}. El informe de la mesa de ayuda institucional se consulta en Tickets; son fuentes distintas y no se suman.");}
  reporte.Nota="Informe interno basado en registros digitales. La presentación de un informe no constituye envío a entes de control ni acredita cumplimiento normativo.";
  return excel?await Excel(reporte,$"Gestion-Informacion-{inicio:yyyy-MM}"):Imprimir(reporte);
 }
}
