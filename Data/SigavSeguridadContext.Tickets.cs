using Microsoft.EntityFrameworkCore;
using Sigav.Areas.Tickets.Models;
namespace Sigav.Data;
public partial class SigavSeguridadContext
{
    public DbSet<TkArea> TkAreas=>Set<TkArea>();
    public DbSet<TkCategoria> TkCategorias=>Set<TkCategoria>();
    public DbSet<TkPrioridad> TkPrioridades=>Set<TkPrioridad>();
    public DbSet<TkSla> TkSlas=>Set<TkSla>();
    public DbSet<TkAgente> TkAgentes=>Set<TkAgente>();
    public DbSet<TkPoliticaRol> TkPoliticasRol=>Set<TkPoliticaRol>();
    public DbSet<TkRolArea> TkRolesAreas=>Set<TkRolArea>();
    public DbSet<TkTicket> TkTickets=>Set<TkTicket>();
    public DbSet<TkMensaje> TkMensajes=>Set<TkMensaje>();
    public DbSet<TkEvento> TkEventos=>Set<TkEvento>();
    public DbSet<TkAdjunto> TkAdjuntos=>Set<TkAdjunto>();
    public DbSet<SistemaParametros> ParametrosSistema=>Set<SistemaParametros>();
    private static void ConfigurarTickets(ModelBuilder m)
    {
        ConfigurarMesaIntegral(m);
        foreach(var tipo in new[]{typeof(TkArea),typeof(TkCategoria),typeof(TkAgente),typeof(TkPrioridad),typeof(TkSla),typeof(TkTicket),typeof(TkMensaje),typeof(TkEvento),typeof(TkAdjunto),typeof(SistemaParametros)})m.Entity(tipo).ToTable(tipo.Name);
        m.Entity<SistemaParametros>().Property(x=>x.Id).ValueGeneratedNever();
        m.Entity<TkPoliticaRol>().ToTable("TkPoliticaRol").HasKey(x=>x.RolId);
        m.Entity<TkPoliticaRol>().HasOne(x=>x.Rol).WithMany().HasForeignKey(x=>x.RolId);
        m.Entity<TkRolArea>().ToTable("TkRolArea").HasIndex(x=>new{x.RolId,x.AreaId}).IsUnique();
        m.Entity<TkArea>().HasIndex(x=>x.Codigo).IsUnique();
        m.Entity<TkArea>().HasOne(x=>x.Dependencia).WithMany().HasForeignKey(x=>x.DependenciaId).OnDelete(DeleteBehavior.Restrict);
        m.Entity<Sigav.Areas.TalentoHumano.Models.ThSolicitudDocumento>().HasOne(x=>x.Ticket).WithMany().HasForeignKey(x=>x.TicketId).OnDelete(DeleteBehavior.Restrict);
        m.Entity<Sigav.Areas.TalentoHumano.Models.ThSolicitudDocumento>().HasIndex(x=>x.TicketId).IsUnique().HasFilter("[TicketId] IS NOT NULL");
        m.Entity<TkCategoria>().HasIndex(x=>new{x.AreaId,x.Nombre}).IsUnique();
        m.Entity<TkCategoria>().HasAlternateKey(x=>new{x.Id,x.AreaId});
        m.Entity<TkTicket>().HasOne(x=>x.Categoria).WithMany().HasForeignKey(x=>new{x.CategoriaId,x.AreaId}).HasPrincipalKey(x=>new{x.Id,x.AreaId});
        m.Entity<TkPrioridad>().HasIndex(x=>x.Nombre).IsUnique();
        m.Entity<TkSla>().HasIndex(x=>new{x.AreaId,x.PrioridadId}).IsUnique();
        m.Entity<TkAgente>().HasIndex(x=>new{x.AreaId,x.UsuarioId}).IsUnique();
        m.Entity<TkTicket>().HasIndex(x=>new{x.AreaId,x.Estado,x.Creado});
        m.Entity<TkTicket>().HasIndex(x=>new{x.SolicitanteId,x.Creado});
        m.Entity<TkTicket>().HasIndex(x=>new{x.AsignadoId,x.Estado});
        m.Entity<TkTicket>().HasIndex(x=>x.VenceResolucion);
        m.Entity<TkMensaje>().HasIndex(x=>new{x.TicketId,x.Fecha});
        m.Entity<TkEvento>().HasIndex(x=>new{x.TicketId,x.Fecha});
        m.Entity<TkAdjunto>().HasIndex(x=>x.Clave).IsUnique();
        m.Entity<TkAdjunto>().HasIndex(x=>x.TicketId);
        foreach(var fk in m.Model.GetEntityTypes().Where(e=>e.ClrType.Namespace==typeof(TkTicket).Namespace||e.ClrType==typeof(SistemaParametros)).SelectMany(e=>e.GetForeignKeys()))fk.DeleteBehavior=DeleteBehavior.Restrict;
    }
}
