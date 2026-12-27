using Microsoft.EntityFrameworkCore;
using Sigav.Areas.Tickets.Models;
namespace Sigav.Data;
public partial class SigavSeguridadContext
{
    public DbSet<TkTipoSolicitud> TkTiposSolicitud=>Set<TkTipoSolicitud>();
    public DbSet<TkReglaServicio> TkReglasServicio=>Set<TkReglaServicio>();
    public DbSet<TkMatrizPrioridad> TkMatrizPrioridades=>Set<TkMatrizPrioridad>();
    public DbSet<TkRelacionTicket> TkRelacionesTicket=>Set<TkRelacionTicket>();
    public DbSet<TkConocimiento> TkConocimientos=>Set<TkConocimiento>();
    public DbSet<TkGestionLaboral> TkGestionesLaborales=>Set<TkGestionLaboral>();
    private static void ConfigurarMesaIntegral(ModelBuilder m)
    {
        m.Entity<TkTipoSolicitud>().ToTable("TkTipoSolicitud").HasIndex(x=>x.Codigo).IsUnique();
        m.Entity<TkReglaServicio>().ToTable("TkReglaServicio").HasIndex(x=>new{x.AreaId,x.CategoriaId,x.PrioridadId}).IsUnique().HasFilter(null);
        m.Entity<TkReglaServicio>().HasOne(x=>x.Categoria).WithMany().HasForeignKey(x=>new{x.CategoriaId,x.AreaId}).HasPrincipalKey(x=>new{x.Id,x.AreaId});
        m.Entity<TkMatrizPrioridad>().ToTable("TkMatrizPrioridad").HasIndex(x=>new{x.AreaId,x.Impacto,x.Urgencia}).IsUnique();
        m.Entity<TkRelacionTicket>().ToTable("TkRelacionTicket").HasIndex(x=>new{x.PrincipalId,x.RelacionadoId}).IsUnique().HasFilter("[Activa] = 1");
        m.Entity<TkRelacionTicket>().HasOne(x=>x.Principal).WithMany().HasForeignKey(x=>x.PrincipalId);
        m.Entity<TkRelacionTicket>().HasOne(x=>x.Relacionado).WithMany().HasForeignKey(x=>x.RelacionadoId);
        m.Entity<TkGestionLaboral>().ToTable("TkGestionLaboral",t=>t.HasCheckConstraint("CK_TkGestionLaboral_Registro","([AusenciaId] IS NOT NULL AND [VacacionId] IS NULL) OR ([AusenciaId] IS NULL AND [VacacionId] IS NOT NULL)")).HasIndex(x=>x.TicketId);
        m.Entity<TkGestionLaboral>().HasIndex(x=>x.AusenciaId).IsUnique().HasFilter("[AusenciaId] IS NOT NULL");
        m.Entity<TkGestionLaboral>().HasIndex(x=>x.VacacionId).IsUnique().HasFilter("[VacacionId] IS NOT NULL");
        m.Entity<TkConocimiento>().ToTable("TkConocimiento").HasIndex(x=>new{x.AreaId,x.Estado,x.Actualizado});
        m.Entity<TkConocimiento>().HasOne(x=>x.Categoria).WithMany().HasForeignKey(x=>new{x.CategoriaId,x.AreaId}).HasPrincipalKey(x=>new{x.Id,x.AreaId});
    }
    private void PrepararHistorialTickets()
    {
        int.TryParse(http?.HttpContext?.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value,out var actor);
        if(actor<=0)return;
        foreach(var cambio in ChangeTracker.Entries<TkTicket>().Where(e=>e.State==EntityState.Added||e.State==EntityState.Modified&&e.Property(t=>t.Estado).IsModified).ToList())
        {
            var antes=cambio.State==EntityState.Added?null:cambio.Property(t=>t.Estado).OriginalValue;
            if(antes==cambio.Entity.Estado)continue;
            var evento=ChangeTracker.Entries<TkEvento>().Where(e=>e.State==EntityState.Added&&(e.Entity.Ticket==cambio.Entity||cambio.Entity.Id>0&&e.Entity.TicketId==cambio.Entity.Id)).Select(e=>e.Entity).LastOrDefault();
            if(evento==null){evento=new TkEvento{Ticket=cambio.Entity,AutorId=actor,Detalle="Cambio de estado registrado."};TkEventos.Add(evento);}
            evento.EstadoAnterior=antes;evento.EstadoNuevo=cambio.Entity.Estado;
        }
    }
}
