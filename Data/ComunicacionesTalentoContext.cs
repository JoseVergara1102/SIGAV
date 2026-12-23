using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
namespace Sigav.Data;
public partial class SigavSeguridadContext
{
 public DbSet<ThComunicacion> ThComunicaciones => Set<ThComunicacion>();
 public DbSet<ThComunicacionDestino> ThComunicacionDestinos => Set<ThComunicacionDestino>();
 private static void ConfigurarComunicacionesTalento(ModelBuilder m)
 {
  m.Entity<ThComunicacion>().ToTable("ThComunicacion");
  m.Entity<ThComunicacion>().Property(x => x.Id).ValueGeneratedNever();
  m.Entity<ThComunicacion>().HasIndex(x => new { x.Estado, x.Programada });
  m.Entity<ThComunicacionDestino>().ToTable("ThComunicacionDestino");
  m.Entity<ThComunicacionDestino>().HasIndex(x => new { x.ComunicacionId, x.EmpleadoId }).IsUnique();
  m.Entity<ThComunicacionDestino>().HasOne(x => x.Comunicacion).WithMany(x => x.Destinos).HasForeignKey(x => x.ComunicacionId).OnDelete(DeleteBehavior.Restrict);
  m.Entity<ThComunicacionDestino>().HasOne(x => x.Empleado).WithMany().HasForeignKey(x => x.EmpleadoId).OnDelete(DeleteBehavior.Restrict);
 }
}
