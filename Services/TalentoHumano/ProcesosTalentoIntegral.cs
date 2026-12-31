using System.Globalization;
using Sigav.Areas.TalentoHumano.Models;
namespace Sigav.Services.TalentoHumano;
public record CampoIntegralTh(string Clave,string Nombre,string Ayuda,string Tipo="text",bool Obligatorio=true,string Seccion="")
{
 /// <summary>Columnas de un campo de cuadrícula. Cada fila se guarda en una línea y las celdas se separan con « | ».</summary>
 public string[] Columnas=>Tipo.StartsWith("tabla:",StringComparison.Ordinal)?Tipo[6..].Split('|'):[];
 /// <summary>Lista de la base de la que se elige: <c>lista:</c> solo admite sus opciones; <c>sugerida:</c> las propone y deja escribir otra.</summary>
 public string? Lista=>Tipo.StartsWith("lista:",StringComparison.Ordinal)||Tipo.StartsWith("sugerida:",StringComparison.Ordinal)?Tipo[(Tipo.IndexOf(':')+1)..].Split('+')[0]:null;
 /// <summary>Al elegir la persona o el proveedor se llenan otros campos: «dato:campo,dato:campo».</summary>
 public string Rellena{get;init;}="";
 /// <summary>Se abre con la persona de la sesión.</summary>
 public bool Yo{get;init;}
 /// <summary>Se abre con la fecha de hoy.</summary>
 public bool Hoy{get;init;}
 /// <summary>La persona elegida queda vinculada al registro.</summary>
 public bool Titular{get;init;}
 /// <summary>Se diligencia, pero el formato en papel no lo trae y no se imprime en la hoja.</summary>
 public bool Fuera{get;init;}
 /// <summary>Lista de frases que se pueden agregar al texto.</summary>
 public string Frases{get;init;}="";
 public string[][] Filas(string? valor)=>(valor??"").Split('\n',StringSplitOptions.RemoveEmptyEntries).Select(f=>f.Split('|').Select(c=>c.Trim()).ToArray()).ToArray();
}
public record ProcesoIntegralTh(string Codigo,string Nombre,string Modulo,string Objetivo,string[] Pasos,CampoIntegralTh[] Campos,bool Reservado=false,bool Individual=false);
public static class ProcesosTalentoIntegral
{
 public static readonly ProcesoIntegralTh[] Todos=[
  new("formacion","Capacitaciones y competencias","th.formacion","Gestionar el plan de formación, actividades, competencias y sus evidencias.",
   ["Definir necesidad, población y competencia.","Programar instructor, modalidad y recursos.","Registrar asistencia, evaluación y resultado.","Verificar brechas y conservar los soportes."],
   [new("competencia","Competencia / necesidad","Competencia y brecha que se trabajará."),new("modalidad","Modalidad e instructor","Interna, externa, presencial o virtual; instructor y material."),new("poblacion","Población y participantes","Cargo, servicio o referencia al listado institucional."),new("presupuesto","Presupuesto estimado","Valor de referencia; su aprobación se documenta por separado.","number"),new("evaluacion","Criterio de aprobación","Instrumento, escala y resultado mínimo esperado."),new("resultados","Resultado y asistencia","Referencia a asistencia, evaluación y refuerzos.",Obligatorio:false)]),
  new("asistencia","Asistencia y control de horarios","th.asistencia","Registrar y revisar las inconsistencias entre la jornada programada y la observada, sin conexión biométrica automática.",
   ["Identificar colaborador y jornada.","Registrar marcaciones o fuente de la inconsistencia.","Contrastar con turnos y novedades aprobadas.","Documentar justificación y decisión del responsable."],
   [new("entrada","Entrada observada","Fecha y hora de entrada en zona local.","datetime-local"),new("salida","Salida observada","Fecha y hora de salida en zona local.","datetime-local"),new("fuente","Fuente y referencia","Registro de marcación, reporte o soporte; no incluye datos biométricos."),new("inconsistencia","Inconsistencia y justificación","Retraso, ausencia, diferencia horaria o corrección sustentada.")],Individual:true),
  new("nomina","Novedades de nómina","th.nomina","Consolidar novedades administrativas para revisión y exportación al sistema de nómina.",
   ["Relacionar colaborador y período.","Registrar concepto, cantidad y soporte.","Obtener revisión y aprobación.","Exportar el consolidado y conservar la referencia del envío."],
   [new("periodo","Período","Período de nómina al que corresponde la novedad.","month"),new("concepto","Concepto","Horas extras, recargo, bonificación, descuento, incapacidad u otro concepto institucional."),new("cantidad","Cantidad / horas","Cantidad sustentada para revisión; sin liquidación automática.","number"),new("valor","Valor informado","Valor sustentado cuando corresponda; no calcula salario ni prestaciones.","number"),new("soporte","Referencia del soporte","Solicitud, autorización o novedad aprobada.")],Individual:true),
  new("sst","Seguridad y salud en el trabajo","th.sst","Gestionar el plan SG-SST, riesgos, inspecciones, EPP, comités y acciones con acceso restringido.",
   ["Clasificar actividad, riesgo o evento.","Definir responsables y medidas.","Adjuntar evidencias de acceso restringido.","Verificar la acción y su eficacia."],
   [new("tipo","Tipo de gestión","Plan, inspección, EPP, accidente, incidente, COPASST, convivencia o vigilancia."),new("riesgo","Peligro y control","Descripción administrativa del riesgo y medidas; los diagnósticos permanecen en custodia clínica."),new("accion","Acción y responsable","Acción preventiva o correctiva y responsable de ejecución."),new("eficacia","Verificación de eficacia","Resultado de seguimiento y medidas pendientes.",Obligatorio:false)],Reservado:true),
  new("bienestar","Bienestar laboral","th.bienestar","Programar actividades, beneficios y acciones de clima con seguimiento de participación.",
   ["Definir objetivo y población.","Coordinar recursos y convocatoria.","Registrar participación y satisfacción.","Evaluar resultados y acciones."],
   [new("actividad","Actividad o beneficio","Tipo de actividad, incentivo o reconocimiento."),new("poblacion","Población","Participantes o grupos convocados."),new("presupuesto","Presupuesto estimado","Recursos estimados para la actividad.","number"),new("resultado","Participación y satisfacción","Referencia al listado, encuesta y evaluación de la actividad.",Obligatorio:false)]),
  new("disciplinarios","Procesos disciplinarios","th.disciplinarios","Registrar actuaciones y soportes de un proceso bajo acceso restringido y decisión humana.",
   ["Registrar hechos y responsable del caso.","Documentar citación, comunicación y descargos.","Conservar evidencias y oportunidad de respuesta.","Registrar la decisión institucional y su notificación."],
   [new("hechos","Hechos y referencia","Descripción objetiva de los hechos y referencia institucional."),new("actuaciones","Actuaciones y comunicaciones","Citaciones, descargos, comunicaciones y fechas."),new("decision","Decisión y fundamento","La autoridad institucional registra su decisión; el sistema no impone sanciones.",Obligatorio:false),new("notificacion","Notificación y recursos","Referencia de notificación y seguimiento.",Obligatorio:false)],Reservado:true,Individual:true),
  new("retiros","Retiro y paz y salvo","th.retiros","Coordinar la desvinculación con lista de verificación y referencias de entrega entre áreas.",
   ["Registrar motivo y fecha efectiva.","Solicitar paz y salvo de Sistemas, Activo Fijo y áreas responsables.","Verificar activos, accesos, contratos y documentos.","Registrar aprobación y cierre con evidencias."],
   [new("motivo","Motivo de retiro","Motivo documentado por la autoridad institucional."),new("efectiva","Fecha efectiva","Fecha prevista o registrada del retiro.","date"),new("entrevista","Entrevista de salida","Referencia al soporte o justificación de no realización."),new("accesos","Accesos cancelados y verificados","Se confirma con evidencia de Sistemas.","checkbox",false),new("activos","Activos devueltos / paz y salvo","Se confirma con actas de Activo Fijo.","checkbox",false),new("contratos","Gestión contractual verificada","Se confirma la actuación contractual y administrativa.","checkbox",false),new("documentos","Documentación entregada","Se confirma la entrega documental.","checkbox",false)],Individual:true),
  new("privilegios","Privilegios clínicos","th.privilegios","Documentar autorizaciones institucionales por profesional, servicio y procedimiento, sin autorizar procedimientos en ORIGEN.",
   ["Identificar competencia, procedimiento y servicio.","Relacionar soportes profesionales verificados.","Registrar decisión de Dirección Médica.","Controlar restricciones, vigencia y renovación."],
   [new("servicio","Servicio","Servicio institucional de aplicación."),new("procedimientos","Procedimientos y alcance","Actividades para las que se tramita la autorización."),new("competencias","Competencias verificadas","Referencias de títulos, requisitos y comprobaciones."),new("vigencia","Fin de vigencia","Fecha para revisión o renovación.","date"),new("restricciones","Restricciones y condiciones","Condiciones institucionales o constancia de ausencia de restricciones.")],Individual:true),
  new("dimensionamiento","Dimensionamiento de personal","th.dimensionamiento","Registrar necesidades por servicio y comparar personal requerido con disponibilidad verificada.",
   ["Definir servicio y período de análisis.","Documentar criterio y demanda observada.","Registrar personal requerido y disponible.","Sustentar la brecha y la necesidad de contratación."],
   [new("servicio","Servicio y sede","Unidad objeto del análisis."),new("requerido","Personal requerido","Cantidad sustentada por el responsable del servicio.","number"),new("disponible","Personal disponible","Cantidad verificada para el período.","number"),new("criterio","Criterio y fuente","Camas, ocupación, carga u otra fuente verificable; no impone relaciones normativas."),new("accion","Acción sobre la brecha","Contratación, redistribución u otra medida propuesta.")])
 ];
 public static ProcesoIntegralTh Obtener(string codigo)=>Todos.Concat(FormatosInstitucionalesTh.Todos.Select(f=>f.Proceso)).SingleOrDefault(p=>p.Codigo==codigo)??throw new ReglaThException("Selecciona un proceso válido de Talento Humano.");
 public static string Estado(EstadoGestionTh e)=>e switch{EstadoGestionTh.EnCurso=>"En ejecución",EstadoGestionTh.EnRevision=>"En revisión",_=>e.ToString()};
 public static Dictionary<string,string> Validar(ProcesoIntegralTh proceso,Dictionary<string,string>? datos)
 {
  datos??=[];if(datos.Count>proceso.Campos.Length||datos.Keys.Any(k=>!proceso.Campos.Any(c=>c.Clave==k)))throw new ReglaThException("El formulario contiene campos ajenos al proceso.");
  var result=new Dictionary<string,string>();
  foreach(var c in proceso.Campos)
  {
   var v=datos.GetValueOrDefault(c.Clave)?.Trim()??"";
   if(c.Columnas.Length>0)v=Tabla(c,v);
   var maximo=c.Columnas.Length>0?120000:c.Tipo is "linea" or "clave"||c.Tipo is "persona" or "proveedor"||c.Lista!=null?300:2000;
   if(v.Length>maximo||c.Obligatorio&&v.Length==0)throw new ReglaThException($"Revisa {c.Nombre}; hasta {maximo} caracteres.");
   if(c.Tipo=="number"&&v.Length>0&&(!decimal.TryParse(v,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out var n)||n<0||n>999999999999m||decimal.Round(n,2)!=n))throw new ReglaThException($"{c.Nombre}: utiliza un valor positivo o cero, con hasta dos decimales.");
   if(c.Tipo=="date"&&v.Length>0&&(!DateOnly.TryParseExact(v,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var d)||d.Year is <1900 or >2100))throw new ReglaThException($"{c.Nombre}: fecha inválida.");
   if(c.Tipo=="month"&&v.Length>0&&(!DateOnly.TryParseExact(v+"-01","yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var m)||m.Year is <1900 or >2100))throw new ReglaThException("Período inválido.");
   if(c.Tipo=="datetime-local"&&v.Length>0&&(!DateTime.TryParseExact(v,new[]{"yyyy-MM-ddTHH:mm","yyyy-MM-ddTHH:mm:ss"},CultureInfo.InvariantCulture,DateTimeStyles.None,out var f)||f.Year is <1900 or >2100))throw new ReglaThException($"{c.Nombre}: fecha y hora inválidas.");
   if(c.Tipo=="time"&&v.Length>0&&!TimeOnly.TryParseExact(v,"HH:mm",CultureInfo.InvariantCulture,DateTimeStyles.None,out _))throw new ReglaThException($"{c.Nombre}: hora inválida.");
   if(c.Tipo=="checkbox")v=v is "true" or "on"?"true":"false";
   if(c.Tipo.StartsWith("select:")&&v.Length>0&&!c.Tipo[7..].Split('|').Contains(v))throw new ReglaThException($"Selecciona una opción válida en {c.Nombre}.");
   result[c.Clave]=v;
  }
  if(proceso.Codigo=="asistencia"&&DateTime.Parse(result["salida"],CultureInfo.InvariantCulture)<=DateTime.Parse(result["entrada"],CultureInfo.InvariantCulture))throw new ReglaThException("La salida debe ser posterior a la entrada.");
  FormatosInstitucionalesTh.Validar(proceso.Codigo,result);
  return result;
 }
 private static string Tabla(CampoIntegralTh c,string valor)
 {
  var filas=c.Filas(valor.Replace("\r","")).Where(f=>f.Any(x=>x.Length>0)).ToArray();
  if(filas.Any(f=>f.Length>c.Columnas.Length))throw new ReglaThException($"{c.Nombre}: hay filas con más columnas de las del formato.");
  if(filas.Length>300)throw new ReglaThException($"{c.Nombre}: registra hasta trescientas filas.");
  return string.Join('\n',filas.Select(f=>string.Join(" | ",f.Concat(Enumerable.Repeat("",c.Columnas.Length-f.Length)))));
 }
 public static void ValidarTransicion(EstadoGestionTh anterior,EstadoGestionTh siguiente,bool evidencia,bool esAutor,bool retiroCompleto)
 {
  var permitidos=anterior switch{
   EstadoGestionTh.Programado=>new[]{EstadoGestionTh.EnCurso,EstadoGestionTh.Anulado},
   EstadoGestionTh.EnCurso=>new[]{EstadoGestionTh.EnRevision,EstadoGestionTh.Anulado},
   EstadoGestionTh.EnRevision=>new[]{EstadoGestionTh.EnCurso,EstadoGestionTh.Aprobado,EstadoGestionTh.Anulado},
   EstadoGestionTh.Aprobado=>new[]{EstadoGestionTh.Finalizado,EstadoGestionTh.Anulado},_=>Array.Empty<EstadoGestionTh>()};
  if(!permitidos.Contains(siguiente))throw new ReglaThException("El cambio de estado no corresponde a la etapa actual.");
  if(siguiente==EstadoGestionTh.Aprobado&&esAutor)throw new ReglaThException("La aprobación debe realizarla un usuario diferente al creador del registro.");
  if(siguiente is EstadoGestionTh.Aprobado or EstadoGestionTh.Finalizado&&!evidencia)throw new ReglaThException("Adjunta evidencia antes de aprobar o finalizar.");
  if(siguiente is EstadoGestionTh.Aprobado or EstadoGestionTh.Finalizado&&!retiroCompleto)throw new ReglaThException("Completa la verificación de accesos, activos, contratos y documentos antes de aprobar o cerrar el retiro.");
 }
}
