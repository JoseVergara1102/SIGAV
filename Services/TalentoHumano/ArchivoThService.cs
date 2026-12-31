using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using Sigav.Areas.TalentoHumano.Models;
namespace Sigav.Services.TalentoHumano;
public class ReglaThException(string mensaje) : Exception(mensaje);
public class ArchivoThService(IWebHostEnvironment env,IConfiguration config)
{
 public const long Maximo=10*1024*1024;
 public string Raiz=>Path.GetFullPath(config["TalentoHumano:RutaDocumentos"]??Path.Combine(env.ContentRootPath,"App_Data","TalentoHumano"));
 public static readonly Dictionary<string,string> Tipos=new(StringComparer.OrdinalIgnoreCase){[".pdf"]="application/pdf",[".png"]="image/png",[".jpg"]="image/jpeg",[".jpeg"]="image/jpeg",[".docx"]="application/vnd.openxmlformats-officedocument.wordprocessingml.document",[".xlsx"]="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"};
 public static async Task<byte[]> LeerLimitado(IFormFile archivo,long maximo)
 {
  if(archivo.Length<=0||archivo.Length>maximo)throw new ReglaThException($"Selecciona un archivo de hasta {maximo/1024/1024} MB.");
  await using var entrada=archivo.OpenReadStream();using var salida=new MemoryStream();var buffer=new byte[81920];int n;
  while((n=await entrada.ReadAsync(buffer))>0){if(salida.Length+n>maximo)throw new ReglaThException("El archivo supera el tamaño permitido.");await salida.WriteAsync(buffer.AsMemory(0,n));}
  return salida.ToArray();
 }
 public static void ValidarImagen(byte[] bytes,string extension)
 {
  var png=bytes.Length>24&&bytes.AsSpan(0,8).SequenceEqual(new byte[]{137,80,78,71,13,10,26,10});
  var jpg=bytes.Length>4&&bytes[0]==255&&bytes[1]==216&&bytes[2]==255&&bytes[^2]==255&&bytes[^1]==217;
  if((extension==".png"&&!png)||((extension==".jpg"||extension==".jpeg")&&!jpg))throw new ReglaThException("El contenido no corresponde a una imagen PNG o JPG válida.");
  if(png){var width=System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(16,4));var height=System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(20,4));if(width<=0||height<=0||width>6000||height>6000)throw new ReglaThException("El logo debe tener dimensiones entre 1 y 6000 píxeles.");}
 }
 public static ZipArchive AbrirExcel(byte[] bytes,bool permitirHipervinculos=false,bool soloLectura=false)
 {
  ZipArchive zip;try{zip=new ZipArchive(new MemoryStream(bytes),ZipArchiveMode.Read);}catch(InvalidDataException){throw new ReglaThException("No se reconoce el archivo XLSX.");}
  try{
   if(zip.Entries.Count>200||zip.Entries.Any(e=>e.Length>10*1024*1024||e.FullName.Contains("..")||e.FullName.Contains("\\")||!soloLectura&&(e.FullName.EndsWith(".bin",StringComparison.OrdinalIgnoreCase)||e.FullName.Contains("/embeddings/",StringComparison.OrdinalIgnoreCase)||e.FullName.Contains("externalLinks",StringComparison.OrdinalIgnoreCase)))||zip.Entries.Sum(e=>e.Length)>40*1024*1024)throw new ReglaThException("El archivo contiene elementos no permitidos o supera los límites de lectura.");
   if(zip.GetEntry("[Content_Types].xml")==null)throw new ReglaThException("El archivo no tiene estructura Office Open XML.");
   // Solo lectura: el archivo no se guarda y esas partes (impresora, vínculos) nunca se abren.
   if(!soloLectura)foreach(var rel in zip.Entries.Where(e=>e.FullName.EndsWith(".rels")))
    foreach(var e in XmlSeguro(rel).Descendants().Where(e=>(string?)e.Attribute("TargetMode")=="External"))
    {
     var hipervinculo=permitirHipervinculos&&((string?)e.Attribute("Type"))?.EndsWith("/hyperlink",StringComparison.Ordinal)==true&&Uri.TryCreate((string?)e.Attribute("Target"),UriKind.Absolute,out var destino)&&destino.Scheme is "https" or "http" or "mailto";
     if(!hipervinculo)throw new ReglaThException("La carga no admite referencias externas de este tipo.");
    }
   return zip;
  }catch{zip.Dispose();throw;}
 }
 public static XDocument XmlSeguro(ZipArchiveEntry entry)
 {
  try{using var stream=entry.Open();using var reader=XmlReader.Create(stream,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=10*1024*1024});return XDocument.Load(reader);}catch(XmlException){throw new ReglaThException("El archivo Office contiene XML inválido o elementos no permitidos.");}
 }
 public async Task<ThDocumento> Guardar(IFormFile archivo,string titulo,string categoria,int usuarioId,int? empleadoId,int? candidatoId)
 {
  var extension=Path.GetExtension(Path.GetFileName(archivo.FileName)).ToLowerInvariant();
  if(!Tipos.ContainsKey(extension))throw new ReglaThException("Se admiten PDF, PNG, JPG, DOCX y XLSX.");
  var bytes=await LeerLimitado(archivo,Maximo);
  if(extension==".pdf"&&(bytes.Length<5||System.Text.Encoding.ASCII.GetString(bytes,0,5)!="%PDF-"))throw new ReglaThException("El archivo no es un PDF válido.");
  if(extension is ".png" or ".jpg" or ".jpeg")ValidarImagen(bytes,extension);
  if(extension is ".docx" or ".xlsx")using(var zip=AbrirExcel(bytes,true)){if(zip.GetEntry(extension==".docx"?"word/document.xml":"xl/workbook.xml")==null)throw new ReglaThException("El contenido no corresponde al tipo de documento.");}
  var key=Guid.NewGuid().ToString("N")+extension;Directory.CreateDirectory(Raiz);await File.WriteAllBytesAsync(Path.Combine(Raiz,key),bytes);
  var nombre=Path.GetFileName(archivo.FileName.Replace('\\','/'));nombre=new string(nombre.Where(c=>!char.IsControl(c)).ToArray());if(nombre.Length>180)nombre=nombre[..180];
  return new ThDocumento{EmpleadoId=empleadoId,CandidatoId=candidatoId,Titulo=titulo.Trim(),Categoria=categoria,NombreOriginal=nombre,ClaveArchivo=key,
   TipoContenido=Tipos[extension],Longitud=bytes.Length,Sha256=Convert.ToHexString(SHA256.HashData(bytes)),SubidoPorId=usuarioId,Fecha=RelojTh.Ahora};
 }
 public string Ruta(ThDocumento documento)
 {
  if(!Regex.IsMatch(documento.ClaveArchivo,@"^[a-f0-9]{32}\.(pdf|png|jpe?g|docx|xlsx)$"))throw new ReglaThException("El documento no está disponible.");
  var path=Path.Combine(Raiz,documento.ClaveArchivo);if(!File.Exists(path))throw new ReglaThException("No se encontró el archivo. Contacta a Talento Humano.");return path;
 }
 public void Descartar(ThDocumento documento){var path=Path.Combine(Raiz,documento.ClaveArchivo);if(Regex.IsMatch(documento.ClaveArchivo,@"^[a-f0-9]{32}\.[a-z0-9]+$")&&File.Exists(path))File.Delete(path);}
 public async Task<string> GuardarLogo(IFormFile archivo)
 {
  var ext=Path.GetExtension(archivo.FileName).ToLowerInvariant();if(ext is not ".png" and not ".jpg" and not ".jpeg")throw new ReglaThException("El logo debe estar en PNG o JPG.");
  var bytes=await LeerLimitado(archivo,2*1024*1024);ValidarImagen(bytes,ext);
  var folder=Path.Combine(env.WebRootPath??Path.Combine(env.ContentRootPath,"wwwroot"),"images");Directory.CreateDirectory(folder);var name="institucion-"+Guid.NewGuid().ToString("N")+ext;await File.WriteAllBytesAsync(Path.Combine(folder,name),bytes);return "/images/"+name;
 }
 public async Task<(byte[] Bytes,string Extension)?> Logo(string? ruta)
 {
  if(string.IsNullOrWhiteSpace(ruta))return null;
  if(!Regex.IsMatch(ruta,@"^/(images|img/formatos)/[A-Za-z0-9/_.-]+\.(svg|png|jpe?g)$",RegexOptions.IgnoreCase)||ruta.Contains(".."))throw new ReglaThException("Para los formatos, configura un logo local SVG, PNG o JPG.");
  var path=Path.Combine(env.WebRootPath??Path.Combine(env.ContentRootPath,"wwwroot"),ruta.TrimStart('/').Replace('/',Path.DirectorySeparatorChar));
  if(!File.Exists(path))throw new ReglaThException("El logo institucional no existe. Revisa Información institucional.");
  var info=new FileInfo(path);if(info.Length>2*1024*1024)throw new ReglaThException("El logo supera los 2 MB.");return(await File.ReadAllBytesAsync(path),Path.GetExtension(path).ToLowerInvariant());
 }
}
