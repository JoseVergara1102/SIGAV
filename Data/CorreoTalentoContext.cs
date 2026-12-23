using Microsoft.EntityFrameworkCore;
using Sigav.Areas.Configuracion.Models;
using Sigav.Areas.TalentoHumano.Models;
namespace Sigav.Data;
public partial class SigavSeguridadContext
{
 public DbSet<CorreoTalentoConfiguracion> CorreoTalento => Set<CorreoTalentoConfiguracion>();
 public DbSet<ThCertificadoEnvio> CertificadoEnvios => Set<ThCertificadoEnvio>();
 private static void ConfigurarCorreoTalento(ModelBuilder m)
 {
  m.Entity<CorreoTalentoConfiguracion>().ToTable("CorreoTalentoConfiguracion", t => t.HasCheckConstraint("CK_CorreoTalento_Id", "[Id]=1"));
  m.Entity<CorreoTalentoConfiguracion>().Property(x => x.Id).ValueGeneratedNever();
  m.Entity<CorreoTalentoConfiguracion>().Property(x => x.Seguridad).HasMaxLength(30);
  var envio = m.Entity<ThCertificadoEnvio>();
  envio.ToTable("ThCertificadoEnvio");
  envio.Property(x => x.Id).ValueGeneratedNever();
  envio.HasOne(x => x.Certificado).WithMany().HasForeignKey(x => x.CertificadoId).OnDelete(DeleteBehavior.Restrict);
  envio.HasIndex(x => new { x.CertificadoId, x.Fecha });
 }
}
