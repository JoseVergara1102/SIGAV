using Microsoft.EntityFrameworkCore;
using Sigav.Areas.Tickets.Models;
namespace Sigav.Services.Tickets;
public partial class TicketsService
{
 public static (DateOnly Desde,DateOnly Hasta) RangoAuditoria(DateTime? desde,DateTime? hasta)
 {
  var hoy=DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(-5)).DateTime);var fin=hasta.HasValue?DateOnly.FromDateTime(hasta.Value):hoy;var inicio=desde.HasValue?DateOnly.FromDateTime(desde.Value):new DateOnly(fin.Year,fin.Month,1).AddMonths(-5);
  if(inicio.Year<2000||fin.Year>2099||inicio>fin)throw new TicketException(400,"Selecciona un período válido entre los años 2000 y 2099.");return(inicio,fin);
 }
 private static DateTimeOffset FechaLocal(DateOnly fecha)=>new(fecha.ToDateTime(TimeOnly.MinValue),TimeSpan.FromHours(-5));
 private async Task<IQueryable<TkTicket>> AmbitoAuditoria(int? areaId,bool exportar)
 {
  var q=await ConsultaIndicadores(exportar);
  if(areaId.HasValue){if(!await Global()&&!(await AreasIndicadoresPermitidas(exportar)).Contains(areaId.Value))throw new TicketException(403,"El rol no permite indicadores de esta área.");if(!await db.TkAreas.AnyAsync(a=>a.Id==areaId))throw new TicketException(400,"Área no encontrada.");q=q.Where(t=>t.AreaId==areaId);}
  return q;
 }
 private static IQueryable<TkTicket> Cohorte(IQueryable<TkTicket> q,DateOnly desde,DateOnly hasta){var inicio=FechaLocal(desde);var fin=FechaLocal(hasta.AddDays(1));return q.Where(t=>t.Creado>=inicio&&t.Creado<fin);}
 private static Task<List<MetricasTicket>> Medir(IQueryable<TkTicket> q,DateTimeOffset corte)
 {
  var proximo=corte.AddHours(24);
  return q.GroupBy(t=>new{t.AreaId,t.Area.Nombre}).OrderBy(g=>g.Key.Nombre).Select(g=>new MetricasTicket{
   AreaId=g.Key.AreaId,Area=g.Key.Nombre,Total=g.Count(),
   Abiertos=g.Count(t=>t.Estado!="Resuelto"&&t.Estado!="Cerrado"&&t.Estado!="Cancelado"),Resueltos=g.Count(t=>t.Estado=="Resuelto"||t.Estado=="Cerrado"),Cancelados=g.Count(t=>t.Estado=="Cancelado"),
   Vencidos=g.Count(t=>t.Estado!="Resuelto"&&t.Estado!="Cerrado"&&t.Estado!="Cancelado"&&t.VenceResolucion<corte),Espera=g.Count(t=>t.Estado=="En espera"),
   SinAsignar=g.Count(t=>t.Estado!="Resuelto"&&t.Estado!="Cerrado"&&t.Estado!="Cancelado"&&t.AsignadoId==null),SinRespuesta=g.Count(t=>t.Estado!="Resuelto"&&t.Estado!="Cerrado"&&t.Estado!="Cancelado"&&t.PrimeraRespuesta==null),
   RespuestaVencida=g.Count(t=>t.Estado!="Cancelado"&&t.PrimeraRespuesta==null&&t.VenceRespuesta<corte),PorVencer=g.Count(t=>t.Estado!="Resuelto"&&t.Estado!="Cerrado"&&t.Estado!="Cancelado"&&t.VenceResolucion>=corte&&t.VenceResolucion<=proximo),
   RespuestaEvaluables=g.Count(t=>t.Estado!="Cancelado"&&(t.PrimeraRespuesta!=null||t.VenceRespuesta<corte)),RespuestaCumplida=g.Count(t=>t.Estado!="Cancelado"&&t.PrimeraRespuesta>=t.Creado&&t.PrimeraRespuesta<=t.VenceRespuesta),Respondidos=g.Count(t=>t.Estado!="Cancelado"&&t.PrimeraRespuesta!=null),
   ResolucionEvaluables=g.Count(t=>t.Estado!="Cancelado"&&(t.Estado=="Resuelto"||t.Estado=="Cerrado"||t.VenceResolucion<corte)),ResolucionCumplida=g.Count(t=>(t.Estado=="Resuelto"||t.Estado=="Cerrado")&&t.Resuelto>=t.Creado&&t.Resuelto<=t.VenceResolucion),
   Reabiertos=g.Count(t=>t.Estado!="Cancelado"&&t.Reaperturas>0),Reaperturas=g.Sum(t=>t.Estado!="Cancelado"?t.Reaperturas:0),
   Valorados=g.Count(t=>(t.Estado=="Resuelto"||t.Estado=="Cerrado")&&t.Calificacion!=null),Insatisfechos=g.Count(t=>(t.Estado=="Resuelto"||t.Estado=="Cerrado")&&t.Calificacion<=2),
   MuestrasRespuesta=g.Count(t=>t.Estado!="Cancelado"&&t.PrimeraRespuesta>=t.Creado),MuestrasResolucion=g.Count(t=>(t.Estado=="Resuelto"||t.Estado=="Cerrado")&&t.Resuelto>=t.Creado),
   MinutosRespuesta=g.Average(t=>t.Estado!="Cancelado"&&t.PrimeraRespuesta>=t.Creado?(double?)EF.Functions.DateDiffSecond(t.Creado,t.PrimeraRespuesta)/60:null),
   MinutosResolucion=g.Average(t=>(t.Estado=="Resuelto"||t.Estado=="Cerrado")&&t.Resuelto>=t.Creado?(double?)EF.Functions.DateDiffSecond(t.Creado,t.Resuelto)/60:null),
   Satisfaccion=g.Average(t=>(t.Estado=="Resuelto"||t.Estado=="Cerrado")?(double?)t.Calificacion:null),
   DatosInconsistentes=g.Count(t=>t.PrimeraRespuesta<t.Creado||t.Resuelto<t.Creado||t.VenceRespuesta<t.Creado||t.VenceResolucion<t.Creado||(t.Estado=="Resuelto"||t.Estado=="Cerrado")&&(t.Resuelto==null||t.PrimeraRespuesta==null)||t.Estado=="Cerrado"&&t.Cerrado==null)
  }).ToListAsync();
 }
 public async Task<AuditoriaTickets> Auditoria(DateTime? desde,DateTime? hasta,int? areaId,bool exportar=false)
 {
  var r=RangoAuditoria(desde,hasta);var corte=DateTimeOffset.UtcNow;var ambito=await AmbitoAuditoria(areaId,exportar);var q=Cohorte(ambito,r.Desde,r.Hasta);var inicio=FechaLocal(r.Desde);var fin=FechaLocal(r.Hasta.AddDays(1));
  var abiertos=ambito.Where(t=>t.Estado!="Resuelto"&&t.Estado!="Cerrado"&&t.Estado!="Cancelado");
  var m=new AuditoriaTickets{Desde=r.Desde,Hasta=r.Hasta,AreaId=areaId,Corte=corte,Areas=await Medir(q,corte),AbiertosActuales=await abiertos.CountAsync(),VencidosActuales=await abiertos.CountAsync(t=>t.VenceResolucion<corte),ResolucionesPeriodo=await ambito.CountAsync(t=>(t.Estado=="Resuelto"||t.Estado=="Cerrado")&&t.Resuelto>=inicio&&t.Resuelto<fin)};
  foreach(var area in (await AreasIndicadores(exportar)).Where(a=>areaId==null||a.Id==areaId))if(!m.Areas.Any(a=>a.AreaId==area.Id))m.Areas.Add(new(){AreaId=area.Id,Area=area.Nombre});m.Areas=m.Areas.OrderBy(a=>a.Area).ToList();
  m.Categorias=await q.GroupBy(t=>new{t.Categoria.Nombre,Area=t.Area.Nombre}).OrderByDescending(g=>g.Count()).ThenBy(g=>g.Key.Nombre).Take(10).Select(g=>new DistribucionTicket(g.Key.Area+" · "+g.Key.Nombre,g.Count(),g.Count(t=>t.Estado!="Resuelto"&&t.Estado!="Cerrado"&&t.Estado!="Cancelado"),g.Count(t=>t.Estado!="Resuelto"&&t.Estado!="Cerrado"&&t.Estado!="Cancelado"&&t.VenceResolucion<corte))).ToListAsync();
  m.Agentes=await q.GroupBy(t=>new{t.AsignadoId,Nombre=t.Asignado==null?"Sin asignar":t.Asignado.nombre??t.Asignado.usuario,Area=t.Area.Nombre}).OrderByDescending(g=>g.Count(t=>t.Estado!="Resuelto"&&t.Estado!="Cerrado"&&t.Estado!="Cancelado")).ThenBy(g=>g.Key.Nombre).Take(10).Select(g=>new DistribucionTicket(g.Key.Area+" · "+g.Key.Nombre,g.Count(),g.Count(t=>t.Estado!="Resuelto"&&t.Estado!="Cerrado"&&t.Estado!="Cancelado"),g.Count(t=>t.Estado!="Resuelto"&&t.Estado!="Cerrado"&&t.Estado!="Cancelado"&&t.VenceResolucion<corte))).ToListAsync();
  m.Prioridades=await q.GroupBy(t=>new{t.Prioridad.Nombre,t.Prioridad.Nivel}).OrderByDescending(g=>g.Key.Nivel).Select(g=>new DistribucionTicket(g.Key.Nombre,g.Count(),g.Count(t=>t.Estado!="Resuelto"&&t.Estado!="Cerrado"&&t.Estado!="Cancelado"),g.Count(t=>t.Estado!="Resuelto"&&t.Estado!="Cerrado"&&t.Estado!="Cancelado"&&t.VenceResolucion<corte))).ToListAsync();
  var pendientes=q.Where(t=>t.Estado!="Resuelto"&&t.Estado!="Cerrado"&&t.Estado!="Cancelado");var d2=corte.AddDays(-2);var d7=corte.AddDays(-7);var d30=corte.AddDays(-30);
  m.Antiguedad=[new("Hasta 2 días",await pendientes.CountAsync(t=>t.Creado>=d2),0,0),new("Más de 2 a 7 días",await pendientes.CountAsync(t=>t.Creado<d2&&t.Creado>=d7),0,0),new("Más de 7 a 30 días",await pendientes.CountAsync(t=>t.Creado<d7&&t.Creado>=d30),0,0),new("Más de 30 días",await pendientes.CountAsync(t=>t.Creado<d30),0,0)];
  var ultimo=new DateOnly(r.Hasta.Year,r.Hasta.Month,1);var primerMes=new DateOnly(r.Desde.Year,r.Desde.Month,1);if(primerMes<ultimo.AddMonths(-11))primerMes=ultimo.AddMonths(-11);
  for(var mes=primerMes;mes<=ultimo;mes=mes.AddMonths(1)){
   var a=FechaLocal(mes<r.Desde?r.Desde:mes);var b=FechaLocal(mes.AddMonths(1)>r.Hasta.AddDays(1)?r.Hasta.AddDays(1):mes.AddMonths(1));
   var datos=await ambito.Where(t=>t.Creado>=a&&t.Creado<b||((t.Estado=="Resuelto"||t.Estado=="Cerrado")&&t.Resuelto>=a&&t.Resuelto<b)).GroupBy(t=>1).Select(g=>new{Entradas=g.Count(t=>t.Creado>=a&&t.Creado<b),Salidas=g.Count(t=>(t.Estado=="Resuelto"||t.Estado=="Cerrado")&&t.Resuelto>=a&&t.Resuelto<b)}).SingleOrDefaultAsync();
   m.Tendencia.Add(new(mes.ToString("MMM yy",System.Globalization.CultureInfo.GetCultureInfo("es-CO")),datos?.Entradas??0,datos?.Salidas??0));
  }
  return m;
 }
 private static IQueryable<TkTicket> FiltroAuditoria(IQueryable<TkTicket> q,string filtro,DateTimeOffset corte)=>filtro switch{
  "vencidos"=>q.Where(t=>t.Estado!="Resuelto"&&t.Estado!="Cerrado"&&t.Estado!="Cancelado"&&t.VenceResolucion<corte),
  "sinasignar"=>q.Where(t=>t.Estado!="Resuelto"&&t.Estado!="Cerrado"&&t.Estado!="Cancelado"&&t.AsignadoId==null),
  "sinrespuesta"=>q.Where(t=>t.Estado!="Cancelado"&&t.PrimeraRespuesta==null&&t.VenceRespuesta<corte),
  "reabiertos"=>q.Where(t=>t.Estado!="Cancelado"&&t.Reaperturas>0),
  "insatisfechos"=>q.Where(t=>(t.Estado=="Resuelto"||t.Estado=="Cerrado")&&t.Calificacion<=2),
  "datos"=>q.Where(t=>t.PrimeraRespuesta<t.Creado||t.Resuelto<t.Creado||t.VenceRespuesta<t.Creado||t.VenceResolucion<t.Creado||(t.Estado=="Resuelto"||t.Estado=="Cerrado")&&(t.Resuelto==null||t.PrimeraRespuesta==null)||t.Estado=="Cerrado"&&t.Cerrado==null),
  "todos"=>q,_=>throw new TicketException(400,"Filtro de auditoría no válido.")};
 public async Task<CasosAuditoriaTickets> CasosAuditoria(DateTime? desde,DateTime? hasta,int? areaId,string filtro,int pagina,bool exportar=false)
 {
  var r=RangoAuditoria(desde,hasta);var corte=DateTimeOffset.UtcNow;var q=FiltroAuditoria(Cohorte(await AmbitoAuditoria(areaId,exportar),r.Desde,r.Hasta),filtro,corte);var total=await q.CountAsync();if(exportar&&total>50000)throw new TicketException(400,"La exportación supera 50000 casos. Reduce el período o filtra un área.");pagina=Math.Clamp(pagina,1,Math.Max(1,(total+14)/15));
  return new(){Desde=r.Desde,Hasta=r.Hasta,AreaId=areaId,Filtro=filtro,Pagina=pagina,Total=total,Corte=corte,Filas=await Ficha(q).OrderBy(t=>t.Creado).ThenBy(t=>t.Id).Skip(exportar?0:(pagina-1)*15).Take(exportar?50000:15).ToListAsync()};
 }
}
