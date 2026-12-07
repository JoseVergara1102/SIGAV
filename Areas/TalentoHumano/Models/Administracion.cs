namespace Sigav.Areas.TalentoHumano.Models;
public record TipoAdministracionTh(string Clave,string Nombre,Type Entidad);
public record OpcionAdministracionTh(string Id,string Texto);
public record CampoAdministracionTh(string Nombre,string Etiqueta,string Valor,string Tipo,bool Obligatorio,int? Maximo,string[] Opciones,string? RelacionTexto=null);
public class ListaAdministracionTh
{
 public string Tipo{get;set;}="ThEmpleado";public string? Q{get;set;}public int Pagina{get;set;}=1;public bool Mas{get;set;}
 public List<OpcionAdministracionTh> Registros{get;set;}=[];
}
public class RegistroAdministracionTh
{
 public string Tipo{get;set;}="";public string Id{get;set;}="";public string Nombre{get;set;}="";public string Codigo{get;set;}="";public string Huella{get;set;}="";
 public List<CampoAdministracionTh> Campos{get;set;}=[];public Dictionary<string,int> Eliminaciones{get;set;}=[];public Dictionary<string,int> Desvinculaciones{get;set;}=[];
 public string? TipoReemplazo{get;set;}public string? ArchivoActual{get;set;}public string? FirmaActual{get;set;}
}
