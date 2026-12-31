using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Sigav.Areas.TalentoHumano.Models;
namespace Sigav.Services.TalentoHumano;

/// <summary>Contraseñas que se entregan en un formato: se ven en pantalla y en la impresión, y en la base quedan cifradas.</summary>
public class ClavesFormatos(IDataProtectionProvider proveedor)
{
 public const string Columna="Contraseña",Oculta="••••••••";private const string Marca="cif:";
 private readonly IDataProtector protector=proveedor.CreateProtector("Sigav.Formatos.Contrasena.v1");
 private static bool Lleva(CampoIntegralTh c)=>c.Tipo=="clave"||c.Columnas.Contains(Columna);
 public static bool Lleva(FormatoInstitucionalTh f)=>f.Campos.Any(Lleva);
 public void Cifrar(FormatoInstitucionalTh f,Dictionary<string,string> datos)=>Cambiar(f,datos,v=>Marca+protector.Protect(v));
 public void Abrir(FormatoInstitucionalTh f,Dictionary<string,string> datos)=>Cambiar(f,datos,Leer);
 /// <summary>Para quien solo consulta, para las exportaciones y para las copias.</summary>
 public static void Quitar(FormatoInstitucionalTh f,Dictionary<string,string> datos,string por=Oculta)=>Cambiar(f,datos,_=>por);
 /// <summary>Deja legible la contraseña del registro, o la oculta si la persona no puede editarlo ni imprimirlo.</summary>
 public void Preparar(FormatoInstitucionalTh f,ThGestionIntegral g,bool visible)
 {
  if(!Lleva(f))return;var d=g.Datos;if(visible)Abrir(f,d);else Quitar(f,d);g.DatosJson=JsonSerializer.Serialize(d);
 }
 private string Leer(string v)
 {
  if(!v.StartsWith(Marca,StringComparison.Ordinal))return v;
  try{return protector.Unprotect(v[Marca.Length..]);}catch(CryptographicException){return "NO DISPONIBLE";}
 }
 private static void Cambiar(FormatoInstitucionalTh f,Dictionary<string,string> datos,Func<string,string> cambio)
 {
  foreach(var c in f.Campos.Where(Lleva))
  {
   if(datos.GetValueOrDefault(c.Clave) is not {Length:>0} v)continue;
   if(c.Tipo=="clave"){datos[c.Clave]=cambio(v);continue;}
   var i=Array.IndexOf(c.Columnas,Columna);var filas=c.Filas(v);foreach(var x in filas)if(x.Length>i&&x[i].Length>0)x[i]=cambio(x[i]);
   datos[c.Clave]=string.Join('\n',filas.Select(x=>string.Join(" | ",x)));
  }
 }
}
