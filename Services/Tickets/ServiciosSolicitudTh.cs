using Sigav.Services.TalentoHumano;
namespace Sigav.Services.Tickets;

public record ServicioSolicitudTh(string Codigo, string Nombre, string Ayuda, string? TipoCertificado = null, bool Periodo = false, bool Fechas = false);
public static class ServiciosSolicitudTh
{
 public static readonly ServicioSolicitudTh[] Todos = [
  new("th.certificado-laboral", "Certificado laboral", "Indica para qué necesitas el certificado y a quién debe dirigirse.", "Certificado laboral"),
  new("th.certificado-ingresos", "Certificado de ingresos y retenciones", "Indica el año o período que necesitas certificar.", "Certificado de ingresos", Periodo:true),
  new("th.nomina", "Desprendible de nómina", "Indica el período de pago que necesitas. No adjuntes documentos de otras personas.", Periodo:true),
  new("th.certificado-funciones", "Certificado de funciones o tiempo de servicio", "Indica las funciones o el tiempo de servicio que necesitas certificar.", "Certificado de funciones"),
  new("th.cartas", "Cartas laborales y recomendaciones", "Describe el propósito de la carta y su destinatario.", "Carta de recomendación"),
  new("th.contratos", "Contratos y otrosíes", "Indica el contrato o documento que necesitas consultar, revisar o firmar."),
  new("th.vacaciones", "Vacaciones", "Indica las fechas solicitadas. Talento Humano verificará los días y la aprobación; radicar el ticket no aprueba las vacaciones.", Fechas:true),
  new("th.permisos", "Permisos y licencias", "Indica las fechas, el tipo de permiso y el motivo para su revisión.", Fechas:true),
  new("th.incapacidades", "Incapacidades y novedades", "Indica las fechas y adjunta únicamente los soportes laborales requeridos, sin historia clínica.", Fechas:true),
  new("th.seguridad-social", "Afiliaciones y seguridad social", "Describe la afiliación, traslado o novedad que necesitas gestionar."),
  new("th.datos", "Actualización de datos y documentos", "Describe qué dato o documento necesitas actualizar en tu ficha."),
  new("th.formacion", "Capacitación e inducción", "Indica el curso, la ruta de inducción o la constancia requerida.", "Certificado de capacitación"),
  new("th.bienestar", "Bienestar y beneficios", "Indica la actividad o el beneficio y tu consulta."),
  new("th.evaluaciones", "Evaluaciones y encuestas", "Indica la evaluación o encuesta y la ayuda que necesitas."),
  new("th.sst", "Seguridad y salud en el trabajo", "Describe la cita ocupacional o actividad de prevención que necesitas gestionar."),
  new("th.retiro", "Retiro y paz y salvo", "Indica la fecha de retiro y los documentos o entregas pendientes.", "Paz y salvo"),
  new("th.documentos", "Otros documentos y solicitudes", "Describe el documento o la gestión laboral que necesitas.", "Otro certificado o carta")
 ];
 public static ServicioSolicitudTh? Buscar(string? codigo) => Todos.SingleOrDefault(s => s.Codigo == codigo);
 public static string ParaTipo(string tipo) => Todos.FirstOrDefault(s => s.TipoCertificado == tipo)?.Codigo ?? "th.documentos";
}
