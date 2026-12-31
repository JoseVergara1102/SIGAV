using System.Globalization;
namespace Sigav.Areas.ActivoFijo.Models;

public class IndicadorSistemas
{
 public int Id{get;set;}public string Codigo{get;set;}="";public string Nombre{get;set;}="";public string Objetivo{get;set;}="";public string Numerador{get;set;}="";public string Denominador{get;set;}="";public string Unidad{get;set;}="";
 public decimal Meta{get;set;}public bool MenorEsMejor{get;set;}public string Dominio{get;set;}="";public string Responsable{get;set;}="";public string? Interpretacion{get;set;}public string? Fuente{get;set;}public string? Interesados{get;set;}
 public bool PorEquipos{get;set;}public bool Activo{get;set;}public string Version{get;set;}="";
 public Dictionary<int,PeriodoIndicador> Periodos{get;set;}=[];
 public bool EsPorcentaje=>Unidad=="Porcentaje";
 /// <summary>Solo es obligatorio en junio y diciembre.</summary>
 public bool Semestral{get;set;}public string Acumula{get;set;}="Suma";public List<ItemIndicador> Items{get;set;}=[];public bool PorItems=>Items.Count>0;
 public bool Toca(int mes)=>!Semestral||mes is 6 or 12;
 public int Factor=>Unidad switch{"Días"=>1,"Por 100000"=>100000,_=>100};
 public string Sufijo=>Unidad switch{"Porcentaje"=>" %","Días"=>" días","Por 100"=>" por 100",_=>" por 100.000"};
 /// <summary>Como se escribe la meta en la ficha.</summary>
 public string NombreUnidad=>Unidad switch{"Porcentaje"=>"%","Días"=>"días","Por 100"=>"por cada 100 trabajadores",_=>"por cada 100.000 trabajadores"};
 public PeriodoIndicador? En(int periodo)=>Periodos.GetValueOrDefault(periodo);
 private static readonly CultureInfo Co=CultureInfo.GetCultureInfo("es-CO");
 public string Valor(decimal? v)=>v==null?"Sin casos":EsPorcentaje?v.Value.ToString("0.#",Co)+" %":v.Value.ToString("#,0.##",Co)+(Unidad=="Días"&&v==1?" día":Sufijo);
 public string Corto(decimal? v)=>v==null?"s/c":Unidad is "Porcentaje" or "Días"?Valor(v):v.Value.ToString("#,0.##",Co);
 public string TextoMeta(decimal? meta=null)=>(MenorEsMejor?"Máximo ":"Mínimo ")+Valor(meta??Meta);
 /// <summary>Cambio frente al último mes anterior con resultado, dentro del mismo año.</summary>
 public (string Texto,string Clase)? Cambio(int mes)
 {
  var d=En(mes);var antes=Enumerable.Range(1,mes-1).Reverse().Select(En).FirstOrDefault(x=>x?.Resultado!=null);if(d?.Resultado==null||antes==null)return null;
  var dif=d.Resultado.Value-antes.Resultado!.Value;var nombre=TableroIndicadoresVista.Meses[antes.Periodo-1].ToLower();if(dif==0)return("Igual que en "+nombre,"nulo");
  return((dif>0?"▲ ":"▼ ")+Math.Abs(dif).ToString(EsPorcentaje?"0.#":"0.##",Co)+(EsPorcentaje?" puntos":Unidad=="Días"?" días":"")+(dif>0?" más":" menos")+" que en "+nombre,dif<0==MenorEsMejor?"ok":"mal");
 }
 public string Formula=>Numerador+" ÷ "+Denominador+(Factor==1?"":Factor==100?" × 100":" × 100.000");
 public string Lectura=>Interpretacion??(MenorEsMejor?$"Entre menor sea el resultado, mejor. La meta es no pasar de {Valor(Meta)}.":$"Entre mayor sea el resultado, mejor. La meta es llegar a {Valor(Meta)}.");
}
public class PeriodoIndicador
{
 public int Periodo{get;set;}public decimal Numerador{get;set;}public decimal Denominador{get;set;}public decimal? Resultado{get;set;}public decimal Meta{get;set;}public bool? Cumple{get;set;}
 public string? Analisis{get;set;}public List<EquiposMes> Equipos{get;set;}=[];public List<int> Items{get;set;}=[];public string? Usuario{get;set;}public DateTimeOffset? Fecha{get;set;}public string? Version{get;set;}
 public string Estado=>Cumple switch{true=>"Cumple",false=>"No cumple",_=>"Sin casos"};
 public string Clase=>Cumple switch{true=>"ok",false=>"mal",_=>"nulo"};
}
public record ItemIndicador(int Id,string Grupo,string Pregunta,decimal Peso);
public class EquiposMes{public string Clase{get;set;}="";public int? Programados{get;set;}public int? Realizados{get;set;}public int? Correctivos{get;set;}}
public class AccionIndicador
{
 public int Id{get;set;}public int IndicadorId{get;set;}public int Anio{get;set;}public int Mes{get;set;}public string? Que{get;set;}public string? Como{get;set;}public string? Quien{get;set;}
 public DateOnly? Programada{get;set;}public DateOnly? Ejecutada{get;set;}public string? Comentarios{get;set;}public string? Version{get;set;}
 public string Estado(DateOnly hoy)=>Ejecutada!=null?"Ejecutada":Programada<hoy?"Vencida":"Pendiente";
}
public record PresentacionIndicadores(int Mes,string Estado,string? PresentadoPor,DateTimeOffset Presentado,string? Nota,string? RevisadoPor,DateTimeOffset? Revisado,string? Observacion);
/// <summary>Reporte mensual enviado a Dirección de Proyectos.</summary>
public record EntregaIndicadores(int Id,string Area,int Anio,int Mes,string Estado,string? PresentadoPor,DateTimeOffset Presentado,string? Nota,string? Observacion,int Cumplen,int Medidos){public string Periodo=>TableroIndicadoresVista.Meses[Mes-1]+" de "+Anio;}
public class TableroIndicadoresVista
{
 public const string Sistemas="Sistemas",Calidad="Calidad";
 public string Area{get;set;}=Sistemas;public bool EsCalidad=>Area==Calidad;
 public string Modulo=>EsCalidad?"cal.tablero":"af.sistemas.indicadores";
 public string Formato=>EsCalidad?"SST-FOR-18":"GC-FOR-13";
 public string Proceso=>EsCalidad?"Seguridad y salud en el trabajo":"Gestión de la Información";
 /// <summary>Vista de Dirección de Proyectos: solo trae los meses enviados.</summary>
 public bool SoloLectura{get;set;}
 /// <summary>Cantidades sin tipo de equipo conocido; solo se muestra en los meses que las tienen.</summary>
 public const string SinClasificar="Sin clasificar";
 public static readonly string[] Clases=["Computadores","Impresoras","UPS","Otros",SinClasificar];
 public static readonly string[] Meses=["Enero","Febrero","Marzo","Abril","Mayo","Junio","Julio","Agosto","Septiembre","Octubre","Noviembre","Diciembre"];
 public static string Corto(int m)=>Meses[m-1][..3];
 public int Anio{get;set;}public int Mes{get;set;}public List<IndicadorSistemas> Todos{get;set;}=[];public List<AccionIndicador> Acciones{get;set;}=[];
 public List<PresentacionIndicadores> Presentaciones{get;set;}=[];public Dictionary<(string Codigo,int Mes,string Dato,string Clase),decimal> Sugeridos{get;set;}=[];public List<int> Anios{get;set;}=[];
 public Sigav.Areas.TalentoHumano.Models.ReporteInstitucional? Reporte{get;set;}
 /// <summary>Un indicador inactivo se sigue viendo en los años en que tuvo registros.</summary>
 public List<IndicadorSistemas> Indicadores=>Todos.Where(i=>i.Activo||i.Periodos.Count>0).ToList();
 public PresentacionIndicadores? Presentacion(int mes)=>Presentaciones.FirstOrDefault(p=>p.Mes==mes);
 public bool Bloqueado(int mes)=>Presentacion(mes)?.Estado is "Presentado" or "Recibido";
 public static bool Futuro(int anio,int mes){var h=Sigav.Services.ActivoFijo.ActivoFijoService.Hoy;return anio*12+mes>h.Year*12+h.Month;}
 /// <summary>En qué va el registro del mes: sirve para la franja de meses del tablero y del registro.</summary>
 public string EstadoMes(int mes){if(Presentacion(mes) is {} p&&(p.Estado!="Devuelto"))return p.Estado;if(Futuro(Anio,mes))return "Por abrir";var f=Faltantes(mes).Count;return Presentacion(mes)!=null?"Devuelto":f==0?(SinExplicar(mes).Count>0?"Sin análisis":"Completo"):f==Todos.Count(i=>i.Activo&&i.Toca(mes))?"Sin datos":"Faltan "+f;}
 public string NombreMes=>Meses[Mes-1];
 /// <summary>Indicadores que no cumplen y no lo explican: la base no deja presentar el mes así.</summary>
 public List<IndicadorSistemas> SinExplicar(int mes)=>Todos.Where(i=>i.Activo&&i.En(mes) is {Cumple:false} d&&string.IsNullOrWhiteSpace(d.Analisis)).ToList();
 public List<IndicadorSistemas> Faltantes(int mes)=>Todos.Where(i=>i.Activo&&i.Toca(mes)&&i.En(mes)==null).ToList();
}
public class MesIndicadoresEntrada{public int Anio{get;set;}public int Mes{get;set;}public List<FilaMesIndicador> Filas{get;set;}=[];}
public class FilaMesIndicador{public int IndicadorId{get;set;}public string? Version{get;set;}public string? Numerador{get;set;}public string? Denominador{get;set;}public List<EquiposMes> Equipos{get;set;}=[];public bool PorItems{get;set;}public List<int> Items{get;set;}=[];public string? Analisis{get;set;}}
