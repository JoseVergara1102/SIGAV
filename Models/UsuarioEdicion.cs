using System.ComponentModel.DataAnnotations;
namespace Sigav.Models;
public class UsuarioEdicion
{
    [Display(Name="Firma del usuario")] public IFormFile? Firma { get; set; }
    public int idCliente { get; set; }
    [Required, StringLength(50), RegularExpression(@"[a-zA-Z0-9_.-]+")]
    [Display(Name="Usuario")] public string usuario { get; set; }="";
    [StringLength(100), Display(Name="Nombre")] public string? nombre { get; set; }
    [Range(1,int.MaxValue), Display(Name="Tipo de identificación")] public int idTipoIdentificacion { get; set; }
    [Required, StringLength(30), RegularExpression(@"[a-zA-Z0-9-]+")]
    [Display(Name="Número de identificación")] public string numeroIdentificacion { get; set; }="";
    [Range(1,int.MaxValue), Display(Name="Rol")] public int idRol { get; set; }
    [Display(Name="Activo")] public bool estado { get; set; }
    [Required] public string Version { get; set; }="";
}
