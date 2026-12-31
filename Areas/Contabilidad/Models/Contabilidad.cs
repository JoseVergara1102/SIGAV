using System.Data;
using System.Globalization;
using Sigav.Areas.Inventario.Models;

namespace Sigav.Areas.Contabilidad.Models;

public static class Cn
{
 public static readonly CultureInfo Es=CultureInfo.GetCultureInfo("es-CO");
 public static readonly Dictionary<string,string> Catalogos=new(){["TipoDocumento"]="Tipos de documento",["Centro"]="Centros de costo",["Concepto"]="Conceptos de compra",["CuentaBancaria"]="Cajas y bancos",["Auxiliar"]="Auxiliares",["Parametro"]="Parámetros"};
 public static readonly (string Valor,string Texto)[] TiposCuenta=[("General","General"),("PorCobrar","Por cobrar"),("PorPagar","Por pagar"),("Inventario","Inventario"),("Caja","Caja"),("Banco","Banco"),("Impuesto","Impuesto"),("Retencion","Retención"),("Diferido","Diferido"),("ActivoFijo","Activo fijo"),("Anticipo","Anticipo"),("Ingreso","Ingreso"),("Costo","Costo"),("Gasto","Gasto")];
 public static readonly (string Valor,string Texto)[] Clases=[("Nota","Nota contable"),("Recaudo","Recaudo"),("Egreso","Egreso"),("Causacion","Causación de proveedor"),("Factura","Factura"),("Radicacion","Radicación"),("Glosa","Glosa"),("Inventario","Inventario"),("Nomina","Nómina"),("Diferido","Diferido"),("Reversion","Reversión")];
 public static readonly (string Valor,string Texto)[] MediosPago=[("Transferencia","Transferencia"),("Consignacion","Consignación"),("Efectivo","Efectivo"),("Cheque","Cheque"),("Tarjeta","Tarjeta"),("Otro","Otro")];
 private static readonly Dictionary<string,string> Rotulos=TiposCuenta.Concat(Clases).Concat([("Asistencial","Asistencial"),("Tesoreria","Tesorería"),("Conciliacion","Conciliación"),("CuentaBancaria","Caja o banco"),("TipoDocumento","Tipo de documento"),("ReglaCuenta","Cuenta de regla"),("Exogena","Exógena"),("Parametro","Parámetro"),("Apertura","Apertura"),("Omitido","Omitido"),("RadianBuzon","Buzón RADIAN"),("RadianSimulacion","Simulación RADIAN"),("RadianRecepcion","Correo RADIAN")]).GroupBy(x=>x.Item1).ToDictionary(g=>g.Key,g=>g.First().Item2);
 public static string Rotulo(string v)=>Rotulos.GetValueOrDefault(v,v);
 public static bool PeriodoValido(int p)=>p/100 is >=2000 and <=2099&&p%100 is >=1 and <=13;
 public static string Mes(int p)=>p/100 is <1 or >9999||p%100 is <0 or >13?"Periodo inválido":(p%100) switch{0=>$"Apertura {p/100}",13=>$"Cierre {p/100}",_=>Es.TextInfo.ToTitleCase(new DateTime(p/100,p%100,1).ToString("MMMM yyyy",Es))};
 public static string Dinero(decimal v)=>(v<0?"-$ ":"$ ")+Math.Abs(v).ToString("N2",Es);
 public static string Num(decimal v)=>v.ToString("N2",Es);
 public static string Clase(string estado)=>estado switch{"Contabilizado" or "Activa" or "Activo" or "Abierto" or "Cerrada" or "Pagada" or "Pagado" or "Causada" or "Procesado"=>"success","Borrador" or "Pendiente" or "Abierta" or "Cerrado" or "En preparación" or "Parcial" or "Por revisar"=>"warning","Error" or "Descartado" or "Anulado" or "Anulada" or "Sin saldo"=>"danger",_=>""};
 public static bool Numerica(DataColumn c)=>c.DataType==typeof(decimal);
 public static string Celda(DataRow r,DataColumn c)
 {
  if(r[c]==DBNull.Value)return "";
  return r[c] switch
  {
   DateTimeOffset f=>f.ToLocalTime().ToString("dd/MM/yyyy HH:mm"),DateTime f=>f.ToString("dd/MM/yyyy"),
   decimal d when c.ColumnName.StartsWith("Tasa")=>d.ToString("0.####",Es),decimal d=>Num(d),
   int p when c.ColumnName is "Periodo" or "Desde"&&p>190000=>$"{p/100}-{p%100:00}",
   long or int=>Convert.ToInt64(r[c]).ToString("N0",Es),
   string s when c.ColumnName is "Estado" or "Uso" or "Origen" or "Módulo" or "Registro" or "Medida"=>Rotulo(s),
   var x=>Convert.ToString(x,Es)??""
  };
 }
}
// Tabla genérica: recibe el resultado de la consulta y un enlace por fila. Las columnas "_" no se muestran.
public class TablaCn
{
 public DataTable Filas{get;set;}=new();public Func<DataRow,string?>? Enlace{get;set;}public string? Columna{get;set;}
 public string Vacio{get;set;}="No hay registros con estos filtros.";public DataRow? Totales{get;set;}
}
public class ListaCn
{
 public string Titulo{get;set;}="";public string Seccion{get;set;}="";public string Descripcion{get;set;}="";
 public DataSet Datos{get;set;}=new();public DataSet? Opciones{get;set;}public int Pagina{get;set;}=1;public int Tamano{get;set;}=50;
 public string? Tipo{get;set;}public string? Q{get;set;}public string? Estado{get;set;}public DateOnly? Desde{get;set;}public DateOnly? Hasta{get;set;}public int? TerceroId{get;set;}public string? TerceroTexto{get;set;}
 public DataTable Filas=>Datos.Tables.Count>0?Datos.Tables[0]:new();
 public int Total=>Datos.Tables.Count>1&&Datos.Tables[1].Columns.Contains("Total")&&Datos.Tables[1].Rows.Count>0?Datos.Tables[1].Rows[0].I("Total"):Filas.Rows.Count;
 public int Paginas=>Math.Max(1,(Total+Tamano-1)/Tamano);
}
public class InformeCn:ListaCn
{
 public string Reporte{get;set;}="";public int PDesde{get;set;}public int PHasta{get;set;}public int? CuentaId{get;set;}public int? CentroId{get;set;}public int Nivel{get;set;}=4;
 public string? CuentaTexto{get;set;}public List<int> Periodos{get;set;}=[];public bool Imprimir{get;set;}
 public DataRow? Resumen=>Datos.Tables.Count>2&&Datos.Tables[2].Rows.Count>0?Datos.Tables[2].Rows[0]:null;
}
public record OpcionCn(string Valor,string Texto);
// Formulario por definición: un solo editor para todos los maestros.
public class CampoCn(string nombre,string etiqueta,string tipo="texto")
{
 public string Nombre=>nombre;public string Etiqueta=>etiqueta;public string Tipo=>tipo;
 public string? Valor{get;set;}public string? Texto{get;set;}public bool Requerido{get;set;}public string? Ayuda{get;set;}public int Max{get;set;}=250;public string? Filtro{get;set;}public bool Ancho{get;set;}public bool SoloLectura{get;set;}
 public IEnumerable<OpcionCn> Opciones{get;set;}=[];
}
public class FormularioCn
{
 public string Titulo{get;set;}="";public string Seccion{get;set;}="";public string Descripcion{get;set;}="";public string Tipo{get;set;}="";public int Id{get;set;}public string? Version{get;set;}public string Volver{get;set;}="";public List<CampoCn> Campos{get;set;}=[];
}
public class ComprobanteCn
{
 public int Id{get;set;}public string? Version{get;set;}public Guid Solicitud{get;set;}=Guid.NewGuid();public int TipoId{get;set;}public DateOnly Fecha{get;set;}=DateOnly.FromDateTime(DateTime.Today);
 public int TerceroId{get;set;}public string? TerceroTexto{get;set;}public string? Detalle{get;set;}public string Lineas{get;set;}="[]";public DataSet? Opciones{get;set;}
}
public class TesoreriaCn
{
 public Guid Solicitud{get;set;}=Guid.NewGuid();public string Clase{get;set;}="Recaudo";public DateOnly Fecha{get;set;}=DateOnly.FromDateTime(DateTime.Today);public int TerceroId{get;set;}public string? TerceroTexto{get;set;}
 public int CuentaBancariaId{get;set;}public string? MedioPago{get;set;}public string? RefPago{get;set;}public string? Detalle{get;set;}public string? Anticipo{get;set;}public string Cruces{get;set;}="[]";public string Otros{get;set;}="[]";public DataSet? Opciones{get;set;}
}
public class CausacionCn
{
 public Guid Solicitud{get;set;}=Guid.NewGuid();public DateOnly Fecha{get;set;}=DateOnly.FromDateTime(DateTime.Today);public int TerceroId{get;set;}public string? TerceroTexto{get;set;}public string? Factura{get;set;}public DateOnly? FechaFactura{get;set;}public DateOnly? Vence{get;set;}public string? Detalle{get;set;}public string Items{get;set;}="[]";public DataSet? Opciones{get;set;}
}
