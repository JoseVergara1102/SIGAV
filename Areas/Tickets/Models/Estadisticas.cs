namespace Sigav.Areas.Tickets.Models;
// Cifras de un grupo de casos (un agente, una dependencia, un tipo...), con las mismas reglas de los indicadores por área.
public class GrupoTicket
{
 public string Nombre{get;set;}="";public int Total{get;set;}public int Abiertos{get;set;}public int Resueltos{get;set;}public int Vencidos{get;set;}
 public int Evaluables{get;set;}public int Cumplidos{get;set;}public double? MinutosResolucion{get;set;}public double? Satisfaccion{get;set;}
 public decimal? Sla=>MetricasTicket.Porcentaje(Cumplidos,Evaluables);
}
public class EstadisticasTickets
{
 public AuditoriaTickets Indicadores{get;set;}=new();
 public DateOnly AnteriorDesde{get;set;}public DateOnly AnteriorHasta{get;set;}public MetricasTicket Anterior{get;set;}=new();
 public List<GrupoTicket> Estados{get;set;}=[];public List<GrupoTicket> Agentes{get;set;}=[];public List<GrupoTicket> Dependencias{get;set;}=[];
 public List<GrupoTicket> Solicitantes{get;set;}=[];public List<GrupoTicket> Tipos{get;set;}=[];public List<GrupoTicket> Categorias{get;set;}=[];public List<GrupoTicket> Prioridades{get;set;}=[];
 public int[] PorDia{get;set;}=new int[7];public int[] PorHora{get;set;}=new int[24];
 public static readonly string[] Dias=["Lunes","Martes","Miércoles","Jueves","Viernes","Sábado","Domingo"];
}
