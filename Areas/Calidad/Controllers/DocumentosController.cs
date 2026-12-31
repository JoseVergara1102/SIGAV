using System.Data;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.Calidad.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services;
using Sigav.Services.Calidad;
using Sigav.Services.TalentoHumano;
namespace Sigav.Areas.Calidad.Controllers;

/// <summary>Gestión documental: leer, aprobar y sacar una nueva versión. Las reglas están en Database/GestionDocumentalCalidad.sql.</summary>
[Modulo("cal.documentos")]
public class DocumentosController(SigavSeguridadContext db,ProcesosSp sp,NavegacionService nav):GestionCalidadController(db,"documentos")
{
    private readonly SigavSeguridadContext datos=db;
    private IQueryable<CalRegistro> Documentos=>datos.CalRegistros.AsNoTracking().Where(r=>r.Tipo=="documentos");
    private IQueryable<int> Leidos=>LecturaDocumentos.Leidos(datos,nav.UsuarioId);
    protected override async Task<IQueryable<CalRegistro>> Preparar(IQueryable<CalRegistro> q)
    {
        var leidos=Leidos;var lectura=Request.Query["lectura"].ToString();
        ViewBag.Lectura=lectura is "pendientes" or "leidos" or "aprobar"?lectura:"";
        ViewBag.PorLeer=await Documentos.CountAsync(r=>r.Estado=="En revisión"&&!leidos.Contains(r.Id));
        ViewBag.PorAprobar=await Documentos.CountAsync(r=>r.Estado!="Cerrado"&&r.Estado!="Anulado");
        ViewBag.Aprobados=await Documentos.CountAsync(r=>r.Estado=="Cerrado");
        ViewBag.Leidos=(await leidos.ToListAsync()).ToHashSet();
        return lectura switch{"pendientes"=>q.Where(r=>r.Estado=="En revisión"&&!leidos.Contains(r.Id)),"leidos"=>q.Where(r=>leidos.Contains(r.Id)),"aprobar"=>q.Where(r=>r.Estado!="Cerrado"&&r.Estado!="Anulado"),_=>q};
    }
    protected override async Task PrepararDetalle(int id)=>ViewBag.Leido=await Leidos.ContainsAsync(id);
    [HttpPost,Permiso(AccionPermiso.Consultar)] public async Task<IActionResult> Leer(int[] ids,bool todos=false,bool leido=true,bool siguiente=false,string? volver=null)
    {
        var bien=await Ejecutar("usp_Cal_DocumentoLeer",n=>!leido?"Quedó otra vez por leer.":n==0?"Ya estaban leídos.":n==1?"Documento marcado como leído.":n+" documentos marcados como leídos.",
            ProcesosSp.P("@Ids",SqlDbType.NVarChar,todos?null:JsonSerializer.Serialize(ids),-1),ProcesosSp.P("@Leido",SqlDbType.Bit,leido));
        if(bien&&siguiente)
        {
            var leidos=Leidos;var otro=await Documentos.Where(r=>r.Estado=="En revisión"&&!leidos.Contains(r.Id)).OrderBy(r=>r.Codigo).Select(r=>(int?)r.Id).FirstOrDefaultAsync();
            if(otro!=null)return RedirectToAction(nameof(Detalle),new{id=otro});
            TempData["Mensaje"]="Terminaste: no te quedan documentos por leer.";return RedirectToAction(nameof(Index));
        }
        return Regresar(volver);
    }
    [HttpPost,Permiso(AccionPermiso.Aprobar)] public async Task<IActionResult> Aprobar(int[] ids,string? nota,string? volver=null)
    {
        if(nota?.Length>2000)TempData["Error"]="La observación admite hasta 2000 caracteres.";
        else await Ejecutar("usp_Cal_DocumentoAprobar",n=>n==1?"Documento aprobado.":n+" documentos aprobados.",ProcesosSp.P("@Ids",SqlDbType.NVarChar,JsonSerializer.Serialize(ids),-1),ProcesosSp.P("@Nota",SqlDbType.NVarChar,nota,2000));
        return Regresar(volver);
    }
    [HttpPost,Permiso(AccionPermiso.Editar)] public async Task<IActionResult> NuevaVersion(int id,string? revision,string? motivo,byte[] version)
    {
        if(revision?.Trim().Length>30||motivo?.Length>2000)TempData["Error"]="La versión admite 30 caracteres y el motivo 2000.";
        else await Ejecutar("usp_Cal_DocumentoNuevaVersion",_=>"Nueva versión abierta. Adjunta el archivo actualizado y apruébala.",ProcesosSp.P("@Id",SqlDbType.Int,id),ProcesosSp.P("@Version",SqlDbType.Binary,version is{Length:8}?version:null,8),ProcesosSp.P("@Revision",SqlDbType.NVarChar,revision?.Trim(),30),ProcesosSp.P("@Motivo",SqlDbType.NVarChar,motivo,2000));
        return RedirectToAction(nameof(Detalle),new{id});
    }
    [HttpPost,Elimina,Permiso(AccionPermiso.Eliminar)] public async Task<IActionResult> Eliminar(int id,string? motivo,byte[] version)
    {
        try
        {
            if(motivo?.Length>2000)throw new ReglaThException("El motivo admite hasta 2000 caracteres.");
            var ds=await sp.Guardar("usp_Cal_DocumentoEliminar",ProcesosSp.P("@Id",SqlDbType.Int,id),ProcesosSp.P("@Version",SqlDbType.Binary,version is{Length:8}?version:null,8),ProcesosSp.P("@Motivo",SqlDbType.NVarChar,motivo,2000));
            // Los archivos se borran cuando la base ya confirmó: un fallo aquí no deja un documento sin su archivo.
            var pendientes=0;
            foreach(DataRow f in ds.Tables[1].Rows)
                try{System.IO.File.Delete(Path.Combine(CarpetaEvidencias(),Path.GetFileName((string)f["Clave"])));}
                catch(Exception ex)when(ex is IOException or UnauthorizedAccessException){pendientes++;HttpContext.RequestServices.GetRequiredService<ILogger<DocumentosController>>().LogError(ex,"No se pudo borrar el archivo {Clave} del documento {Id}",f["Clave"],id);}
            TempData["Mensaje"]="Documento eliminado."+(pendientes>0?" No se pudo borrar del disco "+(pendientes==1?"un archivo":pendientes+" archivos")+"; avisa a Sistemas.":"");
            return RedirectToAction(nameof(Index));
        }
        catch(ReglaThException ex){TempData["Error"]=ex.Message;return RedirectToAction(nameof(Detalle),new{id});}
    }
    private async Task<bool> Ejecutar(string proceso,Func<int,string> mensaje,params Microsoft.Data.SqlClient.SqlParameter[] parametros)
    {
        try{var ds=await sp.Guardar(proceso,parametros);TempData["Mensaje"]=mensaje((int)ds.Tables[0].Rows[0]["Total"]);return true;}
        catch(ReglaThException ex){TempData["Error"]=ex.Message;return false;}
    }
    private IActionResult Regresar(string? volver)=>Url.IsLocalUrl(volver)?LocalRedirect(volver):RedirectToAction(nameof(Index));
}
