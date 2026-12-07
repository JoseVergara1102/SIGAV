using System.ComponentModel.DataAnnotations;
namespace Sigav.Models;
public class Rol
{
    [Key] public int idRol { get; set; }
    [Required(ErrorMessage = "El nombre del rol es obligatorio.")]
    [StringLength(50, ErrorMessage = "El nombre admite hasta 50 caracteres.")]
    [Display(Name = "Nombre del rol")]
    public string nombre { get; set; } = "";
    [Display(Name = "Activo")] public bool estado { get; set; } = true;
}
