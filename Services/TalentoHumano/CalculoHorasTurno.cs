using Sigav.Areas.TalentoHumano.Models;
namespace Sigav.Services.TalentoHumano;
/// <summary>
/// Clasifica cada minuto programado en un único concepto de Nómina. La semana va de lunes a domingo y se acumula en orden;
/// el descanso no pagado se ubica en la mitad del turno. Cada hora pertenece a la fecha en que se trabaja.
/// </summary>
public static class CalculoHorasTurno
{
 public static DateOnly Lunes(DateOnly d)=>d.AddDays(-((int)d.DayOfWeek+6)%7);
 private static DateTime Local(DateTimeOffset f)=>f.ToOffset(TimeSpan.FromHours(-5)).DateTime;
 public static DateOnly Dia(ThTurno t)=>DateOnly.FromDateTime(Local(t.Inicio));
 /// <summary>Recibe los turnos de una sola persona, desde el lunes de la semana en que empieza el rango.</summary>
 public static Dictionary<DateOnly,HorasClasificadas> PorDia(IEnumerable<ThTurno> turnos,ThReglaTurno regla)
 {
  var dias=new Dictionary<DateOnly,HorasClasificadas>();var limiteSemana=(int)(regla.HorasSemana*60);int? limiteDia=regla.HorasDia is{ } h?(int)(h*60):null;
  int nocheDesde=regla.NocheInicio.Hour*60+regla.NocheInicio.Minute,nocheHasta=regla.NocheFin.Hour*60+regla.NocheFin.Minute;
  DateOnly semana=default,jornada=default;int acumuladoSemana=0,acumuladoDia=0;
  foreach(var t in turnos.OrderBy(t=>t.Inicio))
  {
   var inicio=Local(t.Inicio);var duracion=(int)(t.Fin-t.Inicio).TotalMinutes;var pausa=(duracion-t.DescansoMinutos)/2;var hoy=DateOnly.FromDateTime(inicio);
   if(hoy!=jornada){jornada=hoy;acumuladoDia=0;}
   var minuto=inicio.Hour*60+inicio.Minute;var fecha=hoy;var festivo=FestivosColombia.DomingoOFestivo(fecha);
   if(Lunes(fecha)!=semana){semana=Lunes(fecha);acumuladoSemana=0;}
   for(var i=0;i<duracion;i++,minuto++)
   {
    if(minuto==1440){minuto=0;fecha=fecha.AddDays(1);festivo=FestivosColombia.DomingoOFestivo(fecha);if(Lunes(fecha)!=semana){semana=Lunes(fecha);acumuladoSemana=0;}}
    if(i>=pausa&&i<pausa+t.DescansoMinutos)continue;
    var noche=nocheDesde>nocheHasta?minuto>=nocheDesde||minuto<nocheHasta:minuto>=nocheDesde&&minuto<nocheHasta;
    // Una hora extra no vuelve a sumar en la jornada ordinaria: así no se cuenta dos veces.
    var extra=acumuladoSemana>=limiteSemana||limiteDia is{ } maximo&&acumuladoDia>=maximo;
    if(!extra){acumuladoSemana++;acumuladoDia++;}
    if(!dias.TryGetValue(fecha,out var x))dias[fecha]=x=new();
    x.Minutos[(extra?4:0)+(festivo?2:0)+(noche?1:0)]++;
   }
  }
  return dias;
 }
 public static List<string> Alertas(IReadOnlyCollection<ThTurno> turnos,Dictionary<DateOnly,HorasClasificadas> dias,ThReglaTurno regla,RangoTurnos rango)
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
   var total=s.Sum(d=>d.Value.Total);var extras=s.Sum(d=>d.Value.Extras);
   if(extras>12)r.Add($"Semana del {s.Key:dd/MM}: {extras:0.#} h extra, por encima de 12");else if(extras>0)r.Add($"Semana del {s.Key:dd/MM}: {total:0.#} h, con {extras:0.#} h extra");
   if(s.Count(d=>d.Value.Total>0)==7)r.Add($"Semana del {s.Key:dd/MM}: sin día de descanso");
  }
  return r;
 }
}
