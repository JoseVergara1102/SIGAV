using System.Security.Cryptography;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.Calidad.Models;
using Sigav.Models.Navegacion;
using Sigav.Security;
namespace Sigav.Areas.Calidad.Controllers;

public abstract partial class GestionCalidadController
{
    [HttpGet]
    public async Task<IActionResult> VersionAnterior(int id,int revisionId)
    {
        if(!await Consulta.AsNoTracking().AnyAsync(x=>x.Id==id))return NotFound();
        var revision=await db.CalRevisiones.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==revisionId&&x.RegistroId==id);if(revision==null)return NotFound();
        var r=System.Text.Json.JsonSerializer.Deserialize<CalRegistro>(revision.DatosJson);if(r==null)return NotFound();
        r.CargarCampos();
        return View(Carpeta+"Revision.cshtml",new CalRevisionVista(r,revision.Fecha,revision.Usuario));
    }
    [HttpPost,Permiso(AccionPermiso.Editar)]
    public async Task<IActionResult> Compromiso(int id,string descripcion,string responsable,DateTime vencimiento,byte[] version)
    {
        if(string.IsNullOrWhiteSpace(descripcion)||descripcion.Length>250||string.IsNullOrWhiteSpace(responsable)||responsable.Length>120||vencimiento==default)return BadRequest("Completa la actividad, el responsable y la fecha límite.");
        var r=await Consulta.SingleOrDefaultAsync(x=>x.Id==id);if(r==null)return NotFound();
        if(!PuedeModificar(r,version))return BadRequest("Registro finalizado o versión inválida.");
        if(vencimiento.Date<r.Fecha.Date)return BadRequest("La fecha del compromiso no puede ser anterior al registro.");
        Tocar(r,version);
        db.CalCompromisos.Add(new CalCompromiso{RegistroId=id,Descripcion=descripcion.Trim(),Responsable=responsable.Trim(),Vencimiento=vencimiento.Date});
        Anotar(r,"Compromiso asignado: "+descripcion.Trim()+". Responsable: "+responsable.Trim()+". Fecha: "+vencimiento.ToString("dd/MM/yyyy"));
        return await GuardarActividad(id);
    }
    [HttpPost,Permiso(AccionPermiso.Editar)]
    public async Task<IActionResult> CompletarCompromiso(int id,int compromisoId,string resultado,byte[] version,byte[] compromisoVersion)
    {
        if(string.IsNullOrWhiteSpace(resultado)||resultado.Length>2000)return BadRequest("Documenta el resultado de la actividad (hasta 2000 caracteres).");
        var r=await Consulta.SingleOrDefaultAsync(x=>x.Id==id);if(r==null)return NotFound();
        if(!PuedeModificar(r,version))return BadRequest("Registro finalizado o versión inválida.");
        var c=await db.CalCompromisos.SingleOrDefaultAsync(x=>x.Id==compromisoId&&x.RegistroId==id);if(c==null)return NotFound();
        if(c.Completado||compromisoVersion==null||compromisoVersion.Length!=8)return BadRequest("Compromiso finalizado o versión inválida.");
        Tocar(r,version);db.Entry(c).Property(x=>x.Version).OriginalValue=compromisoVersion;
        c.Completado=true;c.Resultado=resultado.Trim();c.CompletadoEn=DateTimeOffset.UtcNow;
        Anotar(r,"Compromiso completado: "+c.Descripcion+". Resultado: "+c.Resultado);
        return await GuardarActividad(id);
    }
    [HttpPost,Permiso(AccionPermiso.Editar),RequestSizeLimit(22*1024*1024),RequestFormLimits(MultipartBodyLengthLimit=22*1024*1024)]
    public async Task<IActionResult> Adjuntar(int id,IFormFile archivo,byte[] version)
    {
        var r=await Consulta.SingleOrDefaultAsync(x=>x.Id==id);if(r==null)return NotFound();
        if(!PuedeModificar(r,version))return BadRequest("Registro finalizado o versión inválida.");
        var config=await db.CalConfiguraciones.AsNoTracking().SingleAsync();
        if(archivo==null||archivo.Length==0||archivo.Length>config.MaxArchivoMb*1024L*1024)return BadRequest("Selecciona un archivo dentro del tamaño permitido: "+config.MaxArchivoMb+" MB.");
        var ext=Path.GetExtension(archivo.FileName).ToLowerInvariant();
        if(ext is not ".pdf" and not ".png" and not ".jpg" and not ".jpeg")return BadRequest("Se permiten archivos PDF, PNG y JPEG.");
        var existentes=db.CalEvidencias.Where(x=>x.RegistroId==id);
        if(await existentes.CountAsync()>=50||(await existentes.SumAsync(x=>(long?)x.Bytes)??0)+archivo.Length>100*1024L*1024)return BadRequest("El registro alcanzó el límite de 50 evidencias o 100 MB.");
        await using var memoria=new MemoryStream();await archivo.CopyToAsync(memoria,HttpContext.RequestAborted);var datos=memoria.ToArray();
        var valido=ext switch {".pdf"=>datos.AsSpan().StartsWith("%PDF-"u8),".png"=>datos.AsSpan().StartsWith(new byte[]{137,80,78,71,13,10,26,10}),_=>datos.Length>3&&datos[0]==255&&datos[1]==216&&datos[2]==255};
        if(!valido)return BadRequest("El contenido del archivo no coincide con su extensión.");
        var nombre=Path.GetFileName(archivo.FileName);nombre=new string(nombre.Where(c=>!char.IsControl(c)).Take(180).ToArray());
        var evidencia=new CalEvidencia{RegistroId=id,Nombre=nombre,Clave=Guid.NewGuid().ToString("N")+ext,Bytes=datos.LongLength,Sha256=Convert.ToHexString(SHA256.HashData(datos)),Usuario=User.Identity!.Name??"Usuario"};
        var carpeta=CarpetaEvidencias();Directory.CreateDirectory(carpeta);var ruta=Path.Combine(carpeta,evidencia.Clave);
        await System.IO.File.WriteAllBytesAsync(ruta,datos,HttpContext.RequestAborted);
        try
        {
            Tocar(r,version);db.CalEvidencias.Add(evidencia);Anotar(r,"Evidencia adjunta: "+nombre+". SHA-256: "+evidencia.Sha256);
            await db.SaveChangesAsync();
        }
        catch(DbUpdateConcurrencyException){System.IO.File.Delete(ruta);return Conflict("El registro cambió. Recarga la página y vuelve a adjuntar.");}
        catch{System.IO.File.Delete(ruta);throw;}
        TempData["Mensaje"]="Evidencia adjunta correctamente.";return RedirectToAction(nameof(Detalle),new{id});
    }
    [HttpGet]
    public async Task<IActionResult> DescargarEvidencia(int id,int evidenciaId,bool ver=false)
    {
        if(!await Consulta.AsNoTracking().AnyAsync(x=>x.Id==id))return NotFound();
        var e=await db.CalEvidencias.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==evidenciaId&&x.RegistroId==id);if(e==null)return NotFound();
        if(!System.Text.RegularExpressions.Regex.IsMatch(e.Clave,@"\A[a-f0-9]{32}\.(pdf|png|jpe?g)\z"))return NotFound();
        var ruta=Path.Combine(CarpetaEvidencias(),e.Clave);if(!System.IO.File.Exists(ruta))return NotFound();
        Response.Headers["X-Content-Type-Options"]="nosniff";Response.Headers.CacheControl="no-store";
        if(ver)return PhysicalFile(ruta,Path.GetExtension(e.Clave) switch{".pdf"=>"application/pdf",".png"=>"image/png",_=>"image/jpeg"});
        return PhysicalFile(ruta,"application/octet-stream",e.Nombre);
    }
    protected string CarpetaEvidencias()=>Path.Combine(HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().ContentRootPath,"App_Data","Calidad","Evidencias");
    private static bool PuedeModificar(CalRegistro r,byte[] version)=>r.Estado is not "Cerrado" and not "Anulado"&&version is {Length:8};
    private void Tocar(CalRegistro r,byte[] version){db.Entry(r).Property(x=>x.Version).OriginalValue=version;r.Actualizado=DateTimeOffset.UtcNow;}
    private void Anotar(CalRegistro r,string nota)=>db.CalSeguimientos.Add(new CalSeguimiento{RegistroId=r.Id,Nota=nota,Estado=r.Estado,Usuario=User.Identity!.Name??"Usuario"});
    private async Task<IActionResult> GuardarActividad(int id)
    {
        try{await db.SaveChangesAsync();}catch(DbUpdateConcurrencyException){return Conflict("Otro usuario modificó el registro. Recarga la página.");}
        TempData["Mensaje"]="Compromiso actualizado correctamente.";return RedirectToAction(nameof(Detalle),new{id});
    }
}
