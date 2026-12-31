using System.Globalization;
using System.IO.Compression;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Sigav.Areas.TalentoHumano.Models;
namespace Sigav.Services.TalentoHumano;

/// <summary>Lee los cuadros de turnos de la clínica: una hoja por servicio, los días en columnas y dos filas por persona (letras y horas).</summary>
public static class LectorCuadroTurnos
{
 private static readonly XNamespace S="http://schemas.openxmlformats.org/spreadsheetml/2006/main",R="http://schemas.openxmlformats.org/officeDocument/2006/relationships";
 private static readonly string[] Meses=["ENERO","FEBRERO","MARZO","ABRIL","MAYO","JUNIO","JULIO","AGOSTO","SEPTIEMBRE","OCTUBRE","NOVIEMBRE","DICIEMBRE"];
 private const string Semana="DLMMJVS";// Mismo orden de DayOfWeek.
 private const int MaximoColumnas=60;
 private sealed record Fila(int Numero,bool Oculta,Dictionary<int,string> Celdas){public string? this[int c]=>Celdas.GetValueOrDefault(c);}
 public static string Limpio(string? texto)=>Regex.Replace(RelojTh.Normalizar(texto??""),@"\s+"," ");
 private static bool EsLetra(string? v)=>v!=null&&Regex.IsMatch(v,@"^[A-ZÑ]{1,3}\d?$");

 public static CuadroExcel Leer(byte[] bytes,DateOnly mes)
 {
  using var zip=ArchivoThService.AbrirExcel(bytes,soloLectura:true);
  XDocument Parte(string ruta)=>ArchivoThService.XmlSeguro(zip.GetEntry(ruta)??throw new ReglaThException("El archivo de Excel está incompleto o dañado."));
  var libro=Parte("xl/workbook.xml");var destinos=Parte("xl/_rels/workbook.xml.rels").Descendants().Where(e=>e.Attribute("Id")!=null).ToDictionary(e=>(string)e.Attribute("Id")!,e=>(string?)e.Attribute("Target")??"");
  var textos=zip.GetEntry("xl/sharedStrings.xml") is{ } t?ArchivoThService.XmlSeguro(t).Descendants(S+"si").Select(e=>string.Concat(e.Descendants(S+"t").Where(x=>x.Parent!.Name!=S+"rPh").Select(x=>x.Value))).ToList():[];
  var personas=new List<PersonaExcelTurno>();var avisos=new List<string>();var otroMes=new List<(string Hoja,string? Dice)>();var hojas=0;
  foreach(var h in libro.Descendants(S+"sheet"))
  {
   var nombre=((string?)h.Attribute("name")??"Hoja").Trim();if((string?)h.Attribute("state") is "hidden" or "veryHidden"){avisos.Add($"La hoja «{nombre}» está oculta y no se leyó.");continue;}
   var destino=destinos.GetValueOrDefault((string?)h.Attribute(R+"id")??"","");if(!destino.Contains("worksheets/"))continue;// Las hojas de gráfico no tienen celdas.
   LeerHoja(nombre,Filas(Parte(destino.StartsWith('/')?destino[1..]:"xl/"+destino),textos),mes,personas,avisos,otroMes);hojas++;
  }
  var es=CultureInfo.GetCultureInfo("es-CO");var elegido=mes.ToString("MMMM 'de' yyyy",es);
  if(personas.Count==0&&otroMes.Count>0)throw new ReglaThException($"El archivo no es de {elegido}{(otroMes.Select(o=>o.Dice).OfType<string>().Distinct().ToList() is{Count:>0} dichos?": dice "+string.Join(" y ",dichos):": sus días de la semana no coinciden")}. Revisa el mes elegido.");
  if(personas.Count==0)throw new ReglaThException("No se encontró un cuadro de turnos. El Excel debe tener los días del mes en columnas y, por cada persona, una fila con las letras y otra debajo con las horas.");
  avisos.AddRange(otroMes.Select(o=>$"La hoja «{o.Hoja}» {(o.Dice==null?"tiene el calendario de otro mes":"dice "+o.Dice)} y no se leyó."));return new(mes,personas,avisos);
 }
 private static List<Fila> Filas(XDocument hoja,List<string> textos)
 {
  var r=new List<Fila>();var n=0;
  foreach(var fila in hoja.Descendants(S+"row"))
  {
   n=(int?)fila.Attribute("r")??n+1;var celdas=new Dictionary<int,string>();var columna=0;
   foreach(var c in fila.Elements(S+"c"))
   {
    columna=(string?)c.Attribute("r") is{Length:>0} referencia?referencia.TakeWhile(char.IsLetter).Aggregate(0,(a,l)=>a*26+(char.ToUpperInvariant(l)-'A'+1)):columna+1;if(columna>MaximoColumnas)break;
    var tipo=(string?)c.Attribute("t");if(tipo=="e")continue;
    var valor=tipo=="inlineStr"?string.Concat(c.Descendants(S+"t").Select(x=>x.Value)):c.Element(S+"v")?.Value;
    if(tipo=="s")valor=int.TryParse(valor,out var i)&&i>=0&&i<textos.Count?textos[i]:throw new ReglaThException("La tabla de textos del Excel está dañada.");
    if(!string.IsNullOrWhiteSpace(valor))celdas[columna]=valor.Trim();
   }
   if(celdas.Count>0)r.Add(new(n,(string?)fila.Attribute("hidden") is "1" or "true",celdas));
  }
  return r;
 }
 private static bool Numero(string? v,out decimal n)=>decimal.TryParse(v,NumberStyles.Float,CultureInfo.InvariantCulture,out n);
 /// <summary>Columnas con los días 1, 2, 3… seguidos. Vacío si la fila no es un calendario.</summary>
 private static List<int> Dias(Fila f)
 {
  var r=new List<int>();
  foreach(var (columna,valor)in f.Celdas.OrderBy(c=>c.Key))
  {
   if(Numero(valor,out var n)&&n==r.Count+1&&(r.Count==0||columna==r[^1]+1))r.Add(columna);
   else if(r.Count>=28)break;else if(Numero(valor,out n)&&n==1){r.Clear();r.Add(columna);}else r.Clear();
  }
  return r.Count>=28?r:[];
 }
 private static void LeerHoja(string hoja,List<Fila> filas,DateOnly mes,List<PersonaExcelTurno> personas,List<string> avisos,List<(string Hoja,string? Dice)> otroMes)
 {
  var inicio=filas.FindIndex(f=>Dias(f).Count>0);if(inicio<0){avisos.Add($"La hoja «{hoja}» no tiene un calendario y no se leyó.");return;}
  var columnas=Dias(filas[inicio]);var enMes=DateTime.DaysInMonth(mes.Year,mes.Month);
  var titulo=Limpio(string.Join(" ",filas.Take(inicio+1).SelectMany(f=>f.Celdas.Where(c=>c.Value.Length>2).OrderBy(c=>c.Key).Select(c=>c.Value))));
  var titulado=Meses.Where(m=>Regex.IsMatch(titulo,$@"\b{m}\b")).ToList();var anio=Regex.Match(titulo,@"\b20\d\d\b").Value;var dice=titulado.Count==1?$"{titulado[0].ToLowerInvariant()}{(anio==""?"":" de "+anio)}":null;
  // Las letras de la semana (L M M J V S D) dicen a qué mes corresponde; el título a veces se queda del mes anterior. La F marca festivos.
  Fila? semana=null;foreach(var i in new[]{inicio+1,inicio-1})if(semana==null&&i>=0&&i<filas.Count&&columnas.Count(c=>filas[i][c] is{Length:1} v&&"DLMJVSF".Contains(Limpio(v)))>=25)semana=filas[i];
  var distintos=semana==null?0:columnas.Take(enMes).Select((c,i)=>(Dice:Limpio(semana[c]),Es:Semana[(int)mes.AddDays(i).DayOfWeek])).Count(x=>x.Dice is{Length:1} d&&d!="F"&&d[0]!=x.Es);
  if(columnas.Count<enMes||distintos>4){otroMes.Add((hoja,dice!=null&&!(titulado[0]==Meses[mes.Month-1]&&(anio==""||anio==mes.Year.ToString()))?dice:null));return;}
  if(dice!=null&&(titulado[0]!=Meses[mes.Month-1]||anio!=""&&anio!=mes.Year.ToString()))avisos.Add(semana==null?$"El título de la hoja «{hoja}» dice {dice}. Confirma que sea del mes elegido.":$"El título de la hoja «{hoja}» dice {dice}, pero sus días corresponden al mes elegido y se leyó.");
  columnas=columnas.Take(enMes).ToList();
  var formato=titulo.Contains("LABORATORIO")||titulo.Contains("BACTERIOLOG")?titulo.Contains("AUXILIAR DE LABORATORIO")?"Auxiliar de laboratorio":"Laboratorio":"General";
  var ocultas=0;
  for(var i=inicio+1;i<filas.Count;i++)
  {
   var f=filas[i];if(f==semana||Dias(f).Count>0||NombreDe(f,columnas[0]) is not{ } nombre)continue;
   var letras=columnas.Select(c=>f[c] is{ } v&&!Numero(v,out _)?Limpio(v):null).ToList();if(!letras.Any(EsLetra))continue;
   if(f.Oculta){ocultas++;continue;}
   // Las horas van en la fila siguiente; en algunas hojas escriben la letra O en lugar del cero.
   var abajo=i+1<filas.Count&&filas[i+1].Numero==f.Numero+1&&(NombreDe(filas[i+1],columnas[0])==null||columnas.Count(c=>Numero(filas[i+1][c],out _))>columnas.Count(c=>EsLetra(filas[i+1][c])))?filas[i+1]:null;
   var celdas=new List<CeldaExcelTurno>();
   for(var d=0;d<columnas.Count;d++)
   {
    var texto=abajo?[columnas[d]];decimal? horas=Numero(texto,out var n)?n:texto is "O" or "o"?0:null;
    if(letras[d]!=null||horas>0)celdas.Add(new(d+1,letras[d]??"",horas));
   }
   string? documento=null;foreach(var x in new[]{f,abajo})if(x!=null)documento??=x.Celdas.Where(c=>c.Key<columnas[0]).Select(c=>Regex.Replace(c.Value,@"[.\s]","")).FirstOrDefault(v=>Regex.IsMatch(v,@"^\d{6,12}$"));
   personas.Add(new(hoja,f.Numero,formato,nombre,documento,celdas));if(abajo!=null)i++;
  }
  if(ocultas>0)avisos.Add($"La hoja «{hoja}» tiene {(ocultas==1?"una fila oculta con turnos que no se leyó":$"{ocultas} filas ocultas con turnos que no se leyeron")}. Muéstralas en Excel si deben cargarse.");
 }
 private static string? NombreDe(Fila f,int primerDia)
 {
  foreach(var v in f.Celdas.Where(c=>c.Key<primerDia).OrderBy(c=>c.Key).Select(c=>Limpio(c.Value)))
   if(v.Length<=150&&Regex.IsMatch(v,@"^\p{L}[\p{L}.'´-]*( \p{L}[\p{L}.'´-]*)+$")&&!Regex.IsMatch(v,@"^(NOMBRE|CEDULA|SERVICIO|CONVENCION|OBSERVACION|TOTAL|HORAS|DIAS|CARGO|AREA|FIRMA|ELABORA|REVISA|APRUEBA)"))return v;
  return null;
 }

 // ---- Nombres ----
 /// <summary>El Excel suele traer un solo nombre o apellido y cambiar una letra (JANIT por JANYT). Exige que coincidan todas las palabras del Excel.</summary>
 public static (List<int> Exactos,List<int> Parecidos) Buscar(string nombre,IEnumerable<(int Id,string Nombre)> colaboradores)
 {
  var palabras=nombre.Split(' ',StringSplitOptions.RemoveEmptyEntries);List<int> exactos=[],parecidos=[];if(palabras.Length<2)return(exactos,parecidos);
  foreach(var c in colaboradores)
  {
   var suyas=Limpio(c.Nombre).Split(' ').ToList();var cambios=0;var todas=true;
   foreach(var p in palabras)
   {
    if(suyas.Remove(p))continue;
    var otra=p.Length>=4?suyas.FirstOrDefault(s=>s.Length>=4&&AUnaLetra(p,s)):null;if(otra==null){todas=false;break;}suyas.Remove(otra);cambios++;
   }
   if(todas)(cambios==0?exactos:parecidos).Add(c.Id);
  }
  return(exactos,parecidos);
 }
 private static bool AUnaLetra(string a,string b)
 {
  if(Math.Abs(a.Length-b.Length)>1)return false;if(a.Length>b.Length)(a,b)=(b,a);var i=0;while(i<a.Length&&a[i]==b[i])i++;
  return a.Length==b.Length?a[Math.Min(i+1,a.Length)..]==b[Math.Min(i+1,b.Length)..]:a[i..]==b[(i+1)..];
 }
}
