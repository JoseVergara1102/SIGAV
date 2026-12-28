using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sigav.Data;
using Sigav.Security;
using Sigav.Services.Nomina;

namespace Sigav.Areas.Nomina.Controllers;
/// <summary>Eliminación definitiva de registros de Nómina. Las reglas y dependencias se validan en usp_Nm_EliminarRegistro.</summary>
[Area("Nomina")]
public class EliminacionController(NominaSp sql,ILogger<EliminacionController> logger):Controller
{
    [HttpPost,Elimina,AccesoSesion,Authorize(Roles="Administrador")]
    public async Task<IActionResult> Eliminar(string entidad,int id,byte[]? version,string? volver)
    {
        if(!ModelState.IsValid||id<=0)return BadRequest();
        try
        {
            await sql.Ejecutar("usp_Nm_EliminarRegistro",NominaSp.P("@Entidad",SqlDbType.NVarChar,entidad,80),NominaSp.P("@Id",SqlDbType.Int,id),NominaSp.P("@Version",SqlDbType.Binary,version is {Length:8}?version:null,8));
            TempData["Mensaje"]="Registro eliminado definitivamente.";
        }
        catch(ReglaNominaException ex){TempData["Error"]=ex.Message;}
        catch(Exception ex)when(ErroresDatos.EsError(ex)){logger.LogError(ex,"Error eliminando información de Nómina.");TempData["Error"]="No fue posible eliminar el registro. No se modificó ningún dato.";}
        return Url.IsLocalUrl(volver)?LocalRedirect(volver):RedirectToAction("Index","Panel");
    }
}
