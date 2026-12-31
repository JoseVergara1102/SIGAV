using System.IO.Compression;
using MailKit;
using MailKit.Net.Imap;
using MailKit.Search;
using MailKit.Security;
using MimeKit;

namespace Sigav.Services.Contabilidad;

public record CuentaBuzon(string Servidor,int Puerto,string Seguridad,string Usuario,string Carpeta,DateOnly LeerDesde,long? UidValidity,long? UltimoUid);
public record ArchivoRadian(int Grupo,string Nombre,string Tipo,byte[] Contenido);
/// <summary>Archivos es null cuando el correo no trae adjuntos de factura: solo se avanza, sin registrarlo.</summary>
public record CorreoRadian(long UidValidity,long Uid,string? MessageId,string? Remitente,string? Asunto,DateTimeOffset Fecha,IReadOnlyList<ArchivoRadian>? Archivos,string? Aviso);
public record LecturaBuzon(int Revisados,int Faltan);
public interface IBuzonRadian
{
 Task Probar(CuentaBuzon cuenta,string clave,CancellationToken ct);
 Task<LecturaBuzon> Leer(CuentaBuzon cuenta,string clave,TimeSpan plazo,Func<CorreoRadian,Task> recibir,CancellationToken ct);
}

/// <summary>Lector IMAP de solo lectura: no marca, mueve, responde ni borra correos.</summary>
public class BuzonImap(ILogger<BuzonImap> logger):IBuzonRadian
{
 private const uint MaximoCorreo=40*1024*1024;private const int Lote=50;
 protected virtual SecureSocketOptions Opcion(string seguridad)=>seguridad switch{"StartTls"=>SecureSocketOptions.StartTls,"SslOnConnect"=>SecureSocketOptions.SslOnConnect,_=>throw new ReglaContabilidadException("Selecciona una conexión segura para el buzón.")};
 private async Task<T> Usar<T>(CuentaBuzon c,string clave,Func<IMailFolder,Task<T>> accion,CancellationToken ct)
 {
  using var imap=new ImapClient{Timeout=30000};
  try
  {
   using(var plazo=CancellationTokenSource.CreateLinkedTokenSource(ct))
   {
    plazo.CancelAfter(TimeSpan.FromSeconds(30));await imap.ConnectAsync(c.Servidor,c.Puerto,Opcion(c.Seguridad),plazo.Token);await imap.AuthenticateAsync(c.Usuario,clave,plazo.Token);
   }
   var carpeta=c.Carpeta.Equals("INBOX",StringComparison.OrdinalIgnoreCase)?imap.Inbox:await imap.GetFolderAsync(c.Carpeta,ct);
   if(carpeta==null)throw new FolderNotFoundException(c.Carpeta);
   await carpeta.OpenAsync(FolderAccess.ReadOnly,ct);var r=await accion(carpeta);
   try{await imap.DisconnectAsync(true,CancellationToken.None);}catch(Exception ex)when(ex is IOException or ProtocolException or OperationCanceledException){}
   return r;
  }
  catch(OperationCanceledException)when(ct.IsCancellationRequested){throw;}
  catch(Exception ex)when(ex is System.Net.Sockets.SocketException or IOException or TimeoutException or OperationCanceledException or AuthenticationException or SslHandshakeException or ProtocolException or CommandException or FolderNotFoundException or ServiceNotAuthenticatedException or ServiceNotConnectedException or NotSupportedException)
  {
   logger.LogWarning(ex,"No se pudo leer el buzón de facturas en {Servidor}:{Puerto}.",c.Servidor,c.Puerto);
   throw new ReglaContabilidadException(ex switch
   {
    AuthenticationException or ServiceNotAuthenticatedException=>"El servidor de correo rechazó el usuario o la contraseña. Gmail exige una contraseña de aplicación; Microsoft 365 no admite contraseña para leer correo por IMAP.",
    SslHandshakeException=>"No se pudo establecer la conexión segura. Revisa el puerto, el tipo de seguridad y el certificado del servidor.",
    FolderNotFoundException=>$"La carpeta «{c.Carpeta}» no existe en el buzón. Para la bandeja de entrada escribe INBOX.",
    CommandException=>"El servidor de correo no aceptó la lectura. Revisa que la cuenta tenga IMAP habilitado y que la carpeta exista.",
    _=>$"No se pudo leer el correo en {c.Servidor} por el puerto {c.Puerto}. Revisa la conexión a internet, el firewall y los datos del servidor."
   });
  }
 }
 public Task Probar(CuentaBuzon cuenta,string clave,CancellationToken ct)=>Usar(cuenta,clave,_=>Task.FromResult(true),ct);
 public Task<LecturaBuzon> Leer(CuentaBuzon cuenta,string clave,TimeSpan plazo,Func<CorreoRadian,Task> recibir,CancellationToken ct)=>Usar(cuenta,clave,async carpeta=>
 {
  var fin=DateTime.UtcNow+plazo;long validez=carpeta.UidValidity;var ultimo=cuenta.UidValidity==validez?cuenta.UltimoUid??0:0;
  // IMAP compara solo fechas; se pide desde el día anterior y luego se descarta con la hora local.
  SearchQuery filtro=SearchQuery.DeliveredAfter(cuenta.LeerDesde.AddDays(-1).ToDateTime(TimeOnly.MinValue));
  if(ultimo>0)filtro=SearchQuery.And(SearchQuery.Uids(new UniqueIdRange(new UniqueId((uint)Math.Min(ultimo+1,uint.MaxValue)),UniqueId.MaxValue)),filtro);
  var ids=(await carpeta.SearchAsync(filtro,ct)).Where(u=>u.Id>ultimo).OrderBy(u=>u.Id).ToList();var hechos=0;
  foreach(var grupo in ids.Chunk(Lote))
  {
   if(DateTime.UtcNow>=fin)break;
   var resumen=(await carpeta.FetchAsync(grupo,MessageSummaryItems.UniqueId|MessageSummaryItems.Envelope|MessageSummaryItems.InternalDate|MessageSummaryItems.Size|MessageSummaryItems.BodyStructure,ct)).ToDictionary(m=>m.UniqueId.Id);
   foreach(var id in grupo)
   {
    if(DateTime.UtcNow>=fin)break;ct.ThrowIfCancellationRequested();
    // Un correo borrado mientras se leía ya no viene en el resumen.
    if(resumen.TryGetValue(id.Id,out var m))
    {
     var fecha=m.InternalDate??m.Envelope?.Date??DateTimeOffset.Now;IReadOnlyList<ArchivoRadian>? archivos=null;string? aviso=null;
     if(DateOnly.FromDateTime(fecha.LocalDateTime)>=cuenta.LeerDesde&&PuedeTraerFactura(m.Body))
     {
      if(m.Size>MaximoCorreo){archivos=[];aviso="El correo pesa más de 40 MB y no se descargó.";}
      else
      {
       try{using var mensaje=await carpeta.GetMessageAsync(id,ct);(archivos,aviso)=ExtractorRadian.Correo(mensaje);if(archivos.Count==0&&aviso==null)archivos=null;}
       catch(MessageNotFoundException){}
       // Un correo ilegible queda señalado y no frena los siguientes.
       catch(Exception ex)when(ex is FormatException or ImapCommandException){logger.LogWarning(ex,"No se pudo descargar el correo {Uid} del buzón de facturas.",id.Id);archivos=[];aviso="No se pudo descargar este correo. Ábrelo en el buzón y carga la factura manualmente.";}
      }
     }
     await recibir(new(validez,id.Id,m.Envelope?.MessageId,m.Envelope?.From?.ToString(),m.Envelope?.Subject,fecha,archivos,aviso));
    }
    hechos++;
   }
  }
  return new LecturaBuzon(hechos,ids.Count-hechos);
 },ct);
 private static bool PuedeTraerFactura(BodyPart? parte)=>parte switch
 {
  null=>true,BodyPartMultipart m=>m.BodyParts.Any(PuedeTraerFactura),BodyPartMessage=>true,
  BodyPartBasic b=>ExtractorRadian.NombreUtil(b.FileName)||b.ContentType.MimeType.ToLowerInvariant() is "application/zip" or "application/x-zip-compressed" or "application/x-zip" or "application/xml" or "text/xml" or "application/octet-stream",_=>false
 };
}

/// <summary>Saca XML y PDF de adjuntos y ZIP. Trabaja en memoria, con límites, y nunca escribe en disco.</summary>
public static class ExtractorRadian
{
 private const int MaximoArchivo=25*1024*1024,MaximoTotal=80*1024*1024,MaximoEntradas=300;
 private sealed class Bolsa{public List<ArchivoRadian> Archivos{get;}=[];public SortedSet<string> Avisos{get;}=[];public int Total,Entradas,Grupos;}
 public static bool NombreUtil(string? n)=>n!=null&&Path.GetExtension(n).ToLowerInvariant() is ".zip" or ".xml" or ".rar" or ".7z";
 public static (List<ArchivoRadian> Archivos,string? Aviso) Correo(MimeMessage mensaje){var b=new Bolsa();Recorrer(mensaje.Body,b,0);return Cerrar(b);}
 public static (List<ArchivoRadian> Archivos,string? Aviso) Cargados(IEnumerable<(string Nombre,byte[] Contenido)> archivos){var b=new Bolsa();foreach(var a in archivos)Agregar(b,0,a.Nombre,a.Contenido,0);return Cerrar(b);}
 private static (List<ArchivoRadian>,string?) Cerrar(Bolsa b)
 {
  // Un PDF sin XML no es una factura electrónica: puede ser cualquier otro documento.
  if(b.Archivos.All(a=>a.Tipo!="xml"))b.Archivos.Clear();
  return(b.Archivos,b.Avisos.Count==0?null:string.Join(" ",b.Avisos));
 }
 private static void Recorrer(MimeEntity? e,Bolsa b,int nivel)
 {
  if(e==null||nivel>8)return;
  switch(e)
  {
   case Multipart m:foreach(var p in m)Recorrer(p,b,nivel+1);break;
   case MessagePart r:Recorrer(r.Message?.Body,b,nivel+1);break;
   case TextPart t when string.IsNullOrEmpty(t.FileName)&&!t.ContentType.IsMimeType("text","xml"):break;
   case MimePart p when p.Content!=null:
    using(var destino=new MemoryStream())
    {
     try{using var origen=p.Content.Open();if(!Copiar(origen,destino,MaximoArchivo)){b.Avisos.Add($"«{Nombre(p.FileName)}» supera 25 MB y no se abrió.");break;}}
     catch(Exception ex)when(ex is FormatException or IOException){b.Avisos.Add($"«{Nombre(p.FileName)}» llegó dañado.");break;}
     Agregar(b,0,p.FileName??"adjunto",destino.ToArray(),0);
    }
    break;
  }
 }
 private static void Agregar(Bolsa b,int grupo,string? nombre,byte[] c,int nivel)
 {
  var n=Nombre(nombre);if(c.Length==0)return;
  if(c.Length>MaximoArchivo){b.Avisos.Add($"«{n}» supera 25 MB y no se abrió.");return;}
  if((b.Total+=c.Length)>MaximoTotal){b.Avisos.Add("Los adjuntos superan el tamaño permitido y no se leyeron completos.");return;}
  if(c.Length>4&&c[0]=='P'&&c[1]=='K'&&c[2]==3&&c[3]==4)
  {
   if(nivel>=2){b.Avisos.Add($"«{n}» tiene demasiados ZIP anidados.");return;}
   Abrir(b,n,c,nivel);return;
  }
  if(c.AsSpan(0,Math.Min(c.Length,1024)).IndexOf("%PDF"u8)>=0){b.Archivos.Add(new(grupo,n,"pdf",c));return;}
  var i=0;if(c.Length>3&&c[0]==0xEF&&c[1]==0xBB&&c[2]==0xBF)i=3;while(i<c.Length&&c[i] is 9 or 10 or 13 or 32)i++;
  var utf16=c.Length>3&&(c[0]==0xFF&&c[1]==0xFE||c[0]==0xFE&&c[1]==0xFF);
  if(i<c.Length&&c[i]=='<'||utf16){if(Path.GetExtension(n).Equals(".xml",StringComparison.OrdinalIgnoreCase)||c.AsSpan(i,Math.Min(c.Length-i,5)).SequenceEqual("<?xml"u8))b.Archivos.Add(new(grupo,n,"xml",i==0?c:c[i..]));return;}
  switch(Path.GetExtension(n).ToLowerInvariant()){case ".rar" or ".7z":b.Avisos.Add($"«{n}» no está en formato ZIP. Pide el archivo en ZIP o carga el XML.");break;case ".xml" or ".zip":b.Avisos.Add($"«{n}» llegó dañado.");break;}
 }
 private static void Abrir(Bolsa b,string nombre,byte[] c,int nivel)
 {
  var grupo=++b.Grupos;
  try
  {
   using var zip=new ZipArchive(new MemoryStream(c,false),ZipArchiveMode.Read);
   foreach(var e in zip.Entries)
   {
    if(e.FullName.EndsWith('/')||e.FullName.StartsWith("__MACOSX",StringComparison.Ordinal))continue;
    if(++b.Entradas>MaximoEntradas){b.Avisos.Add($"«{nombre}» trae demasiados archivos y no se leyó completo.");return;}
    if(Path.GetExtension(e.Name).ToLowerInvariant() is not(".xml" or ".pdf" or ".zip"))continue;
    if(e.IsEncrypted){b.Avisos.Add($"«{nombre}» está protegido con contraseña.");return;}
    // El tamaño declarado puede mentir: se mide lo que realmente se descomprime.
    using var destino=new MemoryStream();using(var origen=e.Open())if(!Copiar(origen,destino,Math.Min(MaximoArchivo,Math.Max(0,MaximoTotal-b.Total)))){b.Avisos.Add($"«{Nombre(e.Name)}» supera el tamaño permitido y no se abrió.");continue;}
    Agregar(b,grupo,e.Name,destino.ToArray(),nivel+1);
   }
  }
  catch(Exception ex)when(ex is InvalidDataException or IOException or NotSupportedException or ArgumentException){b.Avisos.Add($"«{nombre}» no se pudo abrir: el ZIP está dañado o usa un formato no admitido.");}
 }
 private static bool Copiar(Stream origen,Stream destino,int maximo){var buffer=new byte[81920];int n,total=0;while((n=origen.Read(buffer))>0){if((total+=n)>maximo)return false;destino.Write(buffer,0,n);}return true;}
 private static string Nombre(string? n){n=new string((n??"").Replace('\\','/').Split('/')[^1].Where(x=>!char.IsControl(x)).ToArray()).Trim();return n==""?"adjunto":n.Length>180?n[^180..]:n;}
}
