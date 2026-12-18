using Sigav.Areas.TalentoHumano.Models;
namespace Sigav.Areas.Calidad.Models;
public record GuiaCalidad(string Id,string Grupo,string Titulo,string Modulo,string Controlador,string Objetivo,string Responsable,string Preparacion,string[] Funciones,string[] Pasos,string Estados,string Evidencias,string Verificacion,string Errores,string Ejemplo,string Alcance)
{
 public CampoCalidad[] Campos{get;init;}=[];
 public string Busqueda=>string.Join(" ",new[]{Titulo,Objetivo,Responsable,Preparacion,Estados,Evidencias,Verificacion,Errores,Ejemplo,Alcance}.Concat(Funciones).Concat(Pasos).Concat(Campos.Select(c=>c.Nombre)));
}
public class ManualCalidadVista
{
 public const string Version="1.0";public string? Buscar{get;set;}public string? Grupo{get;set;}
 public List<GuiaCalidad> Temas{get;set;}=[];public List<string> Grupos{get;set;}=[];public int Total{get;set;}
 public ReporteInstitucional? Reporte{get;set;}
}
public record CalExpedienteVista(CalDetalle Detalle,List<CalVinculoVista> Vinculos,ReporteInstitucional Reporte);
