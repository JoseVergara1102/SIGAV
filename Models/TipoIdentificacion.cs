using System.ComponentModel.DataAnnotations;
namespace Sigav.Models;
public class TipoIdentificacion
{
    [Key] public int idTipoIdentificacion { get; set; }
    [Required(ErrorMessage = "El código es obligatorio.")]
    [StringLength(10, ErrorMessage = "El código admite hasta 10 caracteres.")]
    [RegularExpression(@"[a-zA-Z0-9]+", ErrorMessage = "Usa solo letras y números para el código.")]
    [Display(Name = "Código")] public string codigo { get; set; } = "";
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100, ErrorMessage = "El nombre admite hasta 100 caracteres.")]
    [Display(Name = "Nombre")] public string nombre { get; set; } = "";
    [Display(Name = "Activo")] public bool estado { get; set; } = true;
}
