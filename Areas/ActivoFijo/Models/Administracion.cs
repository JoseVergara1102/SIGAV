namespace Sigav.Areas.ActivoFijo.Models;
public record TipoRegistroAf(string Clave,string Nombre,Type Tipo);
public record FilaAdministracionAf(string Id,string Nombre,string Estado);
public class ListaAdministracionAf
{
 public string Tipo{get;set;}="AfEquipo";public string? Q{get;set;}public int Pagina{get;set;}=1;public bool Mas{get;set;}public List<FilaAdministracionAf> Filas{get;set;}=[];
}
public record CampoAdministracionAf(string Nombre,string Etiqueta,string Valor,string Tipo,int? Maximo,bool Obligatorio,string[] Opciones);
public class RegistroAdministracionAf
{
 public string Tipo{get;set;}="";public string Id{get;set;}="";public string Nombre{get;set;}="";public string Huella{get;set;}="";
 public List<CampoAdministracionAf> Campos{get;set;}=[];public Dictionary<string,int> Relacionados{get;set;}=[];public string? PropiedadEstado{get;set;}public bool Desactivado{get;set;}
}
