using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace Sigav.Areas.Calidad.Models;

public static class CatalogoCalidad
{
    public static readonly Dictionary<string, (string Nombre, string Descripcion, string Icono)> Modulos = new()
    {
        ["procesos"] = ("Gestión de procesos", "Caracterización, alcance, entradas, salidas y responsables.", "list-tree"),
        ["documentos"] = ("Gestión documental", "Documentos controlados, versiones y revisiones institucionales.", "folder"),
        ["habilitacion"] = ("Habilitación de servicios", "Autoevaluación de servicios, requisitos, brechas y evidencias.", "building-2"),
        ["acreditacion"] = ("Acreditación en salud", "Estándares, autoevaluación y oportunidades de mejora.", "badge-check"),
        ["seguridad"] = ("Seguridad del paciente", "Reporte de incidentes, análisis y acciones preventivas.", "heart-pulse"),
        ["pamec"] = ("PAMEC", "Ciclos de mejoramiento, calidad esperada y calidad observada.", "circle-check"),
        ["auditorias"] = ("Auditorías", "Programación, criterios, hallazgos y conclusiones.", "badge-check"),
        ["indicadores"] = ("Indicadores de gestión", "Mediciones, metas y resultados por período.", "chart-no-axes-combined"),
        ["riesgos"] = ("Gestión de riesgos", "Identificación, valoración y controles de los riesgos.", "shield-check"),
        ["mejoramiento"] = ("Planes de mejoramiento", "Acciones correctivas, compromisos y verificación de eficacia.", "badge-check"),
        ["pqrsf"] = ("PQRSF", "Radicación, clasificación, respuesta y seguimiento de solicitudes.", "contact-round"),
        ["humanizacion"] = ("Humanización y experiencia del paciente", "Iniciativas de trato digno, encuestas y experiencia de atención.", "users-round"),
        ["normativa"] = ("Gestión normativa", "Matriz de normas, aplicabilidad, vigencias y responsables.", "folder"),
        ["guias"] = ("Guías y protocolos clínicos", "Control de versiones, revisión y adopción institucional.", "heart-pulse"),
        ["vigilancia"] = ("Vigilancia y control sanitario", "Visitas, requerimientos, conceptos y compromisos sanitarios.", "shield-check"),
        ["capacitaciones"] = ("Capacitaciones y socializaciones", "Sesiones, cobertura, asistencia y evaluación de aprendizaje.", "users"),
        ["comites"] = ("Comités institucionales", "Sesiones, actas, decisiones y seguimiento de compromisos.", "users-round"),
        ["hallazgos"] = ("Hallazgos y no conformidades", "Criterios incumplidos, causas, contención y verificación de eficacia.", "search"),
        ["cambios"] = ("Gestión de cambios", "Impacto, autorización, pruebas, reversión y evaluación de cambios institucionales.", "settings"),
        ["continuidad"] = ("Continuidad de la operación", "Escenarios de interrupción, contingencias, recuperación y simulacros.", "shield-check"),
        ["direccion"] = ("Revisión por la dirección", "Resultados, recursos, decisiones y compromisos del sistema de gestión.", "users-round")
    };
    public static readonly string[] Estados = ["Borrador", "En gestión", "En revisión", "Cerrado", "Anulado"];
    public static readonly string[] Prioridades = ["Baja", "Media", "Alta", "Crítica"];
}

public class CalRegistro
{
    public int Id { get; set; }
    [Required, StringLength(30)] public string Tipo { get; set; } = "";
    [Required, StringLength(40)] public string Codigo { get; set; } = "";
    [Required, StringLength(180)] public string Titulo { get; set; } = "";
    [Required, StringLength(120)] public string Proceso { get; set; } = "";
    [Required, StringLength(120)] public string Responsable { get; set; } = "";
    [Required, StringLength(20)] public string Prioridad { get; set; } = "Media";
    [Required, StringLength(20)] public string Estado { get; set; } = "Borrador";
    [DataType(DataType.Date)] public DateTime Fecha { get; set; } = Sigav.Services.Calidad.RelojCalidad.Hoy;
    [DataType(DataType.Date)] public DateTime? Vencimiento { get; set; }
    [Required, StringLength(4000)] public string Descripcion { get; set; } = "";
    [StringLength(4000)] public string? Analisis { get; set; }
    [StringLength(2000)] public string? Control { get; set; }
    [StringLength(30)] public string? Revision { get; set; }
    [StringLength(500), Url] public string? Enlace { get; set; }
    public string DatosJson { get; set; } = "{}";
    [NotMapped] public Dictionary<string,string> Campos { get; set; } = new();
    public void CargarCampos() => Campos = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string,string>>(DatosJson) ?? new();
    [Range(0, 1000000000)] public decimal? Numerador { get; set; }
    [Range(0.0001, 1000000000)] public decimal? Denominador { get; set; }
    [Range(0,100)] public decimal? Meta { get; set; }
    public bool MetaMinima { get; set; } = true;
    [Range(1,5)] public int? Probabilidad { get; set; }
    [Range(1,5)] public int? Impacto { get; set; }
    [StringLength(100)] public string CreadoPor { get; set; } = "";
    public DateTimeOffset Creado { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset Actualizado { get; set; } = DateTimeOffset.UtcNow;
    [Timestamp] public byte[] Version { get; set; } = [];
    [NotMapped] public decimal? Resultado => Denominador > 0 ? Numerador / Denominador * 100 : null;
    [NotMapped] public int? NivelRiesgo => Probabilidad * Impacto;
    [NotMapped] public bool Vencido => Vencimiento?.Date < Sigav.Services.Calidad.RelojCalidad.Hoy && Estado is not "Cerrado" and not "Anulado";
}
public class CalSeguimiento
{
    public int Id { get; set; }
    public int RegistroId { get; set; }
    public CalRegistro Registro { get; set; } = null!;
    public DateTimeOffset Fecha { get; set; } = DateTimeOffset.UtcNow;
    [StringLength(100)] public string Usuario { get; set; } = "";
    [Required, StringLength(4000)] public string Nota { get; set; } = "";
    [StringLength(20)] public string Estado { get; set; } = "";
}
public record CalListado(string Tipo, List<CalRegistro> Registros, int Total, int Pagina, string? Buscar, string? Estado, string? Prioridad, bool SoloVencidos, string Orden);
public record CalDetalle(CalRegistro Registro, List<CalSeguimiento> Seguimientos, List<CalCompromiso> Compromisos, List<CalEvidencia> Evidencias, List<CalRevision> Revisiones);
public record CalRevisionVista(CalRegistro Registro,DateTimeOffset Fecha,string Usuario);
public record CalPanel(int Total, int Abiertos, int Vencidos, int Criticos, List<CalRegistro> Proximos, int DiasAlerta, List<CalResumen> Resumen, int CompromisosVencidos);
public record CalResumen(string Tipo,int Total,int Abiertos,int Vencidos);
