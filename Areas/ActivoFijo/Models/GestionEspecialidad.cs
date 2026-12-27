namespace Sigav.Areas.ActivoFijo.Models;
public record VencimientoAf(DateOnly Fecha,string Tipo,string Titulo,string Detalle,string Controlador,string Accion,int? Id=null);
public record PasoInicioAf(string Nombre,string Detalle,bool Completo,string Controlador,string? Seccion=null);
/// <summary>Trabajo pendiente de Mantenimiento o Biomédica: solicitudes de la ticketera, órdenes y vencimientos.</summary>
public class OperacionEspecialidad
{
 public DateOnly Hoy{get;set;}public int? AreaId{get;set;}
 public bool TicketsVisibles{get;set;}public int PorAsignar{get;set;}public int PorRecibir{get;set;}public int EnAtencion{get;set;}public int PorConfirmar{get;set;}public int Vencidos{get;set;}public int SinActivo{get;set;}
 public bool OrdenesVisibles{get;set;}public int SinResponsable{get;set;}public int OrdenesSinRecibir{get;set;}public int OrdenesHoy{get;set;}public int OrdenesAtrasadas{get;set;}public int OrdenesEnCurso{get;set;}public int MisOrdenes{get;set;}
 public int TotalVencimientos{get;set;}public List<VencimientoAf> Vencimientos{get;set;}=[];
 public List<PasoInicioAf> Inicio{get;set;}=[];
}
public record MesGestionAf(string Nombre,int Preventivos,int Correctivos,decimal Costo);
public record TecnicoGestionAf(string Nombre,int Finalizadas,int Preventivas,int Correctivas,decimal? DiasPromedio,int Pendientes);
public record ActivoReincidenteAf(int Id,string Codigo,string Nombre,int Correctivos,decimal Costo);
public class IndicadoresEspecialidad
{
 public DateOnly Desde{get;set;}public DateOnly Hasta{get;set;}public DateOnly Corte{get;set;}
 public int PreventivosExigibles{get;set;}public int PreventivosCumplidos{get;set;}public int PreventivosATiempo{get;set;}
 public decimal? Cumplimiento=>Porcentaje(PreventivosCumplidos,PreventivosExigibles);public decimal? Oportunidad=>Porcentaje(PreventivosATiempo,PreventivosExigibles);
 public int Finalizadas{get;set;}public int Preventivas{get;set;}public int Correctivas{get;set;}public int NoRealizadas{get;set;}public int Pendientes{get;set;}public int Atrasadas{get;set;}
 public decimal? DiasReparacion{get;set;}public decimal CostoPreventivo{get;set;}public decimal CostoCorrectivo{get;set;}public decimal Costo=>CostoPreventivo+CostoCorrectivo;
 public int Equipos{get;set;}public int Operativos{get;set;}public decimal? Disponibilidad=>Porcentaje(Operativos,Equipos);public int ConPlan{get;set;}public decimal? CoberturaPlan=>Porcentaje(ConPlan,Equipos);
 public bool ControlesVisibles{get;set;}public int Controles{get;set;}public int Conformes{get;set;}public int NoConformes{get;set;}public int RequierenCalibracion{get;set;}public int CalibracionVigente{get;set;}public decimal? CoberturaCalibracion=>Porcentaje(CalibracionVigente,RequierenCalibracion);
 public bool EventosVisibles{get;set;}public int EventosRegistrados{get;set;}public int EventosCerrados{get;set;}public int EventosAbiertos{get;set;}
 public bool TicketsVisibles{get;set;}public int Solicitudes{get;set;}public int Resueltas{get;set;}public int ResueltasATiempo{get;set;}public decimal? CumplimientoSolicitudes=>Porcentaje(ResueltasATiempo,Resueltas);public decimal? HorasSolucion{get;set;}public int SolicitudesAbiertas{get;set;}
 public List<MesGestionAf> Meses{get;set;}=[];public List<TecnicoGestionAf> Tecnicos{get;set;}=[];public List<ActivoReincidenteAf> Reincidentes{get;set;}=[];
 private static decimal? Porcentaje(int parte,int total)=>total==0?null:decimal.Round(parte*100m/total,1);
}
