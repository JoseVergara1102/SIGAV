using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.Nomina.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services.Nomina;

namespace Sigav.Areas.Nomina.Controllers;
/// <summary>Ajuste masivo de contratos al salario mínimo de una vigencia, con revisión previa.</summary>
[Area("Nomina"),Modulo("nom.contratos"),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public class SalarioMinimoController(NominaSp sql,SigavNominaContext db):Controller
{
    [HttpGet]public async Task<IActionResult> Index(int? empresaId,int? anio)
    {
        if(!ModelState.IsValid)return BadRequest();
        empresaId??=await db.Empresas.Where(e=>e.Activa).Select(e=>(int?)e.Id).FirstOrDefaultAsync();if(empresaId is null)return RedirectToAction("Index","Empresas");
        return View(new NormativaNominaVista{EmpresaId=empresaId.Value,Datos=await sql.Ejecutar("usp_Nm_ConsultarSalarioMinimo",NominaSp.P("@EmpresaId",SqlDbType.Int,empresaId),NominaSp.P("@Anio",SqlDbType.Int,anio))});
    }
    [HttpPost,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Aplicar(int empresaId,int anio,string minimo,int[]? contratos)
    {
        if(!ModelState.IsValid||!decimal.TryParse(minimo,System.Globalization.NumberStyles.AllowDecimalPoint,System.Globalization.CultureInfo.InvariantCulture,out var valor))return BadRequest();
        try
        {
            var r=await sql.Ejecutar("usp_Nm_AplicarSalarioMinimo",NominaSp.P("@EmpresaId",SqlDbType.Int,empresaId),NominaSp.P("@Anio",SqlDbType.Int,anio),NominaSp.P("@Minimo",SqlDbType.Decimal,valor),NominaSp.P("@Contratos",SqlDbType.NVarChar,NominaSp.Json(contratos??[]),-1));
            TempData["Mensaje"]=$"Contratos ajustados al salario mínimo de {anio}: {r.Tables[0].Rows[0]["Ajustados"]}. El salario anterior se conserva en el histórico.";
        }
        catch(ReglaNominaException ex){TempData["Error"]=ex.Message;}
        return RedirectToAction(nameof(Index),new{empresaId,anio});
    }
}
