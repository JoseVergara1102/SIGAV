using System.ComponentModel.DataAnnotations;
namespace Sigav.Areas.ActivoFijo.Models;

public class AfActividadPlanSistemas:IRegistroAf
{
 public int Id{get;set;}public int Anio{get;set;}[StringLength(60)]public string Codigo{get;set;}="";
 public int GestionId{get;set;}public AfGestionInformacion Gestion{get;set;}=null!;
 [StringLength(1000)]public string Indicador{get;set;}="";
 [StringLength(1000)]public string Meta{get;set;}="";
 [StringLength(2000)]public string Entregable{get;set;}="";
 [StringLength(1000)]public string Apoyo{get;set;}="";
 [StringLength(1000)]public string Recursos{get;set;}="";
 [StringLength(80)]public string Modulo{get;set;}="";
 [Timestamp]public byte[] Version{get;set;}=[];
 string IRegistroAf.ReferenciaAuditoria=>$"plan-coordinador:{Anio}:{Codigo}:{GestionId}";
}
public record LineaPlanSistemas(string Codigo,ProcesoGi Eje,string Titulo,string Objetivo,string Indicador,string Meta,string Entregable,string Apoyo,string Modulo,string Frecuencia,int MesInicio,int MesFin);
public class PlanCoordinadorVista
{
 public int Anio{get;set;}public int? Mes{get;set;}public EstadoGi? Estado{get;set;}public ProcesoGi? Eje{get;set;}public bool Vencidos{get;set;}
 public int TotalAnual{get;set;}public int Finalizadas{get;set;}public int Anuladas{get;set;}public int Pendientes{get;set;}
 public int TotalFiltrado{get;set;}public int Pagina{get;set;}public int Paginas=>Math.Max(1,(int)Math.Ceiling(TotalFiltrado/15d));
 public List<AfActividadPlanSistemas> Actividades{get;set;}=[];
 public List<LineaPlanSistemas> Lineas{get;set;}=[];
 public List<AfActividadPlanSistemas> Programacion{get;set;}=[];
 public string Periodo=>Mes.HasValue?$"{System.Globalization.CultureInfo.GetCultureInfo("es-CO").DateTimeFormat.GetMonthName(Mes.Value)} de {Anio}":Anio.ToString();
}
public class ActividadPlanEntrada
{
 public int Id{get;set;}public int Anio{get;set;}public string? Version{get;set;}public string? VersionGestion{get;set;}
 public ProcesoGi Eje{get;set;}
 [Required,StringLength(200)]public string Titulo{get;set;}="";
 [Required,StringLength(3000)]public string Descripcion{get;set;}="";
 [Required,StringLength(150)]public string Responsable{get;set;}="Coordinador de Sistemas";
 [Required,StringLength(150)]public string Unidad{get;set;}="Sistemas";
 public DateOnly Inicio{get;set;}public DateOnly Limite{get;set;}
 [Required,StringLength(1000)]public string Indicador{get;set;}="";
 [Required,StringLength(1000)]public string Meta{get;set;}="";
 [Required,StringLength(2000)]public string Entregable{get;set;}="";
 [Required,StringLength(1000)]public string Apoyo{get;set;}="";
 [Required,StringLength(1000)]public string Recursos{get;set;}="Coordinación de Sistemas, auxiliar técnico, herramientas de SIGAV y soporte de proveedores; las compras se tramitarán con autorización de Gerencia.";
}
