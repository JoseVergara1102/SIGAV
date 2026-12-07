using System.ComponentModel.DataAnnotations;
namespace Sigav.Models;
public class LoginModelo
{
    [Required(ErrorMessage = "Ingresa el usuario.")] [StringLength(50)]
    [Display(Name = "Usuario")] public string usuario { get; set; } = "";
    [Required(ErrorMessage = "Ingresa la contraseña.")] [StringLength(72)]
    [DataType(DataType.Password)] [Display(Name = "Contraseña")] public string pass { get; set; } = "";
    public string? ReturnUrl { get; set; }
}
