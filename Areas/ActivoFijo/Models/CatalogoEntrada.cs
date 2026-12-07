using System.ComponentModel.DataAnnotations;
namespace Sigav.Areas.ActivoFijo.Models;
public class CatalogoEntrada
{
 public int Id{get;set;}[Required]public string Tipo{get;set;}="";[Required]public string Version{get;set;}="";
 [Required,StringLength(100)]public string Nombre{get;set;}="";public int? DependenciaId{get;set;}
 [StringLength(30)]public string? Nit{get;set;}[StringLength(100)]public string? Contacto{get;set;}[StringLength(40)]public string? Telefono{get;set;}
 [EmailAddress,StringLength(150)]public string? Email{get;set;}[StringLength(200)]public string? Direccion{get;set;}
}
