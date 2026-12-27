using System.Text.Json.Serialization;
namespace Sigav.Areas.TalentoHumano.Models;
public class FilaColaborador
{
 public int Fila {get;set;}
 public Dictionary<string,string> Campos {get;set;}=[];
 public List<string> Errores {get;set;}=[];
 [JsonIgnore] public ThEmpleado Datos {get;set;}=new();
 public string Identificacion=>Campos.GetValueOrDefault("TIPOIDENTIFICACION")+" "+Campos.GetValueOrDefault("NUMEROIDENTIFICACION");
 public string Nombre=>Campos.GetValueOrDefault("NOMBRES")+" "+Campos.GetValueOrDefault("APELLIDOS");
}
public class ImportacionColaboradoresVista
{
 public ThImportacion Lote {get;set;}=null!;
 public List<FilaColaborador> Filas {get;set;}=[];
 public int Consultados {get;set;} public int Omitidos {get;set;}
 public bool EsNomina=>Filas.Count>0&&Filas.All(f=>f.Campos.GetValueOrDefault("ORIGEN")=="NOMINA_EXTERNA");
 public bool PuedeConfirmar=>Filas.Count>0&&(EsNomina?Filas.Any(f=>f.Errores.Count==0):Filas.All(f=>f.Errores.Count==0))&&!Lote.Confirmada&&Lote.Fecha>=DateTimeOffset.UtcNow.AddMinutes(-15);
}
