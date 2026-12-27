using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.Nomina.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services.Nomina;
using System.Data;

namespace Sigav.Areas.Nomina.Controllers;
[Area("Nomina"),Modulo("nom.parametros"),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public class NormativaController(NominaSp sql,SigavNominaContext db):Controller
{
    [HttpGet]public async Task<IActionResult> Index(int? empresaId)
    {
        empresaId??=await db.Empresas.Where(e=>e.Activa).Select(e=>(int?)e.Id).FirstOrDefaultAsync();if(empresaId is null)return RedirectToAction("Index","Empresas");
        return View(new NormativaNominaVista{EmpresaId=empresaId.Value,Datos=await sql.Ejecutar("usp_Nm_ConsultarNormativa",NominaSp.P("@EmpresaId",SqlDbType.Int,empresaId))});
    }
    [HttpPost,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Perfil(int empresaId,bool? exonerado,string soporte,byte[] version)
    {
        if(!ModelState.IsValid||exonerado is null||string.IsNullOrWhiteSpace(soporte)||soporte.Length>1000){TempData["Error"]="Selecciona el tratamiento tributario y registra su soporte.";return RedirectToAction(nameof(Index),new{empresaId});}
        try{await sql.Ejecutar("usp_Nm_PerfilLegal",NominaSp.P("@EmpresaId",SqlDbType.Int,empresaId),NominaSp.P("@Exonerado",SqlDbType.Bit,exonerado),NominaSp.P("@Soporte",SqlDbType.NVarChar,soporte,1000),NominaSp.P("@Version",SqlDbType.Binary,version is {Length:8}?version:null,8));TempData["Mensaje"]="Perfil tributario registrado con su soporte.";}
        catch(ReglaNominaException ex){TempData["Error"]=ex.Message;}
        return RedirectToAction(nameof(Index),new{empresaId});
    }
    [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Aplicar(int empresaId)
    {
        try{await sql.Ejecutar("usp_Nm_AplicarPrivada2027",NominaSp.P("@EmpresaId",SqlDbType.Int,empresaId));TempData["Mensaje"]="Reglas de 2027 preparadas. Los ajustes del mínimo tienen vigencia desde enero; se conserva el histórico.";}
        catch(ReglaNominaException ex){TempData["Error"]=ex.Message;}
        return RedirectToAction(nameof(Index),new{empresaId});
    }
    [HttpGet,Modulo("nom.bases")]public async Task<IActionResult> Revisar(int periodoId,int contratoId)
    {
        var x=await Leer(periodoId,contratoId);if(x==null)return NotFound();return View(x);
    }
    private async Task<DatoLegalNominaEntrada?> Leer(int periodoId,int contratoId)
    {
        var datos=await sql.Ejecutar("usp_Nm_ConsultarLegalPeriodo",NominaSp.P("@PeriodoId",SqlDbType.Int,periodoId),NominaSp.P("@ContratoId",SqlDbType.Int,contratoId));
        if(datos.Tables[0].Rows.Count==0)return null;var r=datos.Tables[0].Rows[0];
        decimal? Valor(string nombre)=>r[nombre] is decimal valor?valor:null;
        return new(){PeriodoId=periodoId,ContratoId=contratoId,Version=r["Version"] as byte[],BaseVersion=(byte[])r["BaseVersion"],DiasTransporte=Valor("DiasTransporte"),DevengoMensual=Valor("DevengoMensual"),IbcMensual=Valor("IbcMensual"),BaseParafiscal=Valor("BaseParafiscal"),BaseParafiscalMensual=Valor("BaseParafiscalMensual"),Fuente=r["Fuente"] as string??"",Colaborador=(string)r["Colaborador"],Contrato=(string)r["Contrato"],Periodo=(string)r["Periodo"],Estado=(string)r["Estado"],DiasSalario=(decimal)r["DiasSalario"],IbcPeriodo=(decimal)r["IBC"],Salario=(decimal)r["SalarioVigente"]};
    }
    [HttpPost,Modulo("nom.bases"),Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Revisar(DatoLegalNominaEntrada x)
    {
        if(ModelState.IsValid)
        {
            try{await sql.Ejecutar("usp_Nm_DatoLegalPeriodo",NominaSp.P("@PeriodoId",SqlDbType.Int,x.PeriodoId),NominaSp.P("@ContratoId",SqlDbType.Int,x.ContratoId),NominaSp.P("@DiasTransporte",SqlDbType.Decimal,x.DiasTransporte),NominaSp.P("@DevengoMensual",SqlDbType.Decimal,x.DevengoMensual),NominaSp.P("@IbcMensual",SqlDbType.Decimal,x.IbcMensual),NominaSp.P("@BaseParafiscal",SqlDbType.Decimal,x.BaseParafiscal),NominaSp.P("@BaseParafiscalMensual",SqlDbType.Decimal,x.BaseParafiscalMensual),NominaSp.P("@Fuente",SqlDbType.NVarChar,x.Fuente,1000),NominaSp.P("@Version",SqlDbType.Binary,x.Version is {Length:8}?x.Version:null,8),NominaSp.P("@BaseVersion",SqlDbType.Binary,x.BaseVersion is {Length:8}?x.BaseVersion:null,8));TempData["Mensaje"]="Días y bases legales revisados.";return RedirectToAction("Preparar","Liquidaciones",new{periodoId=x.PeriodoId});}
            catch(ReglaNominaException ex){ModelState.AddModelError("",ex.Message);}
        }
        var cabecera=await Leer(x.PeriodoId,x.ContratoId);if(cabecera==null)return NotFound();x.Colaborador=cabecera.Colaborador;x.Contrato=cabecera.Contrato;x.Periodo=cabecera.Periodo;x.Estado=cabecera.Estado;x.DiasSalario=cabecera.DiasSalario;x.IbcPeriodo=cabecera.IbcPeriodo;x.Salario=cabecera.Salario;return View(x);
    }
    [HttpPost]public async Task<IActionResult> Retencion(int empresaId,decimal baseMensual)
    {
        if(!ModelState.IsValid||baseMensual<0)return BadRequest();
        try{var r=(await sql.Ejecutar("usp_Nm_ConsultarRetencion2027",NominaSp.P("@BaseMensual",SqlDbType.Decimal,baseMensual))).Tables[0].Rows[0];TempData["Mensaje"]=$"Retención mensual sobre la base depurada registrada: $ {((decimal)r["RetencionPesos"]):N0}. Registra el valor del periodo revisado en el concepto de retención.";}
        catch(ReglaNominaException ex){TempData["Error"]=ex.Message;}
        return RedirectToAction(nameof(Index),new{empresaId});
    }
}
