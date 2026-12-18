using System.ComponentModel.DataAnnotations;
namespace Sigav.Areas.Calidad.Models;

public record CampoCalidad(string Clave,string Nombre,string Tipo="text",bool Obligatorio=false,string[]? Opciones=null,int Maximo=2000);
public static class FichasCalidad
{
    private static CampoCalidad Texto(string clave,string nombre,bool requerido=true)=>new(clave,nombre,"text",requerido,null,250);
    private static CampoCalidad Lista(string clave,string nombre,params string[] opciones)=>new(clave,nombre,"select",true,opciones);
    private static CampoCalidad Area(string clave,string nombre,bool requerido=false)=>new(clave,nombre,"textarea",requerido);
    public static readonly Dictionary<string,CampoCalidad[]> Campos = new()
    {
        ["procesos"]=[Lista("clase","Clase de proceso","Estratégico","Misional","Apoyo","Evaluación"),Texto("objetivo","Objetivo del proceso"),Area("entradas","Entradas y proveedores"),Area("salidas","Salidas y usuarios"),Area("interacciones","Interacciones con otros procesos")],
        ["documentos"]=[Lista("clase","Tipo documental","Manual","Procedimiento","Instructivo","Formato","Política","Otro"),Texto("elaborador","Elaborado por"),Texto("revisor","Revisado por",false),Texto("aprobador","Aprobado por",false)],
        ["habilitacion"]=[Texto("sede","Sede"),Texto("servicio","Servicio evaluado"),Texto("criterio","Estándar / requisito"),Lista("cumplimiento","Resultado de autoevaluación","Sin evaluar","Cumple","No cumple","No aplica"),Area("brecha","Brecha y evidencia de cumplimiento")],
        ["acreditacion"]=[Texto("grupo","Grupo de estándares"),Texto("estandar","Estándar evaluado"),new("calificacion","Calificación interna (0 a 5)","score",true),Area("fortalezas","Fortalezas"),Area("oportunidades","Oportunidades de mejora")],
        ["seguridad"]=[Lista("clase","Clasificación","Incidente","Evento adverso","Indicio de atención insegura","Otro"),Texto("servicio","Servicio involucrado"),Lista("severidad","Severidad reportada","Sin daño","Leve","Moderada","Grave","Por determinar"),Area("inmediatas","Acciones inmediatas")],
        ["pamec"]=[Texto("ciclo","Ciclo / período"),Lista("etapa","Etapa de trabajo","Autoevaluación","Selección de procesos","Priorización","Calidad esperada","Medición inicial","Plan de acción","Evaluación","Aprendizaje organizacional"),Area("esperada","Calidad esperada",true),Area("observada","Calidad observada",true),Area("aprendizaje","Aprendizaje organizacional")],
        ["auditorias"]=[Lista("clase","Tipo de auditoría","Interna","Externa","Seguimiento"),Texto("auditor","Auditor líder"),Area("criterios","Criterios de auditoría",true),Area("hallazgos","Hallazgos / no conformidades")],
        ["indicadores"]=[Texto("periodo","Período de medición"),Texto("fuente","Fuente de información"),Lista("frecuencia","Frecuencia","Mensual","Bimestral","Trimestral","Semestral","Anual","Otra")],
        ["riesgos"]=[Lista("clase","Clase de riesgo","Estratégico","Operativo","Clínico","Financiero","Tecnológico","Otro"),Area("causas","Causas del riesgo",true),Area("consecuencias","Consecuencias"),Area("residual","Evaluación de los controles y riesgo residual")],
        ["mejoramiento"]=[Texto("origen","Origen del hallazgo"),Lista("clase","Tipo de acción","Correctiva","Preventiva","Mejora"),Area("causa","Causa identificada",true),Area("eficacia","Criterio de verificación de eficacia")],
        ["pqrsf"]=[Lista("clase","Tipo de solicitud","Petición","Queja","Reclamo","Sugerencia","Felicitación"),Lista("canal","Canal de recepción","Presencial","Telefónico","Correo electrónico","Web","Buzón","Otro"),Texto("referencia","Referencia interna del solicitante"),new("fechaRespuesta","Fecha de respuesta","date"),Area("respuesta","Respuesta y constancia de comunicación")],
        ["humanizacion"]=[Lista("clase","Línea de trabajo","Trato digno","Comunicación","Accesibilidad","Experiencia del paciente","Otra"),Texto("poblacion","Población / servicio"),Area("metodologia","Método de evaluación",true),Area("resultados","Resultados y oportunidades de mejora")],
        ["normativa"]=[Texto("numero","Número / referencia de norma"),Texto("emisor","Entidad emisora"),new("expedicion","Fecha de expedición","date",true),Lista("aplicabilidad","Aplicabilidad","Aplica","No aplica","En evaluación"),Area("obligaciones","Obligaciones y evidencia de cumplimiento")],
        ["guias"]=[Texto("especialidad","Servicio / especialidad"),Texto("version","Versión del protocolo"),Texto("fuente","Fuente / referencia"),Lista("adopcion","Estado de adopción","En revisión","Adoptada","Adaptada","Retirada"),Area("socializacion","Adopción y socialización")],
        ["vigilancia"]=[Texto("autoridad","Autoridad / entidad"),Texto("acta","Número de acta / requerimiento"),Lista("concepto","Concepto reportado","Pendiente","Favorable","Con requerimientos","Desfavorable","No aplica"),Area("requerimientos","Requerimientos y hallazgos",true)],
        ["capacitaciones"]=[Texto("facilitador","Facilitador"),Texto("poblacion","Población objetivo"),new("convocados","Personas convocadas","integer",true),new("asistentes","Personas asistentes","integer",true),Area("evaluacion","Evaluación y resultados de aprendizaje")],
        ["comites"]=[Texto("comite","Nombre del comité"),Texto("acta","Número de acta"),Texto("secretario","Secretario / relator"),Lista("quorum","Quórum","Pendiente de verificar","Con quórum","Sin quórum"),Area("decisiones","Decisiones adoptadas",true)],
        ["hallazgos"]=[Lista("origen","Origen","Auditoría","Tickets","Sistemas","Talento Humano","Revisión institucional","Otro"),Lista("clase","Clasificación","No conformidad","Observación","Oportunidad de mejora"),Texto("criterio","Criterio / requisito evaluado"),Area("objetiva","Evidencia objetiva",true),Area("contencion","Corrección o contención inmediata"),Area("causa","Análisis de causa"),Area("eficacia","Resultado de verificación de eficacia")],
        ["cambios"]=[Lista("ambito","Ámbito del cambio","Tecnología","Proceso","Talento Humano","Documentación","Infraestructura","Otro"),Texto("solicitante","Solicitante"),Area("justificacion","Justificación y resultado esperado",true),Area("impacto","Impacto, dependencias y riesgos",true),Area("pruebas","Plan de pruebas y criterios de aceptación",true),Area("reversion","Plan de reversión o contingencia",true),Texto("autorizacion","Referencia de autorización",false),Area("resultado","Resultado de implementación y verificación")],
        ["continuidad"]=[Texto("servicio","Servicio / proceso crítico"),Texto("escenario","Escenario de interrupción"),Area("dependencias","Dependencias tecnológicas y de personal",true),Texto("rto","Tiempo objetivo de recuperación (RTO)"),Texto("rpo","Pérdida de información tolerada (RPO)"),Area("contingencia","Procedimiento de contingencia y comunicación",true),Area("recuperacion","Procedimiento de recuperación",true),new("fechaPrueba","Fecha del simulacro / prueba","date"),Area("resultado","Resultado, tiempos observados y lecciones")],
        ["direccion"]=[Texto("periodo","Período de revisión"),Texto("lider","Líder de la revisión"),Area("entradas","Resultados de auditorías, indicadores, riesgos y operación",true),Area("recursos","Necesidades de recursos y capacidades",true),Area("decisiones","Decisiones y prioridades",true),Area("evaluacion","Evaluación del cumplimiento de decisiones")]
    };
}
public class CalCompromiso
{
    public int Id { get; set; }
    public int RegistroId { get; set; }
    public CalRegistro Registro { get; set; } = null!;
    [Required,StringLength(250)] public string Descripcion { get; set; }="";
    [Required,StringLength(120)] public string Responsable { get; set; }="";
    public DateTime Vencimiento { get; set; }
    public bool Completado { get; set; }
    [StringLength(2000)] public string? Resultado { get; set; }
    public DateTimeOffset? CompletadoEn { get; set; }
    [Timestamp] public byte[] Version { get; set; }=[];
}
public class CalEvidencia
{
    public int Id { get; set; }
    public int RegistroId { get; set; }
    public CalRegistro Registro { get; set; }=null!;
    [StringLength(180)] public string Nombre { get; set; }="";
    [StringLength(80)] public string Clave { get; set; }="";
    [StringLength(64)] public string Sha256 { get; set; }="";
    public long Bytes { get; set; }
    [StringLength(100)] public string Usuario { get; set; }="";
    public DateTimeOffset Fecha { get; set; }=DateTimeOffset.UtcNow;
}
public class CalConfiguracion
{
    public int Id { get; set; }=1;
    [Range(1,90)] public int DiasAlerta { get; set; }=15;
    [Range(1,365)] public int DiasPqrsf { get; set; }=15;
    [Range(1,20)] public int MaxArchivoMb { get; set; }=10;
    public bool ExigirCompromisosCerrados { get; set; }=true;
    [Timestamp] public byte[] Version { get; set; }=[];
}
public class CalRevision
{
    public int Id { get; set; }
    public int RegistroId { get; set; }
    public CalRegistro Registro { get; set; }=null!;
    public string DatosJson { get; set; }="{}";
    [StringLength(100)] public string Usuario { get; set; }="";
    public DateTimeOffset Fecha { get; set; }=DateTimeOffset.UtcNow;
}
