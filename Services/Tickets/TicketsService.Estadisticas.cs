using System.Globalization;
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Areas.Tickets.Models;
namespace Sigav.Services.Tickets;
public partial class TicketsService
{
 private static Task<List<GrupoTicket>> Agrupar(IQueryable<TkTicket> q,Expression<Func<TkTicket,string>> clave,DateTimeOffset corte,int limite)=>
  q.GroupBy(clave).OrderByDescending(g=>g.Count()).ThenBy(g=>g.Key).Take(limite).Select(g=>new GrupoTicket{
   Nombre=g.Key,Total=g.Count(),
   Abiertos=g.Count(t=>t.Estado!="Resuelto"&&t.Estado!="Cerrado"&&t.Estado!="Cancelado"),Resueltos=g.Count(t=>t.Estado=="Resuelto"||t.Estado=="Cerrado"),
   Vencidos=g.Count(t=>t.Estado!="Resuelto"&&t.Estado!="Cerrado"&&t.Estado!="Cancelado"&&t.VenceResolucion<corte),
   Evaluables=g.Count(t=>t.Estado!="Cancelado"&&(t.Estado=="Resuelto"||t.Estado=="Cerrado"||t.VenceResolucion<corte)),
   Cumplidos=g.Count(t=>(t.Estado=="Resuelto"||t.Estado=="Cerrado")&&t.Resuelto>=t.Creado&&t.Resuelto<=t.VenceResolucion),
   MinutosResolucion=g.Average(t=>(t.Estado=="Resuelto"||t.Estado=="Cerrado")&&t.Resuelto>=t.Creado?(double?)EF.Functions.DateDiffSecond(t.Creado,t.Resuelto)/60:null),
   Satisfaccion=g.Average(t=>(t.Estado=="Resuelto"||t.Estado=="Cerrado")?(double?)t.Calificacion:null)
  }).ToListAsync();
 public async Task<EstadisticasTickets> Estadisticas(DateTime? desde,DateTime? hasta,int? areaId,bool exportar=false)
 {
  var m=new EstadisticasTickets{Indicadores=await Auditoria(desde,hasta,areaId,exportar)};var i=m.Indicadores;var corte=i.Corte;var limite=exportar?1000:10;
  var ambito=await AmbitoAuditoria(areaId,exportar);var q=Cohorte(ambito,i.Desde,i.Hasta);
  // El período anterior tiene la misma cantidad de días y termina justo antes del consultado.
  m.AnteriorHasta=i.Desde.AddDays(-1);m.AnteriorDesde=i.Desde.AddDays(-(i.Hasta.DayNumber-i.Desde.DayNumber+1));
  m.Anterior=MetricasTicket.Sumar(await Medir(Cohorte(ambito,m.AnteriorDesde,m.AnteriorHasta),corte));
  m.Estados=await Agrupar(q,t=>t.Estado,corte,limite);
  m.Agentes=await Agrupar(q,t=>t.Asignado==null?"Sin asignar":(t.Asignado.nombre??t.Asignado.usuario)+" · "+t.Asignado.usuario,corte,limite);
  m.Dependencias=await Agrupar(q,t=>t.Dependencia==null?"Sin dependencia registrada":t.Dependencia.Nombre+" · "+t.Dependencia.Sede.Nombre,corte,limite);
  m.Solicitantes=await Agrupar(q,t=>(t.Solicitante.nombre??t.Solicitante.usuario)+" · "+t.Solicitante.usuario,corte,limite);
  m.Tipos=await Agrupar(q,t=>t.TipoSolicitud==null?"Sin tipo registrado":t.TipoSolicitud.Nombre,corte,limite);
  m.Categorias=await Agrupar(q,t=>t.Area.Nombre+" · "+t.Categoria.Nombre,corte,limite);
  m.Prioridades=await Agrupar(q,t=>t.Prioridad.Nombre,corte,limite);
  // El día y la hora se leen en horario de Colombia.
  foreach(var x in await q.Select(t=>EF.Functions.AtTimeZone(t.Creado,"SA Pacific Standard Time")).GroupBy(f=>new{f.Date,f.Hour}).Select(g=>new{g.Key.Date,g.Key.Hour,Total=g.Count()}).ToListAsync())
  {m.PorDia[((int)x.Date.DayOfWeek+6)%7]+=x.Total;m.PorHora[x.Hour]+=x.Total;}
  return m;
 }
 // Completa el informe institucional que se imprime o se descarga en Excel.
 public static void LlenarInforme(ReporteInstitucional r,EstadisticasTickets m,bool numeros)
 {
  var i=m.Indicadores;var t=i.Total;var cultura=numeros?CultureInfo.InvariantCulture:CultureInfo.GetCultureInfo("es-CO");
  string D(double? n)=>n?.ToString("0.0",cultura)??"";string P(decimal? n)=>n?.ToString("0.0",cultura)??"";string Pct(decimal? n)=>n.HasValue?P(n)+" %":"sin base";string Hrs(double? n)=>n.HasValue?D(n/60)+" h":"sin muestra";
  r.Columnas=["Grupo","Concepto","Cantidad radicados","Cantidad abiertos","Cantidad resueltos","Cantidad vencidos","Porcentaje resuelto a tiempo","Horas promedio de solución","Puntaje de satisfacción"];
  void Fila(string grupo,string nombre,int total,int abiertos,int resueltos,int vencidos,decimal? sla,double? minutos,double? satisfaccion)=>r.Filas.Add([grupo,nombre,total.ToString(cultura),abiertos.ToString(cultura),resueltos.ToString(cultura),vencidos.ToString(cultura),P(sla),D(minutos/60),D(satisfaccion)]);
  void Area(string grupo,string nombre,MetricasTicket x)=>Fila(grupo,nombre,x.Total,x.Abiertos,x.Resueltos,x.Vencidos,x.SlaResolucion,x.MinutosResolucion,x.Satisfaccion);
  void Grupo(string grupo,IEnumerable<GrupoTicket> filas){foreach(var x in filas)Fila(grupo,x.Nombre,x.Total,x.Abiertos,x.Resueltos,x.Vencidos,x.Sla,x.MinutosResolucion,x.Satisfaccion);}
  Area("Resumen","Período consultado",t);Area("Resumen",$"Período anterior ({m.AnteriorDesde:dd/MM/yyyy} a {m.AnteriorHasta:dd/MM/yyyy})",m.Anterior);
  foreach(var x in i.Areas)Area("Área",x.Area,x);
  Grupo("Estado",m.Estados);Grupo("Agente",m.Agentes);Grupo("Dependencia",m.Dependencias);Grupo("Solicitante",m.Solicitantes);Grupo("Tipo de solicitud",m.Tipos);Grupo("Categoría",m.Categorias);Grupo("Prioridad",m.Prioridades);
  foreach(var x in i.Tendencia)r.Filas.Add(["Mes",x.Periodo,x.Radicados.ToString(cultura),"",x.Resueltos.ToString(cultura),"","","",""]);
  for(var d=0;d<7;d++)r.Filas.Add(["Día de radicación",EstadisticasTickets.Dias[d],m.PorDia[d].ToString(cultura),"","","","","",""]);
  for(var h=0;h<24;h++)if(m.PorHora[h]>0)r.Filas.Add(["Hora de radicación",$"{h:00}:00 a {h:00}:59",m.PorHora[h].ToString(cultura),"","","","","",""]);
  r.Parrafos.Add($"Se radicaron {t.Total} casos: {t.Resueltos} resueltos, {t.Abiertos} abiertos y {t.Cancelados} cancelados. Respuesta a tiempo: {Pct(t.SlaRespuesta)}. Solución a tiempo: {Pct(t.SlaResolucion)}. Primera respuesta promedio: {Hrs(t.MinutosRespuesta)}. Solución promedio: {Hrs(t.MinutosResolucion)}.");
  r.Parrafos.Add($"En el período anterior de igual duración se radicaron {m.Anterior.Total} casos. Solución a tiempo: {Pct(m.Anterior.SlaResolucion)}.");
  r.Nota="Las horas son calendario desde la radicación. El porcentaje a tiempo cuenta como incumplidos los casos abiertos con plazo vencido y excluye los cancelados. En las filas por mes, los resueltos se cuentan por su fecha de solución. Las cifras reflejan el estado de los casos al generar el informe.";
 }
}
