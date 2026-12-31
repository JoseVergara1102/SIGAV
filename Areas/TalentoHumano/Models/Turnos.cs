using System.ComponentModel.DataAnnotations;
namespace Sigav.Areas.TalentoHumano.Models;

/// <summary>Lista de turnos de un tipo de personal (Asistencial, Administrativo…), cada una con sus horarios.</summary>
public class ThGrupoTurno:IRegistroTh
{
 public int Id{get;set;}
 [Required,StringLength(40)]public string Nombre{get;set;}="";
 [Range(0,9999)]public int Orden{get;set;}
 [Timestamp]public byte[] Version{get;set;}=[];
 string IRegistroTh.ReferenciaAuditoria=>$"grupo-turno:{Nombre}";
 /// <summary>Reparte los tipos en sus grupos, incluidos los grupos que aún no tienen ninguno.</summary>
 public static List<(ThGrupoTurno Grupo,List<ThTipoTurno> Tipos)> Dividir(IEnumerable<ThGrupoTurno> grupos,IEnumerable<ThTipoTurno> tipos)
 {
  var porGrupo=tipos.ToLookup(t=>t.GrupoId);var r=grupos.Select(g=>(g,porGrupo[g.Id].ToList())).ToList();
  if(porGrupo[null].Any())r.Add((new(){Nombre="Sin grupo"},porGrupo[null].ToList()));return r;
 }
}
/// <summary>Grupo de turnos que usa un servicio. El servicio es el centro de costo del contrato en Nómina.</summary>
public class ThServicioTurno:IRegistroTh
{
 public int Id{get;set;}public int CentroCostoId{get;set;}public int GrupoId{get;set;}public ThGrupoTurno Grupo{get;set;}=null!;
 [Timestamp]public byte[] Version{get;set;}=[];
 string IRegistroTh.ReferenciaAuditoria=>$"servicio-turno:{CentroCostoId}";
}
public record ServicioTurnos(int Id,string Nombre,int? GrupoId);
/// <summary>Turno predefinido (Día, Noche, Corrido…) con el que se llena el cuadro.</summary>
public class ThTipoTurno:IRegistroTh
{
 public int Id{get;set;}
 public int? GrupoId{get;set;}public ThGrupoTurno? Grupo{get;set;}
 [Required,StringLength(4),RegularExpression(@"[A-Za-z0-9ÁÉÍÓÚÑáéíóúñ]+",ErrorMessage="La sigla admite hasta 4 letras o números.")]public string Codigo{get;set;}="";
 [Required,StringLength(40)]public string Nombre{get;set;}="";
 [DataType(DataType.Time)]public TimeOnly HoraInicio{get;set;}
 [DataType(DataType.Time)]public TimeOnly HoraFin{get;set;}
 [Range(0,720)]public int DescansoMinutos{get;set;}
 [Required,RegularExpression("#[0-9A-Fa-f]{6}",ErrorMessage="Selecciona un color válido."),StringLength(7)]public string Color{get;set;}="#2f6fb0";
 [Range(0,999)]public int Orden{get;set;}
 public bool Activo{get;set;}=true;
 [Timestamp]public byte[] Version{get;set;}=[];
 string IRegistroTh.ReferenciaAuditoria=>$"tipo-turno:{Codigo}";
 /// <summary>Si la hora final no es posterior a la inicial, el turno termina al día siguiente.</summary>
 public bool CruzaMedianoche=>HoraFin<=HoraInicio;
 public decimal Horas=>Math.Round(((decimal)(HoraFin.ToTimeSpan()-HoraInicio.ToTimeSpan()).TotalMinutes+(CruzaMedianoche?1440:0)-DescansoMinutos)/60,2);
}
/// <summary>Reglas con las que se clasifican las horas programadas. Un solo registro.</summary>
public class ThReglaTurno:IRegistroTh
{
 public int Id{get;set;}
 [Range(typeof(decimal),"1","84",ParseLimitsInInvariantCulture=true,ConvertValueInInvariantCulture=true)]public decimal HorasSemana{get;set;}=42;
 /// <summary>Artículo 165 del Código Sustantivo del Trabajo: en el trabajo por turnos las horas se promedian en un periodo de hasta tres semanas. Sale de los parámetros generales.</summary>
 [System.ComponentModel.DataAnnotations.Schema.NotMapped]public int SemanasCiclo{get;set;}=3;
 /// <summary>Parámetro general: con N las vacaciones y ausencias no bajan las horas del ciclo.</summary>
 [System.ComponentModel.DataAnnotations.Schema.NotMapped]public bool AusenciasBajanMeta{get;set;}=true;
 /// <summary>Horas ordinarias del ciclo. Lo que falte en una semana se repone en otra del mismo ciclo; solo lo que pase de aquí es extra.</summary>
 public decimal HorasCiclo=>HorasSemana*SemanasCiclo;
 /// <summary>Lo que vale cada día de lunes a sábado: es lo que baja la meta del ciclo por un día de vacaciones o de ausencia. El domingo es descanso y no baja nada.</summary>
 public decimal HorasDiaLaboral=>HorasSemana/6;
 /// <summary>Vacío: las extras se cuentan solo por ciclo.</summary>
 [Range(typeof(decimal),"1","24",ParseLimitsInInvariantCulture=true,ConvertValueInInvariantCulture=true)]public decimal? HorasDia{get;set;}
 [DataType(DataType.Time)]public TimeOnly NocheInicio{get;set;}=new(19,0);
 [DataType(DataType.Time)]public TimeOnly NocheFin{get;set;}=new(6,0);
 [Range(0,48)]public int DescansoEntreTurnos{get;set;}=12;
 [Timestamp]public byte[] Version{get;set;}=[];
 string IRegistroTh.ReferenciaAuditoria=>"reglas-turnos";
}
public record ConceptoHoras(string Codigo,string Corto,string Nombre);
public class HorasClasificadas
{
 /// <summary>Mismos conceptos y orden de Nómina. La posición 0 son las horas ordinarias diurnas, sin recargo.</summary>
 public static readonly ConceptoHoras[] Conceptos=[new("","Ordinarias","Ordinarias diurnas"),new("DV05","Nocturnas","Recargo nocturno"),new("DV06","Dom./fest.","Dominical o festiva diurna"),new("DV07","Noct. fest.","Nocturna dominical o festiva"),new("DV08","Extra día","Extra diurna"),new("DV09","Extra noche","Extra nocturna"),new("DV10","Extra fest.","Extra dominical o festiva"),new("DV11","Extra noct. fest.","Extra nocturna dominical o festiva")];
 public int[] Minutos{get;}=new int[8];
 public decimal Horas(int concepto)=>Math.Round(Minutos[concepto]/60m,2);
 public decimal Total=>Math.Round(Minutos.Sum()/60m,2);
 public decimal Nocturnas=>Math.Round((Minutos[1]+Minutos[3]+Minutos[5]+Minutos[7])/60m,2);
 public decimal Festivas=>Math.Round((Minutos[2]+Minutos[3]+Minutos[6]+Minutos[7])/60m,2);
 public decimal Extras=>Math.Round((Minutos[4]+Minutos[5]+Minutos[6]+Minutos[7])/60m,2);
 public void Sumar(HorasClasificadas otra){for(var i=0;i<8;i++)Minutos[i]+=otra.Minutos[i];}
}
public record RangoTurnos(string Vista,DateOnly Desde,DateOnly Hasta)
{
 public int Dias=>Hasta.DayNumber-Desde.DayNumber+1;
 public IEnumerable<DateOnly> Fechas=>Enumerable.Range(0,Dias).Select(Desde.AddDays);
 public DateOnly Anterior=>Vista=="mes"?Desde.AddMonths(-1):Vista=="quincena"?Desde.AddDays(-1):Desde.AddDays(-7);
 public DateOnly Siguiente=>Hasta.AddDays(1);
 public string Texto{get{var c=System.Globalization.CultureInfo.GetCultureInfo("es-CO");return Vista=="mes"?Desde.ToString("MMMM 'de' yyyy",c):$"{Desde.ToString("d 'de' MMMM",c)} al {Hasta.ToString("d 'de' MMMM 'de' yyyy",c)}";}}
 public static RangoTurnos Crear(string? vista,DateOnly fecha)
 {
  if(vista=="semana"){var lunes=fecha.AddDays(-((int)fecha.DayOfWeek+6)%7);return new("semana",lunes,lunes.AddDays(6));}
  var primero=new DateOnly(fecha.Year,fecha.Month,1);var ultimo=primero.AddMonths(1).AddDays(-1);
  if(vista=="quincena")return fecha.Day<=15?new("quincena",primero,primero.AddDays(14)):new("quincena",primero.AddDays(15),ultimo);
  return new("mes",primero,ultimo);
 }
}
/// <summary>Días en que la persona no puede tener turno: vacaciones o ausencia aprobada.</summary>
public record NovedadCuadro(string Sigla,string Texto){public bool Vacaciones=>Sigla=="V";}
public class FilaCuadro
{
 public ThEmpleado Empleado{get;set;}=null!;public string Area{get;set;}="";
 public ILookup<DateOnly,ThTurno> Turnos{get;set;}=null!;
 public Dictionary<DateOnly,NovedadCuadro> Novedades{get;set;}=[];
 /// <summary>Horas por fecha, ya clasificadas con la meta de cada ciclo de la persona.</summary>
 public Dictionary<DateOnly,HorasClasificadas> Dias{get;set;}=[];
 public HorasClasificadas Horas{get;set;}=new();public List<string> Alertas{get;set;}=[];
}
public class CuadroVista
{
 public RangoTurnos Rango{get;set;}=null!;public string? Area{get;set;}public int? CargoId{get;set;}public string? Q{get;set;}
 public List<string> Areas{get;set;}=[];public List<ThCargo> Cargos{get;set;}=[];
 public List<ThTipoTurno> Tipos{get;set;}=[];public List<ThGrupoTurno> Grupos{get;set;}=[];public ThReglaTurno Regla{get;set;}=new();
 public List<ServicioTurnos> Servicios{get;set;}=[];
 /// <summary>Grupo del servicio filtrado. Vacío: se ofrecen todos los turnos.</summary>
 public int? GrupoServicio=>Area==null?null:Servicios.FirstOrDefault(s=>s.Nombre==Area)?.GrupoId;
 public List<FilaCuadro> Filas{get;set;}=[];
 /// <summary>Quiénes se muestran: «con» turnos en el periodo, «sin» turnos o «todos». Vacío: la pantalla no ofrece el filtro.</summary>
 public string? Mostrar{get;set;}
 /// <summary>Totales con los demás filtros aplicados, sin importar a quiénes se muestra.</summary>
 public int ConTurnos{get;set;}public int Personas{get;set;}
 public ThTipoTurno Tipo(ThTurno t)
 {
  if(t.TipoTurnoId!=null&&Tipos.FirstOrDefault(x=>x.Id==t.TipoTurnoId) is{ } propio)return propio;
  if(Tipos.FirstOrDefault(x=>x.Nombre.Equals(t.Tipo,StringComparison.OrdinalIgnoreCase)) is{ } tipo)return tipo;
  var inicio=t.Inicio.ToOffset(TimeSpan.FromHours(-5));return new(){Codigo=t.Tipo[..1].ToUpperInvariant(),Nombre=t.Tipo,Color=inicio.Hour is >=18 or <5?"#4b4fa8":"#5b6b7d"};
 }
}
public class CalendarioTurnos{public CuadroVista Cuadro{get;set;}=null!;public FilaCuadro Fila{get;set;}=null!;public LiquidacionHoras? Valores{get;set;}public bool Portal{get;set;}}
public class CeldaTurno{public int EmpleadoId{get;set;}public DateOnly Dia{get;set;}}
public class PintarEntrada{public int TipoId{get;set;}public List<CeldaTurno> Celdas{get;set;}=[];}
public class PatronEntrada
{
 public List<int> Empleados{get;set;}=[];public List<int> Ciclo{get;set;}=[];
 public DateOnly Desde{get;set;}public DateOnly Hasta{get;set;}public int Escalonar{get;set;}public bool Reemplazar{get;set;}
}
public class CopiaEntrada{public List<int> Empleados{get;set;}=[];public string Vista{get;set;}="mes";public DateOnly Fecha{get;set;}}
public record ResultadoTurnos(int Creados,int Quitados,List<string> Omitidos);
public class ContratoHoras{public int ContratoId{get;set;}public decimal Salario{get;set;}public decimal HorasMes{get;set;}public string TipoSalario{get;set;}="";public int EmpresaId{get;set;}public int GrupoId{get;set;}public string Periodicidad{get;set;}="";public decimal ValorHora=>HorasMes>0?Salario/HorasMes:0;}
public class PeriodoHoras{public int Id{get;set;}public string Codigo{get;set;}="";public string Nombre{get;set;}="";public string Estado{get;set;}="";}
/// <summary>Horas de una persona, con su valor por concepto cuando existe contrato y regla de Nómina.</summary>
public class LiquidacionHoras
{
 public FilaCuadro Fila{get;set;}=null!;public ContratoHoras? Contrato{get;set;}
 public decimal?[] Valores{get;set;}=new decimal?[8];public decimal Total=>Valores.Sum(v=>v??0);
 public string Estado{get;set;}="";public string? Motivo{get;set;}public bool Enviable=>Motivo==null;
 /// <summary>«Pago», «Compensatorio» o nulo si nadie ha decidido qué hacer con las horas extras del periodo.</summary>
 public string? Decision{get;set;}
 /// <summary>Hubo una decisión y se revirtió: la persona vuelve a estar por decidir.</summary>
 public bool Revertida{get;set;}
 public int DecisionId{get;set;}public byte[]? DecisionVersion{get;set;}
 /// <summary>Horas que tenía la persona al decidir, en el orden de los conceptos 4 a 7.</summary>
 public decimal[]? Decididas{get;set;}
 public bool PorDecidir=>Enviable&&Fila.Horas.Extras>0&&Decision==null;
 public bool CambiaronExtras=>Decididas!=null&&Enumerable.Range(4,4).Any(i=>Decididas[i-4]!=Fila.Horas.Horas(i));
 /// <summary>Horas que deben ir en la nómina: los recargos siempre; las extras, solo si se decidió pagarlas.</summary>
 public decimal ANomina(int concepto)=>concepto<4||Decision=="Pago"?Fila.Horas.Horas(concepto):0;
}
public class HorasVista
{
 public CuadroVista Cuadro{get;set;}=null!;public List<LiquidacionHoras> Filas{get;set;}=[];public List<PeriodoHoras> Periodos{get;set;}=[];
 /// <summary>Lo que hoy tiene la nómina por persona y concepto, enviado desde el cuadro.</summary>
 public Dictionary<(int Empleado,string Codigo),decimal> EnNomina{get;set;}=[];
 public bool ConValores{get;set;}public bool PuedeEnviar{get;set;}public bool SinReglas{get;set;}public string Huella{get;set;}="";
}
public class TiposTurnoVista{public List<ThGrupoTurno> Grupos{get;set;}=[];public List<ThTipoTurno> Tipos{get;set;}=[];public ThReglaTurno Regla{get;set;}=new();}
