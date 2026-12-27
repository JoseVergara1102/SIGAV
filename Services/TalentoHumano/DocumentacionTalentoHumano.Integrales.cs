using Sigav.Areas.TalentoHumano.Models;
namespace Sigav.Services.TalentoHumano;
public static partial class DocumentacionTalentoHumano
{
 private static IEnumerable<TemaManualTh> Integrales()
 {
  foreach(var p in ProcesosTalentoIntegral.Todos)
  {
   var (roles,antes,verificar,errores,ejemplo,alcance)=p.Codigo switch
   {
    "formacion"=>("Talento Humano coordina; instructores y líderes aportan soportes; un revisor autorizado aprueba.",
     "Identifica la competencia y la población; prepara material, instructor, recursos y criterio de evaluación.",
     "Relaciona asistencia, evaluación y resultado con la necesidad inicial. Para que una actividad aparezca en el portal debe estar aprobada o finalizada y vinculada a esa ficha.",
     "Confundir personas convocadas con capacitadas; publicar una actividad institucional como si estuviera asignada individualmente; aprobar sin evidencia de participación.",
     "Ejemplo ilustrativo: se programa formación sobre una plataforma, se adjunta asistencia y evaluación y un revisor diferente valida los soportes.",
     "La actividad documenta formación y competencias. El aprendizaje por pasos utiliza Inducción; este expediente no es un LMS completo ni un banco automático de preguntas."),
    "asistencia"=>("Talento Humano y responsables de jornada revisan; el aprobador autorizado registra la decisión.",
     "Identifica la persona, la jornada programada y una fuente verificable de entrada y salida.",
     "La salida debe ser posterior a la entrada. Contrasta fechas y justificación con turnos y novedades aprobadas; conserva la fuente de la marcación.",
     "Registrar solo horas sin fecha; corregir sin soporte; suponer que este formulario está conectado a un reloj biométrico.",
     "Ejemplo ilustrativo: se documenta una diferencia entre programación y marcación observada, se incorpora la justificación y se remite a revisión.",
     "Los registros son manuales y referenciados. No se almacenan huellas biométricas ni se liquidan recargos automáticamente."),
    "nomina"=>("Talento Humano consolida; los responsables autorizados verifican y aprueban; nómina recibe el consolidado.",
     "Determina período, persona, concepto y soporte aprobado. Verifica la unidad de cantidad y el origen del valor informado.",
     "Contrasta período, cantidad y valor con el soporte. Revisa el estado de cada fila exportada y conserva la referencia de entrega al sistema de nómina.",
     "Exportar pendientes como si fueran aprobados; duplicar una novedad ya remitida; considerar el valor informado como liquidación calculada por SIGAV.",
     "Ejemplo ilustrativo: una novedad de horas se registra con referencia de autorización, se revisa por otro usuario y se incluye en el consolidado identificado por período.",
     "El Excel consolida los registros del proceso y sus estados; requiere revisión del receptor. Finalizar un expediente no cierra automáticamente un período de nómina ni realiza envío por API."),
    "sst"=>("Responsables SG-SST expresamente autorizados; los profesionales ocupacionales conservan su competencia y custodia clínica.",
     "Define si se trata de plan, inspección, EPP, evento, comité o vigilancia. Determina responsable y clasificación de los soportes.",
     "Comprueba la acción, su responsable y la evidencia de eficacia. Verifica que anexos y notas solo se consulten desde el proceso autorizado.",
     "Adjuntar soportes ocupacionales al expediente general; escribir diagnósticos en reportes generales; asumir que un usuario técnico tiene acceso por administrar la plataforma.",
     "Ejemplo ilustrativo: una inspección identifica una condición de riesgo, se programa su control, se adjunta el soporte y se documenta la verificación de la acción.",
     "Expediente restringido, separado de documentos administrativos y portal. La gestión del proceso no reemplaza la historia clínica ocupacional ni la investigación especializada requerida por la institución."),
    "bienestar"=>("Talento Humano y responsables de bienestar; participan las unidades convocadas.",
     "Define la actividad o beneficio, población, recursos y forma de recoger participación o satisfacción.",
     "Contrasta convocados con los soportes de participación y documenta resultados y oportunidades de mejora.",
     "Registrar una convocatoria como actividad ejecutada; aprobar solo con fotografías sin identificar alcance; interpretar una actividad como encuesta de clima respondida.",
     "Ejemplo ilustrativo: se programa una jornada institucional, se registra su población y presupuesto de referencia y se incorporan asistencia y resultados.",
     "El expediente controla la actividad. Las encuestas de clima se administran en Evaluaciones; no hay motor automático de incentivos o beneficios."),
    "disciplinarios"=>("Responsables institucionales con permiso específico de Gestión Disciplinaria; las decisiones son humanas.",
     "Identifica a la persona y la referencia del caso; organiza hechos, comunicaciones y soportes autorizados.",
     "Comprueba cronología, actuaciones, decisión y referencia de notificación. Conserva la oportunidad de respuesta y los soportes del procedimiento institucional.",
     "Incluir conclusiones como hechos comprobados sin soporte; compartir el expediente por el portal; tratar el cambio de estado como una sanción automática.",
     "Ejemplo ilustrativo: se registra una actuación, se adjunta la comunicación y se conserva el soporte de respuesta antes de documentar la decisión institucional.",
     "El acceso es restringido y no publica actuaciones en el expediente administrativo general. La plataforma registra el proceso; no determina culpabilidad, impone sanciones ni sustituye la revisión competente."),
    "retiros"=>("Talento Humano coordina; Sistemas, Activo Fijo y áreas responsables acreditan sus entregas; el aprobador verifica.",
     "Confirma persona, motivo y fecha efectiva. Coordina entrevista y solicita soportes de paz y salvo a las áreas.",
     "Antes de aprobar o finalizar deben estar verificadas las casillas de accesos, activos, contratos y documentación, respaldadas por evidencia.",
     "Marcar paz y salvo sin acta; asumir que finalizar desactiva una cuenta; confundir un equipo consultado en el portal con un activo devuelto.",
     "Ejemplo ilustrativo: Sistemas entrega la referencia de cancelación de accesos y Activo Fijo el acta de devolución; Talento Humano verifica el conjunto antes del cierre.",
     "La lista documenta actuaciones autorizadas. El cierre no cancela usuarios, libera equipos ni liquida contratos automáticamente; cada área realiza su operación en el módulo correspondiente."),
    "privilegios"=>("Dirección Médica y responsables con permiso específico; Talento Humano aporta soportes autorizados.",
     "Identifica profesional, servicio, procedimientos, competencias verificadas y condiciones institucionales de autorización.",
     "Contrasta el alcance con los soportes de formación, la decisión institucional, restricciones y fecha de revisión o renovación.",
     "Confundir una titulación con una autorización institucional; omitir restricciones; interpretar el registro como permiso automático para ejecutar procedimientos en ORIGEN.",
     "Ejemplo ilustrativo: se documenta una autorización para un servicio y procedimientos definidos, indicando soporte, condiciones y fin de vigencia.",
     "El proceso conserva autorizaciones administrativas de la institución. No se conecta a ORIGEN ni bloquea o habilita la ejecución clínica en otro sistema."),
    _=>("Talento Humano, coordinadores de servicio y responsables de planeación.",
     "Define sede, servicio y período de análisis. Reúne fuentes de demanda y disponibilidad real y el criterio institucional utilizado.",
     "Contrasta requerido y disponible con sus fuentes y explica la brecha y la acción propuesta. Documenta restricciones que afecten la disponibilidad.",
     "Utilizar cifras ilustrativas como datos reales; convertir el número de contratados en disponibilidad efectiva; aplicar una relación de personal sin una fuente validada.",
     "Ejemplo ilustrativo: se compara personal requerido y disponible de un servicio para sustentar una redistribución o solicitud de contratación.",
     "Las cantidades son registradas y sustentadas por el responsable. No se obtiene ocupación hospitalaria automáticamente ni se impone una razón normativa de personal.")
   };
   var accion=p.Codigo switch{"formacion"=>"Formacion","asistencia"=>"Asistencia","nomina"=>"Nomina","sst"=>"Sst","bienestar"=>"Bienestar","disciplinarios"=>"Disciplinarios","retiros"=>"Retiros","privilegios"=>"Privilegios",_=>"Dimensionamiento"};
   yield return D(p.Codigo,"5. Procesos especializados",p.Nombre,p.Modulo,"GestionIntegral",accion,
    "Campos comunes: título, colaborador "+(p.Individual?"obligatorio":"opcional para actividades institucionales")+", responsable, inicio, límite y alcance. Los campos específicos se describen a continuación.",
    ["Crear un expediente con programación y responsable.","Diligenciar el formulario específico del proceso.","Adjuntar soportes privados con autor y fecha.","Registrar actuaciones y devolución para ajuste.","Obtener aprobación de un usuario diferente al creador y finalizar con evidencia.","Exportar el consolidado cuando el perfil lo permita."],antes,verificar,errores,ejemplo,
    "Programado → En ejecución → En revisión → Aprobado → Finalizado. Desde revisión puede devolverse a ejecución. La anulación conserva el expediente; los registros cerrados no admiten cambios normales.",roles,alcance,p.Codigo=="formacion") with{Campos=p.Campos.Select(c=>new CampoManualTh(c.Nombre,c.Ayuda+(c.Obligatorio?" Campo obligatorio.":" Se completa cuando corresponda."))).ToArray()};
  }
 }
}
