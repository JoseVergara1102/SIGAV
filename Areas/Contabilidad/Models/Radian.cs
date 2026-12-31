using System.Data;

namespace Sigav.Areas.Contabilidad.Models;

public class RadianCn:ListaCn
{
 public static readonly string[] Estados=["Recibida","Causada","Por revisar","Nota recibida"],Clases=["Factura","Nota crédito","Nota débito"],MotivosReclamo=["Documento con inconsistencias","Mercancía no entregada totalmente","Mercancía no entregada parcialmente","Servicio no prestado"],EstadosCorreo=["Procesado","Repetido","Sin factura","Error"];
 public string? Clase{get;set;}
 public DataRow? Resumen=>Datos.Tables.Count>2&&Datos.Tables[2].Rows.Count>0?Datos.Tables[2].Rows[0]:null;
 public DataRow? Buzon=>Datos.Tables.Count>3&&Datos.Tables[3].Rows.Count>0?Datos.Tables[3].Rows[0]:null;
}
public class BuzonCn
{
 public string? Version{get;set;}public bool Activo{get;set;}=true;public string? Servidor{get;set;}public int Puerto{get;set;}=993;public string? Seguridad{get;set;}="SslOnConnect";public string? Usuario{get;set;}public string? Clave{get;set;}public string? Carpeta{get;set;}="INBOX";
 public DateOnly LeerDesde{get;set;}=DateOnly.FromDateTime(DateTime.Today);public int Minutos{get;set;}=15;public bool TieneClave{get;set;}
}
