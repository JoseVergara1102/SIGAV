using System.ComponentModel.DataAnnotations;
using Sigav.Models;
using Sigav.Models.Navegacion;
namespace Sigav.Areas.TalentoHumano.Models;
public interface IRegistroTh { string ReferenciaAuditoria { get; } }
public enum EstadoDocumento { Pendiente, Aprobado, Rechazado, Anulado }
public enum TipoVencimiento { Poliza, CursoNormativo }
public enum TipoContrato { Indefinido, Fijo, PrestacionServicios, Aprendizaje, Otro, [Display(Name="Obra o labor")] ObraLabor }
public enum EstadoContrato { Activo, Finalizado, Anulado }
public enum EstadoNovedad { Pendiente, Aprobada, Anulada }
public enum TipoEvaluacion { Desempeno, ClimaLaboral }
public enum EstadoProceso { Borrador, Abierto, Cerrado }
public enum EtapaCandidato { Postulado, Revision, Entrevista, Seleccionado, Contratado, Descartado }
public class ThCargo : IRegistroTh
{
 public int Id {get;set;} [Required,StringLength(30)] public string Codigo {get;set;}="";
 [Required,StringLength(150)] public string Nombre {get;set;}=""; public bool Activo {get;set;}=true;
 [Timestamp] public byte[] Version {get;set;}=[]; string IRegistroTh.ReferenciaAuditoria=>Codigo;
}
public class ThEmpleado : IRegistroTh
{
 public int Id {get;set;} public int? UsuarioId {get;set;} public Usuario? Usuario {get;set;}
 [Range(1,int.MaxValue)] public int TipoIdentificacionId {get;set;} public TipoIdentificacion TipoIdentificacion {get;set;}=null!;
 [Required,StringLength(30),RegularExpression(@"[A-Za-z0-9-]+")] public string NumeroIdentificacion {get;set;}="";
 [Required,StringLength(100)] public string Nombres {get;set;}="";
 [Required,StringLength(100)] public string Apellidos {get;set;}="";
 [DataType(DataType.Date)] public DateOnly? FechaNacimiento {get;set;}
 [DataType(DataType.Date)] public DateOnly? FechaIngreso {get;set;}
 [StringLength(150),EmailAddress] public string? Email {get;set;}
 [StringLength(30)] public string? Telefono {get;set;}
 [StringLength(200)] public string? Direccion {get;set;}
 public int? CargoId {get;set;} public ThCargo? Cargo {get;set;}
 public int? DependenciaId {get;set;} public Dependencia? Dependencia {get;set;}
 public byte[]? FirmaImagen {get;set;} public string? FirmaTipo {get;set;}
 public bool Activo {get;set;}=true; public DateTimeOffset FechaRegistro {get;set;}
 [Timestamp] public byte[] Version {get;set;}=[];
 [System.ComponentModel.DataAnnotations.Schema.NotMapped] public string NombreCompleto=>Nombres+" "+Apellidos;
 string IRegistroTh.ReferenciaAuditoria=>NumeroIdentificacion;
}
public class ThContrato : IRegistroTh
{
 public int Id {get;set;} [Range(1,int.MaxValue)] public int EmpleadoId {get;set;} public ThEmpleado Empleado {get;set;}=null!;
 [Required,StringLength(40)] public string Numero {get;set;}="";
 [EnumDataType(typeof(TipoContrato))] public TipoContrato Tipo {get;set;}
 [DataType(DataType.Date)] public DateOnly Inicio {get;set;}
 [DataType(DataType.Date)] public DateOnly? Fin {get;set;}
 [StringLength(1000)] public string? Objeto {get;set;}
 public EstadoContrato Estado {get;set;}=EstadoContrato.Activo;
 [Timestamp] public byte[] Version {get;set;}=[]; string IRegistroTh.ReferenciaAuditoria=>Numero;
}
public class ThVencimiento : IRegistroTh
{
 public int Id {get;set;} public int? EmpleadoId {get;set;} public ThEmpleado? Empleado {get;set;}
 [EnumDataType(typeof(TipoVencimiento))] public TipoVencimiento Tipo {get;set;}
 [Required,StringLength(150)] public string Nombre {get;set;}="";
 [DataType(DataType.Date)] public DateOnly FechaVencimiento {get;set;}
 [Range(0,365)] public int DiasAnticipacion {get;set;}=30;
 [StringLength(1000)] public string? Observacion {get;set;}
 public bool Activo {get;set;}=true; [Timestamp] public byte[] Version {get;set;}=[];
 string IRegistroTh.ReferenciaAuditoria=>$"{Tipo}:{EmpleadoId}:{Nombre}";
}
public class ThDocumento : IRegistroTh
{
 public int Id {get;set;} public int? EmpleadoId {get;set;} public ThEmpleado? Empleado {get;set;}
 public int? CandidatoId {get;set;} public ThCandidato? Candidato {get;set;}
 [Required,StringLength(100)] public string Titulo {get;set;}="";
 [Required,StringLength(40)] public string Categoria {get;set;}="General";
 [Required,StringLength(180)] public string NombreOriginal {get;set;}="";
 [Required,StringLength(80)] public string ClaveArchivo {get;set;}="";
 [Required,StringLength(100)] public string TipoContenido {get;set;}="";
 [Required,StringLength(64)] public string Sha256 {get;set;}="";
 public long Longitud {get;set;} public int SubidoPorId {get;set;} public Usuario SubidoPor {get;set;}=null!;
 public DateTimeOffset Fecha {get;set;} public EstadoDocumento Estado {get;set;}=EstadoDocumento.Pendiente;
 [StringLength(500)] public string? Revision {get;set;}
 [Timestamp] public byte[] Version {get;set;}=[]; string IRegistroTh.ReferenciaAuditoria=>$"documento:{EmpleadoId}:{CandidatoId}:{Titulo}";
}
public class ThSolicitudDocumento : IRegistroTh
{
 public int Id {get;set;} public int EmpleadoId {get;set;} public ThEmpleado Empleado {get;set;}=null!;
 [Required,StringLength(100)] public string Tipo {get;set;}="";
 [StringLength(8000)] public string? Detalle {get;set;} public DateTimeOffset Fecha {get;set;}
 public int? TicketId {get;set;}
 public Sigav.Areas.Tickets.Models.TkTicket? Ticket {get;set;}
 [StringLength(20)] public string Estado {get;set;}="Pendiente";
 public int? DocumentoId {get;set;} public ThDocumento? Documento {get;set;}
 [StringLength(500)] public string? Respuesta {get;set;}
 [Timestamp] public byte[] Version {get;set;}=[]; string IRegistroTh.ReferenciaAuditoria=>$"solicitud:{EmpleadoId}:{Tipo}";
}
public class ThMotivoAusencia : IRegistroTh
{
 public int Id {get;set;} [Required,StringLength(30)] public string Codigo {get;set;}="";
 [Required,StringLength(100)] public string Nombre {get;set;}=""; public bool Activo {get;set;}=true;
 [Timestamp] public byte[] Version {get;set;}=[]; string IRegistroTh.ReferenciaAuditoria=>Codigo;
}
public class ThAusencia : IRegistroTh
{
 public int Id {get;set;} public int EmpleadoId {get;set;} public ThEmpleado Empleado {get;set;}=null!;
 public int MotivoId {get;set;} public ThMotivoAusencia Motivo {get;set;}=null!;
 public DateTimeOffset Inicio {get;set;} public DateTimeOffset Fin {get;set;}
 public decimal Horas {get;set;} [StringLength(500)] public string? Observacion {get;set;}
 public EstadoNovedad Estado {get;set;}=EstadoNovedad.Pendiente;
 public Guid? ImportacionId {get;set;} public ThImportacion? Importacion {get;set;}
 public int RegistradoPorId {get;set;} public Usuario RegistradoPor {get;set;}=null!;
 [Timestamp] public byte[] Version {get;set;}=[]; string IRegistroTh.ReferenciaAuditoria=>$"ausencia:{EmpleadoId}:{Inicio:yyyyMMddHHmm}";
}
public class ThImportacion
{
 [StringLength(30)] public string Tipo {get;set;}="Ausencias";
 public Guid Id {get;set;}=Guid.NewGuid(); public int UsuarioId {get;set;} public Usuario Usuario {get;set;}=null!;
 [Required,StringLength(64)] public string Sha256 {get;set;}="";
 [Required,StringLength(180)] public string NombreArchivo {get;set;}="";
 public DateTimeOffset Fecha {get;set;} public bool Confirmada {get;set;}
 public int Filas {get;set;} [Required] public string DatosJson {get;set;}="";
 [Timestamp] public byte[] Version {get;set;}=[];
}
public class ThTurno : IRegistroTh
{
 public int Id {get;set;} public int EmpleadoId {get;set;} public ThEmpleado Empleado {get;set;}=null!;
 public DateTimeOffset Inicio {get;set;} public DateTimeOffset Fin {get;set;}
 public int DescansoMinutos {get;set;} [Required,StringLength(40)] public string Tipo {get;set;}="Jornada";
 /// <summary>Tipo predefinido del que salió. Vacío en los horarios especiales con nombre propio.</summary>
 public int? TipoTurnoId {get;set;}
 [StringLength(300)] public string? Nota {get;set;} public bool Anulado {get;set;}
 [Timestamp] public byte[] Version {get;set;}=[]; string IRegistroTh.ReferenciaAuditoria=>$"turno:{EmpleadoId}:{Inicio:yyyyMMddHHmm}";
}
public class ThEvaluacion : IRegistroTh
{
 public int Id {get;set;} [Required,StringLength(150)] public string Titulo {get;set;}="";
 [StringLength(1500)] public string? Descripcion {get;set;}
 [EnumDataType(typeof(TipoEvaluacion))] public TipoEvaluacion Tipo {get;set;}
 [DataType(DataType.Date)] public DateOnly Inicio {get;set;}
 [DataType(DataType.Date)] public DateOnly Fin {get;set;}
 public EstadoProceso Estado {get;set;}=EstadoProceso.Borrador;
 [Timestamp] public byte[] Version {get;set;}=[]; string IRegistroTh.ReferenciaAuditoria=>Titulo;
}
public class ThPregunta : IRegistroTh
{
 public int Id {get;set;} public int EvaluacionId {get;set;} public ThEvaluacion Evaluacion {get;set;}=null!;
 [Required,StringLength(250)] public string Texto {get;set;}=""; public int Orden {get;set;}
 string IRegistroTh.ReferenciaAuditoria=>$"pregunta:{EvaluacionId}:{Orden}";
}
public class ThAsignacionEvaluacion : IRegistroTh
{
 public int Id {get;set;} public int EvaluacionId {get;set;} public ThEvaluacion Evaluacion {get;set;}=null!;
 public int EmpleadoId {get;set;} public ThEmpleado Empleado {get;set;}=null!;
 public int EvaluadorId {get;set;} public Usuario Evaluador {get;set;}=null!;
 public DateTimeOffset? Completada {get;set;} [StringLength(1000)] public string? Observacion {get;set;}
 [Timestamp] public byte[] Version {get;set;}=[]; string IRegistroTh.ReferenciaAuditoria=>$"evaluacion:{EvaluacionId}:empleado:{EmpleadoId}";
}
public class ThRespuestaEvaluacion
{
 public int Id {get;set;} public int AsignacionId {get;set;} public ThAsignacionEvaluacion Asignacion {get;set;}=null!;
 public int PreguntaId {get;set;} public ThPregunta Pregunta {get;set;}=null!; public int Puntaje {get;set;}
}
public class ThRutaInduccion : IRegistroTh
{
 public int Id {get;set;} [Required,StringLength(150)] public string Titulo {get;set;}="";
 [StringLength(1500)] public string? Descripcion {get;set;} public bool Activa {get;set;}
 [Timestamp] public byte[] Version {get;set;}=[]; string IRegistroTh.ReferenciaAuditoria=>Titulo;
}
public class ThPasoInduccion : IRegistroTh
{
 public int Id {get;set;} public int RutaId {get;set;} public ThRutaInduccion Ruta {get;set;}=null!;
 [Required,StringLength(150)] public string Titulo {get;set;}="";
 [Required,StringLength(6000)] public string Contenido {get;set;}="";
 [StringLength(500)] public string? RecursoUrl {get;set;}
 [StringLength(250)] public string? Pregunta {get;set;}
 [StringLength(64)] public string? RespuestaHash {get;set;} public int Orden {get;set;}
 string IRegistroTh.ReferenciaAuditoria=>$"induccion:{RutaId}:{Orden}";
}
public class ThAsignacionInduccion : IRegistroTh
{
 public int Id {get;set;} public int RutaId {get;set;} public ThRutaInduccion Ruta {get;set;}=null!;
 public int EmpleadoId {get;set;} public ThEmpleado Empleado {get;set;}=null!;
 public DateTimeOffset Fecha {get;set;} [DataType(DataType.Date)] public DateOnly? Limite {get;set;}
 public DateTimeOffset? Completada {get;set;} [Timestamp] public byte[] Version {get;set;}=[];
 string IRegistroTh.ReferenciaAuditoria=>$"induccion:{RutaId}:empleado:{EmpleadoId}";
}
public class ThProgresoInduccion
{
 public int Id {get;set;} public int AsignacionId {get;set;} public ThAsignacionInduccion Asignacion {get;set;}=null!;
 public int PasoId {get;set;} public ThPasoInduccion Paso {get;set;}=null!; public DateTimeOffset Fecha {get;set;}
}
public class ThEleccion : IRegistroTh
{
 public int Id {get;set;} [Required,StringLength(150)] public string Titulo {get;set;}="";
 [StringLength(1000)] public string? Descripcion {get;set;}
 [DataType(DataType.Date)] public DateOnly Inicio {get;set;}
 [DataType(DataType.Date)] public DateOnly Fin {get;set;} public bool PermitirAutovoto {get;set;}
 public EstadoProceso Estado {get;set;}=EstadoProceso.Borrador; [Timestamp] public byte[] Version {get;set;}=[];
 string IRegistroTh.ReferenciaAuditoria=>Titulo;
}
public class ThPostulacion : IRegistroTh
{
 public int Id {get;set;} public int EleccionId {get;set;} public ThEleccion Eleccion {get;set;}=null!;
 public int EmpleadoId {get;set;} public ThEmpleado Empleado {get;set;}=null!;
 [StringLength(500)] public string? Presentacion {get;set;}
 string IRegistroTh.ReferenciaAuditoria=>$"eleccion:{EleccionId}:candidato:{EmpleadoId}";
}
public class ThVoto
{
 public int Id {get;set;} public int EleccionId {get;set;} public ThEleccion Eleccion {get;set;}=null!;
 public int VotanteId {get;set;} public ThEmpleado Votante {get;set;}=null!;
 public int CandidatoId {get;set;} public ThPostulacion Candidato {get;set;}=null!; public DateTimeOffset Fecha {get;set;}
}
public class ThVacante : IRegistroTh
{
 public int Id {get;set;} public int CargoId {get;set;} public ThCargo Cargo {get;set;}=null!;
 [Required,StringLength(150)] public string Titulo {get;set;}="";
 [Required,StringLength(3000)] public string Descripcion {get;set;}="";
 [DataType(DataType.Date)] public DateOnly Apertura {get;set;}
 [DataType(DataType.Date)] public DateOnly? Cierre {get;set;} public bool Abierta {get;set;}=true;
 [Timestamp] public byte[] Version {get;set;}=[]; string IRegistroTh.ReferenciaAuditoria=>Titulo;
}
public class ThCandidato : IRegistroTh
{
 public int Id {get;set;} public int VacanteId {get;set;} public ThVacante Vacante {get;set;}=null!;
 [Required,StringLength(150)] public string Nombre {get;set;}="";
 [Required,StringLength(150),EmailAddress] public string Email {get;set;}="";
 [StringLength(30)] public string? Telefono {get;set;}
 public EtapaCandidato Etapa {get;set;}=EtapaCandidato.Postulado; public DateTimeOffset Fecha {get;set;}
 [Timestamp] public byte[] Version {get;set;}=[]; string IRegistroTh.ReferenciaAuditoria=>$"vacante:{VacanteId}:{Email}";
}
public class ThMovimientoCandidato : IRegistroTh
{
 public int Id {get;set;} public int CandidatoId {get;set;} public ThCandidato Candidato {get;set;}=null!;
 public EtapaCandidato EtapaAnterior {get;set;} public EtapaCandidato EtapaNueva {get;set;}
 public DateTimeOffset Fecha {get;set;} public int UsuarioId {get;set;} public Usuario Usuario {get;set;}=null!;
 [Required,StringLength(1000)] public string Comentario {get;set;}="";
 string IRegistroTh.ReferenciaAuditoria=>$"candidato:{CandidatoId}:{EtapaNueva}";
}
public class ThParametros : IRegistroTh
{
 public int Id {get;set;} [Range(0,365)] public int DiasContratos {get;set;}=30;
 [Range(0,60)] public int DiasCumpleanos {get;set;}=7;
 string IRegistroTh.ReferenciaAuditoria=>"Alertas";
}
