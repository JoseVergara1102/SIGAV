namespace Sigav.Services.TalentoHumano;
/// <summary>Días hábiles de vacaciones: no cuentan domingos ni festivos; el sábado cuenta según el parámetro general.</summary>
public static class CalculoVacaciones
{
 public static bool Habil(DateOnly dia,bool sabado)=>!FestivosColombia.DomingoOFestivo(dia)&&(sabado||dia.DayOfWeek!=DayOfWeek.Saturday);
 public static int Dias(DateOnly inicio,DateOnly fin,bool sabado){var n=0;for(var d=inicio;d<=fin;d=d.AddDays(1))if(Habil(d,sabado))n++;return n;}
 public static DateOnly Fin(DateOnly inicio,int dias,bool sabado){var d=inicio;while(true){if(Habil(d,sabado)&&--dias<=0)return d;d=d.AddDays(1);}}
 public static DateOnly Reintegro(DateOnly fin,bool sabado){do fin=fin.AddDays(1);while(!Habil(fin,sabado));return fin;}
}
