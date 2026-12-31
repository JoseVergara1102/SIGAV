namespace Sigav.Areas.TalentoHumano.Models;

/// <summary>Un día del Excel tal como viene: la letra de arriba y las horas de abajo.</summary>
public record CeldaExcelTurno(int Dia,string Letra,decimal? Horas);
public record PersonaExcelTurno(string Hoja,int Fila,string Formato,string Nombre,string? Documento,List<CeldaExcelTurno> Celdas);
public record CuadroExcel(DateOnly Mes,List<PersonaExcelTurno> Personas,List<string> Avisos);

/// <summary>Qué significa una letra. Clase: Turno, Libre o Novedad.</summary>
public record LetraTurno(int Id,string Formato,string Letra,decimal? Horas,string Clase,int? TipoTurnoId,string? Significado);
public record NombreTurno(int Id,string Nombre,int? EmpleadoId);
public record EquivalenciasTurnos(List<LetraTurno> Letras,List<NombreTurno> Nombres);

public record PersonaTurnoOpcion(int Id,string Nombre,string Cargo);
public record NombreExcel(string Nombre,string Hojas,int? EmpleadoId,bool Parecido);
public record LetraExcel(string Formato,string Letra,decimal? Horas,int Veces,string Ejemplo);
public record DiaExcel(int EmpleadoId,string Colaborador,DateOnly Dia,string Excel,string Sigav,ThTurno? Turno);
public record DudaExcel(string Colaborador,string Dias,string Motivo);
public class ImportacionTurnosVista
{
 public ThImportacion Lote{get;set;}=null!;public DateOnly Mes{get;set;}public List<string> Avisos{get;set;}=[];
 public List<DiaExcel> Nuevos{get;set;}=[];public List<DiaExcel> Distintos{get;set;}=[];public int Iguales{get;set;}public int Personas{get;set;}
 /// <summary>Nombres sin reconocer o reconocidos por parecido: conviene que alguien los confirme.</summary>
 public List<NombreExcel> Nombres{get;set;}=[];public List<LetraExcel> Letras{get;set;}=[];public List<DudaExcel> Dudas{get;set;}=[];public List<DudaExcel> Novedades{get;set;}=[];
 public List<PersonaTurnoOpcion> Colaboradores{get;set;}=[];public List<ThTipoTurno> Tipos{get;set;}=[];public List<ThGrupoTurno> Grupos{get;set;}=[];
 public int SinReconocer=>Nombres.Count(n=>n.EmpleadoId==null);
}
public class InicioLecturaTurnos{public string Mes{get;set;}="";public EquivalenciasTurnos Equivalencias{get;set;}=new([],[]);public Dictionary<int,string> Colaboradores{get;set;}=[];public Dictionary<int,string> Tipos{get;set;}=[];}
/// <summary>EmpleadoId: vacío sin decidir, -1 no cargar a esa persona.</summary>
public class NombreElegido{public string Nombre{get;set;}="";public int? EmpleadoId{get;set;}}
/// <summary>Valor: vacío sin decidir, «libre», «novedad» o el Id del tipo de turno. Horas con punto decimal.</summary>
public class LetraElegida{public string Formato{get;set;}="";public string Letra{get;set;}="";public string? Horas{get;set;}public string? Valor{get;set;}}
