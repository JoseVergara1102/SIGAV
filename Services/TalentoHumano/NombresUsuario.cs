using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Sigav.Data;
namespace Sigav.Services.TalentoHumano;

/// <summary>Nombre de usuario institucional: inicial del nombre y primer apellido. Si está ocupado, usa el segundo apellido, el segundo nombre y, por último, un número.</summary>
public class NombresUsuario
{
 private static readonly HashSet<string> Particulas=["DE","DEL","LA","LAS","LOS","Y","SAN","SANTA","VAN","VON","DA","DI"];
 // Referencias frecuentes para reconocer fichas con nombres y apellidos intercambiados cuando la base no da información suficiente.
 private static readonly HashSet<string> NombresComunes=[.."MARIA JOSE JUAN CARLOS LUIS ANA ANGELA ANDREA ANDRES CAMILO CAMILA CAROLINA CLAUDIA DANIEL DANIELA DAVID DARWIN DIANA EDUARDO FERNANDO JESUS ALBERTO JORGE KAROL LAURA LILIANA MARCELA MARGARITA MAYRA MIGUEL PAOLA PATRICIA PAULA PEDRO RAFAEL SANDRA SHIRLENA SHIRLEY WENDY YANITH YODENI YUDI YUDY ALEJANDRO ALEJANDRA".Split(' ')];
 private static readonly HashSet<string> ApellidosComunes=[.."ALVAREZ ARROYO BUSTILLO CARABALLO CASTILLO CASTRO DIAZ FERNANDEZ FLOREZ GARCIA GOMEZ GONZALEZ GUERRA GUTIERREZ HERNANDEZ HERRERA JIMENEZ LOPEZ MARTINEZ MENDOZA MORALES MORENO MUÑOZ OQUENDO ORTIZ PEREZ PERNETT PETRO PUERTA RAMIREZ RAMOS RODRIGUEZ ROJAS RUIZ SANCHEZ SUAREZ TORRES VALDEZ VARGAS VERGARA WILCHEZ".Split(' ').Select(Limpiar)];
 private readonly Dictionary<string,int> nombres=[],apellidos=[];
 public static async Task<NombresUsuario> Preparar(SigavSeguridadContext db)
 {
  var n=new NombresUsuario();
  foreach(var e in await db.ThEmpleados.AsNoTracking().Select(e=>new{e.Nombres,e.Apellidos}).ToListAsync()){Contar(n.nombres,e.Nombres);Contar(n.apellidos,e.Apellidos);}
  return n;
 }
 private static void Contar(Dictionary<string,int> mapa,string texto){foreach(var p in Palabras(texto).Distinct())mapa[p]=mapa.GetValueOrDefault(p)+1;}
 private static string Limpiar(string texto)
 {
  var s=new StringBuilder();foreach(var c in (texto??"").Normalize(NormalizationForm.FormD))if(CharUnicodeInfo.GetUnicodeCategory(c)!=UnicodeCategory.NonSpacingMark&&char.IsAsciiLetter(c))s.Append(char.ToUpperInvariant(c));return s.ToString();
 }
 private static IEnumerable<string> Palabras(string texto)=>(texto??"").Split([' ','\t','-','\u00a0'],StringSplitOptions.RemoveEmptyEntries).Select(Limpiar).Where(p=>p.Length>0&&!Particulas.Contains(p));
 /// <summary>Apellidos con sus partículas unidas: "DE LA HOZ PEREZ" son dos apellidos, DELAHOZ y PEREZ.</summary>
 private static List<string> Apellidos(string texto)
 {
  var lista=new List<string>();var prefijo="";
  foreach(var p in (texto??"").Split([' ','\t','-','\u00a0'],StringSplitOptions.RemoveEmptyEntries).Select(Limpiar).Where(p=>p.Length>0)){if(Particulas.Contains(p)){prefijo+=p;continue;}lista.Add(prefijo+p);prefijo="";}
  if(prefijo!="")lista.Add(prefijo);return lista;
 }
 /// <summary>Indica si la ficha parece tener los apellidos en el campo de nombres. Solo orienta la propuesta; no modifica la ficha.</summary>
 public bool Invertido(string nombresFicha,string apellidosFicha)
 {
  int Puntos(string texto,int propioNombre,int propioApellido)=>Palabras(texto).Distinct().Sum(p=>
   Math.Sign(nombres.GetValueOrDefault(p)-propioNombre-(apellidos.GetValueOrDefault(p)-propioApellido))+(NombresComunes.Contains(p)?1:0)-(ApellidosComunes.Contains(p)?1:0));
  return Puntos(nombresFicha,1,0)<0&&Puntos(apellidosFicha,0,1)>0;
 }
 public (string Nombres,string Apellidos) Orden(string nombresFicha,string apellidosFicha)=>Invertido(nombresFicha,apellidosFicha)?(apellidosFicha,nombresFicha):(nombresFicha,apellidosFicha);
 public string NombreCompleto(string nombresFicha,string apellidosFicha){var o=Orden(nombresFicha,apellidosFicha);return string.Join(' ',(o.Nombres+" "+o.Apellidos).Split(' ',StringSplitOptions.RemoveEmptyEntries));}
 /// <summary>Opciones en orden de preferencia, sin números.</summary>
 public List<string> Candidatos(string nombresFicha,string apellidosFicha)
 {
  var o=Orden(nombresFicha,apellidosFicha);var n=Palabras(o.Nombres).ToList();var a=Apellidos(o.Apellidos);
  if(n.Count==0||a.Count==0)return [];
  var primero=n[0][..1];var segundo=n.Count>1?n[1][..1]:"";var lista=new List<string>{primero+a[0]};
  if(a.Count>1)lista.Add(primero+a[0]+a[1][..1]);
  if(segundo!="")lista.Add(primero+segundo+a[0]);
  if(a.Count>1)lista.Add(primero+a[0]+a[1]);
  if(segundo!=""&&a.Count>1)lista.Add(primero+segundo+a[0]+a[1]);
  return lista.Select(x=>x[..Math.Min(x.Length,46)]).Distinct().ToList();
 }
 public string? Proponer(string nombresFicha,string apellidosFicha,ISet<string> ocupados)
 {
  var lista=Candidatos(nombresFicha,apellidosFicha);if(lista.Count==0)return null;
  var libre=lista.FirstOrDefault(x=>!ocupados.Contains(x));for(var i=2;libre==null;i++)if(!ocupados.Contains(lista[0]+i))libre=lista[0]+i;return libre;
 }
}
