using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Sigav.Models;
using Sigav.Models.Navegacion;
namespace Sigav.Areas.Tickets.Models;

public interface IRegistroTicket { }
public static class EstadosTicket
{
    public const string Nuevo="Nuevo",Asignado="Asignado",Atencion="En atención",Espera="En espera",Resuelto="Resuelto",Cerrado="Cerrado",Cancelado="Cancelado";
    public static readonly string[] Todos=[Nuevo,Asignado,Atencion,Espera,Resuelto,Cerrado,Cancelado];
    public static bool Final(string estado)=>estado is Resuelto or Cerrado or Cancelado;
}
public class TkArea:IRegistroTicket
{
    public int Id {get;set;}
    [Required,StringLength(30)] public string Codigo {get;set;}="";
    [Required,StringLength(100)] public string Nombre {get;set;}="";
    public bool Activa {get;set;}=true;
    public int? DependenciaId {get;set;}
    public Dependencia? Dependencia {get;set;}
    [Timestamp] public byte[] Version {get;set;}=[];
}
public class TkCategoria:IRegistroTicket
{
    public int Id {get;set;}
    public int AreaId {get;set;}
    public TkArea Area {get;set;}=null!;
    [Required,StringLength(120)] public string Nombre {get;set;}="";
    [StringLength(500)] public string? Ayuda {get;set;}
    [StringLength(50)] public string? ServicioCodigo {get;set;}
    public bool Activa {get;set;}=true;
    [Timestamp] public byte[] Version {get;set;}=[];
}
public class TkAgente:IRegistroTicket
{
    public int Id {get;set;}
    public int AreaId {get;set;}
    public TkArea Area {get;set;}=null!;
    public int UsuarioId {get;set;}
    public Usuario Usuario {get;set;}=null!;
    public bool Coordina {get;set;}
    public bool Activo {get;set;}=true;
    [Timestamp] public byte[] Version {get;set;}=[];
}
public class TkPrioridad:IRegistroTicket
{
    public int Id {get;set;}
    [Required,StringLength(30)] public string Nombre {get;set;}="";
    [Range(1,10)] public int Nivel {get;set;}
    public bool Activa {get;set;}=true;
    [Timestamp] public byte[] Version {get;set;}=[];
}
public class TkSla:IRegistroTicket
{
    public int Id {get;set;}
    public int AreaId {get;set;}
    public TkArea Area {get;set;}=null!;
    public int PrioridadId {get;set;}
    public TkPrioridad Prioridad {get;set;}=null!;
    [Range(1,720)] public int RespuestaHoras {get;set;}=8;
    [Range(1,2160)] public int ResolucionHoras {get;set;}=48;
    [Timestamp] public byte[] Version {get;set;}=[];
}
public class SistemaParametros:IRegistroTicket
{
    [Range(15,15,ErrorMessage="Los listados muestran 15 registros por página.")] public int ResultadosBusqueda {get;set;}=15;
    [Range(5,100)] public int UmbralSelectorBusqueda {get;set;}=10;
    [Range(3,64)] public int LongitudMinimaClave {get;set;}=8;
    [Range(1,180)] public int HorizontePreventivosDias {get;set;}=30;
    public bool GenerarUsuariosColaboradores {get;set;}=true;
    public bool GenerarUsuariosMasivo {get;set;}=true;
    /// <summary>«Puede eliminar el rol Administrador»: S muestra y permite Eliminar en todos los módulos; N lo oculta y lo rechaza.</summary>
    [Required,StringLength(1),RegularExpression("[SN]",ErrorMessage="Indica S o N en «Puede eliminar el rol Administrador».")] public string AdministradorElimina {get;set;}="N";
    /// <summary>«Maneja Nómina en contratos»: con S, Talento Humano › Contratos muestra la gestión de contratos de Nómina a quien tenga acceso a ella.</summary>
    [Required,StringLength(1),RegularExpression("[SN]",ErrorMessage="Indica S o N en «Maneja Nómina en contratos».")] public string ManejaNominaContratos {get;set;}="N";
    /// <summary>Ventana de «Contratos por vencer» en Talento Humano y Calidad.</summary>
    [Range(1,365,ErrorMessage="Los días de contratos por vencer van de 1 a 365.")] public int DiasContratosPorVencer {get;set;}=90;
    /// <summary>Ventana de «Próximos vencimientos» de contratos en el inicio.</summary>
    [Range(1,365,ErrorMessage="Los días de contratos en el inicio van de 1 a 365.")] public int DiasContratosInicio {get;set;}=30;
    [Range(1,365,ErrorMessage="Los días de aviso de licencias van de 1 a 365.")] public int DiasAvisoLicencias {get;set;}=90;
    /// <summary>Garantías, controles, contratos de servicio y órdenes próximas en los paneles de Activo Fijo.</summary>
    [Range(1,180,ErrorMessage="Los días de vencimientos de equipos van de 1 a 180.")] public int DiasVencimientosActivos {get;set;}=30;
    /// <summary>Artículo 165 del Código Sustantivo del Trabajo: el promedio de horas admite un periodo de hasta tres semanas.</summary>
    [Range(1,3,ErrorMessage="Las horas se promedian en ciclos de 1 a 3 semanas (artículo 165 del Código Sustantivo del Trabajo).")] public int SemanasCicloTurnos {get;set;}=3;
    [Required,StringLength(1),RegularExpression("[SN]",ErrorMessage="Indica S o N en «Las vacaciones y ausencias bajan las horas del ciclo».")] public string AusenciasBajanMeta {get;set;}="S";
    [Required,StringLength(1),RegularExpression("[SN]",ErrorMessage="Indica S o N en «Al registrar vacaciones, el sábado aparece como laboral».")] public string SabadoHabilVacaciones {get;set;}="S";
    public int Id {get;set;}=1;
    [Range(5,120)] public int SesionMinutos {get;set;}=30;
    [Range(1,10)] public int MaxArchivoMb {get;set;}=8;
    [Range(5,100)] public int MaxAdjuntosTicket {get;set;}=30;
    [Range(1,90)] public int ReaperturaDias {get;set;}=7;
    public bool RecibirTickets {get;set;}=true;
    [Required,StringLength(100)] public string NombreMesa {get;set;}="Mesa de servicio institucional";
    [StringLength(150),EmailAddress] public string? CorreoSoporte {get;set;}
    [StringLength(1000)] public string MensajePortal {get;set;}="Describe tu solicitud y adjunta las evidencias necesarias para ayudarte.";
    [Timestamp] public byte[] Version {get;set;}=[];
}
public class TkTicket:IRegistroTicket
{
    public int? TipoSolicitudId {get;set;}
    public TkTipoSolicitud? TipoSolicitud {get;set;}
    [Range(1,3)] public int Impacto {get;set;}=2;
    [Range(1,3)] public int Urgencia {get;set;}=2;
    public bool RiesgoAsistencial {get;set;}
    public DateTimeOffset? Recibido {get;set;}
    public int? RecibidoPorId {get;set;}
    public int? RespuestaObjetivoMinutos {get;set;}
    public int? ResolucionObjetivoMinutos {get;set;}
    public int Id {get;set;}
    [NotMapped] public string Codigo=>$"TK-{Creado.Year}-{Id:D7}";
    [Required,StringLength(180)] public string Titulo {get;set;}="";
    [Required,StringLength(8000)] public string Descripcion {get;set;}="";
    public int SolicitanteId {get;set;}
    public Usuario Solicitante {get;set;}=null!;
    public int AreaId {get;set;}
    public TkArea Area {get;set;}=null!;
    public int CategoriaId {get;set;}
    public TkCategoria Categoria {get;set;}=null!;
    public int PrioridadId {get;set;}
    public TkPrioridad Prioridad {get;set;}=null!;
    public int? AsignadoId {get;set;}
    public Usuario? Asignado {get;set;}
    public int? SedeId {get;set;}
    public Sede? Sede {get;set;}
    public int? DependenciaId {get;set;}
    public Dependencia? Dependencia {get;set;}
    [StringLength(80)] public string? ReferenciaActivo {get;set;}
    [StringLength(30)] public string Estado {get;set;}=EstadosTicket.Nuevo;
    public DateTimeOffset Creado {get;set;}=DateTimeOffset.UtcNow;
    public DateTimeOffset Actualizado {get;set;}=DateTimeOffset.UtcNow;
    public DateTimeOffset VenceRespuesta {get;set;}
    public DateTimeOffset VenceResolucion {get;set;}
    public DateTimeOffset? PrimeraRespuesta {get;set;}
    public DateTimeOffset? Resuelto {get;set;}
    public DateTimeOffset? Cerrado {get;set;}
    public int Reaperturas {get;set;}
    [Range(1,5)] public int? Calificacion {get;set;}
    [StringLength(1000)] public string? ComentarioCalificacion {get;set;}
    [Timestamp] public byte[] Version {get;set;}=[];
    [NotMapped] public bool Vencido=>!EstadosTicket.Final(Estado)&&VenceResolucion<DateTimeOffset.UtcNow;
}
public class TkMensaje
{
    public int Id {get;set;}
    public int TicketId {get;set;}
    public TkTicket Ticket {get;set;}=null!;
    public int AutorId {get;set;}
    public Usuario Autor {get;set;}=null!;
    [Required,StringLength(8000)] public string Cuerpo {get;set;}="";
    public bool Interno {get;set;}
    public DateTimeOffset Fecha {get;set;}=DateTimeOffset.UtcNow;
}
public class TkEvento
{
    [StringLength(30)] public string? EstadoAnterior {get;set;}
    [StringLength(30)] public string? EstadoNuevo {get;set;}
    public int Id {get;set;}
    public int TicketId {get;set;}
    public TkTicket Ticket {get;set;}=null!;
    public int AutorId {get;set;}
    public Usuario Autor {get;set;}=null!;
    [StringLength(500)] public string Detalle {get;set;}="";
    public DateTimeOffset Fecha {get;set;}=DateTimeOffset.UtcNow;
}
public class TkAdjunto
{
    public int Id {get;set;}
    public int TicketId {get;set;}
    public TkTicket Ticket {get;set;}=null!;
    public int AutorId {get;set;}
    public Usuario Autor {get;set;}=null!;
    [StringLength(180)] public string Nombre {get;set;}="";
    [StringLength(50)] public string Clave {get;set;}="";
    [StringLength(40)] public string Tipo {get;set;}="";
    [StringLength(64)] public string Sha256 {get;set;}="";
    public long Bytes {get;set;}
    public bool Interno {get;set;}
    public DateTimeOffset Fecha {get;set;}=DateTimeOffset.UtcNow;
}
