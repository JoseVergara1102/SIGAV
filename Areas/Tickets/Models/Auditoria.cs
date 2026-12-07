namespace Sigav.Areas.Tickets.Models;
public class MetricasTicket
{
 public int AreaId{get;set;}public string Area{get;set;}="";
 public int Total{get;set;}public int Abiertos{get;set;}public int Resueltos{get;set;}public int Cancelados{get;set;}public int Vencidos{get;set;}
 public int Espera{get;set;}public int SinAsignar{get;set;}public int SinRespuesta{get;set;}public int RespuestaVencida{get;set;}public int PorVencer{get;set;}
 public int RespuestaEvaluables{get;set;}public int RespuestaCumplida{get;set;}public int Respondidos{get;set;}public int ResolucionEvaluables{get;set;}public int ResolucionCumplida{get;set;}
 public int Reabiertos{get;set;}public int Reaperturas{get;set;}public int Valorados{get;set;}public int Insatisfechos{get;set;}public int DatosInconsistentes{get;set;}
 public int MuestrasRespuesta{get;set;}public int MuestrasResolucion{get;set;}public double? MinutosRespuesta{get;set;}public double? MinutosResolucion{get;set;}public double? Satisfaccion{get;set;}
 public decimal? SlaRespuesta=>Porcentaje(RespuestaCumplida,RespuestaEvaluables);public decimal? SlaResolucion=>Porcentaje(ResolucionCumplida,ResolucionEvaluables);
 public static decimal? Porcentaje(int n,int d)=>d>0?100m*n/d:null;
 public static MetricasTicket Sumar(IEnumerable<MetricasTicket> origen)
 {
  var filas=origen.ToList();var m=new MetricasTicket{Area="Total autorizado"};
  foreach(var p in typeof(MetricasTicket).GetProperties().Where(p=>p.PropertyType==typeof(int)&&p.Name!="AreaId"))p.SetValue(m,filas.Sum(f=>(int)p.GetValue(f)!));
  m.MinutosRespuesta=m.MuestrasRespuesta>0?filas.Sum(f=>(f.MinutosRespuesta??0)*f.MuestrasRespuesta)/m.MuestrasRespuesta:null;
  m.MinutosResolucion=m.MuestrasResolucion>0?filas.Sum(f=>(f.MinutosResolucion??0)*f.MuestrasResolucion)/m.MuestrasResolucion:null;
  m.Satisfaccion=m.Valorados>0?filas.Sum(f=>(f.Satisfaccion??0)*f.Valorados)/m.Valorados:null;return m;
 }
}
public record SerieTicket(string Periodo,int Radicados,int Resueltos);
public record DistribucionTicket(string Nombre,int Total,int Abiertos,int Vencidos);
public class AuditoriaTickets
{
 public DateOnly Desde{get;set;}public DateOnly Hasta{get;set;}public int? AreaId{get;set;}public DateTimeOffset Corte{get;set;}
 public List<MetricasTicket> Areas{get;set;}=[];public MetricasTicket Total=>MetricasTicket.Sumar(Areas);
 public List<SerieTicket> Tendencia{get;set;}=[];public List<DistribucionTicket> Categorias{get;set;}=[];public List<DistribucionTicket> Agentes{get;set;}=[];public List<DistribucionTicket> Prioridades{get;set;}=[];
 public List<DistribucionTicket> Antiguedad{get;set;}=[];public int AbiertosActuales{get;set;}public int VencidosActuales{get;set;}public int ResolucionesPeriodo{get;set;}
}
public class CasosAuditoriaTickets
{
 public DateOnly Desde{get;set;}public DateOnly Hasta{get;set;}public int? AreaId{get;set;}public string Filtro{get;set;}="todos";public int Pagina{get;set;}public int Total{get;set;}public DateTimeOffset Corte{get;set;}
 public List<TkTicket> Filas{get;set;}=[];
}
