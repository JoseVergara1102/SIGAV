using System.ComponentModel.DataAnnotations;
using Sigav.Models.Navegacion;
namespace Sigav.Areas.TalentoHumano.Models;
public class CatalogoEntrada
{
 public int Id {get;set;} [Required,StringLength(30)] public string Codigo {get;set;}="";
 [Required,StringLength(120)] public string Nombre {get;set;}="";
 public int? SedeId {get;set;} public bool Activo {get;set;}=true; public string? Version {get;set;}
}
public class CatalogoVista
{
 public string Tipo {get;set;}=""; public string Titulo {get;set;}="";
 public List<CatalogoEntrada> Filas {get;set;}=[]; public List<Sede> Sedes {get;set;}=[];
}
public class DocumentoCarga
{
 public int? EmpleadoId {get;set;} public int? CandidatoId {get;set;}
 [Required,StringLength(100)] public string Titulo {get;set;}="";
 [Required,StringLength(40)] public string Categoria {get;set;}="General";
 [Required] public IFormFile? Archivo {get;set;}
}
public class TurnoEntrada
{
 public int Id {get;set;} [Range(1,int.MaxValue)] public int EmpleadoId {get;set;}
 [DataType(DataType.DateTime)] public DateTime Inicio {get;set;}
 [DataType(DataType.DateTime)] public DateTime Fin {get;set;}
 [Range(0,1440)] public int DescansoMinutos {get;set;}
 [Required,StringLength(40)] public string Tipo {get;set;}="Jornada"; public int? TipoTurnoId {get;set;}
 [StringLength(300)] public string? Nota {get;set;} public string? Version {get;set;}
}
public class AusenciaEntrada
{
 [Range(1,int.MaxValue)] public int EmpleadoId {get;set;} [Range(1,int.MaxValue)] public int MotivoId {get;set;}
 [DataType(DataType.DateTime)] public DateTime Inicio {get;set;}
 [DataType(DataType.DateTime)] public DateTime Fin {get;set;}
 [Range(typeof(decimal),"0.01","10000",ParseLimitsInInvariantCulture=true)] public decimal Horas {get;set;}
 [StringLength(500)] public string? Observacion {get;set;}
}
public class FilaAusencia
{
 public int Fila {get;set;} public string TipoIdentificacion {get;set;}=""; public string NumeroIdentificacion {get;set;}="";
 public int EmpleadoId {get;set;} public string Empleado {get;set;}=""; public DateTimeOffset Inicio {get;set;}
 public DateTimeOffset Fin {get;set;} public string Motivo {get;set;}=""; public int MotivoId {get;set;}
 public decimal Horas {get;set;} public string? Observacion {get;set;} public List<string> Errores {get;set;}=[];
}
public class ImportacionVista
{
 public ThImportacion Lote {get;set;}=null!; public List<FilaAusencia> Filas {get;set;}=[];
 public bool PuedeConfirmar=>Filas.Count>0&&Filas.All(f=>f.Errores.Count==0)&&!Lote.Confirmada&&Lote.Fecha>=DateTimeOffset.UtcNow.AddMinutes(-15);
}
public class IndicadoresAusentismo
{
 public DateOnly Mes {get;set;} public decimal HorasAusentes {get;set;} public decimal HorasProgramadas {get;set;}
 public int Novedades {get;set;} public int EmpleadosAfectados {get;set;} public decimal? Indice=>HorasProgramadas>0?decimal.Round(HorasAusentes/HorasProgramadas*100,2):null;
 public List<ThAusencia> Filas {get;set;}=[]; public Dictionary<string,decimal> PorMotivo {get;set;}=[];
}
public class EvaluacionEntrada
{
 [Required,StringLength(150)] public string Titulo {get;set;}="";
 [StringLength(1500)] public string? Descripcion {get;set;}
 [EnumDataType(typeof(TipoEvaluacion))] public TipoEvaluacion Tipo {get;set;}
 [DataType(DataType.Date)] public DateOnly Inicio {get;set;}
 [DataType(DataType.Date)] public DateOnly Fin {get;set;}
 [Required,StringLength(8000)] public string Preguntas {get;set;}="Calidad del trabajo\nCumplimiento de compromisos\nTrabajo en equipo\nComunicación\nResponsabilidad";
}
public class EvaluacionDetalle
{
 public ThEvaluacion Evaluacion {get;set;}=null!;public List<ThPregunta> Preguntas {get;set;}=[];
 public List<ThAsignacionEvaluacion> Asignaciones {get;set;}=[]; public List<ThRespuestaEvaluacion> Respuestas {get;set;}=[];
}
public class RespuestaEntrada { public int PreguntaId {get;set;} [Range(1,5)] public int Puntaje {get;set;} }
public class ResponderEvaluacion
{
 public int AsignacionId {get;set;} public List<RespuestaEntrada> Respuestas {get;set;}=[];
 [StringLength(1000)] public string? Observacion {get;set;}
 public ThAsignacionEvaluacion? Asignacion {get;set;} public List<ThPregunta> Preguntas {get;set;}=[];
}
public class PasoEntrada
{
 public int RutaId {get;set;} [Required,StringLength(150)] public string Titulo {get;set;}="";
 [Required,StringLength(6000)] public string Contenido {get;set;}="";
 [StringLength(500)] public string? RecursoUrl {get;set;}
 [StringLength(250)] public string? Pregunta {get;set;} [StringLength(100)] public string? Respuesta {get;set;}
}
public class InduccionDetalle
{
 public ThRutaInduccion Ruta {get;set;}=null!; public List<ThPasoInduccion> Pasos {get;set;}=[];
 public List<ThAsignacionInduccion> Asignaciones {get;set;}=[];
}
public class InduccionColaborador
{
 public ThAsignacionInduccion Asignacion {get;set;}=null!;
 public List<ThPasoInduccion> Pasos {get;set;}=[]; public HashSet<int> Completados {get;set;}=[];
}
public class EleccionDetalle
{
 public ThEleccion Eleccion {get;set;}=null!; public List<ThPostulacion> Candidatos {get;set;}=[];
 public Dictionary<int,int> Resultados {get;set;}=[];public bool YaVoto {get;set;} public int? MiEmpleadoId {get;set;}
}
public class CandidatoDetalle
{
 public ThCandidato Candidato {get;set;}=null!; public List<ThMovimientoCandidato> Historial {get;set;}=[];
 public List<ThDocumento> Documentos {get;set;}=[];
}
public record AlertaTh(string Tipo,string Titulo,string Detalle,DateOnly Fecha,string Destino,int? EmpleadoId)
{
 public string Modulo{get;init;}="";
 public int RegistroId{get;init;}
 // Día en que la alerta empezó a mostrarse; vacío si no puede determinarse.
 public DateOnly? Desde{get;init;}
 public int Dias=>Fecha.DayNumber-DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(-5)).DateTime).DayNumber;
 public string Estado=>Dias<0?"Vencido":Dias==0?"Hoy":"Próximo";
}
public class PanelTh
{
 public int? ContratosPorVencer{get;set;}public int? VacantesAbiertas{get;set;}public int? EvaluacionesPendientes{get;set;}public int? InduccionesPendientes{get;set;}
 public int EmpleadosActivos {get;set;} public int ContratosActivos {get;set;} public int DocumentosPendientes {get;set;}
 public int CandidatosActivos {get;set;} public List<AlertaTh> Alertas {get;set;}=[];
 public IndicadoresAusentismo? Indicadores {get;set;}
}
public class PortalVista
{
 public List<CeldaCumplimientoTh> Cumplimiento{get;set;}=[];
 public List<ThGestionIntegral> Formacion{get;set;}=[];
 public ThEmpleado? Empleado {get;set;} public List<ThDocumento> Documentos {get;set;}=[];
 public List<ThSolicitudDocumento> Solicitudes {get;set;}=[]; public List<ThTurno> Turnos {get;set;}=[];
 public List<ThAsignacionEvaluacion> Evaluaciones {get;set;}=[];public List<ThAsignacionInduccion> Inducciones {get;set;}=[];
 public List<ThAusencia> Ausencias {get;set;}=[]; public List<AlertaTh> Alertas {get;set;}=[];
}
public class ReporteInstitucional
{
 public Institucion Institucion {get;set;}=new(); public string Titulo {get;set;}="";public string? Subtitulo {get;set;}
 public DateTimeOffset Fecha {get;set;} public string Usuario {get;set;}="";
 public List<string> Columnas {get;set;}=[];public List<List<string>> Filas {get;set;}=[];
 public List<string> Parrafos {get;set;}=[];public string? Nota {get;set;}
 /// <summary>Columnas que Excel debe poder sumar, por posición, y celdas (fila, columna) que se marcan con color.</summary>
 public HashSet<int> Numericas {get;set;}=[];public HashSet<(int Fila,int Columna)> Resaltadas {get;set;}=[];
}
