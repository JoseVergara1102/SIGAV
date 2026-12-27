using System.ComponentModel.DataAnnotations;
namespace Sigav.Areas.Calidad.Models;
public class CalVinculo
{
 public int Id{get;set;}public int RegistroId{get;set;}public CalRegistro Registro{get;set;}=null!;
 [Required,StringLength(30)]public string Fuente{get;set;}="";public int OrigenId{get;set;}
 [Required,StringLength(500)]public string Justificacion{get;set;}="";
 [StringLength(100)]public string Usuario{get;set;}="";public DateTimeOffset Fecha{get;set;}=DateTimeOffset.UtcNow;
 public bool Sincronizar{get;set;}public bool Retirado{get;set;}[StringLength(500)]public string? MotivoRetiro{get;set;}
 [StringLength(100)]public string? RetiradoPor{get;set;}public DateTimeOffset? RetiradoEn{get;set;}
 [Timestamp]public byte[] Version{get;set;}=[];
}
public record CalOrigen(string Fuente,int Id,string Referencia,string Estado,string Area,string Controlador,string Accion);
public record CalFuente(string Codigo,string Nombre,string Modulo);
public record CalVinculoVista(CalVinculo Vinculo,CalOrigen? Origen);
public record CalMetrica(string Titulo,int Valor,string Criterio,string Area,string Controlador,string Accion,string? Alerta=null);
public class CalControlVista
{
 public DateTimeOffset Corte{get;set;}=DateTimeOffset.UtcNow;
 public List<CalMetrica> Metricas{get;set;}=[];public List<string> SinAcceso{get;set;}=[];
}
public record CalAgenda(List<CalCompromiso> Filas,int Total,int Pagina,string? Responsable,string? Tipo,bool Vencidos);
public record CalVinculacion(CalRegistro Registro,List<CalFuente> Fuentes,List<CalOrigen> Resultados,string? Fuente,string? Buscar);
