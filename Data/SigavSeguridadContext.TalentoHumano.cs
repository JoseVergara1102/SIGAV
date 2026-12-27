using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
namespace Sigav.Data;
public partial class SigavSeguridadContext
{
 public DbSet<ThVacacion> ThVacaciones=>Set<ThVacacion>();
 public DbSet<ThPrestamo> ThPrestamos=>Set<ThPrestamo>();
 public DbSet<ThAbonoPrestamo> ThAbonosPrestamo=>Set<ThAbonoPrestamo>();
 public DbSet<ThCertificado> ThCertificados=>Set<ThCertificado>();
 public DbSet<ThCargo> ThCargos=>Set<ThCargo>(); public DbSet<ThEmpleado> ThEmpleados=>Set<ThEmpleado>();
 public DbSet<ThContrato> ThContratos=>Set<ThContrato>(); public DbSet<ThVencimiento> ThVencimientos=>Set<ThVencimiento>();
 public DbSet<ThDocumento> ThDocumentos=>Set<ThDocumento>(); public DbSet<ThSolicitudDocumento> ThSolicitudes=>Set<ThSolicitudDocumento>();
 public DbSet<ThMotivoAusencia> ThMotivos=>Set<ThMotivoAusencia>(); public DbSet<ThAusencia> ThAusencias=>Set<ThAusencia>();
 public DbSet<ThImportacion> ThImportaciones=>Set<ThImportacion>(); public DbSet<ThTurno> ThTurnos=>Set<ThTurno>();
 public DbSet<ThEvaluacion> ThEvaluaciones=>Set<ThEvaluacion>(); public DbSet<ThPregunta> ThPreguntas=>Set<ThPregunta>();
 public DbSet<ThAsignacionEvaluacion> ThAsignacionesEvaluacion=>Set<ThAsignacionEvaluacion>(); public DbSet<ThRespuestaEvaluacion> ThRespuestas=>Set<ThRespuestaEvaluacion>();
 public DbSet<ThRutaInduccion> ThRutas=>Set<ThRutaInduccion>(); public DbSet<ThPasoInduccion> ThPasos=>Set<ThPasoInduccion>();
 public DbSet<ThAsignacionInduccion> ThAsignacionesInduccion=>Set<ThAsignacionInduccion>(); public DbSet<ThProgresoInduccion> ThProgresos=>Set<ThProgresoInduccion>();
 public DbSet<ThEleccion> ThElecciones=>Set<ThEleccion>(); public DbSet<ThPostulacion> ThPostulaciones=>Set<ThPostulacion>(); public DbSet<ThVoto> ThVotos=>Set<ThVoto>();
 public DbSet<ThVacante> ThVacantes=>Set<ThVacante>(); public DbSet<ThCandidato> ThCandidatos=>Set<ThCandidato>();
 public DbSet<ThMovimientoCandidato> ThMovimientosCandidato=>Set<ThMovimientoCandidato>(); public DbSet<ThParametros> ThConfiguracion=>Set<ThParametros>();
 private static void ConfigurarTalentoHumano(ModelBuilder m)
 {
  Type[] entidades=[typeof(ThCargo),typeof(ThEmpleado),typeof(ThContrato),typeof(ThVencimiento),typeof(ThDocumento),typeof(ThSolicitudDocumento),typeof(ThMotivoAusencia),typeof(ThAusencia),typeof(ThImportacion),typeof(ThTurno),typeof(ThEvaluacion),typeof(ThPregunta),typeof(ThAsignacionEvaluacion),typeof(ThRespuestaEvaluacion),typeof(ThRutaInduccion),typeof(ThPasoInduccion),typeof(ThAsignacionInduccion),typeof(ThProgresoInduccion),typeof(ThEleccion),typeof(ThPostulacion),typeof(ThVoto),typeof(ThVacante),typeof(ThCandidato),typeof(ThMovimientoCandidato),typeof(ThParametros)];
  entidades=entidades.Concat(new[]{typeof(ThVacacion),typeof(ThPrestamo),typeof(ThAbonoPrestamo),typeof(ThCertificado)}).ToArray();
  foreach(var tipo in entidades)
  {
   var entity=m.Entity(tipo);entity.ToTable(tipo.Name);
   foreach(var property in tipo.GetProperties().Where(p=>p.PropertyType.IsEnum))entity.Property(property.Name).HasConversion(typeof(string)).HasMaxLength(30);
  }
  m.Entity<ThVacacion>().Property(e=>e.DiasHabiles).HasPrecision(6,2);
  m.Entity<ThVacacion>().HasIndex(e=>new{e.EmpleadoId,e.Inicio,e.Fin});
  m.Entity<ThPrestamo>().Property(e=>e.MontoTotal).HasPrecision(16,2);
  m.Entity<ThPrestamo>().Property(e=>e.ValorCuota).HasPrecision(16,2);
  m.Entity<ThPrestamo>().HasIndex(e=>new{e.EmpleadoId,e.Entidad,e.Referencia}).IsUnique();
  m.Entity<ThAbonoPrestamo>().Property(e=>e.Valor).HasPrecision(16,2);
  m.Entity<ThAbonoPrestamo>().HasIndex(e=>new{e.PrestamoId,e.Referencia}).IsUnique().HasFilter("[Anulado]=0");
  m.Entity<ThCertificado>().HasIndex(e=>e.Numero).IsUnique();
  m.Entity<ThCertificado>().HasIndex(e=>e.SolicitudId).IsUnique().HasFilter("[SolicitudId] IS NOT NULL AND [Anulado]=0");
  m.Entity<ThCargo>().HasIndex(e=>e.Codigo).IsUnique();
  m.Entity<ThEmpleado>().HasIndex(e=>e.UsuarioId).IsUnique().HasFilter("[UsuarioId] IS NOT NULL");
  m.Entity<ThEmpleado>().HasIndex(e=>new{e.TipoIdentificacionId,e.NumeroIdentificacion}).IsUnique();
  m.Entity<ThEmpleado>().HasOne(e=>e.Usuario).WithMany().HasForeignKey(e=>e.UsuarioId);
  m.Entity<ThEmpleado>().HasOne(e=>e.TipoIdentificacion).WithMany().HasForeignKey(e=>e.TipoIdentificacionId);
  m.Entity<ThEmpleado>().Property(e=>e.FirmaTipo).HasMaxLength(30);
  m.Entity<ThEmpleado>().HasOne(e=>e.Cargo).WithMany().HasForeignKey(e=>e.CargoId);
  m.Entity<ThEmpleado>().HasOne(e=>e.Dependencia).WithMany().HasForeignKey(e=>e.DependenciaId);
  m.Entity<ThContrato>().HasIndex(e=>e.Numero).IsUnique();m.Entity<ThContrato>().HasIndex(e=>new{e.EmpleadoId,e.Inicio,e.Fin});
  m.Entity<ThDocumento>().ToTable("ThDocumento",t=>t.HasCheckConstraint("CK_ThDocumento_Propietario","([EmpleadoId] IS NOT NULL AND [CandidatoId] IS NULL) OR ([EmpleadoId] IS NULL AND [CandidatoId] IS NOT NULL)"));
  m.Entity<ThDocumento>().HasOne(e=>e.SubidoPor).WithMany().HasForeignKey(e=>e.SubidoPorId);
  m.Entity<ThMotivoAusencia>().HasIndex(e=>e.Codigo).IsUnique();
  m.Entity<ThAusencia>().Property(e=>e.Horas).HasPrecision(12,2);
  m.Entity<ThAusencia>().HasIndex(e=>new{e.EmpleadoId,e.Inicio,e.Fin});
  m.Entity<ThAusencia>().HasOne(e=>e.RegistradoPor).WithMany().HasForeignKey(e=>e.RegistradoPorId);
  m.Entity<ThAusencia>().ToTable("ThAusencia",t=>{t.HasCheckConstraint("CK_ThAusencia_Fechas","[Fin]>[Inicio]");t.HasCheckConstraint("CK_ThAusencia_Horas","[Horas]>0");});
  m.Entity<ThTurno>().HasIndex(e=>new{e.EmpleadoId,e.Inicio,e.Fin});
  m.Entity<ThTurno>().ToTable("ThTurno",t=>t.HasCheckConstraint("CK_ThTurno_Fechas","[Fin]>[Inicio] AND [DescansoMinutos]>=0"));
  m.Entity<ThImportacion>().HasIndex(e=>e.Sha256).IsUnique().HasFilter("[Confirmada]=1");
  m.Entity<ThAsignacionEvaluacion>().HasIndex(e=>new{e.EvaluacionId,e.EmpleadoId}).IsUnique();
  m.Entity<ThAsignacionEvaluacion>().HasOne(e=>e.Evaluador).WithMany().HasForeignKey(e=>e.EvaluadorId);
  m.Entity<ThRespuestaEvaluacion>().HasIndex(e=>new{e.AsignacionId,e.PreguntaId}).IsUnique();
  m.Entity<ThRespuestaEvaluacion>().ToTable("ThRespuestaEvaluacion",t=>t.HasCheckConstraint("CK_ThRespuesta_Puntaje","[Puntaje] BETWEEN 1 AND 5"));
  m.Entity<ThAsignacionInduccion>().HasIndex(e=>new{e.RutaId,e.EmpleadoId}).IsUnique();
  m.Entity<ThProgresoInduccion>().HasIndex(e=>new{e.AsignacionId,e.PasoId}).IsUnique();
  m.Entity<ThPasoInduccion>().HasIndex(e=>new{e.RutaId,e.Orden}).IsUnique();
  m.Entity<ThPostulacion>().HasIndex(e=>new{e.EleccionId,e.EmpleadoId}).IsUnique();
  m.Entity<ThPostulacion>().HasAlternateKey(e=>new{e.EleccionId,e.Id});
  m.Entity<ThVoto>().HasIndex(e=>new{e.EleccionId,e.VotanteId}).IsUnique();
  m.Entity<ThVoto>().HasOne(e=>e.Candidato).WithMany().HasForeignKey(e=>new{e.EleccionId,e.CandidatoId}).HasPrincipalKey(e=>new{e.EleccionId,e.Id});
  m.Entity<ThVoto>().HasOne(e=>e.Votante).WithMany().HasForeignKey(e=>e.VotanteId);
  m.Entity<ThCandidato>().HasIndex(e=>new{e.VacanteId,e.Email}).IsUnique();
  m.Entity<ThMovimientoCandidato>().HasOne(e=>e.Usuario).WithMany().HasForeignKey(e=>e.UsuarioId);
  foreach(var fk in m.Model.GetEntityTypes().Where(e=>e.ClrType.Name.StartsWith("Th")).SelectMany(e=>e.GetForeignKeys()))fk.DeleteBehavior=DeleteBehavior.Restrict;
  foreach(var tipo in new[]{typeof(ThEmpleado),typeof(ThContrato),typeof(ThCargo)})m.Entity(tipo).HasAnnotation("Sigav:MaestroCompartido",true);
 }
}
