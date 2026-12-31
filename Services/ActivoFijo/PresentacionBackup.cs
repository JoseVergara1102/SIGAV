using System.Linq.Expressions;
using System.Text.Json;
using Sigav.Areas.ActivoFijo.Models;
namespace Sigav.Services.ActivoFijo;
public static class PresentacionBackup
{
 public static readonly (int Bit,string Corto,string Nombre)[] Dias=[(1,"Lun","Lunes"),(2,"Mar","Martes"),(4,"Mié","Miércoles"),(8,"Jue","Jueves"),(16,"Vie","Viernes"),(32,"Sáb","Sábado"),(64,"Dom","Domingo")];
 public static int Bit(DateOnly dia)=>1<<(((int)dia.DayOfWeek+6)%7);
 public static string Programacion(AfOrigenBackup o)
 {
  var dias=o.DiasSemana==127?"Todos los días":o.DiasSemana==31?"Lunes a viernes":string.Join(", ",Dias.Where(d=>(o.DiasSemana&d.Bit)!=0).Select(d=>d.Corto));
  return o.HoraProgramada is {} h?dias+" · "+h.ToString("HH:mm"):dias;
 }
 /// <summary>Copias activas que ya debieron correr ese día. Las de hoy cuentan solo desde su hora programada.</summary>
 public static Expression<Func<AfOrigenBackup,bool>> DebioCorrer(DateOnly dia)
 {
  var hoy=ActivoFijoService.Hoy;var bit=Bit(dia);var hora=TimeOnly.FromDateTime(ActivoFijoService.Ahora.DateTime);
  if(dia>hoy)return o=>false;
  if(dia<hoy)return o=>o.Activo&&(o.DiasSemana&bit)!=0;
  return o=>o.Activo&&(o.DiasSemana&bit)!=0&&(o.HoraProgramada==null||o.HoraProgramada<=hora);
 }
 /// <summary>Copia generada que todavía no se ha llevado al NAS.</summary>
 public static readonly Expression<Func<AfBackupNas,bool>> PorSubir=b=>b.Realizada==true&&b.ExisteCopia==true&&!b.EnNas&&!b.EliminadaNas;
 public static (string Texto,string Clase) Estado(AfBackupNas b)=>
  b.Realizada!=true||b.ExisteCopia!=true?("No generada","text-bg-danger"):
  b.EnNas?("En el NAS","text-bg-success"):
  b.EliminadaNas?("Retirada del NAS","text-bg-secondary"):("Falta subir al NAS","text-bg-warning");
 public static List<(string Campo,string Antes,string Despues)> Cambios(string? antes,string? despues)
 {
  var salida=new List<(string,string,string)>();
  try
  {
   using var a=JsonDocument.Parse(antes??"{}");using var d=JsonDocument.Parse(despues??"{}");
   string Valor(JsonElement root,string key)
   {
    if(!root.TryGetProperty(key,out var p)||p.ValueKind==JsonValueKind.Null)return "—";
    if(p.ValueKind==JsonValueKind.True)return "Sí";if(p.ValueKind==JsonValueKind.False)return "No";
    var value=p.ValueKind==JsonValueKind.String?p.GetString()??"":p.ToString();
    return key is "FechaCopia" or "Verificada" or "FechaPrueba" or "ConservarHasta" or "FechaSubidaNas"&&DateOnly.TryParse(value,out var fecha)?fecha.ToString("dd/MM/yyyy"):value;
   }
   foreach(var (key,label) in new[]{("Origen","Origen"),("FechaCopia","Fecha del control"),("Realizada","Se realizó la copia"),("ExisteCopia","Existe copia"),("EstadoVerificado","Estado verificado"),("Verificada","Fecha de verificación"),("ResultadoVerificacion","Resultado de verificación"),("PruebaRealizada","Copia probada"),("FechaPrueba","Fecha de prueba"),("ResultadoPrueba","Resultado de prueba"),("EnNas","Montada en NAS"),("FechaSubidaNas","Fecha de subida al NAS"),("EnNube","Montada en nube"),("EliminadaNas","Eliminada del NAS"),("EliminadaEquipo","Eliminada del equipo"),("EliminadaServidorLocal","Eliminada del servidor local"),("Nas","NAS"),("Ruta","Ruta en NAS"),("RutaNube","Ruta en nube"),("RutaEquipo","Ruta en equipo"),("RutaServidorLocal","Ruta en servidor local"),("Observaciones","Observaciones"),("Tipo","Tipo de copia"),("TamanoGb","Tamaño GB"),("ConservarHasta","Conservar hasta")})
   {var previo=Valor(a.RootElement,key);var nuevo=Valor(d.RootElement,key);if(previo!=nuevo)salida.Add((label,previo,nuevo));}
  }catch(JsonException){salida.Add(("Detalle","—","Detalle anterior no disponible en este formato."));}
  return salida;
 }
}
