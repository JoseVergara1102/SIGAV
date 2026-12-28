using Microsoft.EntityFrameworkCore;
using Sigav.Areas.Nomina.Models;

namespace Sigav.Data;

public class SigavNominaContext(DbContextOptions<SigavNominaContext> options) : DbContext(options)
{
    public DbSet<NmEmpresa> Empresas => Set<NmEmpresa>();
    public DbSet<NmCatalogo> Catalogos => Set<NmCatalogo>();
    public DbSet<NmMunicipio> Municipios => Set<NmMunicipio>();
    public DbSet<NmEmpleado> Empleados => Set<NmEmpleado>();
    public DbSet<NmContrato> Contratos => Set<NmContrato>();
    public DbSet<NmPeriodo> Periodos => Set<NmPeriodo>();
    public DbSet<NmConcepto> Conceptos => Set<NmConcepto>();
    public DbSet<NmNovedad> Novedades => Set<NmNovedad>();
    public DbSet<NmParametroAnual> Parametros => Set<NmParametroAnual>();
    public DbSet<NmAuditoria> Auditoria => Set<NmAuditoria>();
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) => optionsBuilder.AddInterceptors(ConsultasSistemaInterceptor.Instancia);
    protected override void OnModelCreating(ModelBuilder m)
    {
        foreach(var tipo in new[]{typeof(NmEmpresa),typeof(NmCatalogo),typeof(NmMunicipio),typeof(NmEmpleado),typeof(NmContrato),typeof(NmPeriodo),typeof(NmConcepto),typeof(NmNovedad),typeof(NmParametroAnual),typeof(NmAuditoria)}) m.Entity(tipo).ToTable(tipo.Name);
        m.Entity<NmEmpresa>().HasIndex(x=>x.Nit).IsUnique();
        m.Entity<NmEmpresa>().ToView("vw_Nm_Empresa");
        m.Entity<NmCatalogo>().HasIndex(x=>new{x.Tipo,x.Codigo}).IsUnique();
        m.Entity<NmMunicipio>().HasIndex(x=>x.Codigo).IsUnique();
        m.Entity<NmEmpleado>().HasIndex(x=>new{x.TipoIdentificacion,x.Identificacion}).IsUnique();
        m.Entity<NmContrato>().HasIndex(x=>new{x.EmpresaId,x.Numero}).IsUnique();
        m.Entity<NmPeriodo>().HasIndex(x=>new{x.EmpresaId,x.Codigo}).IsUnique();
        m.Entity<NmConcepto>().HasIndex(x=>x.Codigo).IsUnique();
        m.Entity<NmParametroAnual>().HasIndex(x=>x.Anio).IsUnique();
        m.Entity<NmNovedad>().HasIndex(x=>new{x.PeriodoId,x.ContratoId,x.ConceptoId,x.Referencia}).IsUnique();
        m.Entity<NmAuditoria>().HasIndex(x=>x.Fecha);
        foreach(var propiedad in m.Model.GetEntityTypes().SelectMany(e=>e.GetProperties()).Where(p=>p.ClrType==typeof(decimal)||p.ClrType==typeof(decimal?))){propiedad.SetPrecision(18);propiedad.SetScale(4);}
        foreach(var fk in m.Model.GetEntityTypes().SelectMany(e=>e.GetForeignKeys())) fk.DeleteBehavior=DeleteBehavior.Restrict;
        m.Entity<NmContrato>().ToTable(t=>{t.HasCheckConstraint("CK_NmContrato_Fechas","[Fin] IS NULL OR [Fin]>=[Inicio]");t.HasCheckConstraint("CK_NmContrato_Salario","[Salario]>0 AND [HorasMes]>0");});
        m.Entity<NmPeriodo>().ToTable(t=>t.HasCheckConstraint("CK_NmPeriodo_Fechas","[Fin]>=[Inicio] AND [Pago]>=[Fin]"));
        m.Entity<NmNovedad>().ToTable(t=>t.HasCheckConstraint("CK_NmNovedad_Valores","[Valor]>0 AND [Cantidad]>0"));
    }
    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken=default)=>Task.FromException<int>(new InvalidOperationException("Las escrituras de Nómina se ejecutan exclusivamente por sus procedimientos de proceso."));
    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess,CancellationToken cancellationToken=default)=>SaveChangesAsync(cancellationToken);
    public override int SaveChanges()=>throw new InvalidOperationException("Las escrituras de Nómina se ejecutan exclusivamente por sus procedimientos de proceso.");
    public override int SaveChanges(bool acceptAllChangesOnSuccess)=>SaveChanges();
}
