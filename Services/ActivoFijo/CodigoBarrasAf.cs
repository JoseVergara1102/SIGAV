using System.Text;
namespace Sigav.Services.ActivoFijo;
public static class CodigoBarrasAf
{
 // Tabla estándar Code 39 contrastada con ZXing Code39Reader (Apache-2.0):
 // https://github.com/zxing/zxing/blob/master/core/src/main/java/com/google/zxing/oned/Code39Reader.java
 private const string Alfabeto="0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ-. $/+%";
 private static readonly int[] Patrones=[0x034,0x121,0x061,0x160,0x031,0x130,0x070,0x025,0x124,0x064,0x109,0x049,0x148,0x019,0x118,0x058,0x00D,0x10C,0x04C,0x01C,0x103,0x043,0x142,0x013,0x112,0x052,0x007,0x106,0x046,0x016,0x181,0x0C1,0x1C0,0x091,0x190,0x0D0,0x085,0x184,0x0C4,0x0A8,0x0A2,0x08A,0x02A];
 public static string Svg(string codigo)
 {
  if(codigo.Length>40||codigo.Any(c=>!Alfabeto.Contains(c)))throw new ArgumentException("Código no compatible con Code 39.");
  var barras=new StringBuilder();var x=12;
  foreach(var c in "*"+codigo+"*"){var patron=c=='*'?0x094:Patrones[Alfabeto.IndexOf(c)];for(var bit=8;bit>=0;bit--){var ancho=(patron&(1<<bit))!=0?3:1;if(bit%2==0)barras.Append($"<rect x='{x}' y='0' width='{ancho}' height='42'/>");x+=ancho;}x++;}
  return $"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 {x+12} 42' role='img' aria-label='{System.Net.WebUtility.HtmlEncode(codigo)}'><g fill='black'>{barras}</g></svg>";
 }
}
