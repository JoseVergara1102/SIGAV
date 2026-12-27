using Microsoft.EntityFrameworkCore;
using Sigav.Areas.Calidad.Models;
namespace Sigav.Data;
public partial class SigavSeguridadContext
{
    public DbSet<CalRegistro> CalRegistros => Set<CalRegistro>();
    public DbSet<CalSeguimiento> CalSeguimientos => Set<CalSeguimiento>();
    public DbSet<CalCompromiso> CalCompromisos => Set<CalCompromiso>();
    public DbSet<CalEvidencia> CalEvidencias => Set<CalEvidencia>();
    public DbSet<CalConfiguracion> CalConfiguraciones => Set<CalConfiguracion>();
    public DbSet<CalRevision> CalRevisiones => Set<CalRevision>();
    public DbSet<CalVinculo> CalVinculos => Set<CalVinculo>();
    private static void ConfigurarCalidad(ModelBuilder m)
    {
        var r = m.Entity<CalRegistro>(); r.ToTable("CalRegistros");
        r.HasIndex(x => new { x.Tipo, x.Codigo }).IsUnique();
        r.HasIndex(x => new { x.Tipo, x.Estado, x.Vencimiento });
        r.Property(x => x.Numerador).HasPrecision(18,4);
        r.Property(x => x.Denominador).HasPrecision(18,4);
        r.Property(x => x.Meta).HasPrecision(7,4);
        var s = m.Entity<CalSeguimiento>(); s.ToTable("CalSeguimientos");
        s.HasOne(x => x.Registro).WithMany().HasForeignKey(x => x.RegistroId).OnDelete(DeleteBehavior.Restrict);
        s.HasIndex(x => new { x.RegistroId, x.Fecha });
        var c=m.Entity<CalCompromiso>();c.ToTable("CalCompromisos");
        c.HasOne(x=>x.Registro).WithMany().HasForeignKey(x=>x.RegistroId).OnDelete(DeleteBehavior.Restrict);
        c.HasIndex(x=>new{x.RegistroId,x.Completado,x.Vencimiento});
        var e=m.Entity<CalEvidencia>();e.ToTable("CalEvidencias");
        e.HasOne(x=>x.Registro).WithMany().HasForeignKey(x=>x.RegistroId).OnDelete(DeleteBehavior.Restrict);
        e.HasIndex(x=>x.Clave).IsUnique();
        m.Entity<CalConfiguracion>().ToTable("CalConfiguracion").Property(x=>x.Id).ValueGeneratedNever();
        var revision=m.Entity<CalRevision>();revision.ToTable("CalRevisiones");
        revision.HasOne(x=>x.Registro).WithMany().HasForeignKey(x=>x.RegistroId).OnDelete(DeleteBehavior.Restrict);
        revision.HasIndex(x=>new{x.RegistroId,x.Fecha});
        var vinculo=m.Entity<CalVinculo>();vinculo.ToTable("CalVinculos");
        vinculo.HasOne(x=>x.Registro).WithMany().HasForeignKey(x=>x.RegistroId).OnDelete(DeleteBehavior.Restrict);
        vinculo.HasIndex(x=>new{x.RegistroId,x.Fuente,x.OrigenId}).IsUnique().HasFilter("[Retirado] = 0");
        vinculo.HasIndex(x=>x.OrigenId,"UX_CalVinculos_TicketGestion").IsUnique().HasFilter("[Fuente] = N'ticket' AND [Sincronizar] = 1 AND [Retirado] = 0");
    }
}
