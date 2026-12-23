using System.ComponentModel.DataAnnotations;
namespace Sigav.Areas.TalentoHumano.Models;

public class ThCertificadoEnvio : IRegistroTh
{
 public Guid Id { get; set; }
 public int CertificadoId { get; set; }
 public ThCertificado Certificado { get; set; } = null!;
 [Required,StringLength(150)] public string Destinatario { get; set; } = "";
 [Required,StringLength(30)] public string Estado { get; set; } = "Preparando";
 public DateTimeOffset Fecha { get; set; }
 public DateTimeOffset? Enviado { get; set; }
 public int UsuarioId { get; set; }
 [Timestamp] public byte[] Version { get; set; } = [];
 string IRegistroTh.ReferenciaAuditoria => $"certificado:{CertificadoId}/envio:{Id}";
}

public class CertificadoCorreoVista
{
 public ThCertificado Certificado { get; set; } = null!;
 public string? Destinatario { get; set; }
 public bool CorreoActivo { get; set; }
 public Guid Solicitud { get; set; } = Guid.NewGuid();
 public List<ThCertificadoEnvio> Envios { get; set; } = [];
}
