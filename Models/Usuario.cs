using System.ComponentModel.DataAnnotations;
namespace Sigav.Models;
public class Usuario
{
    [Key] public int idCliente { get; set; }
    public string usuario { get; set; } = "";
    public string? nombre { get; set; }
    public int idTipoIdentificacion { get; set; }
    public string numeroIdentificacion { get; set; } = "";
    public int idRol { get; set; }
    public string pass { get; set; } = "";
    public DateTimeOffset fechaRegistro { get; set; }
    public bool estado { get; set; }
    public bool DebeCambiarClave { get; set; }
    public byte[]? FirmaImagen { get; set; }
    public string? FirmaTipo { get; set; }
    public Rol Rol { get; set; } = null!;
    public TipoIdentificacion TipoIdentificacion { get; set; } = null!;
}
