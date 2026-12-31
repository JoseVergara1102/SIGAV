using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Html;
namespace Sigav.Services.TalentoHumano;

/// <summary>Dibuja los campos de una hoja: controles al diligenciar y texto al imprimir, sobre la misma plantilla.</summary>
public sealed class HojaFormato(FormatoInstitucionalTh formato,IReadOnlyDictionary<string,string> datos,bool editar,DatosFormatos? opciones=null)
{
 private static readonly CultureInfo Es=CultureInfo.GetCultureInfo("es-CO");
 private readonly HashSet<string> usadas=[];
 public FormatoInstitucionalTh Formato=>formato;public bool Editar=>editar;public DatosFormatos Opciones=>opciones??new();
 private static string E(string? t)=>HtmlEncoder.Default.Encode(t??"");
 private static HtmlString H(string t)=>new(t);
 public CampoIntegralTh Campo(string clave)=>formato.Campos.Single(c=>c.Clave==clave);
 public string V(string clave)=>datos.GetValueOrDefault(clave)??"";
 /// <summary>Nombre o rol de quien genera el formato: se toma de la sesión y no se escribe.</summary>
 public bool EsFirma(string clave)=>formato.Firma(datos) is {} k&&(clave==k.Nombre||clave==k.Rol);
 public IHtmlContent C(string clave,string css="",bool dinero=false,bool fijo=false)
 {
  var c=Campo(clave);var v=V(clave);
  if(!editar)return H(c.Tipo=="text"?"<span class=\"hf-texto\">"+E(v)+"</span>":dinero?Contable(v):E(Legible(c.Tipo,v)));
  var nombre=$" id=\"campo_{clave}\" name=\"Datos[{clave}]\" aria-label=\"{E(c.Nombre)}\" title=\"{E(c.Nombre)}\" class=\"hf-in {css}{(EsFirma(clave)?" hf-firmado":"")}\"{(EsFirma(clave)?" data-firma readonly tabindex=\"-1\"":"")}"+(c.Obligatorio?" required":"")+(fijo?" readonly tabindex=\"-1\"":"")
   +(c.Rellena.Length>0?$" data-rellena=\"{E(c.Rellena)}\"":"")+(c.Titular?" data-titular":"");
  if(c.Tipo=="text")return H($"<textarea{nombre} maxlength=\"2000\">{E(v)}</textarea>");
  if(c.Tipo.StartsWith("select:"))return Selector(nombre,c.Tipo[7..].Split('|').Select(o=>new OpcionFormato(o,o)),v,null);
  if(c.Tipo.StartsWith("lista:"))return Selector(nombre,Lista(c),v,opciones?.PuedeAgregar==true&&opciones.Editables.Contains(c.Lista!)?c.Lista:null);
  return H($"<input{nombre} value=\"{E(v)}\""+Entrada(c.Tipo,c.Lista)+"/>");
 }
 private IEnumerable<OpcionFormato> Lista(CampoIntegralTh c)=>(opciones?.Listas.GetValueOrDefault(c.Lista!)??[]).Concat(c.Tipo.Split('+').Skip(1).Select(o=>new OpcionFormato(o,o)));
 private string Entrada(string tipo,string? lista)
 {
  if(tipo=="clave")return " maxlength=\"100\" autocomplete=\"off\" spellcheck=\"false\" autocapitalize=\"off\"";
  if(tipo is "date" or "time")return $" type=\"{tipo}\"";if(tipo=="numero")return " inputmode=\"decimal\" maxlength=\"60\" autocomplete=\"off\"";
  if(tipo=="number")return " type=\"number\" min=\"0\" step=\"0.01\"";
  if(tipo=="persona")return " maxlength=\"300\" autocomplete=\"off\" list=\"dl-personas\" data-origen=\"personas\"";
  if(tipo=="proveedor")return " maxlength=\"300\" autocomplete=\"off\" list=\"dl-proveedores\" data-origen=\"proveedores\"";
  if(lista!=null){usadas.Add(lista);return $" maxlength=\"300\" autocomplete=\"off\" list=\"dl-{lista}\"";}
  return " maxlength=\"300\" autocomplete=\"off\"";
 }
 private static HtmlString Selector(string atributos,IEnumerable<OpcionFormato> lista,string v,string? agregar)
 {
  var s=new StringBuilder($"<select{atributos} data-native-select"+(agregar!=null?$" data-agregar-lista=\"{E(agregar)}\"":"")+"><option value=\"\"></option>");var hay=v.Length==0;
  foreach(var o in lista){var elegida=o.Valor==v;hay|=elegida;s.Append($"<option value=\"{E(o.Valor)}\"{(elegida?" selected":"")}>{E(o.Texto)}</option>");}
  // Un valor ya guardado que salió de la lista se conserva.
  if(!hay)s.Append($"<option value=\"{E(v)}\" selected>{E(v)}</option>");
  if(agregar!=null)s.Append("<option value=\"__agregar__\">+ Agregar opción…</option>");
  return H(s.Append("</select>").ToString());
 }
 public static string Legible(string tipo,string v)=>tipo=="date"&&DateOnly.TryParseExact(v,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var f)?f.ToString("dd/MM/yyyy",CultureInfo.InvariantCulture)
  :tipo=="time"&&TimeOnly.TryParseExact(v,"HH:mm",CultureInfo.InvariantCulture,DateTimeStyles.None,out var h)?h.ToString("hh:mm",CultureInfo.InvariantCulture)+(h.Hour<12?" a. m.":" p. m."):v;
 public static string Dinero(string v)=>decimal.TryParse(v,NumberStyles.Number,CultureInfo.InvariantCulture,out var n)?"$ "+n.ToString(n==decimal.Truncate(n)?"N0":"N2",Es):v;
 /// <summary>Fecha en letras: 30 de Julio de 2026.</summary>
 public string FechaLarga(string clave)=>DateOnly.TryParseExact(V(clave),"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var f)?$"{f.Day} de {Es.TextInfo.ToTitleCase(Es.DateTimeFormat.GetMonthName(f.Month))} de {f.Year}":"____ de ______________ de ______";
 /// <summary>Día, mes o año de una fecha (0, 1, 2).</summary>
 public string Parte(string clave,int n){var p=V(clave).Split('-');return p.Length==3?p[2-n]:"";}
 public IHtmlContent Casilla(string clave,string? texto=null)
 {
  var t=E(texto??Campo(clave).Nombre);var si=V(clave)=="true";
  return H(editar?$"<label class=\"hf-casilla\"><input type=\"checkbox\" name=\"Datos[{clave}]\" value=\"true\"{(si?" checked":"")}/><i></i><span>{t}</span></label>":$"<span class=\"hf-casilla{(si?" si":"")}\"><i></i><span>{t}</span></span>");
 }
 /// <summary>Recuadro que se marca cuando el campo tiene esa opción. Con <paramref name="signo"/> vacío se dibuja como casilla.</summary>
 public IHtmlContent Marca(string clave,string opcion,string css="",string signo="X")
 {
  var si=V(clave)==opcion;var c=Campo(clave);
  return H(editar?$"<label class=\"hf-marca {css}\" title=\"{E(c.Nombre+": "+opcion)}\"><input type=\"radio\" name=\"Datos[{clave}]\" value=\"{E(opcion)}\"{(si?" checked":"")}{(c.Obligatorio?" required":" data-quitable")}/><b>{E(signo)}</b></label>":$"<span class=\"hf-marca {css}{(si?" si":"")}\"><b>{E(signo)}</b></span>");
 }
 /// <summary>Filas de una cuadrícula, con las vacías que hagan falta para conservar el alto de la hoja.</summary>
 public string[][] Filas(string clave,int minimo)
 {
  var c=Campo(clave);var n=c.Columnas.Length;var filas=c.Filas(V(clave)).Select(f=>f.Concat(Enumerable.Repeat("",Math.Max(0,n-f.Length))).Take(n).ToArray()).ToList();
  while(filas.Count<minimo)filas.Add(Enumerable.Repeat("",n).ToArray());
  return filas.ToArray();
 }
 /// <summary>Formato contable de la hoja de Excel: el signo a la izquierda, el valor a la derecha y un guion cuando es cero.</summary>
 private static string Contable(string v){var t=Dinero(v);return t.StartsWith("$ ")?"<span class=\"hf-dinero\"><span>$ </span><span>"+E(t=="$ 0"?"-":t[2..])+"</span></span>":E(t);}
 public IHtmlContent T(string clave,string[] fila,int col,string tipo="linea",bool dinero=false,bool fijo=false)
 {
  var v=fila[col];if(!editar)return H(dinero?Contable(v):E(tipo=="number"&&decimal.TryParse(v,NumberStyles.Number,CultureInfo.InvariantCulture,out var n)?n.ToString("0.##",Es):Legible(tipo,v)));
  var a=$" class=\"hf-in\" data-tabla=\"{clave}\" data-col=\"{col}\" aria-label=\"{E(Campo(clave).Columnas[col])}\""+(fijo?" readonly tabindex=\"-1\"":"");
  if(tipo.StartsWith("lista:"))return Selector(a,opciones?.Listas.GetValueOrDefault(tipo[6..])??[],v,null);
  if(tipo.StartsWith("select:"))return Selector(a,tipo[7..].Split('|').Select(o=>new OpcionFormato(o,o)),v,null);
  if(tipo=="marca")return H($"<input{a.Replace("hf-in","hf-in hf-equis")} value=\"{E(v)}\" maxlength=\"1\" readonly data-equis/>");
  if(tipo=="equipo")return H($"<input{a} value=\"{E(v)}\" maxlength=\"300\" autocomplete=\"off\" list=\"dl-equipos\" data-equipo-fila/>");
  return H($"<input{a} value=\"{E(v)}\""+Entrada(tipo,tipo.StartsWith("sugerida:")?tipo[9..]:null)+"/>");
 }
 /// <summary>Texto de la cuadrícula que viaja en el formulario.</summary>
 /// <summary>Renglones de la hoja; los que no caben en el recuadro quedan ocultos.</summary>
 public IHtmlContent Rayas()=>H("<span class=\"hf-rayas\" aria-hidden=\"true\">"+string.Concat(Enumerable.Repeat("<i></i>",60))+"</span>");
 public IHtmlContent Oculto(string clave)=>H(editar?$"<textarea hidden name=\"Datos[{clave}]\" data-cuadricula=\"{clave}\"{(formato.FilasEquipo==clave&&formato.ColumnasEquipo.Length>0?$" data-columnas-equipo=\"{E(formato.ColumnasEquipo)}\"":"")}{(Campo(clave).Obligatorio?" data-obligatoria":"")}>\n{E(V(clave))}</textarea>":"");
 public IHtmlContent Quitar()=>H(editar?"<button type=\"button\" class=\"hf-quitar\" data-quitar-fila title=\"Quitar fila\" aria-label=\"Quitar fila\">×</button>":"");
 public IHtmlContent Agregar(string clave)=>H(editar?$"<button type=\"button\" class=\"hf-agregar\" data-agregar-fila=\"{clave}\">+ Agregar fila</button>":"");
 /// <summary>Dibuja una página tomada del archivo original: reemplaza cada marca {{…}} por su campo.</summary>
 public IHtmlContent Plantilla(string pagina,string logo,IEnumerable<PlantillaFormato.CampoPlantilla> campos)
 {
  var fijos=campos.Where(c=>c.Fijo==1).Select(c=>c.Clave).ToHashSet();string S(IHtmlContent c)=>c.ToString()!;
  string Marcas(string html,string[]? fila,int n)=>Regex.Replace(html,@"\{\{(\w)(?:\|([^}]*))?\}\}",m=>{var p=m.Groups[2].Value.Split('|');return m.Groups[1].Value switch{
   "c"=>S(C(p[0],"",false,fijos.Contains(p[0]))),"i"=>S(C(p[0],p.ElementAtOrDefault(1)??"")),"m"=>S(Marca(p[0],p[1],p.ElementAtOrDefault(2)??"")),
   "t"=>S(T(p[0],fila!,int.Parse(p[1],CultureInfo.InvariantCulture),string.Join('|',p.Skip(2)))),"n"=>$"<span data-item>{n}</span>","q"=>S(Quitar()),
   "a"=>editar?$"<tr class=\"hf-mas\"><td colspan=\"{p[1]}\">{S(Agregar(p[0]))}{S(Oculto(p[0]))}</td></tr>":"","logo"=>Logo(logo,p[0]),_=>throw new InvalidOperationException("Marca desconocida: "+m.Value)};});
  // «logo» tiene más de una letra: se cambia antes que las demás.
  pagina=Regex.Replace(pagina,@"\{\{logo\|(\d+)\}\}",m=>Logo(logo,m.Groups[1].Value));
  pagina=Regex.Replace(pagina,@"\{\{f\|([^|}]+)\|(\d+)\}\}(.*?)\{\{/f\}\}",m=>string.Concat(Filas(m.Groups[1].Value,int.Parse(m.Groups[2].Value,CultureInfo.InvariantCulture)).Select((f,i)=>Marcas(m.Groups[3].Value,f,i+1))),RegexOptions.Singleline);
  return H(Marcas(pagina,null,0));
 }
 private static string Logo(string ruta,string alto)=>$"<img src=\"{E(ruta)}\" style=\"height:{alto}pt\" alt=\"Logo de la clínica\"/>";
 /// <summary>Se llama después de dibujar la hoja: solo incluye las listas que se usaron.</summary>
 public IHtmlContent ListasSugeridas()
 {
  var s=new StringBuilder();
  foreach(var l in usadas){s.Append($"<datalist id=\"dl-{l}\">");foreach(var o in opciones?.Listas.GetValueOrDefault(l)??[])s.Append($"<option value=\"{E(o.Valor)}\"></option>");s.Append("</datalist>");}
  s.Append("<datalist id=\"dl-personas\"></datalist><datalist id=\"dl-proveedores\"></datalist><datalist id=\"dl-equipos\"></datalist>");
  // El codificador de JSON escapa <, > y &, así que el texto no puede cerrar la etiqueta.
  s.Append("<script type=\"application/json\" id=\"hojaDatos\">"+JsonSerializer.Serialize(new{personas=Opciones.Personas,equipos=Opciones.Equipos,proveedores=Opciones.Proveedores})+"</script>");
  return H(s.ToString());
 }
}

/// <summary>Encabezado común de las hojas de Excel: celdas que ocupa cada parte y textos del original.</summary>
public sealed record CabezaHoja(string Titulo,string Codigo,int Logo,int Centro,int Rotulo,int Valor,string Alto="16pt",string Sistema="SISTEMA DE GESTION DE LA CALIDAD",string Clinica="CLÍNICA CARDIOVASCULAR DEL CARIBE S.A.S");
