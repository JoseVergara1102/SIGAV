namespace Sigav.Areas.TalentoHumano.Models;
public record CampoManualTh(string Nombre,string Explicacion);
public record TemaManualTh(string Id,string Grupo,string Titulo,string Modulo,string Controlador,string Accion,
 string Objetivo,string Responsables,string Preparacion,string Datos,string[] Funciones,string[] Pasos,
 string Estados,string Evidencias,string Verificacion,string Errores,string Ejemplo,string Alcance,bool Colaborador=false)
{
 public string Area=>Modulo.StartsWith("cfg.",StringComparison.Ordinal)?"Configuracion":"TalentoHumano";
 public CampoManualTh[] Campos{get;init;}=[];
 public string TextoBusqueda=>string.Join(" ",new[]{Titulo,Grupo,Objetivo,Responsables,Preparacion,Datos,Estados,Evidencias,Verificacion,Errores,Ejemplo,Alcance}.Concat(Funciones).Concat(Pasos).Concat(Campos.Select(c=>c.Nombre+" "+c.Explicacion)));
}
public class ManualTalentoHumanoVista
{
 public string? Q{get;set;}public string? Grupo{get;set;}public bool SoloColaborador{get;set;}
 public List<TemaManualTh> Temas{get;set;}=[];public List<string> Grupos{get;set;}=[];public int Total{get;set;}
 public const string Version="1.0";
}
