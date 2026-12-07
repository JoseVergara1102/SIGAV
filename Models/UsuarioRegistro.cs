using System.ComponentModel.DataAnnotations;
using System.Text;
namespace Sigav.Models;
public class UsuarioRegistro : IValidatableObject
{
    [Display(Name="Firma del usuario")] public IFormFile? Firma { get; set; }
    [Required(ErrorMessage = "El usuario es obligatorio.")]
    [StringLength(50, ErrorMessage = "El usuario admite hasta 50 caracteres.")]
    [RegularExpression(@"[a-zA-Z0-9_.-]+", ErrorMessage = "Usa letras, números, punto, guion o guion bajo.")]
    [Display(Name = "Usuario")] public string usuario { get; set; } = "";
    [StringLength(100, ErrorMessage = "El nombre admite hasta 100 caracteres.")]
    [Display(Name = "Nombre")] public string? nombre { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona un tipo de identificación.")]
    [Display(Name = "Tipo de identificación")] public int idTipoIdentificacion { get; set; }
    [Required(ErrorMessage = "El número de identificación es obligatorio.")]
    [StringLength(30, ErrorMessage = "La identificación admite hasta 30 caracteres.")]
    [RegularExpression(@"[a-zA-Z0-9-]+", ErrorMessage = "La identificación solo admite letras, números y guion.")]
    [Display(Name = "Número de identificación")] public string numeroIdentificacion { get; set; } = "";
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona un rol.")]
    [Display(Name = "Rol")] public int idRol { get; set; }
    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    [StringLength(72, MinimumLength = 3, ErrorMessage = "La contraseña debe tener entre 3 y 72 caracteres.")]
    [DataType(DataType.Password)] [Display(Name = "Contraseña")] public string pass { get; set; } = "";
    [Display(Name = "Activo")] public bool estado { get; set; } = true;
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Encoding.UTF8.GetByteCount(pass ?? "") > 72)
            yield return new ValidationResult("La contraseña supera los 72 bytes admitidos.", new[] { nameof(pass) });
    }
}
