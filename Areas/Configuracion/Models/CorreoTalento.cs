using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
namespace Sigav.Areas.Configuracion.Models;

public class CorreoTalentoConfiguracion
{
 public int Id { get; set; } = 1;
 public bool Activo { get; set; }
 [Required, StringLength(200)] public string Servidor { get; set; } = "";
 [Range(1,65535)] public int Puerto { get; set; } = 587;
 [Required, RegularExpression("^(StartTls|SslOnConnect)$")] public string Seguridad { get; set; } = "StartTls";
 [Required, EmailAddress, StringLength(150)] public string Remitente { get; set; } = "";
 [Required, StringLength(120)] public string NombreRemitente { get; set; } = "Talento Humano";
 [Required, StringLength(200)] public string Usuario { get; set; } = "";
 public string ClaveProtegida { get; set; } = "";
 [Timestamp] public byte[] Version { get; set; } = [];
}

public class CorreoTalentoEntrada
{
 public bool Activo { get; set; }
 [Required, StringLength(200), RegularExpression(@"^[a-zA-Z0-9][a-zA-Z0-9.\-]*$", ErrorMessage="Escribe el nombre del servidor SMTP, sin rutas ni espacios.")] public string Servidor { get; set; } = "";
 [Range(1,65535)] public int Puerto { get; set; } = 587;
 [Required, RegularExpression("^(StartTls|SslOnConnect)$")] public string Seguridad { get; set; } = "StartTls";
 [Required, EmailAddress, StringLength(150)] public string Remitente { get; set; } = "";
 [Required, StringLength(120)] public string NombreRemitente { get; set; } = "Talento Humano";
 [Required, StringLength(200)] public string Usuario { get; set; } = "";
 [StringLength(500), DataType(DataType.Password)] public string? Clave { get; set; }
 public string Version { get; set; } = "";
 [BindNever] public bool TieneClave { get; set; }
}
