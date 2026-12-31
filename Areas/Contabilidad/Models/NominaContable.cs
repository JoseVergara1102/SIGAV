using System.Data;

namespace Sigav.Areas.Contabilidad.Models;

public class FiltroNominaCn
{
 public int? Desde{get;set;}public int? Hasta{get;set;}public string? Parte{get;set;}public string? Estado{get;set;}public string? Quincena{get;set;}public int? CuentaId{get;set;}public int? TerceroId{get;set;}public int? CentroId{get;set;}
 public string? Q{get;set;}public string? Grupo{get;set;}public int? HechoId{get;set;}public int? DocumentoId{get;set;}public int Pagina{get;set;}=1;
}
/// <summary>Consulta de usp_Cn_Nomina: filas, total, sumas, rango, meses, quincenas y centros.</summary>
public class NominaCn:ListaCn
{
 public static readonly (string Vista,string Accion,string Titulo,string Descripcion)[] Vistas=[
  ("Recepcion","Index","Recepción","Cada quincena que entrega Nómina, con su comprobante y la comparación contra el libro."),
  ("Movimientos","Movimientos","Movimientos","Cada línea por cuenta, tercero, centro y concepto."),
  ("Resumen","Resumen","Resumen","Débitos y créditos agrupados para revisar el asiento."),
  ("Costos","Costos","Costo de personal","Lo que asume la empresa: cuentas de gasto y costo."),
  ("Saldos","Saldos","Saldos por pagar","Lo causado, lo pagado y lo que falta por pagar de los pasivos laborales, según el libro."),
  ("Revision","Revision","Revisión","Lo que impide contabilizar y lo que conviene revisar.")];
 public static readonly (string Valor,string Texto)[] Partes=[("Liquidacion","Nómina"),("Provision","Provisiones"),("Aportes","Parafiscales"),("Prestacion","Prestaciones"),("Pago","Pagos")];
 public static readonly string[] Estados=["Por recibir","Pendiente","Error","Contabilizado","Reversado","Omitido","Sin aprobar","Por reversar"];
 public static readonly (string Valor,string Texto)[] Grupos=[("Cuenta","Por cuenta"),("Concepto","Por concepto"),("Centro","Por centro de costo"),("Tercero","Por tercero o colaborador"),("Quincena","Por quincena"),("Mes","Por mes")];
 public string Vista{get;set;}="Recepcion";public FiltroNominaCn Filtro{get;set;}=new();public string? CuentaTexto{get;set;}
 public DataRow? Sumas=>Datos.Tables.Count>2&&Datos.Tables[2].Rows.Count>0?Datos.Tables[2].Rows[0]:null;
 public int PDesde=>Valor(3,"Desde");public int PHasta=>Valor(3,"Hasta");
 public IEnumerable<DataRow> Lista(int i)=>Datos.Tables.Count>i?Datos.Tables[i].Rows.Cast<DataRow>():[];
 private int Valor(int tabla,string campo)=>Lista(tabla).FirstOrDefault() is{} r?Convert.ToInt32(r[campo]):0;
}
