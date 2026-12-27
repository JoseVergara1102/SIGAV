using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
namespace Sigav.Areas.TalentoHumano.Models;

public record PlantillaComunicacionTh(string Codigo, string Nombre, bool Individual, string Asunto, string Cuerpo);
public static class PlantillasComunicacionTh
{
 public static readonly PlantillaComunicacionTh[] Todas = [
  new("nomina", "Desprendibles de nómina", true, "Comprobante de nómina", "Compartimos la información de tu comprobante de pago. Para consultas sobre la liquidación, comunícate con Talento Humano."),
  new("vacaciones", "Vacaciones y permisos", true, "Información sobre tu solicitud de vacaciones o permiso", "Compartimos información sobre tu solicitud de vacaciones o permiso. Para confirmar fechas, estado de la solicitud y condiciones de reintegro, comunícate con Talento Humano."),
  new("contratos", "Contratos y documentos laborales", true, "Documentación laboral", "Compartimos información relacionada con tu documentación laboral. Revisa las indicaciones de esta comunicación antes de realizar la firma o entregar los soportes correspondientes."),
  new("bienvenida", "Ingreso y bienvenida", true, "Bienvenida e inducción", "Te damos la bienvenida a la institución. Talento Humano te acompañará en tu proceso de ingreso e inducción y en la preparación de los documentos requeridos."),
  new("capacitaciones", "Capacitaciones", false, "Invitación a capacitación", "Te invitamos a participar en las actividades de capacitación institucional. Consulta las indicaciones de esta comunicación para conocer la programación y la forma de participación."),
  new("evaluaciones", "Evaluaciones de desempeño", true, "Evaluación de desempeño", "Compartimos información de tu proceso de evaluación de desempeño. Revisa las actividades y orientaciones de esta comunicación y contacta a Talento Humano si necesitas acompañamiento."),
  new("sst", "Seguridad y salud en el trabajo", true, "Información de seguridad y salud en el trabajo", "Compartimos información relacionada con las actividades de seguridad y salud en el trabajo. Revisa las indicaciones de esta comunicación para conocer la programación y los requisitos de participación."),
  new("bienestar", "Bienestar y beneficios", false, "Bienestar y beneficios", "Queremos compartir contigo información sobre las actividades de bienestar y los beneficios institucionales. Consulta las indicaciones de esta comunicación para conocer los requisitos y la forma de participación."),
  new("comunicados", "Comunicados internos", false, "Comunicado de Talento Humano", "Compartimos información de interés para los colaboradores de la institución. Si tienes inquietudes sobre esta comunicación, puedes dirigirte a Talento Humano."),
  new("encuestas", "Encuestas", false, "Invitación a participar en encuesta", "Tu opinión es importante para mejorar nuestros procesos. Te invitamos a participar en la encuesta institucional siguiendo las indicaciones de esta comunicación."),
  new("datos", "Actualización de datos y vencimientos", false, "Actualización de datos y documentos", "Te solicitamos revisar tus datos y documentos registrados en el portal del colaborador. Actualiza la información que corresponda y contacta a Talento Humano si necesitas orientación."),
  new("retiro", "Retiro de personal", true, "Entrega del cargo y proceso de retiro", "Compartimos información para acompañar tu proceso de retiro. Coordina con Talento Humano la entrega del cargo, los documentos y los demás requisitos aplicables.")
 ];
 public static PlantillaComunicacionTh Obtener(string codigo) => Todas.SingleOrDefault(p => p.Codigo == codigo) ?? throw new Sigav.Services.TalentoHumano.ReglaThException("Selecciona un tipo de comunicación válido.");
 public static readonly string[] Meses = ["Enero","Febrero","Marzo","Abril","Mayo","Junio","Julio","Agosto","Septiembre","Octubre","Noviembre","Diciembre"];
 public static string PersonalizarAsunto(string texto, ThEmpleado empleado) => Regex.Replace(texto,@"\{\s*nombre\s*\}",_=>empleado.NombreCompleto.Trim(),RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
 public static string Personalizar(string cuerpo, ThEmpleado empleado)
 {
  var nombre=empleado.NombreCompleto.Trim();
  if(string.IsNullOrWhiteSpace(nombre))throw new Sigav.Services.TalentoHumano.ReglaThException("Completa el nombre del colaborador antes de preparar el correo.");
  return Regex.IsMatch(cuerpo,@"\{\s*nombre\s*\}",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant)?PersonalizarAsunto(cuerpo,empleado):$"Hola, {nombre}.\n\n{cuerpo}";
 }
 public static string LeerPeriodo(string cuerpo)
 {
  var coincidencia=Regex.Match(cuerpo,@"\APeríodo: ([^\r\n]{1,80})\r?\n\r?\n");
  return coincidencia.Success?coincidencia.Groups[1].Value:"";
 }
 public static (string Asunto,string Cuerpo) ConPeriodo(string asunto,string cuerpo,string? periodo)
 {
  periodo=periodo?.Trim()??"";
  if(periodo.Length>80||periodo.IndexOfAny(['\r','\n','{','}','[',']'])>=0)throw new Sigav.Services.TalentoHumano.ReglaThException("Escribe un período de hasta 80 caracteres, sin saltos de línea ni marcadores pendientes.");
  var anterior=LeerPeriodo(cuerpo);
  if(anterior.Length>0){cuerpo=Regex.Replace(cuerpo,@"\APeríodo: [^\r\n]{1,80}\r?\n\r?\n","");var sufijo=" · "+anterior;if(asunto.EndsWith(sufijo,StringComparison.Ordinal))asunto=asunto[..^sufijo.Length];}
  if(periodo.Length>0)
  {
   asunto=Regex.Replace(asunto,@"\[(?:per[ií]odo)\]|\{\s*per[ií]odo\s*\}",_=>periodo,RegexOptions.IgnoreCase);
   cuerpo=Regex.Replace(cuerpo,@"\[(?:per[ií]odo)\]|\{\s*per[ií]odo\s*\}",_=>periodo,RegexOptions.IgnoreCase);
   if(!asunto.EndsWith(" · "+periodo,StringComparison.Ordinal))asunto+=" · "+periodo;cuerpo=$"Período: {periodo}\n\n{cuerpo}";
  }
  if(asunto.Length>200||cuerpo.Length>12000)throw new Sigav.Services.TalentoHumano.ReglaThException("El asunto con el período admite hasta 200 caracteres y el mensaje hasta 12000.");
  return(asunto.Trim(),cuerpo.Trim());
 }
 public static void ValidarEnvio(string asunto,string cuerpo)
 {
  if(asunto.Length>200||asunto.Contains('\r')||asunto.Contains('\n'))throw new Sigav.Services.TalentoHumano.ReglaThException("El asunto personalizado debe ocupar una línea y tener hasta 200 caracteres.");
  if(Regex.IsMatch(asunto+"\n"+cuerpo,@"\[[^\]\r\n]{1,100}\]|\{[^{}\r\n]{1,100}\}"))throw new Sigav.Services.TalentoHumano.ReglaThException("El mensaje contiene campos pendientes de completar. Revisa la vista previa y edita el borrador antes de autorizar.");
 }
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
 [StringLength(80)] public string? Periodo { get; set; }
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
 [StringLength(80)] public string? Periodo { get; set; }
 public Guid Id { get; set; }
 [Required] public string Version { get; set; } = "";
 [Required, StringLength(200)] public string Asunto { get; set; } = "";
 [Required, StringLength(12000)] public string Cuerpo { get; set; } = "";
}
