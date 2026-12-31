using System.ComponentModel.DataAnnotations;
namespace Sigav.Areas.Configuracion.Models;
public class InstitucionEdicion
{
    [StringLength(30)] public string? CodigoPrestador { get; set; }
    [StringLength(30)] public string? Nit { get; set; }
    [StringLength(200)] public string? Direccion { get; set; }
    [StringLength(40)] public string? Telefono { get; set; }
    [StringLength(200),Url] public string? Web { get; set; }
    [StringLength(150),EmailAddress] public string? Email { get; set; }
    public IFormFile? ArchivoLogo { get; set; }
    [Required, StringLength(120)] public string Nombre { get; set; } = "";
    [Required, StringLength(30)] public string Sigla { get; set; } = "";
    [StringLength(160), Display(Name="Lema")] public string? Lema { get; set; }
    [StringLength(200)] public string? Logo { get; set; }
    [Required, RegularExpression("^#[0-9a-fA-F]{6}$")] public string ColorPrimario { get; set; } = "#176b87";
    [Required, RegularExpression("^#[0-9a-fA-F]{6}$")] public string ColorSidebar { get; set; } = "#102c46";
    public string Version { get; set; } = "";
}
