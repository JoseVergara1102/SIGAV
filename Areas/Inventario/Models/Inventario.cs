using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Globalization;

namespace Sigav.Areas.Inventario.Models;

public static class Iv
{
 public static readonly Dictionary<string,string> Maestros=new(){["Articulo"]="Artículos",["Bodega"]="Bodegas",["Proveedor"]="Proveedores",["Unidad"]="Unidades de medida",["Categoria"]="Categorías",["Fabricante"]="Fabricantes",["Clasificacion"]="Clasificaciones",["TipoArticulo"]="Tipos de artículo",["Embalaje"]="Embalajes",["PrincipioActivo"]="Principios activos",["MotivoNota"]="Motivos de notas a proveedor"};
 public static readonly Dictionary<string,string> Tipos=new(){["SaldoInicial"]="Saldo inicial",["Entrada"]="Entrada de compra",["Salida"]="Salida de consumo",["Traslado"]="Traslado entre bodegas",["AjusteEntrada"]="Ajuste de entrada",["AjusteSalida"]="Ajuste de salida",["DevolucionProveedor"]="Devolución a proveedor",["DevolucionConsumo"]="Devolución de consumo",["PrestamoEntregado"]="Préstamo entregado",["DevPrestamoEntregado"]="Retorno de préstamo entregado",["PrestamoRecibido"]="Préstamo recibido",["DevPrestamoRecibido"]="Devolución de préstamo recibido",["RectificacionLote"]="Rectificación de lote",["Reversion"]="Reversión",["Conteo"]="Ajuste por conteo"};
 // Tipos que nacen de un documento original o de su propio flujo: no se eligen en un documento nuevo.
 public static bool EsDerivado(string? tipo)=>tipo is "Reversion" or "Conteo"||Devolucion.ContainsValue(tipo??"");
 public static readonly Dictionary<string,string> Devolucion=new(){["Entrada"]="DevolucionProveedor",["Salida"]="DevolucionConsumo",["PrestamoEntregado"]="DevPrestamoEntregado",["PrestamoRecibido"]="DevPrestamoRecibido"};
 public static string Texto(string? valor)=>valor!=null&&Tipos.TryGetValue(valor,out var texto)?texto:valor??"—";
 public static string S(this DataRow row,string col)=>row.Table.Columns.Contains(col)&&row[col]!=DBNull.Value?Convert.ToString(row[col],CultureInfo.CurrentCulture)??"":"";
 public static int I(this DataRow row,string col)=>row.Table.Columns.Contains(col)&&row[col]!=DBNull.Value?Convert.ToInt32(row[col]):0;
 public static decimal D(this DataRow row,string col)=>row.Table.Columns.Contains(col)&&row[col]!=DBNull.Value?Convert.ToDecimal(row[col]):0;
 public static bool B(this DataRow row,string col)=>row.Table.Columns.Contains(col)&&row[col]!=DBNull.Value&&Convert.ToBoolean(row[col]);
 public static string N(this DataRow row,string col)=>row.D(col).ToString("N4").TrimEnd('0').TrimEnd(CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator.ToCharArray());
 public static string Dinero(this DataRow row,string col)=>row.D(col).ToString("C2",CultureInfo.GetCultureInfo("es-CO"));
 public static string Fecha(this DataRow row,string col)=>!row.Table.Columns.Contains(col)||row[col]==DBNull.Value?"—":row[col] is DateTimeOffset fecha?fecha.ToString("dd/MM/yyyy"):Convert.ToDateTime(row[col]).ToString("dd/MM/yyyy");
 public static string Version(this DataRow row)=>Convert.ToBase64String((byte[])row["Version"]);
 public static T Map<T>(DataRow row)where T:new()
 {
  var result=new T();foreach(var p in typeof(T).GetProperties().Where(p=>p.CanWrite&&row.Table.Columns.Contains(p.Name)&&row[p.Name]!=DBNull.Value))
  {var type=Nullable.GetUnderlyingType(p.PropertyType)??p.PropertyType;var value=row[p.Name];p.SetValue(result,type==typeof(DateOnly)?DateOnly.FromDateTime(Convert.ToDateTime(value)):type==typeof(string)&&value is byte[] bytes?Convert.ToBase64String(bytes):Convert.ChangeType(value,type,CultureInfo.InvariantCulture));}return result;
 }
}
public class ListaIv
{
 public string? Origen{get;set;}
 public string Titulo{get;set;}="";public string Descripcion{get;set;}="";public string Vista{get;set;}="";public string? Tipo{get;set;}public string? Q{get;set;}public string? Estado{get;set;}public int? BodegaId{get;set;}public int? ArticuloId{get;set;}public DateOnly? Desde{get;set;}public DateOnly? Hasta{get;set;}public int Pagina{get;set;}=1;
 public DataSet Datos{get;set;}=new();public DataSet Opciones{get;set;}=new();
 public DataTable Filas=>Datos.Tables.Count>0?Datos.Tables[0]:new();public int Total=>Datos.Tables.Count>1&&Datos.Tables[1].Rows.Count>0?Datos.Tables[1].Rows[0].I("Total"):Filas.Rows.Count;
 public int Paginas=>Math.Max(1,(Total+19)/20);
}
public class MaestroIv
{
 public int Id{get;set;}[Required]public string Tipo{get;set;}="Articulo";
 [StringLength(80)]public string Codigo{get;set;}="";[Required,StringLength(180)]public string Nombre{get;set;}="";
 public bool Activo{get;set;}=true;public string? Version{get;set;}
 public int? UnidadId{get;set;}public int? CategoriaId{get;set;}public bool Lote{get;set;}public bool Vencimiento{get;set;}
 [Range(typeof(decimal),"0","999999999",ParseLimitsInInvariantCulture=true)]public decimal Minimo{get;set;}
 [Range(typeof(decimal),"0","999999999",ParseLimitsInInvariantCulture=true)]public decimal Maximo{get;set;}
 [StringLength(60)]public string? CodigoBarras{get;set;}[StringLength(40)]public string? Cum{get;set;}[StringLength(60)]public string? Invima{get;set;}[StringLength(500)]public string? Descripcion{get;set;}
 public int? SedeId{get;set;}public int? DependenciaId{get;set;}[StringLength(30)]public string? Identificacion{get;set;}[EmailAddress,StringLength(150)]public string? Correo{get;set;}[StringLength(40)]public string? Telefono{get;set;}[StringLength(200)]public string? Direccion{get;set;}
 [StringLength(120)]public string? Fabricante{get;set;}[StringLength(120)]public string? Presentacion{get;set;}[StringLength(80)]public string? Concentracion{get;set;}[StringLength(180)]public string? PrincipioActivo{get;set;}[StringLength(80)]public string? CodigoAtc{get;set;}public bool Refrigerado{get;set;}public DateOnly? VigenciaRegistro{get;set;}
 [StringLength(80)]public string? CodigoReferencia{get;set;}[StringLength(60)]public string? TipoArticulo{get;set;}[StringLength(120)]public string? Clasificacion{get;set;}[StringLength(250)]public string? FormaFarmaceutica{get;set;}public bool? Regulado{get;set;}public bool? Antibiotico{get;set;}public bool? RegistroVerificado{get;set;}[StringLength(10)]public string? TipoIdentificacion{get;set;}
 public DateOnly? FechaRegistroSanitario{get;set;}
 public DataSet Opciones{get;set;}=new();
}
public class LineaIv
{
 public int Id{get;set;}[Range(1,int.MaxValue)]public int ArticuloId{get;set;}public string? Articulo{get;set;}
 [StringLength(60)]public string? Lote{get;set;}public DateOnly? Vence{get;set;}
 [Range(typeof(decimal),"0.0001","999999999",ParseLimitsInInvariantCulture=true)]public decimal Cantidad{get;set;}=1;
 [Range(typeof(decimal),"0","999999999",ParseLimitsInInvariantCulture=true)]public decimal Costo{get;set;}
 public int? OrdenDetalleId{get;set;}public int? ReferenciaDetalleId{get;set;}[StringLength(60)]public string? LoteDestino{get;set;}public DateOnly? VenceDestino{get;set;}
}
public class OrdenIv
{
 public int Id{get;set;}[Required]public string Tipo{get;set;}="Compra";[Range(1,int.MaxValue)]public int BodegaId{get;set;}public int? ProveedorId{get;set;}public int? DependenciaId{get;set;}
 public DateOnly Fecha{get;set;}=DateOnly.FromDateTime(DateTime.Today);[Required,StringLength(500)]public string Observacion{get;set;}="";
 public string? Version{get;set;}public Guid Solicitud{get;set;}=Guid.NewGuid();public List<LineaIv> Items{get;set;}=[new()];public DataSet Opciones{get;set;}=new();
}
public class DocumentoIv
{
 public int Id{get;set;}[Required]public string Tipo{get;set;}="Entrada";[Range(1,int.MaxValue)]public int BodegaId{get;set;}public int? DestinoId{get;set;}public int? ProveedorId{get;set;}public int? OrdenId{get;set;}public int? ReferenciaId{get;set;}
 public DateOnly Fecha{get;set;}=DateOnly.FromDateTime(DateTime.Today);[Required,StringLength(100)]public string Referencia{get;set;}="";[Required,StringLength(500)]public string Observacion{get;set;}="";
 public string? Version{get;set;}public Guid Solicitud{get;set;}=Guid.NewGuid();public List<LineaIv> Items{get;set;}=[new()];public DataSet Opciones{get;set;}=new();
}
public class DetalleIv{public string Tipo{get;set;}="";public DataSet Datos{get;set;}=new();public DataRow Cabecera=>Datos.Tables[0].Rows[0];}
public class ConteoNuevoIv{[Range(1,int.MaxValue)]public int BodegaId{get;set;}[Required,StringLength(500)]public string Observacion{get;set;}="";public Guid Solicitud{get;set;}=Guid.NewGuid();public DataSet Opciones{get;set;}=new();}
public class ContadoIv{public int Id{get;set;}[Range(typeof(decimal),"0","999999999",ParseLimitsInInvariantCulture=true)]public decimal? Contado{get;set;}}
public record EditorLineasIv(List<LineaIv> Items,bool Documento,bool Costo,bool Vinculado,string? EtiquetaCosto=null,bool SoloReferencia=false,bool LoteLibre=false,bool Rectifica=false);
public class NivelIv
{
 public int Id{get;set;}[Range(1,int.MaxValue)]public int BodegaId{get;set;}[Range(1,int.MaxValue)]public int ArticuloId{get;set;}
 [Range(typeof(decimal),"0","999999999",ParseLimitsInInvariantCulture=true)]public decimal Minimo{get;set;}
 [Range(typeof(decimal),"0","999999999",ParseLimitsInInvariantCulture=true)]public decimal Maximo{get;set;}
 public bool Activo{get;set;}=true;public string? Version{get;set;}public DataSet Opciones{get;set;}=new();
}
public class PeriodosIv{public int Anio{get;set;}=DateTime.Today.Year;public DataSet Datos{get;set;}=new();}
