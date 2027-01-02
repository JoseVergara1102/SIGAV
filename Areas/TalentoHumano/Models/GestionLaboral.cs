using System.ComponentModel.DataAnnotations;
using Sigav.Models;
namespace Sigav.Areas.TalentoHumano.Models;
public enum TipoObligacion { Prestamo, Libranza }
public class ThVacacion : IRegistroTh
{
 public int Id {get;set;} [Range(1,int.MaxValue)] public int EmpleadoId {get;set;} public ThEmpleado Empleado {get;set;}=null!;
 [DataType(DataType.Date)] public DateOnly CausacionInicio {get;set;}
 [DataType(DataType.Date)] public DateOnly CausacionFin {get;set;}
 [DataType(DataType.Date)] public DateOnly Inicio {get;set;}
 [DataType(DataType.Date)] public DateOnly Fin {get;set;}
 [DataType(DataType.Date)] public DateOnly Reintegro {get;set;}
 [Range(typeof(decimal),"0.5","365",ParseLimitsInInvariantCulture=true)] public decimal DiasHabiles {get;set;}
 /// <summary>Si el sábado cuenta como día hábil para esta persona. Sin marcar, tampoco se cuentan los sábados.</summary>
 public bool SabadoLaboral {get;set;}=true;
 [StringLength(1000)] public string? Observaciones {get;set;}
 public EstadoNovedad Estado {get;set;}=EstadoNovedad.Pendiente;
 public int RegistradoPorId {get;set;} public Usuario RegistradoPor {get;set;}=null!;
 public DateTimeOffset Fecha {get;set;} [Timestamp] public byte[] Version {get;set;}=[];
 string IRegistroTh.ReferenciaAuditoria=>$"vacaciones:{EmpleadoId}:{Inicio:yyyyMMdd}";
}
public enum FrecuenciaDescuento{[Display(Name="En cada nómina")]CadaNomina,[Display(Name="Una vez al mes, en la última nómina")]Mensual}
public class ThPrestamo : IRegistroTh
{
 public int Id {get;set;} [Range(1,int.MaxValue)] public int EmpleadoId {get;set;} public ThEmpleado Empleado {get;set;}=null!;
 [EnumDataType(typeof(TipoObligacion))] public TipoObligacion Tipo {get;set;}
 [Required,StringLength(150)] public string Entidad {get;set;}="";
 [Required,StringLength(80)] public string Referencia {get;set;}="";
 [Range(typeof(decimal),"0.01","999999999999",ParseLimitsInInvariantCulture=true)] public decimal MontoTotal {get;set;}
 [Range(1,600)] public int Cuotas {get;set;}
 [Range(typeof(decimal),"0.01","999999999999",ParseLimitsInInvariantCulture=true)] public decimal ValorCuota {get;set;}
 [DataType(DataType.Date)] public DateOnly InicioDescuento {get;set;}
 /// <summary>En qué nóminas se descuenta la cuota.</summary>
 public FrecuenciaDescuento Frecuencia {get;set;}
 /// <summary>Concepto de Nómina con el que se descuenta. Vacío: lo elige el sistema según la entidad.</summary>
 public int? ConceptoId {get;set;}
 [StringLength(1000)] public string? Observaciones {get;set;}
 public EstadoNovedad Estado {get;set;}=EstadoNovedad.Pendiente;
 public int RegistradoPorId {get;set;} public Usuario RegistradoPor {get;set;}=null!;
 public DateTimeOffset Fecha {get;set;} [Timestamp] public byte[] Version {get;set;}=[];
 public List<ThAbonoPrestamo> Abonos {get;set;}=[];
 [System.ComponentModel.DataAnnotations.Schema.NotMapped] public decimal Pagado=>Abonos.Where(a=>!a.Anulado).Sum(a=>a.Valor);
 [System.ComponentModel.DataAnnotations.Schema.NotMapped] public decimal Saldo=>MontoTotal-Pagado;
 string IRegistroTh.ReferenciaAuditoria=>$"{Tipo}:{EmpleadoId}:{Referencia}";
}
public class ThAbonoPrestamo : IRegistroTh
{
 public int Id {get;set;} public int PrestamoId {get;set;} public ThPrestamo Prestamo {get;set;}=null!;
 [DataType(DataType.Date)] public DateOnly FechaPago {get;set;}
 [Range(typeof(decimal),"0.01","999999999999",ParseLimitsInInvariantCulture=true)] public decimal Valor {get;set;}
 [Required,StringLength(80)] public string Referencia {get;set;}="";
 [StringLength(500)] public string? Observacion {get;set;}
 public int RegistradoPorId {get;set;} public Usuario RegistradoPor {get;set;}=null!;
 /// <summary>Lo descontó o registró Nómina; se corrige allá.</summary>
 public bool DeNomina {get;set;}
 public bool Anulado {get;set;} [Timestamp] public byte[] Version {get;set;}=[];
 string IRegistroTh.ReferenciaAuditoria=>$"abono:{PrestamoId}:{Referencia}";
}
public class ThCertificado : IRegistroTh
{
 public int Id {get;set;} public int EmpleadoId {get;set;} public ThEmpleado Empleado {get;set;}=null!;
 [Required,StringLength(30)] public string Numero {get;set;}="";
 [Required,StringLength(100)] public string Tipo {get;set;}="";
 [Required,StringLength(150)] public string Titulo {get;set;}="";
 [StringLength(200)] public string? Destinatario {get;set;}
 [Required,StringLength(12000)] public string Contenido {get;set;}="";
 [Required,StringLength(150)] public string Firmante {get;set;}="";
 [Required,StringLength(150)] public string CargoFirmante {get;set;}="";
 public byte[]? FirmaImagen {get;set;}
 [StringLength(30)] public string? FirmaTipo {get;set;}
 public string InstitucionJson {get;set;}="";
 public DateTimeOffset Fecha {get;set;} public bool Anulado {get;set;}
 public int EmitidoPorId {get;set;} public Usuario EmitidoPor {get;set;}=null!;
 public int? SolicitudId {get;set;} public ThSolicitudDocumento? Solicitud {get;set;}
 [Timestamp] public byte[] Version {get;set;}=[];
 string IRegistroTh.ReferenciaAuditoria=>Numero;
}
public class CertificadoEntrada
{
 [Range(1,int.MaxValue)] public int EmpleadoId {get;set;}
 [Required,StringLength(100)] public string Tipo {get;set;}="Certificado laboral";
 [Required,StringLength(150)] public string Titulo {get;set;}="Certificado laboral";
 [StringLength(200)] public string? Destinatario {get;set;}
 [Required,StringLength(12000)] public string Contenido {get;set;}="";
 [StringLength(150)] public string Firmante {get;set;}="";
 [StringLength(150)] public string CargoFirmante {get;set;}="";
 public int? CargoFirmanteId {get;set;}
 public int? SolicitudId {get;set;}
 public string? Aviso {get;set;}
 public bool? IncluirSalario {get;set;}
}
public class CertificadoImpresion
{
 public ThCertificado Certificado {get;set;}=null!;
 public Sigav.Models.Navegacion.Institucion Institucion {get;set;}=new();
}
public record FirmanteActual(string Nombre,int? CargoId,string? Cargo,byte[]? FirmaImagen,string? FirmaTipo);
public class GestionPersonalVista
{
 public List<ThVacacion> Vacaciones {get;set;}=[];
 public List<ThPrestamo> Prestamos {get;set;}=[];
 public List<ThCertificado> Certificados {get;set;}=[];
}
public static class TiposCertificado
{
 public static readonly string[] Todos=["Certificado laboral","Carta de recomendación","Certificado de ingresos","Certificado de funciones","Certificado de tiempo de servicio","Certificado de vacaciones","Certificado de capacitación","Constancia de prácticas","Paz y salvo","Otro certificado o carta"];
}
