using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
namespace Sigav.Data;
public partial class SigavSeguridadContext
{
 private static void ConfigurarTalentoIntegral(ModelBuilder m)
 {
  Type[] tipos=[typeof(ThPerfilColaborador),typeof(ThTrayectoriaColaborador),typeof(ThRequisitoPersonal),typeof(ThVerificacionPersonal),typeof(ThGestionIntegral),typeof(ThSeguimientoIntegral),typeof(ThEvidenciaIntegral),typeof(ThSalario),typeof(ThCambioSalario)];
  foreach(var tipo in tipos){var e=m.Entity(tipo);e.ToTable(tipo.Name);foreach(var p in tipo.GetProperties().Where(p=>p.PropertyType.IsEnum))e.Property(p.Name).HasConversion<string>().HasMaxLength(30);}
  m.Entity<ThPerfilColaborador>().HasIndex(p=>p.EmpleadoId).IsUnique();
  m.Entity<ThTipoTurno>().ToTable("ThTipoTurno",t=>t.HasCheckConstraint("CK_ThTipoTurno_Descanso","[DescansoMinutos]>=0"));m.Entity<ThTipoTurno>().HasIndex(p=>p.Codigo).IsUnique();m.Entity<ThTipoTurno>().HasIndex(p=>new{p.GrupoId,p.Nombre}).IsUnique();
  m.Entity<ThGrupoTurno>().ToTable("ThGrupoTurno");m.Entity<ThGrupoTurno>().HasIndex(p=>p.Nombre).IsUnique();m.Entity<ThTipoTurno>().HasOne(p=>p.Grupo).WithMany().HasForeignKey(p=>p.GrupoId).OnDelete(DeleteBehavior.Restrict);
  m.Entity<ThServicioTurno>().ToTable("ThServicioTurno");m.Entity<ThServicioTurno>().HasIndex(p=>p.CentroCostoId).IsUnique();m.Entity<ThServicioTurno>().HasOne(p=>p.Grupo).WithMany().HasForeignKey(p=>p.GrupoId).OnDelete(DeleteBehavior.Restrict);
  m.Entity<ThTurno>().HasOne<ThTipoTurno>().WithMany().HasForeignKey(t=>t.TipoTurnoId).OnDelete(DeleteBehavior.SetNull);
  m.Entity<ThReglaTurno>().ToTable("ThReglaTurno",t=>t.HasCheckConstraint("CK_ThReglaTurno_Horas","[HorasSemana]>0 AND ([HorasDia] IS NULL OR [HorasDia]>0)"));m.Entity<ThReglaTurno>().Property(p=>p.HorasSemana).HasPrecision(5,2);m.Entity<ThReglaTurno>().Property(p=>p.HorasDia).HasPrecision(5,2);
  m.Entity<ThSalario>().HasIndex(p=>p.EmpleadoId).IsUnique();
  m.Entity<ThSalario>().Property(p=>p.SalarioBase).HasPrecision(18,2);
  m.Entity<ThSalario>().ToTable("ThSalario",t=>t.HasCheckConstraint("CK_ThSalario_Valor","[SalarioBase] IS NULL OR [SalarioBase]>=0"));
  m.Entity<ThCambioSalario>().HasIndex(p=>new{p.EmpleadoId,p.Fecha});
  m.Entity<ThCambioSalario>().Property(p=>p.Anterior).HasPrecision(18,2);
  m.Entity<ThCambioSalario>().Property(p=>p.Nuevo).HasPrecision(18,2);
  m.Entity<ThPerfilColaborador>().HasOne(p=>p.Empleado).WithMany().HasForeignKey(p=>p.EmpleadoId);
  m.Entity<ThPerfilColaborador>().HasOne(p=>p.Jefe).WithMany().HasForeignKey(p=>p.JefeId);
  m.Entity<ThRequisitoPersonal>().HasIndex(p=>p.Codigo).IsUnique();
  m.Entity<ThVerificacionPersonal>().HasIndex(p=>new{p.EmpleadoId,p.RequisitoId,p.Registrado});
  m.Entity<ThGestionIntegral>().HasIndex(p=>new{p.Proceso,p.Estado,p.Limite});
  m.Entity<ThSeguimientoIntegral>().HasIndex(p=>new{p.GestionId,p.Fecha});
  foreach(var fk in tipos.SelectMany(t=>m.Entity(t).Metadata.GetForeignKeys()))fk.DeleteBehavior=DeleteBehavior.Restrict;
 }
}
