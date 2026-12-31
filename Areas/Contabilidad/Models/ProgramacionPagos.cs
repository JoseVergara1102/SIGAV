using System.Data;

namespace Sigav.Areas.Contabilidad.Models;

public class ProgramacionCn
{
 public int Id{get;set;}public string? Version{get;set;}public Guid Solicitud{get;set;}=Guid.NewGuid();public string? Nombre{get;set;}public DateOnly Fecha{get;set;}=DateOnly.FromDateTime(DateTime.Today);
 public int CuentaBancariaId{get;set;}public string? MedioPago{get;set;}="Transferencia";public string? Tope{get;set;}public string? Observacion{get;set;}
 /// <summary>Documentos elegidos: TerceroId, CuentaId, DocRef, Valor y, para mostrarlos, Tercero.</summary>
 public string Items{get;set;}="[]";public DataSet? Opciones{get;set;}
}
public class PagosCn:ListaCn
{
 public static readonly string[] Estados=["En preparación","Aprobada","Parcial","Pagada","Anulada"];
 public DataRow? Sumas=>Datos.Tables.Count>2&&Datos.Tables[2].Rows.Count>0?Datos.Tables[2].Rows[0]:null;
}
