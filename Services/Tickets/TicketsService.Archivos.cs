using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.Tickets.Models;
namespace Sigav.Services.Tickets;
public partial class TicketsService
{
    private string Carpeta=>Path.Combine(env.ContentRootPath,"App_Data","Tickets","Adjuntos");
    private async Task<List<TkAdjunto>> PrepararArchivos(TkTicket t,List<IFormFile> archivos,bool interno,SistemaParametros config)
    {
        if(archivos.Count>5)throw new TicketException(400,"Puedes cargar hasta cinco archivos por envío.");
        var preparados=new List<TkAdjunto>();
        try
        {
            foreach(var archivo in archivos)
            {
                if(archivo.Length<1||archivo.Length>config.MaxArchivoMb*1024L*1024)throw new TicketException(400,"Cada archivo debe tener contenido y no superar "+config.MaxArchivoMb+" MB.");
                var extension=Path.GetExtension(archivo.FileName).ToLowerInvariant();
                if(extension is not ".png" and not ".jpg" and not ".jpeg" and not ".pdf")throw new TicketException(400,"Solo se permiten imágenes PNG/JPEG y documentos PDF.");
                await using var memoria=new MemoryStream();await archivo.CopyToAsync(memoria);var datos=memoria.ToArray();
                var firma=extension switch{".png"=>datos.AsSpan().StartsWith(new byte[]{137,80,78,71,13,10,26,10}),".pdf"=>datos.AsSpan().StartsWith("%PDF-"u8),_=>datos.Length>3&&datos[0]==255&&datos[1]==216&&datos[2]==255};
                if(!firma)throw new TicketException(400,"El contenido del archivo no coincide con su extensión.");
                var nombre=new string(Path.GetFileName(archivo.FileName).Where(c=>!char.IsControl(c)).Take(180).ToArray());
                var adjunto=new TkAdjunto{Ticket=t,AutorId=UsuarioId,Nombre=nombre,Clave=Guid.NewGuid().ToString("N")+extension,Tipo=extension==".png"?"image/png":extension==".pdf"?"application/pdf":"image/jpeg",Bytes=datos.LongLength,Sha256=Convert.ToHexString(SHA256.HashData(datos)),Interno=interno};
                Directory.CreateDirectory(Carpeta);preparados.Add(adjunto);await File.WriteAllBytesAsync(Path.Combine(Carpeta,adjunto.Clave),datos);
            }
            return preparados;
        }
        catch{BorrarPreparados(preparados);throw;}
    }
    private void BorrarPreparados(IEnumerable<TkAdjunto> archivos){foreach(var archivo in archivos){var path=Path.Combine(Carpeta,archivo.Clave);if(File.Exists(path))File.Delete(path);}}
    public async Task Adjuntar(int id,List<IFormFile> archivos,bool interno,byte[] version)
    {
        var t=await Obtener(id,true);if(!await Responde(t)||interno&&(!await Gestiona(t)||!await VerInternos(t)))throw new TicketException(403,"No puedes adjuntar evidencias de este tipo.");Abierto(t);Version(t,version);
        if(archivos.Count==0)throw new TicketException(400,"Selecciona al menos un archivo.");
        var config=await db.ParametrosSistema.AsNoTracking().SingleAsync();
        if(await db.TkAdjuntos.CountAsync(x=>x.TicketId==id)+archivos.Count>config.MaxAdjuntosTicket)throw new TicketException(400,"Se alcanzó el límite de adjuntos del caso.");
        if((await db.TkAdjuntos.Where(x=>x.TicketId==id).SumAsync(x=>(long?)x.Bytes)??0)+archivos.Sum(x=>x.Length)>200*1024L*1024)throw new TicketException(400,"El caso alcanzó el límite de 200 MB de evidencias.");
        var preparados=await PrepararArchivos(t,archivos,interno,config);
        try{db.TkAdjuntos.AddRange(preparados);Evento(t,interno?"Evidencias internas agregadas.":"Evidencias agregadas.");await Guardar();}catch{BorrarPreparados(preparados);throw;}
    }
    public async Task<(TkAdjunto Adjunto,string Ruta)> Archivo(int ticketId,int adjuntoId)
    {
        var t=await Obtener(ticketId);var interno=await VerInternos(t);
        var a=await db.TkAdjuntos.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==adjuntoId&&x.TicketId==ticketId&&(!x.Interno||interno))??throw new TicketException(404,"Archivo no encontrado.");
        if(!System.Text.RegularExpressions.Regex.IsMatch(a.Clave,@"\A[a-f0-9]{32}\.(png|jpe?g|pdf)\z"))throw new TicketException(404,"Archivo no encontrado.");
        var ruta=Path.Combine(Carpeta,a.Clave);if(!File.Exists(ruta))throw new TicketException(404,"El archivo no está disponible.");return(a,ruta);
    }
}
