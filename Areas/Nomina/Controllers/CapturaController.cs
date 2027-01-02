using System.Data;
using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services.Nomina;

namespace Sigav.Areas.Nomina.Controllers;

/// <summary>Corrige o agrega valores de una persona en un periodo. El cálculo y las validaciones viven en NominaCaptura.sql.</summary>
[Modulo("nom.captura")]
public class CapturaController(NominaSp sql,ILogger<CapturaController> logger):GestionSqlController(sql,logger)
{
    [HttpGet]public async Task<IActionResult> Index(int? periodoId)
    {
        if(!ModelState.IsValid)return BadRequest();
        try{return View(await Sql.Ejecutar("usp_Nm_CapturaNovedades",NominaSp.P("@PeriodoId",SqlDbType.Int,periodoId)));}catch(ReglaNominaException){return NotFound();}
    }
    [HttpGet]public async Task<IActionResult> Persona(int periodoId,int contratoId)
    {
        if(!ModelState.IsValid)return BadRequest();
        try{return PartialView("_Persona",await Sql.Ejecutar("usp_Nm_CapturaNovedades",NominaSp.P("@PeriodoId",SqlDbType.Int,periodoId),NominaSp.P("@ContratoId",SqlDbType.Int,contratoId)));}catch(ReglaNominaException){return NotFound();}
    }
    /// <summary>Llegan en paralelo el concepto y su valor en pesos; los que quedan vacíos no se tocan.</summary>
    [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Guardar(int periodoId,int contratoId,byte[] version,List<string?> conceptos,List<string?> valores,string? motivo,Guid solicitud)
    {
        var filas=new List<object>();
        if(conceptos.Count!=valores.Count)ModelState.AddModelError("","");
        else for(var i=0;i<conceptos.Count;i++)
        {
            if(string.IsNullOrWhiteSpace(conceptos[i])||string.IsNullOrWhiteSpace(valores[i]))continue;
            if(int.TryParse(conceptos[i],NumberStyles.None,CultureInfo.InvariantCulture,out var c)&&decimal.TryParse(valores[i],NumberStyles.AllowDecimalPoint|NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture,out var v)&&Math.Abs(v)<1_000_000_000_000m)filas.Add(new{ConceptoId=c,Valor=v});else ModelState.AddModelError("","");
        }
        return Aplicar(periodoId,contratoId,version,JsonSerializer.Serialize(filas),motivo,solicitud,false);
    }
    /// <summary>Quita los valores manuales de la persona en el periodo: vuelve a lo que da la fórmula.</summary>
    [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Recalcular(int periodoId,int contratoId,byte[] version,Guid solicitud)=>Aplicar(periodoId,contratoId,version,null,"Se quitan los valores cambiados a mano",solicitud,true);
    private async Task<IActionResult> Aplicar(int periodoId,int contratoId,byte[] version,string? valores,string? motivo,Guid solicitud,bool restaurar)
    {
        if(!ModelState.IsValid){TempData["Error"]="Revisa los valores: van en pesos, sin puntos ni letras. No se hizo ningún cambio.";return RedirectToAction(nameof(Index),new{periodoId});}
        try
        {
            var r=(await Sql.Ejecutar("usp_Nm_GuardarValoresManuales",NominaSp.P("@PeriodoId",SqlDbType.Int,periodoId),NominaSp.P("@ContratoId",SqlDbType.Int,contratoId),NominaSp.P("@Version",SqlDbType.Binary,version is {Length:8}?version:null,8),NominaSp.P("@Valores",SqlDbType.NVarChar,valores,-1),NominaSp.P("@Motivo",SqlDbType.NVarChar,motivo,500),NominaSp.P("@Solicitud",SqlDbType.UniqueIdentifier,solicitud),NominaSp.P("@Restaurar",SqlDbType.Bit,restaurar))).Tables.Cast<DataTable>().Last().Rows[0];
            static string M(object v)=>"$ "+(v is decimal d?d:0).ToString("N0",CultureInfo.GetCultureInfo("es-CO"));
            TempData["Mensaje"]=(bool)r["Recalculada"]
                ?$"{r["Nombre"]}: {(restaurar?"sus valores volvieron a lo que da la fórmula":"valores guardados y nómina recalculada")}. Neto del periodo: {M(r["Ahora"])}, antes {M(r["Antes"])}."+((int)r["OtrasPersonas"]>0?$" Al recalcular también cambió el neto de {r["OtrasPersonas"]} personas más porque tenían novedades sin aplicar: revísalo en la liquidación.":"")
                :$"{r["Nombre"]}: {(restaurar?"se quitaron sus valores cambiados a mano":"valores guardados")}. Se aplican cuando calcules la nómina del periodo.";
        }
        catch(ReglaNominaException ex){TempData["Error"]=ex.Message;}
        catch(Exception ex)when(Sigav.Data.ErroresDatos.EsError(ex)){logger.LogError(ex,"Error en la captura de novedades.");TempData["Error"]="No fue posible guardar los valores. Vuelve a abrir la captura e inténtalo de nuevo.";}
        return RedirectToAction(nameof(Index),new{periodoId});
    }
}
