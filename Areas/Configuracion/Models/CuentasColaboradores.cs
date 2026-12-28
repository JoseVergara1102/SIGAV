namespace Sigav.Areas.Configuracion.Models;
public record ColaboradorSinCuenta(int Id,string Version,string Nombre,string Documento,string? Cargo,string? Dependencia,bool Activo,string? Usuario,bool Invertido,string? CuentaExistente);
public class CuentaNueva
{
 public int Id {get;set;} public string? Version {get;set;} public string? Usuario {get;set;} public int RolId {get;set;} public bool Vincular {get;set;}
}
public class CuentasColaboradoresVista
{
 public List<ColaboradorSinCuenta> Filas {get;set;}=[];public string? Q {get;set;} public string Estado {get;set;}="activos";
 public int Activos {get;set;} public int Inactivos {get;set;} public int RolId {get;set;} public bool Masivo {get;set;} public List<(int Id,string Nombre)> Roles {get;set;}=[];
}
