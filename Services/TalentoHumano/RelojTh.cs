using System.Globalization;
using System.Security.Cryptography;
using System.Text;
namespace Sigav.Services.TalentoHumano;
public static class RelojTh
{
 public static DateTimeOffset Ahora=>DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(-5));
 public static DateOnly Hoy=>DateOnly.FromDateTime(Ahora.DateTime);
 public static DateTimeOffset Local(DateTime fecha){if(fecha.Year is <1900 or >2100)throw new ReglaThException("Selecciona una fecha entre 1900 y 2100.");return new(DateTime.SpecifyKind(fecha,DateTimeKind.Unspecified),TimeSpan.FromHours(-5));}
 public static DateTimeOffset Inicio(DateOnly fecha)=>Local(fecha.ToDateTime(TimeOnly.MinValue));
 public static string Fecha(DateTimeOffset fecha)=>fecha.Year<1900?"—":fecha.ToOffset(TimeSpan.FromHours(-5)).ToString("dd/MM/yyyy HH:mm",CultureInfo.GetCultureInfo("es-CO"));
 public static string Hash(string valor)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(valor)));
 public static string Normalizar(string valor)=>new string(valor.Trim().ToUpperInvariant().Normalize(NormalizationForm.FormD).Where(c=>CharUnicodeInfo.GetUnicodeCategory(c)!=UnicodeCategory.NonSpacingMark).ToArray());
 public static bool Version(string? texto,out byte[] bytes){bytes=[];if(string.IsNullOrEmpty(texto))return false;try{bytes=Convert.FromBase64String(texto);return bytes.Length==8;}catch(FormatException){return false;}}
}
