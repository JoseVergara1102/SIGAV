using System.ComponentModel.DataAnnotations;
using System.Text;
namespace Sigav.Models;
public class CambioClaveModelo : IValidatableObject
{
    [Required(ErrorMessage="Ingresa la contraseña actual."),StringLength(72),DataType(DataType.Password)]
    public string Actual { get; set; } = "";
    [Required(ErrorMessage="Ingresa la nueva contraseña."),StringLength(72,MinimumLength=3),DataType(DataType.Password)]
    public string Nueva { get; set; } = "";
    [Required(ErrorMessage="Confirma la nueva contraseña."),Compare(nameof(Nueva),ErrorMessage="Las contraseñas no coinciden."),DataType(DataType.Password)]
    public string Confirmacion { get; set; } = "";
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if(Encoding.UTF8.GetByteCount(Nueva??"")>72) yield return new ValidationResult("La contraseña supera los 72 bytes admitidos.",[nameof(Nueva)]);
        if(Encoding.UTF8.GetByteCount(Actual??"")>72) yield return new ValidationResult("La contraseña actual supera los 72 bytes admitidos.",[nameof(Actual)]);
    }
}
