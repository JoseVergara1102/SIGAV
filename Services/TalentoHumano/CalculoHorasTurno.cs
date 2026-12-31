using Sigav.Areas.TalentoHumano.Models;
namespace Sigav.Services.TalentoHumano;
/// <summary>
/// Clasifica cada minuto programado en un único concepto de Nómina. Las horas se acumulan en orden por ciclos fijos, de tres semanas si los parámetros generales no indican menos;
/// el descanso no pagado se ubica en la mitad del turno. Cada hora pertenece a la fecha en que se trabaja.
/// </summary>
public static class CalculoHorasTurno
{
 public static DateOnly Lunes(DateOnly d)=>d.AddDays(-((int)d.DayOfWeek+6)%7);
 private static DateTime Local(DateTimeOffset f)=>f.ToOffset(TimeSpan.FromHours(-5)).DateTime;
 // Lunes de la primera semana completa cargada en SIGAV: los ciclos se cuentan desde aquí y no dependen de la vista consultada.
 private static readonly DateOnly PrimerCiclo=new(2026,11,2);
 private static int DiasCiclo(ThReglaTurno regla)=>Math.Clamp(regla.SemanasCiclo,1,3)*7;
 /// <summary>Lunes en que empieza el ciclo de una fecha.</summary>
 public static DateOnly Ciclo(DateOnly d,ThReglaTurno regla){var n=DiasCiclo(regla);return d.AddDays(-(((d.DayNumber-PrimerCiclo.DayNumber)%n+n)%n));}
 public static DateOnly FinCiclo(DateOnly d,ThReglaTurno regla)=>Ciclo(d,regla).AddDays(DiasCiclo(regla)-1);
 private static decimal EnCiclo(DateOnly ciclo,ThReglaTurno regla,Func<DateOnly,decimal>? horas)=>horas==null?0:Enumerable.Range(0,DiasCiclo(regla)).Sum(i=>horas(ciclo.AddDays(i)));
 /// <summary>Horas ordinarias de una persona en un ciclo: las de la regla menos las de sus vacaciones y ausencias.</summary>
 public static decimal Meta(ThReglaTurno regla,DateOnly ciclo,Func<DateOnly,decimal>? ausente)=>Math.Max(0,regla.HorasCiclo-EnCiclo(ciclo,regla,ausente));
 /// <summary>Horas de la jornada de un día que cubren unas ausencias. Un permiso corto cuenta solo sus horas; ninguno pasa de la jornada del día.</summary>
 public static decimal HorasAusente(DateOnly d,IEnumerable<ThAusencia> ausencias,ThReglaTurno regla)
 {
  if(d.DayOfWeek==DayOfWeek.Sunday)return 0;var desde=RelojTh.Inicio(d);var hasta=RelojTh.Inicio(d.AddDays(1));
  return Math.Min(regla.HorasDiaLaboral,ausencias.Sum(a=>Math.Max(0,(decimal)((a.Fin<hasta?a.Fin:hasta)-(a.Inicio>desde?a.Inicio:desde)).TotalHours)));
 }
 public static DateOnly Dia(ThTurno t)=>DateOnly.FromDateTime(Local(t.Inicio));
 /// <summary>Recibe los turnos de una sola persona, desde el inicio del ciclo en que empieza el rango, y sus horas de vacaciones o ausencia por fecha.</summary>
 public static Dictionary<DateOnly,HorasClasificadas> PorDia(IEnumerable<ThTurno> turnos,ThReglaTurno regla,Func<DateOnly,decimal>? ausente=null)
 {
  var dias=new Dictionary<DateOnly,HorasClasificadas>();var limiteCiclo=0;int? limiteDia=regla.HorasDia is{ } h?(int)(h*60):null;
  int nocheDesde=regla.NocheInicio.Hour*60+regla.NocheInicio.Minute,nocheHasta=regla.NocheFin.Hour*60+regla.NocheFin.Minute;
  DateOnly ciclo=default,jornada=default;int acumuladoCiclo=0,acumuladoDia=0;
  void Empezar(DateOnly c){ciclo=c;acumuladoCiclo=0;limiteCiclo=(int)(Meta(regla,c,ausente)*60);}
  foreach(var t in turnos.OrderBy(t=>t.Inicio))
  {
   var inicio=Local(t.Inicio);var duracion=(int)(t.Fin-t.Inicio).TotalMinutes;var pausa=(duracion-t.DescansoMinutos)/2;var hoy=DateOnly.FromDateTime(inicio);
   if(hoy!=jornada){jornada=hoy;acumuladoDia=0;}
   var minuto=inicio.Hour*60+inicio.Minute;var fecha=hoy;var festivo=FestivosColombia.DomingoOFestivo(fecha);
   if(Ciclo(fecha,regla)!=ciclo)Empezar(Ciclo(fecha,regla));
   for(var i=0;i<duracion;i++,minuto++)
   {
    if(minuto==1440){minuto=0;fecha=fecha.AddDays(1);festivo=FestivosColombia.DomingoOFestivo(fecha);if(Ciclo(fecha,regla)!=ciclo)Empezar(Ciclo(fecha,regla));}
    if(i>=pausa&&i<pausa+t.DescansoMinutos)continue;
    var noche=nocheDesde>nocheHasta?minuto>=nocheDesde||minuto<nocheHasta:minuto>=nocheDesde&&minuto<nocheHasta;
    // Una hora extra no vuelve a sumar en la jornada ordinaria: así no se cuenta dos veces.
    var extra=acumuladoCiclo>=limiteCiclo||limiteDia is{ } maximo&&acumuladoDia>=maximo;
    if(!extra){acumuladoCiclo++;acumuladoDia++;}
    if(!dias.TryGetValue(fecha,out var x))dias[fecha]=x=new();
    x.Minutos[(extra?4:0)+(festivo?2:0)+(noche?1:0)]++;
   }
  }
  return dias;
 }
 public static List<string> Alertas(IReadOnlyCollection<ThTurno> turnos,Dictionary<DateOnly,HorasClasificadas> dias,ThReglaTurno regla,RangoTurnos rango,Func<DateOnly,decimal>? ausente=null,Func<DateOnly,decimal>? compensado=null)
 {
  var r=new List<string>();var lista=turnos.OrderBy(t=>t.Inicio).ToList();
  for(var i=1;i<lista.Count;i++)
  {
   var libre=(lista[i].Inicio-lista[i-1].Fin).TotalHours;var dia=Dia(lista[i]);
   // Los turnos continuos (mañana + tarde) forman una sola jornada.
   if(libre>0&&libre<regla.DescansoEntreTurnos&&Dia(lista[i-1])!=dia&&dia>=rango.Desde&&dia<=rango.Hasta)r.Add($"{dia:dd/MM}: solo {libre:0.#} h de descanso antes del turno");
  }
  foreach(var s in dias.GroupBy(d=>Lunes(d.Key)).OrderBy(s=>s.Key))
  {
   if(s.Key>rango.Hasta||s.Key.AddDays(6)<rango.Desde)continue;
   if(s.Count(d=>d.Value.Total>0)==7)r.Add($"Semana del {s.Key:dd/MM}: sin día de descanso");
  }
  for(var c=Ciclo(rango.Desde,regla);c<=rango.Hasta;c=c.AddDays(DiasCiclo(regla)))
  {
   var fin=c.AddDays(DiasCiclo(regla)-1);var suyos=dias.Where(d=>d.Key>=c&&d.Key<=fin).ToList();var total=suyos.Sum(d=>d.Value.Total);var extras=suyos.Sum(d=>d.Value.Extras);
   var meta=Meta(regla,c,ausente);var baja=regla.HorasCiclo-meta;var nota=baja>0?$" (meta de {meta:0.#}: se restan {baja:0.#} por vacaciones o ausencias)":"";
   // Lo que falta solo se conoce al cerrar el ciclo. El tiempo compensatorio no baja la meta, pero tampoco es una hora pendiente.
   var faltan=meta-total-EnCiclo(c,regla,compensado);
   if(extras>0)r.Add($"Ciclo del {c:dd/MM} al {fin:dd/MM}: {total:0.#} h, con {extras:0.#} h extra{nota}");
   else if(fin<=rango.Hasta&&total>0&&faltan>0)r.Add($"Ciclo del {c:dd/MM} al {fin:dd/MM}: {total:0.#} h, faltan {faltan:0.#} para las {meta:0.#}{nota}");
  }
  return r;
 }
}
