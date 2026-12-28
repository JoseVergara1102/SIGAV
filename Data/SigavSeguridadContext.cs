using Microsoft.EntityFrameworkCore;
using Sigav.Models;
using Sigav.Models.Navegacion;
using System.Text.Json;
namespace Sigav.Data;
public partial class SigavSeguridadContext(DbContextOptions<SigavSeguridadContext> options, IHttpContextAccessor? http = null) : DbContext(options)
{
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)=>optionsBuilder.AddInterceptors(ConsultasSistemaInterceptor.Instancia);
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Rol> Roles => Set<Rol>();
    public DbSet<TipoIdentificacion> TiposIdentificacion => Set<TipoIdentificacion>();
    public DbSet<Modulo> Modulos => Set<Modulo>();
    public DbSet<PermisoRol> Permisos => Set<PermisoRol>();
    public DbSet<RegistroAuditoria> Auditoria => Set<RegistroAuditoria>();
    public DbSet<Institucion> Instituciones => Set<Institucion>();
    public DbSet<Sede> Sedes => Set<Sede>();
    public DbSet<Dependencia> Dependencias => Set<Dependencia>();
    public DbSet<UsuarioSede> UsuarioSedes => Set<UsuarioSede>();
    public DbSet<Favorito> Favoritos => Set<Favorito>();
    public DbSet<AvisoInstitucional> Avisos => Set<AvisoInstitucional>();
    protected override void OnModelCreating(ModelBuilder m)
    {
        var u = m.Entity<Usuario>();
        u.ToTable("Usuarios");
        u.Property(x => x.idCliente).UseIdentityColumn();
        u.Property(x => x.usuario).HasMaxLength(50).IsRequired();
        u.Property(x => x.nombre).HasMaxLength(100);
        u.Property(x => x.numeroIdentificacion).HasMaxLength(30).IsRequired();
        u.Property(x => x.pass).HasMaxLength(100).IsRequired();
        u.Property(x => x.FirmaTipo).HasMaxLength(30);
        u.Property(x => x.fechaRegistro).HasDefaultValueSql("TODATETIMEOFFSET(DATEADD(HOUR, -5, SYSUTCDATETIME()), '-05:00')");
        u.HasIndex(x => x.usuario).IsUnique();
        u.HasIndex(x => new { x.idTipoIdentificacion, x.numeroIdentificacion }).IsUnique();
        u.HasOne(x => x.Rol).WithMany().HasForeignKey(x => x.idRol).OnDelete(DeleteBehavior.Restrict);
        u.HasOne(x => x.TipoIdentificacion).WithMany().HasForeignKey(x => x.idTipoIdentificacion).OnDelete(DeleteBehavior.Restrict);
        var r = m.Entity<Rol>(); r.ToTable("Roles"); r.Property(x => x.idRol).UseIdentityColumn(); r.HasIndex(x => x.nombre).IsUnique();
        var t = m.Entity<TipoIdentificacion>(); t.ToTable("TiposIdentificacion"); t.Property(x => x.idTipoIdentificacion).UseIdentityColumn();
        t.HasIndex(x => x.codigo).IsUnique(); t.HasIndex(x => x.nombre).IsUnique();
        var mod = m.Entity<Modulo>(); mod.ToTable("NavModulos"); mod.HasIndex(x => x.Codigo).IsUnique();
        mod.HasOne(x => x.Padre).WithMany().HasForeignKey(x => x.PadreId).OnDelete(DeleteBehavior.Restrict);
        var p = m.Entity<PermisoRol>(); p.ToTable("NavPermisos"); p.HasIndex(x => new { x.RolId, x.ModuloId }).IsUnique();
        p.HasOne(x => x.Rol).WithMany().HasForeignKey(x => x.RolId).OnDelete(DeleteBehavior.Restrict);
        p.HasOne(x => x.Modulo).WithMany().HasForeignKey(x => x.ModuloId).OnDelete(DeleteBehavior.Restrict);
        m.Entity<RegistroAuditoria>().ToTable("NavAuditoria").HasIndex(x => x.Fecha);
        m.Entity<Institucion>().ToTable("NavInstitucion");
        m.Entity<Sede>().ToTable("Sedes").HasIndex(x => x.Codigo).IsUnique();
        m.Entity<Dependencia>().ToTable("Dependencias").HasIndex(x => new { x.SedeId, x.Codigo }).IsUnique();
        m.Entity<Dependencia>().HasOne(x => x.Sede).WithMany().HasForeignKey(x => x.SedeId).OnDelete(DeleteBehavior.Restrict);
        m.Entity<UsuarioSede>().ToTable("UsuarioSedes").HasKey(x => new { x.UsuarioId, x.SedeId });
        m.Entity<UsuarioSede>().HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Restrict);
        m.Entity<UsuarioSede>().HasOne(x => x.Sede).WithMany().HasForeignKey(x => x.SedeId).OnDelete(DeleteBehavior.Restrict);
        m.Entity<Favorito>().ToTable("NavFavoritos").HasKey(x => new { x.UsuarioId, x.ModuloId });
        m.Entity<Favorito>().HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Restrict);
        m.Entity<Favorito>().HasOne(x => x.Modulo).WithMany().HasForeignKey(x => x.ModuloId).OnDelete(DeleteBehavior.Restrict);
        m.Entity<AvisoInstitucional>().ToTable("NavAvisos");
        ConfigurarTalentoHumano(m);
        ConfigurarTalentoIntegral(m);
        ConfigurarActivoFijo(m);
        ConfigurarCalidad(m);
        ConfigurarTickets(m);
        ConfigurarCorreoTalento(m);
        ConfigurarComunicacionesTalento(m);
        ProcedimientosSistema.Configurar(m);
    }

    private void PrepararAuditoria()
    {
        if(EspecialidadConsulta is {} especialidad)foreach(var entry in ChangeTracker.Entries().Where(e=>e.State==EntityState.Added)){switch(entry.Entity){case Sigav.Areas.ActivoFijo.Models.AfEquipo x:x.Especialidad=especialidad;break;case Sigav.Areas.ActivoFijo.Models.AfProveedor x:x.Especialidad=especialidad;break;case Sigav.Areas.ActivoFijo.Models.AfGrupoResponsable x:x.Especialidad=especialidad;break;case Sigav.Areas.ActivoFijo.Models.AfUbicacion x:x.Especialidad=especialidad;break;case Sigav.Areas.ActivoFijo.Models.AfCategoria x:x.Especialidad=especialidad;break;case Sigav.Areas.ActivoFijo.Models.AfInventario x:x.Especialidad=especialidad;break;case Sigav.Areas.ActivoFijo.Models.AfImportacion x:x.Especialidad=especialidad;break;case Sigav.Areas.ActivoFijo.Models.AfRepuesto x:x.Especialidad=especialidad;break;case Sigav.Areas.ActivoFijo.Models.AfContratoServicio x:x.Especialidad=especialidad;break;}}
        ChangeTracker.DetectChanges();
        PrepararHistorialTickets();
        foreach(var cambio in ChangeTracker.Entries<Sigav.Areas.TalentoHumano.Models.ThEmpleado>().Where(e=>e.State==EntityState.Modified).ToList())
        {
            var cargo=cambio.Property(e=>e.CargoId);var dependencia=cambio.Property(e=>e.DependenciaId);
            if((cargo.IsModified&&!Equals(cargo.OriginalValue,cargo.CurrentValue))||(dependencia.IsModified&&!Equals(dependencia.OriginalValue,dependencia.CurrentValue)))
            {
                int.TryParse(http?.HttpContext?.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value,out var actor);
                Set<Sigav.Areas.TalentoHumano.Models.ThTrayectoriaColaborador>().Add(new(){EmpleadoId=cambio.Entity.Id,Tipo=Sigav.Areas.TalentoHumano.Models.TipoTrayectoriaTh.MovimientoInterno,Titulo="Actualización de cargo o dependencia",Institucion="Registro institucional de movimientos",Inicio=Sigav.Services.TalentoHumano.RelojTh.Hoy,Detalle=$"Cargo anterior: {cargo.OriginalValue?.ToString()??"sin asignar"}; cargo actual: {cargo.CurrentValue?.ToString()??"sin asignar"}. Dependencia anterior: {dependencia.OriginalValue?.ToString()??"sin asignar"}; dependencia actual: {dependencia.CurrentValue?.ToString()??"sin asignar"}.",RegistradoPorId=actor,Registrado=Sigav.Services.TalentoHumano.RelojTh.Ahora});
            }
        }
        if(ChangeTracker.Entries<Sigav.Areas.ActivoFijo.Models.AfCierreAnual>().Any(e=>e.State is EntityState.Modified or EntityState.Deleted))throw new Sigav.Services.TalentoHumano.ReglaThException("Los cierres anuales aprobados se conservan sin modificación.");
        var registros = ChangeTracker.Entries().Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .Where(e => e.Entity is Modulo or PermisoRol or Institucion or Rol or TipoIdentificacion or Sede or Dependencia or AvisoInstitucional or Usuario or Sigav.Areas.TalentoHumano.Models.IRegistroTh or Sigav.Areas.ActivoFijo.Models.IRegistroAf or Sigav.Areas.Calidad.Models.CalRegistro or Sigav.Areas.Calidad.Models.CalSeguimiento or Sigav.Areas.Calidad.Models.CalCompromiso or Sigav.Areas.Calidad.Models.CalEvidencia or Sigav.Areas.Calidad.Models.CalConfiguracion or Sigav.Areas.Tickets.Models.IRegistroTicket)
            .Concat(ChangeTracker.Entries<Sigav.Areas.Calidad.Models.CalVinculo>().Where(e=>e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted))
            .Where(e => e.Entity is not Usuario || e.State != EntityState.Modified || e.Properties.Any(p => p.IsModified && p.Metadata.Name != "pass")).ToList();
        foreach (var e in registros)
        {
            string Datos(bool original) => JsonSerializer.Serialize(e.Properties.Where(p => AuditoriaTalentoIntegral.Permitir(e.Entity,p.Metadata.Name) && !p.Metadata.IsPrimaryKey() && !(e.Entity is Sigav.Areas.Tickets.Models.TkTicket && new[]{"Titulo","Descripcion","ComentarioCalificacion"}.Contains(p.Metadata.Name)) && p.Metadata.Name is not "Version" and not "pass" and not "RespuestaHash" and not "ClaveArchivo" and not "Clave" and not "DatosJson" and not "Observacion" and not "Html" and not "InformeJson" and not "DetalleJson" and not "FirmaImagen" and not "FirmaTipo")
                .ToDictionary(p => p.Metadata.Name, p => original ? p.OriginalValue : p.CurrentValue));
            Auditoria.Add(new RegistroAuditoria {
                Fecha = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(-5)), Usuario = http?.HttpContext?.User.Identity?.Name ?? "Sistema",
                Entidad = e.Metadata.ClrType.Name, Operacion = e.State.ToString(),
                Registro = e.Entity switch { Modulo x => x.Codigo, PermisoRol x => $"rol:{x.RolId}/modulo:{x.ModuloId}", Rol x => x.nombre,
                    TipoIdentificacion x => x.codigo, Usuario x => x.usuario, Sigav.Areas.TalentoHumano.Models.IRegistroTh x => x.ReferenciaAuditoria[..Math.Min(x.ReferenciaAuditoria.Length,100)], Sigav.Areas.ActivoFijo.Models.IRegistroAf x=>x.ReferenciaAuditoria[..Math.Min(x.ReferenciaAuditoria.Length,100)], _ => e.Properties.FirstOrDefault(p => p.Metadata.IsPrimaryKey())?.CurrentValue?.ToString() ?? "" },
                Antes = e.State == EntityState.Added ? null : Datos(true), Despues = e.State == EntityState.Deleted ? null : Datos(false),
                Ip = http?.HttpContext?.Connection.RemoteIpAddress?.ToString()
            });
        }
    }
    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        PrepararAuditoria();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }
    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess,CancellationToken cancellationToken=default)
    {
        PrepararAuditoria();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess,cancellationToken);
    }
}
