using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Globalization;

namespace Sigav.Areas.Inventario.Models;

public class GestionListadoIv:ListaIv
{
 public int? ProveedorId{get;set;}public int? CategoriaId{get;set;}
}
public class ConsignacionIv
{
 public int Id{get;set;}public string? Version{get;set;}
 [Required]public string Tipo{get;set;}="Entrada";
 [Range(1,int.MaxValue)]public int ProveedorId{get;set;}
 [Range(1,int.MaxValue)]public int BodegaId{get;set;}
 public DateOnly Fecha{get;set;}=DateOnly.FromDateTime(DateTime.Today);
 [Required,StringLength(100)]public string Remision{get;set;}="";
 [Required,StringLength(500)]public string Observacion{get;set;}="";
 public int? ReferenciaId{get;set;}public Guid Solicitud{get;set;}=Guid.NewGuid();
 public List<LineaIv> Items{get;set;}=[new()];public DataSet Opciones{get;set;}=new();
}
public class PresupuestoIv:IValidatableObject
{
 public int Id{get;set;}public string? Version{get;set;}
 [Required]public string Mes{get;set;}=DateTime.Today.ToString("yyyy-MM");
 [Range(1,int.MaxValue)]public int BodegaId{get;set;}
 [Required,Range(typeof(decimal),"0","999999999999999",ParseLimitsInInvariantCulture=true)]public decimal? Monto{get;set;}
 [Required,StringLength(500,MinimumLength=10)]public string Observacion{get;set;}="";
 public DataSet Opciones{get;set;}=new();
 public DateOnly Periodo{get{DateOnly.TryParseExact(Mes+"-01","yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var fecha);return fecha;}}
 public IEnumerable<ValidationResult> Validate(ValidationContext context)
 {if(!DateOnly.TryParseExact(Mes+"-01","yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out _))yield return new("Selecciona un mes válido.",[nameof(Mes)]);}
}
public class EvaluacionProveedorIv
{
 [Range(1,int.MaxValue)]public int ProveedorId{get;set;}
 public int? OrdenId{get;set;}public DateOnly Fecha{get;set;}=DateOnly.FromDateTime(DateTime.Today);
 [Required,StringLength(100)]public string Referencia{get;set;}="";
 [Required,Range(1,5)]public int? Calidad{get;set;}
 [Required,Range(1,5)]public int? Cumplimiento{get;set;}
 [Required,Range(1,5)]public int? Documentacion{get;set;}
 [Required,Range(1,5)]public int? Servicio{get;set;}
 [Required,Range(1,5)]public int? Precio{get;set;}
 [Required,StringLength(500,MinimumLength=10)]public string Observacion{get;set;}="";
 public Guid Solicitud{get;set;}=Guid.NewGuid();public DataSet Opciones{get;set;}=new();public DataTable Ordenes{get;set;}=new();
}
public static class GestionIv
{
 public static string Nivel(decimal puntaje)=>puntaje>=90?"Excelente":puntaje>=75?"Bueno":puntaje>=60?"Seguimiento":"Requiere mejora";
 public static string Porcentaje(decimal valor)=>valor.ToString("N2",CultureInfo.GetCultureInfo("es-CO"))+" %";
}
