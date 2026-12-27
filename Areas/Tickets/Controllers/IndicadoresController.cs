using Microsoft.AspNetCore.Mvc;
using Sigav.Security;
using Sigav.Models.Navegacion;
using Sigav.Services.Tickets;
using Sigav.Services.Calidad;
using Sigav.Services.TalentoHumano;
using Sigav.Areas.TalentoHumano.Models;
namespace Sigav.Areas.Tickets.Controllers;
[Area("Tickets"),Modulo("tk.indicadores"),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public class IndicadoresController(TicketsService tickets):Controller
{
 [HttpGet]public async Task<IActionResult> Index(DateTime? desde,DateTime? hasta,int? areaId){if(!ModelState.IsValid)return BadRequest(new ValidationProblemDetails(ModelState));ViewBag.Areas=await tickets.AreasIndicadores();return View(await tickets.Estadisticas(desde,hasta,areaId));}
 private async Task<ReporteInstitucional> Informe(DateTime? desde,DateTime? hasta,int? areaId,TalentoHumanoService reportero,bool numeros)
 {
  var m=await tickets.Estadisticas(desde,hasta,areaId,true);var areas=areaId.HasValue?string.Join(", ",m.Indicadores.Areas.Select(a=>a.Area)):"todas las áreas autorizadas";
  var r=await reportero.Reporte("Indicadores de la mesa de servicio",$"Casos radicados del {m.Indicadores.Desde:dd/MM/yyyy} al {m.Indicadores.Hasta:dd/MM/yyyy} · Área: {areas}");TicketsService.LlenarInforme(r,m,numeros);Response.Headers.CacheControl="private, no-store";return r;
 }
 // El informe reúne los mismos datos que la exportación, por eso exige el mismo permiso.
 [HttpGet,Permiso(AccionPermiso.Exportar)]public async Task<IActionResult> Imprimir(DateTime? desde,DateTime? hasta,int? areaId,[FromServices]TalentoHumanoService reportero){if(!ModelState.IsValid)return BadRequest(new ValidationProblemDetails(ModelState));return View("~/Views/Shared/Reportes/Tabla.cshtml",await Informe(desde,hasta,areaId,reportero,false));}
 [HttpGet,Permiso(AccionPermiso.Exportar)]public async Task<IActionResult> Excel(DateTime? desde,DateTime? hasta,int? areaId,[FromServices]TalentoHumanoService reportero,[FromServices]ExcelThService excel)
 {
  if(!ModelState.IsValid)return BadRequest(new ValidationProblemDetails(ModelState));var rango=TicketsService.RangoAuditoria(desde,hasta);
  return File(await excel.Crear(await Informe(desde,hasta,areaId,reportero,true)),"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",$"Indicadores-tickets-{rango.Desde:yyyyMMdd}-{rango.Hasta:yyyyMMdd}.xlsx");
 }
 [HttpGet]public async Task<IActionResult> Casos(DateTime? desde,DateTime? hasta,int? areaId,string filtro="todos",int pagina=1){if(!ModelState.IsValid)return BadRequest(new ValidationProblemDetails(ModelState));return View(await tickets.CasosAuditoria(desde,hasta,areaId,filtro,pagina));}
 private static string N(double? n)=>n?.ToString("0.00",System.Globalization.CultureInfo.InvariantCulture)??"";
 private static string P(decimal? n)=>n?.ToString("0.00",System.Globalization.CultureInfo.InvariantCulture)??"";
 private FileContentResult Csv(IEnumerable<string[]> filas,string nombre)
 {
  var texto=new System.Text.StringBuilder();foreach(var fila in filas)texto.AppendLine(string.Join(";",fila.Select(ConsultaCalidad.CeldaCsv)));Response.Headers.CacheControl="no-store";return File(System.Text.Encoding.UTF8.GetPreamble().Concat(System.Text.Encoding.UTF8.GetBytes(texto.ToString())).ToArray(),"text/csv; charset=utf-8",nombre);
 }
 [HttpGet,Permiso(AccionPermiso.Exportar)]public async Task<IActionResult> Exportar(DateTime? desde,DateTime? hasta,int? areaId)
 {
  if(!ModelState.IsValid)return BadRequest(new ValidationProblemDetails(ModelState));var m=await tickets.Auditoria(desde,hasta,areaId,true);
  var filas=new List<string[]>{new[]{"Área","Desde radicación","Hasta radicación","Corte Colombia","Radicados","Abiertos","Resueltos","Cancelados","Vencidos","En espera","Sin asignar abiertos","Sin respuesta abiertos","Respuesta vencida sin responder","Vence resolución en 24 h","Respondidos","Respuesta dentro del SLA","Respuesta evaluables","SLA respuesta %","Resolución dentro del SLA","Resolución evaluables","SLA resolución %","Promedio respuesta horas","Muestras respuesta","Promedio resolución horas","Muestras resolución","Casos con reapertura","Total reaperturas","Satisfacción","Valoraciones","Valoraciones de 1 o 2","Alertas de datos"}};
  foreach(var x in m.Areas)filas.Add([x.Area,m.Desde.ToString("yyyy-MM-dd"),m.Hasta.ToString("yyyy-MM-dd"),m.Corte.ToOffset(TimeSpan.FromHours(-5)).ToString("yyyy-MM-dd HH:mm:ss"),x.Total.ToString(),x.Abiertos.ToString(),x.Resueltos.ToString(),x.Cancelados.ToString(),x.Vencidos.ToString(),x.Espera.ToString(),x.SinAsignar.ToString(),x.SinRespuesta.ToString(),x.RespuestaVencida.ToString(),x.PorVencer.ToString(),x.Respondidos.ToString(),x.RespuestaCumplida.ToString(),x.RespuestaEvaluables.ToString(),P(x.SlaRespuesta),x.ResolucionCumplida.ToString(),x.ResolucionEvaluables.ToString(),P(x.SlaResolucion),N(x.MinutosRespuesta/60),x.MuestrasRespuesta.ToString(),N(x.MinutosResolucion/60),x.MuestrasResolucion.ToString(),x.Reabiertos.ToString(),x.Reaperturas.ToString(),N(x.Satisfaccion),x.Valorados.ToString(),x.Insatisfechos.ToString(),x.DatosInconsistentes.ToString()]);
  return Csv(filas,$"Indicadores-tickets-{m.Desde:yyyyMMdd}-{m.Hasta:yyyyMMdd}.csv");
 }
 [HttpGet,Permiso(AccionPermiso.Exportar)]public async Task<IActionResult> ExportarCasos(DateTime? desde,DateTime? hasta,int? areaId,string filtro="todos")
 {
  if(!ModelState.IsValid)return BadRequest(new ValidationProblemDetails(ModelState));var m=await tickets.CasosAuditoria(desde,hasta,areaId,filtro,1,true);string F(DateTimeOffset? f)=>f?.ToOffset(TimeSpan.FromHours(-5)).ToString("yyyy-MM-dd HH:mm:ss")??"";
  var filas=new List<string[]>{new[]{"Caso","Área actual","Categoría","Prioridad","Estado al corte","Agente actual","Radicación Colombia","Plazo respuesta","Primera respuesta","Plazo resolución","Resolución vigente","Cierre vigente","Reaperturas","Calificación","Corte Colombia"}};
  foreach(var t in m.Filas)filas.Add([t.Codigo,t.Area.Nombre,t.Categoria.Nombre,t.Prioridad.Nombre,t.Estado,t.Asignado?.nombre??t.Asignado?.usuario??"Sin asignar",F(t.Creado),F(t.VenceRespuesta),F(t.PrimeraRespuesta),F(t.VenceResolucion),F(t.Resuelto),F(t.Cerrado),t.Reaperturas.ToString(),t.Calificacion?.ToString()??"",F(m.Corte)]);
  return Csv(filas,$"Auditoria-tickets-{filtro}-{m.Desde:yyyyMMdd}-{m.Hasta:yyyyMMdd}.csv");
 }
}

