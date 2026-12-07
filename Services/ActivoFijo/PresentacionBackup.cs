using System.Text.Json;
namespace Sigav.Services.ActivoFijo;
public static class PresentacionBackup
{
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
    return key is "FechaCopia" or "Verificada" or "FechaPrueba" or "ConservarHasta"&&DateOnly.TryParse(value,out var fecha)?fecha.ToString("dd/MM/yyyy"):value;
   }
   foreach(var (key,label) in new[]{("Origen","Origen"),("FechaCopia","Fecha del control"),("Realizada","Se realizó la copia"),("ExisteCopia","Existe copia"),("EstadoVerificado","Estado verificado"),("Verificada","Fecha de verificación"),("ResultadoVerificacion","Resultado de verificación"),("PruebaRealizada","Copia probada"),("FechaPrueba","Fecha de prueba"),("ResultadoPrueba","Resultado de prueba"),("EnNas","Montada en NAS"),("EnNube","Montada en nube"),("EliminadaNas","Eliminada del NAS"),("EliminadaEquipo","Eliminada del equipo"),("EliminadaServidorLocal","Eliminada del servidor local"),("Nas","NAS"),("Ruta","Ruta en NAS"),("RutaNube","Ruta en nube"),("RutaEquipo","Ruta en equipo"),("RutaServidorLocal","Ruta en servidor local"),("Observaciones","Observaciones"),("Tipo","Tipo de copia"),("TamanoGb","Tamaño GB"),("ConservarHasta","Conservar hasta")})
   {var previo=Valor(a.RootElement,key);var nuevo=Valor(d.RootElement,key);if(previo!=nuevo)salida.Add((label,previo,nuevo));}
  }catch(JsonException){salida.Add(("Detalle","—","Detalle anterior no disponible en este formato."));}
  return salida;
 }
}
