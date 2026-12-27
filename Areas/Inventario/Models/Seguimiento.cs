using System.ComponentModel.DataAnnotations;
using System.Data;

namespace Sigav.Areas.Inventario.Models;

public class RangoAmbientalIv
{
 public int Id{get;set;}
 [Range(1,int.MaxValue)]public int BodegaId{get;set;}
 [Required,StringLength(80)]public string Punto{get;set;}="";
 [Required,Range(typeof(decimal),"-100","150",ParseLimitsInInvariantCulture=true)]public decimal? TemperaturaMin{get;set;}
 [Required,Range(typeof(decimal),"-100","150",ParseLimitsInInvariantCulture=true)]public decimal? TemperaturaMax{get;set;}
 [Required,Range(typeof(decimal),"0","100",ParseLimitsInInvariantCulture=true)]public decimal? HumedadMin{get;set;}
 [Required,Range(typeof(decimal),"0","100",ParseLimitsInInvariantCulture=true)]public decimal? HumedadMax{get;set;}
 public bool Activo{get;set;}=true;public string? Version{get;set;}public DataSet Opciones{get;set;}=new();
}
public class LecturaAmbientalIv
{
 [Range(1,int.MaxValue)]public int RangoId{get;set;}
 [Required]public DateTime? Fecha{get;set;}=DateTime.Now;
 [Required,Range(typeof(decimal),"-100","150",ParseLimitsInInvariantCulture=true)]public decimal? Temperatura{get;set;}
 [Required,Range(typeof(decimal),"0","100",ParseLimitsInInvariantCulture=true)]public decimal? Humedad{get;set;}
 [Required,StringLength(80)]public string Equipo{get;set;}="";
 [StringLength(500)]public string? Observacion{get;set;}
 public Guid Solicitud{get;set;}=Guid.NewGuid();public DataTable Puntos{get;set;}=new();
}
public class GestionAmbientalIv
{
 [Range(1,int.MaxValue)]public int Id{get;set;}
 [Required]public string Version{get;set;}="";
 [Required,StringLength(500,MinimumLength=10)]public string Gestion{get;set;}="";
}
