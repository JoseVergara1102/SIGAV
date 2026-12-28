namespace Sigav.Services.TalentoHumano;
/// <summary>Festivos nacionales: fijos, trasladados al lunes (Ley 51 de 1983) y los que dependen de la Pascua.</summary>
public static class FestivosColombia
{
 private static readonly System.Collections.Concurrent.ConcurrentDictionary<int,Dictionary<DateOnly,string>> Anios=new();
 public static string? Nombre(DateOnly dia)=>Anios.GetOrAdd(dia.Year,Calcular).GetValueOrDefault(dia);
 public static bool DomingoOFestivo(DateOnly dia)=>dia.DayOfWeek==DayOfWeek.Sunday||Nombre(dia)!=null;
 public static IReadOnlyDictionary<DateOnly,string> DelAnio(int anio)=>Anios.GetOrAdd(anio,Calcular);
 public static DateOnly Pascua(int anio)
 {
  int a=anio%19,b=anio/100,c=anio%100,d=b/4,e=b%4,f=(b+8)/25,g=(b-f+1)/3,h=(19*a+b-d-g+15)%30,i=c/4,k=c%4,l=(32+2*e+2*i-h-k)%7,m=(a+11*h+22*l)/451,n=h+l-7*m+114;
  return new(anio,n/31,n%31+1);
 }
 private static Dictionary<DateOnly,string> Calcular(int anio)
 {
  var r=new Dictionary<DateOnly,string>();
  void Fijo(int mes,int dia,string nombre)=>r[new(anio,mes,dia)]=nombre;
  void Lunes(DateOnly d,string nombre){var x=d.AddDays((8-(int)d.DayOfWeek)%7);r[x]=r.TryGetValue(x,out var otro)?otro+" y "+nombre:nombre;}
  Fijo(1,1,"Año Nuevo");Fijo(5,1,"Día del Trabajo");Fijo(7,20,"Independencia");Fijo(8,7,"Batalla de Boyacá");Fijo(12,8,"Inmaculada Concepción");Fijo(12,25,"Navidad");
  Lunes(new(anio,1,6),"Reyes Magos");Lunes(new(anio,3,19),"San José");Lunes(new(anio,6,29),"San Pedro y San Pablo");Lunes(new(anio,8,15),"Asunción de la Virgen");Lunes(new(anio,10,12),"Día de la Diversidad");Lunes(new(anio,11,1),"Todos los Santos");Lunes(new(anio,11,11),"Independencia de Cartagena");
  // Ley 2578 de 2026: aplica desde el calendario de 2027.
  if(anio>=2027)Lunes(new(anio,7,9),"Virgen de Chiquinquirá");
  var p=Pascua(anio);r[p.AddDays(-3)]="Jueves Santo";r[p.AddDays(-2)]="Viernes Santo";r[p.AddDays(43)]="Ascensión del Señor";r[p.AddDays(64)]="Corpus Christi";
  var s=p.AddDays(71);r[s]=r.TryGetValue(s,out var previo)?previo+" y Sagrado Corazón":"Sagrado Corazón";
  return r;
 }
}
