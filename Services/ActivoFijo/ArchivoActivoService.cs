using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Services.TalentoHumano;
namespace Sigav.Services.ActivoFijo;
public class ArchivoActivoService(IWebHostEnvironment env,IConfiguration configuracion)
{
 public string Raiz=>Path.GetFullPath(configuracion["ActivoFijo:RutaDocumentos"]??Path.Combine(env.ContentRootPath,"App_Data","ActivoFijo"));
 private static readonly Dictionary<string,string> Tipos=new(){[".pdf"]="application/pdf",[".png"]="image/png",[".jpg"]="image/jpeg",[".jpeg"]="image/jpeg",[".docx"]="application/vnd.openxmlformats-officedocument.wordprocessingml.document"};
 public async Task<AfAdjunto> Guardar(IFormFile archivo,int equipoId,CategoriaAdjuntoAf categoria,int usuarioId)
 {
  var extension=Path.GetExtension(archivo.FileName).ToLowerInvariant();if(!Tipos.ContainsKey(extension)||!Enum.IsDefined(categoria))throw new ReglaThException("Carga PDF, PNG, JPG o DOCX y selecciona una categoría válida.");
  if(categoria==CategoriaAdjuntoAf.Fotografia&&extension is not ".png" and not ".jpg" and not ".jpeg")throw new ReglaThException("La fotografía debe ser PNG o JPG.");
  var bytes=await ArchivoThService.LeerLimitado(archivo,10*1024*1024);
  if(extension==".pdf"&&(bytes.Length<5||System.Text.Encoding.ASCII.GetString(bytes,0,5)!="%PDF-"))throw new ReglaThException("El archivo no es un PDF válido.");
  if(extension is ".png" or ".jpg" or ".jpeg")ArchivoThService.ValidarImagen(bytes,extension);
  if(extension==".docx")using(var zip=ArchivoThService.AbrirExcel(bytes,true)){if(zip.GetEntry("word/document.xml")==null)throw new ReglaThException("El archivo no es un documento DOCX válido.");}
  var clave=Guid.NewGuid().ToString("N")+extension;Directory.CreateDirectory(Raiz);await File.WriteAllBytesAsync(Path.Combine(Raiz,clave),bytes);
  var nombre=Path.GetFileName(archivo.FileName.Replace('\\','/'));nombre=new string(nombre.Where(c=>!char.IsControl(c)).ToArray());if(nombre.Length>180)nombre=nombre[..180];
  return new(){EquipoId=equipoId,Categoria=categoria,Nombre=nombre,Clave=clave,TipoContenido=Tipos[extension],Sha256=Convert.ToHexString(SHA256.HashData(bytes)),Longitud=bytes.Length,UsuarioId=usuarioId,Fecha=ActivoFijoService.Ahora};
 }
 public string Ruta(AfAdjunto a){if(!Regex.IsMatch(a.Clave,@"^[a-f0-9]{32}\.(pdf|png|jpe?g|docx)$"))throw new ReglaThException("Archivo no disponible.");var ruta=Path.Combine(Raiz,a.Clave);if(!File.Exists(ruta))throw new ReglaThException("No se encontró el documento almacenado.");return ruta;}
 public void Descartar(AfAdjunto a){var ruta=Path.Combine(Raiz,a.Clave);if(Regex.IsMatch(a.Clave,@"^[a-f0-9]{32}\.[a-z]+$")&&File.Exists(ruta))File.Delete(ruta);}
 public async Task<string?> Foto(AfAdjunto? a)=>a==null?null:"data:"+a.TipoContenido+";base64,"+Convert.ToBase64String(await File.ReadAllBytesAsync(Ruta(a)));
}
