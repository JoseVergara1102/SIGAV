using System.ComponentModel.DataAnnotations;
namespace Sigav.Areas.TalentoHumano.Models;

public record PlantillaComunicacionTh(string Codigo, string Nombre, bool Individual, string Asunto, string Cuerpo);
public static class PlantillasComunicacionTh
{
 public static readonly PlantillaComunicacionTh[] Todas = [
  new("nomina", "Desprendibles de nómina", true, "Comprobante de nómina · [período]", "Hola, {nombre}.\n\nAdjuntamos tu comprobante de pago del período [período]. Para consultas sobre la liquidación, comunícate con Talento Humano."),
  new("vacaciones", "Vacaciones y permisos", true, "Respuesta a tu solicitud de vacaciones o permiso", "Hola, {nombre}.\n\nTu solicitud de [vacaciones / permiso] para las fechas [fechas] se encuentra [estado].\n\nObservaciones: [detalle]."),
  new("contratos", "Contratos y documentos laborales", true, "Documento laboral para revisión o firma", "Hola, {nombre}.\n\nCompartimos tu [contrato / otrosí / documento] para revisión.\n\nInstrucciones para la firma: [instrucciones].\nFecha límite: [fecha]."),
  new("bienvenida", "Ingreso y bienvenida", true, "Bienvenida e inducción", "Hola, {nombre}.\n\nTe damos la bienvenida. Tu inducción está prevista para [fecha y hora] en [lugar].\n\nDocumentos requeridos: [documentos].\nPersona de contacto: [contacto]."),
  new("capacitaciones", "Capacitaciones", false, "Invitación a capacitación · [tema]", "Hola, {nombre}.\n\nTe invitamos a la capacitación [tema].\nFecha y hora: [fecha y hora].\nLugar o enlace: [lugar o enlace].\nInscripción y asistencia: [instrucciones]."),
  new("evaluaciones", "Evaluaciones de desempeño", true, "Evaluación de desempeño · [período]", "Hola, {nombre}.\n\nCompartimos la información de tu evaluación de desempeño del período [período].\n\nActividad o resultado: [detalle].\nFecha límite y pasos a seguir: [instrucciones]."),
  new("sst", "Seguridad y salud en el trabajo", true, "Citación de seguridad y salud en el trabajo", "Hola, {nombre}.\n\nTe convocamos a [examen ocupacional / jornada / actividad].\nFecha y hora: [fecha y hora].\nLugar: [lugar].\nPreparación requerida: [instrucciones]."),
  new("bienestar", "Bienestar y beneficios", false, "Bienestar · [actividad o beneficio]", "Hola, {nombre}.\n\nQueremos compartir contigo [actividad / beneficio / reconocimiento].\n\nFechas, requisitos y forma de participación: [detalle]."),
  new("comunicados", "Comunicados internos", false, "Comunicado de Talento Humano · [tema]", "Hola, {nombre}.\n\nInformamos lo siguiente: [comunicado].\n\nFecha de aplicación: [fecha].\nCanal de consultas: [contacto]."),
  new("encuestas", "Encuestas", false, "Participa en nuestra encuesta · [tema]", "Hola, {nombre}.\n\nTe invitamos a responder la encuesta sobre [tema].\nEnlace: [enlace].\nFecha límite: [fecha].\n\nUso de las respuestas y condiciones de participación: [detalle]."),
  new("datos", "Actualización de datos y vencimientos", false, "Actualización de datos y documentos", "Hola, {nombre}.\n\nTe solicitamos revisar y actualizar [datos o documentos] antes del [fecha].\n\nRealiza la actualización por el canal institucional: [instrucciones]."),
  new("retiro", "Retiro de personal", true, "Entrega del cargo y proceso de retiro", "Hola, {nombre}.\n\nCompartimos las instrucciones para tu proceso de retiro.\nEntrega del cargo: [detalle].\nPaz y salvo: [instrucciones].\nEncuesta de salida: [enlace].\nContacto: [contacto].")
 ];
 public static PlantillaComunicacionTh Obtener(string codigo) => Todas.SingleOrDefault(p => p.Codigo == codigo) ?? throw new Sigav.Services.TalentoHumano.ReglaThException("Selecciona un tipo de comunicación válido.");
 public static string Personalizar(string cuerpo, ThEmpleado empleado) => cuerpo.Replace("{nombre}", empleado.NombreCompleto, StringComparison.Ordinal);
}

public class ThComunicacion : IRegistroTh
{
 public Guid Id { get; set; }
 [Required, StringLength(30)] public string Tipo { get; set; } = "";
 [Required, StringLength(200)] public string Asunto { get; set; } = "";
 [Required, StringLength(12000)] public string Cuerpo { get; set; } = "";
 [StringLength(30)] public string Estado { get; set; } = "Borrador";
 public DateTimeOffset Creada { get; set; }
 public DateTimeOffset? Programada { get; set; }
 public DateTimeOffset? Iniciada { get; set; }
 public DateTimeOffset? Finalizada { get; set; }
 public int CreadaPorId { get; set; }
 public int? AprobadaPorId { get; set; }
 [StringLength(180)] public string? NombreAdjunto { get; set; }
 [StringLength(80)] public string? ClaveArchivo { get; set; }
 [StringLength(100)] public string? TipoAdjunto { get; set; }
 [StringLength(64)] public string? Sha256 { get; set; }
 public long Longitud { get; set; }
 [Timestamp] public byte[] Version { get; set; } = [];
 public List<ThComunicacionDestino> Destinos { get; set; } = [];
 string IRegistroTh.ReferenciaAuditoria => $"comunicacion:{Id}";
}
public class ThComunicacionDestino : IRegistroTh
{
 public int Id { get; set; }
 public Guid ComunicacionId { get; set; }
 public ThComunicacion Comunicacion { get; set; } = null!;
 public int EmpleadoId { get; set; }
 public ThEmpleado Empleado { get; set; } = null!;
 [Required, StringLength(150)] public string Destinatario { get; set; } = "";
 [StringLength(30)] public string Estado { get; set; } = "Pendiente";
 [StringLength(500)] public string? Resultado { get; set; }
 public DateTimeOffset? Enviado { get; set; }
 [Timestamp] public byte[] Version { get; set; } = [];
 string IRegistroTh.ReferenciaAuditoria => $"comunicacion:{ComunicacionId}:destino:{Id}";
}
public class ComunicacionEntrada
{
 public Guid Solicitud { get; set; } = Guid.NewGuid();
 [Required, StringLength(30)] public string Tipo { get; set; } = "comunicados";
 [Required, StringLength(200)] public string Asunto { get; set; } = "";
 [Required, StringLength(12000)] public string Cuerpo { get; set; } = "";
 public int? EmpleadoId { get; set; }
 public bool Grupo { get; set; }
 public int? DependenciaId { get; set; }
 public IFormFile? Adjunto { get; set; }
}
public class ComunicacionLista
{
 public List<ThComunicacion> Comunicaciones { get; set; } = [];
 public int Pagina { get; set; }
 public int Total { get; set; }
 public string? Tipo { get; set; }
 public string? Estado { get; set; }
 public int Paginas => Math.Max(1, (Total + 19) / 20);
}
public class ComunicacionEdicion
{
 public Guid Id { get; set; }
 [Required] public string Version { get; set; } = "";
 [Required, StringLength(200)] public string Asunto { get; set; } = "";
 [Required, StringLength(12000)] public string Cuerpo { get; set; } = "";
}
