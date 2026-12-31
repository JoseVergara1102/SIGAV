using System.Data;
using System.Globalization;
using Sigav.Models.Navegacion;
namespace Sigav.Services.TalentoHumano;

public sealed record OpcionFormato(string Valor,string Texto);
public sealed record FirmanteFormato(string Nombre,string Rol,string Telefono,string Documento="");
/// <summary>Lo que se elige al diligenciar un formato de Sistemas. Las filas llevan los nombres que usan <c>Rellena</c> y <c>RellenaEquipo</c>.</summary>
public sealed class DatosFormatos
{
 public Dictionary<string,OpcionFormato[]> Listas{get;init;}=[];public HashSet<string> Editables{get;init;}=[];
 public List<Dictionary<string,string>> Personas{get;init;}=[];public List<Dictionary<string,string>> Equipos{get;init;}=[];public List<Dictionary<string,string>> Proveedores{get;init;}=[];
 public bool PuedeAgregar{get;init;}public FirmanteFormato? Firmante{get;init;}
}
public class FormatosSistemasService(ProcesosSp sp,NavegacionService nav)
{
 public const string Modulo="af.sistemas.formatos";
 private static Microsoft.Data.SqlClient.SqlParameter De(string modulo)=>ProcesosSp.P("@Modulo",SqlDbType.NVarChar,modulo,80);
 public async Task<DatosFormatos> Datos(AccionPermiso accion,string modulo=Modulo)
 {
  var ds=await sp.Ejecutar("usp_Af_FormatoDatos",ProcesosSp.P("@Accion",SqlDbType.NVarChar,accion.ToString(),20),De(modulo));
  var listas=ds.Tables[0].Rows.Cast<DataRow>().ToLookup(r=>(string)r["Lista"]);
  return new(){Listas=listas.ToDictionary(g=>g.Key,g=>g.Select(r=>new OpcionFormato((string)r["Valor"],(string)r["Texto"])).ToArray()),
   Editables=(await sp.Ejecutar("usp_Af_FormatoOpciones",De(modulo))).Tables[0].Rows.Cast<DataRow>().Select(r=>(string)r["Codigo"]).ToHashSet(),
   Personas=ds.Tables[1].Rows.Cast<DataRow>().Select(Fila).ToList(),Equipos=ds.Tables[2].Rows.Cast<DataRow>().Select(Equipo).ToList(),Proveedores=ds.Tables[3].Rows.Cast<DataRow>().Select(Fila).ToList(),PuedeAgregar=await nav.PuedeAsync(modulo,AccionPermiso.Editar),Firmante=await Firmante(sp,modulo)};
 }
 /// <summary>El usuario de la sesión y su rol, tal como firman los formatos que genera.</summary>
 public static async Task<FirmanteFormato> Firmante(ProcesosSp sp,string modulo=Modulo)
 {
  var f=(await sp.Ejecutar("usp_Af_FormatoFirmante",De(modulo))).Tables[0].Rows.Cast<DataRow>().Select(Fila).FirstOrDefault()??throw new ReglaThException("No se encontró tu usuario para firmar el formato.");
  return new(f["nombre"],f["rol"],f.GetValueOrDefault("telefono")??"",f.GetValueOrDefault("documento")??"");
 }
 /// <summary>Pone la firma: en un registro nuevo, la del usuario de la sesión; al corregir uno existente se conserva la de quien lo generó.</summary>
 public static void Firmar(FormatoInstitucionalTh f,Dictionary<string,string> datos,FirmanteFormato sesion,IReadOnlyDictionary<string,string>? guardados=null)
 {
  if(f.Firma(datos) is not {} k)return;
  var nombre=sesion.Nombre;var rol=sesion.Rol;var documento=sesion.Documento;
  if(guardados!=null&&f.Firma(guardados) is {} g&&guardados.GetValueOrDefault(g.Nombre) is {Length:>0} previo){nombre=previo;rol=guardados.GetValueOrDefault(g.Rol)??"";documento=guardados.GetValueOrDefault(g.Documento)??"";}
  datos[k.Nombre]=nombre;if(f.Campos.Any(c=>c.Clave==k.Rol))datos[k.Rol]=rol;if(documento.Length>0&&f.Campos.Any(c=>c.Clave==k.Documento))datos[k.Documento]=documento;
 }
 public Task<DataSet> Opciones(string? lista,string modulo=Modulo)=>sp.Ejecutar("usp_Af_FormatoOpciones",De(modulo),ProcesosSp.P("@Lista",SqlDbType.NVarChar,lista,30));
 public async Task<string> Guardar(int id,string? lista,string? valor,bool activa,string? version,string modulo=Modulo)
 {
  if(valor?.Length>200)throw new ReglaThException("La opción admite hasta 200 caracteres.");
  var ds=await sp.Guardar("usp_Af_FormatoOpcionGuardar",ProcesosSp.P("@Id",SqlDbType.Int,id),ProcesosSp.P("@Lista",SqlDbType.NVarChar,lista,30),ProcesosSp.P("@Valor",SqlDbType.NVarChar,valor,200),ProcesosSp.P("@Activa",SqlDbType.Bit,activa),ProcesosSp.P("@Version",SqlDbType.Binary,ProcesosSp.Version(version),8),De(modulo));
  return (string)ds.Tables[0].Rows[0]["Valor"];
 }
 /// <summary>Lista de la que sale cada evaluación de desempeño: «equipo ; orden ; simulador ; serie ; unidad ; referencia ; precisión ; mínimo ; máximo».</summary>
 public const string ListaDesempeno="parametros-desempeno";
 public static string[][] ParametrosDesempeno(DatosFormatos d)=>d.Listas.GetValueOrDefault(ListaDesempeno)?.Select(o=>o.Valor.Split(';').Select(x=>x.Trim()).ToArray()).Where(p=>p.Length==9).OrderBy(p=>p[0],StringComparer.Ordinal).ThenBy(p=>p[1],StringComparer.Ordinal).ToArray()??[];
 /// <summary>Datos con los que se abre un formato nuevo: valores fijos, fecha de hoy y la persona de la sesión con su cargo.</summary>
 public static Dictionary<string,string> Iniciales(FormatoInstitucionalTh f,DatosFormatos d)
 {
  var datos=new Dictionary<string,string>(f.Iniciales);
  foreach(var c in f.Campos.Where(c=>c.Hoy))datos[c.Clave]=RelojTh.Hoy.ToString("yyyy-MM-dd");
  if(d.Firmante!=null&&f.Firma(datos) is {} k&&f.Campos.Any(c=>c.Clave==k.Telefono))datos[k.Telefono]=d.Firmante.Telefono;
  if(f.Campos.Any(c=>c.Clave=="anio"))datos["anio"]=RelojTh.Hoy.Year.ToString(CultureInfo.InvariantCulture);
  return datos;
 }
 private static Dictionary<string,string> Fila(DataRow r)
 {
  var d=new Dictionary<string,string>();
  foreach(DataColumn c in r.Table.Columns)if(r[c] is not DBNull){var v=r[c] switch{bool b=>b?"1":"0",DateTime f=>f.ToString("dd/MM/yyyy",CultureInfo.InvariantCulture),var o=>string.Join(' ',Convert.ToString(o,CultureInfo.InvariantCulture)!.Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries))};if(v.Length>0)d[char.ToLowerInvariant(c.ColumnName[0])+c.ColumnName[1..]]=v;}
  return d;
 }
 private static Dictionary<string,string> Equipo(DataRow r)
 {
  var d=Fila(r);string V(string k)=>d.GetValueOrDefault(k)??"";
  if(d.ContainsKey("ram"))d["ram"]+=" GB";if(d.ContainsKey("disco"))d["disco"]+=" GB";
  // Hay modelos registrados con la marca incluida («HP 280 G3»): no se repite.
  d["marcaModelo"]=V("modelo").StartsWith(V("marca"),StringComparison.OrdinalIgnoreCase)?V("modelo"):(V("marca")+" "+V("modelo")).Trim();d["componentes"]=(V("tipo")+" "+d["marcaModelo"]).ToUpperInvariant().Trim();
  d["serieModelo"]=string.Join("\n",new[]{V("serie").Length>0?"SERIE "+V("serie"):"",V("modelo").Length>0?"MODELO "+V("modelo"):""}.Where(x=>x.Length>0));
  if(d.ContainsKey("fechaCompra"))d["adquisicion"]=V("fechaCompra")+(V("vidaUtilMeses") is {Length:>0} and not "0"?" · "+V("vidaUtilMeses")+" MESES":"");
  if(d.ContainsKey("licenciaWindows"))d["licenciaSo"]=V("licenciaWindows")=="1"?"CON LICENCIA":"NO LICENCIA";
  return d;
 }
}
