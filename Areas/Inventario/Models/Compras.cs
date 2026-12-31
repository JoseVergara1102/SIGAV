using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Globalization;

namespace Sigav.Areas.Inventario.Models;

public class NotaProveedorIv
{
 public int Id{get;set;}public string? Version{get;set;}
 [Required]public string Origen{get;set;}="SIGAV";[Range(1,int.MaxValue)]public int CompraId{get;set;}
 [Required]public string Tipo{get;set;}="Devolucion";
 [Range(1,int.MaxValue,ErrorMessage="Selecciona el motivo.")]public int MotivoId{get;set;}
 public DateOnly Fecha{get;set;}=DateOnly.FromDateTime(DateTime.Today);
 [Required]public string EstadoFactura{get;set;}="SinInformar";
 [StringLength(60)]public string? NumeroNota{get;set;}
 [Required,StringLength(500,MinimumLength=10)]public string Observacion{get;set;}="";
 public bool AfectaExistencias{get;set;}
 [Range(typeof(decimal),"0","999999999999",ParseLimitsInInvariantCulture=true)]public decimal Impuestos{get;set;}
 public Guid Solicitud{get;set;}=Guid.NewGuid();public List<LineaNotaIv> Items{get;set;}=[];
 public DataSet Opciones{get;set;}=new();public DataSet Compra{get;set;}=new();
}
public class LineaNotaIv
{
 public bool Incluir{get;set;}public int LineaId{get;set;}
 [Range(typeof(decimal),"0","999999999",ParseLimitsInInvariantCulture=true)]public decimal Cantidad{get;set;}
 [Range(typeof(decimal),"0","999999999",ParseLimitsInInvariantCulture=true)]public decimal ValorUnitario{get;set;}
}
public class UsoNotaIv
{
 [Range(1,int.MaxValue)]public int NotaId{get;set;}[Required]public string Tipo{get;set;}="Factura";
 public DateOnly Fecha{get;set;}=DateOnly.FromDateTime(DateTime.Today);[Required,StringLength(100)]public string Referencia{get;set;}="";
 [Range(typeof(decimal),"0.01","999999999999",ParseLimitsInInvariantCulture=true)]public decimal Valor{get;set;}
 [StringLength(500)]public string? Observacion{get;set;}public Guid Solicitud{get;set;}
}
public class PreparacionPresupuestoIv
{
 [Required]public string Mes{get;set;}=DateTime.Today.AddMonths(1).ToString("yyyy-MM");
 [Required]public string Base{get;set;}="Compras";[Range(1,12)]public int Meses{get;set;}=3;
 [Range(typeof(decimal),"-90","200",ParseLimitsInInvariantCulture=true)]public decimal Ajuste{get;set;}
 public DataSet Datos{get;set;}=new();
 public DateOnly? Periodo=>DateOnly.TryParseExact(Mes+"-01","yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var f)?f:null;
}
public static class NotaIv
{
 public static readonly Dictionary<string,string> Tipos=new(){["Averia"]="Mercancía dañada",["Devolucion"]="Devolución de mercancía",["Valor"]="Ajuste de valor"};
 public static readonly Dictionary<string,string> Facturas=new(){["SinInformar"]="Sin informar",["SinPagar"]="Sin pagar",["Abonada"]="Con abonos",["Pagada"]="Pagada"};
 public static readonly Dictionary<string,string> Usos=new(){["Factura"]="Descuento en una factura",["Reembolso"]="Reembolso de dinero",["Reposicion"]="Reposición de mercancía"};
 public static readonly string[] Estados=["Borrador","Aplicada","Anulada","Revertida"];
 public static string T(this Dictionary<string,string> d,string clave)=>d.TryGetValue(clave,out var v)?v:clave;
}
