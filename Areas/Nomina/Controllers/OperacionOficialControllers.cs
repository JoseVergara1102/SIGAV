using System.Data;
using Microsoft.AspNetCore.Mvc;
using Sigav.Areas.Nomina.Models;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services.Nomina;

namespace Sigav.Areas.Nomina.Controllers;

// Prestaciones, pagos, aportes y comparativos. Las reglas y transacciones viven en NominaOperacion.sql.
[Modulo("nom.prestaciones")]
public class PrestacionesController(NominaSp sql,ILogger<PrestacionesController> logger):GestionSqlController(sql,logger)
{
    [HttpGet]public async Task<IActionResult> Index()=>View("Index",await Sql.Ejecutar("usp_Nm_ConsultarPrestaciones"));
    [HttpGet,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Registrar()=>Index();
    [HttpGet]public async Task<IActionResult> Detalle(int id)
    {try{return View(await Sql.Ejecutar("usp_Nm_ConsultarPrestaciones",NominaSp.P("@Id",SqlDbType.Int,id)));}catch(ReglaNominaException){return NotFound();}}
    [HttpGet]public async Task<IActionResult> Comprobante(int id)
    {
        try
        {
            var hojas=ComprobantePago.Prestacion(await Sql.Ejecutar("usp_Nm_ConsultarPrestaciones",NominaSp.P("@Id",SqlDbType.Int,id)));if(hojas.Count==0)return NotFound();
            return View("VisorComprobantes",new VisorComprobantes(hojas[0].Titulo,$"{hojas[0].Periodo} · {hojas[0].Estado}",hojas,Url.Action("Detalle",new{id})!,Url.Action("Exportar",new{id})));
        }
        catch(ReglaNominaException){return NotFound();}
    }
    [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Registrar(PrestacionEntrada x)
    {
        if(x.Tipo=="Retiro"&&x.IncluyeDias==null){TempData["Error"]="Indica si la liquidación incluye los días laborados. No se hizo ningún cambio.";return RedirectToAction(nameof(Index));}
        var r=await Procesar(()=>Calcular(x),"Prestaciones");
        if(x.Tipo=="Retiro"&&TempData.Peek("Mensaje")!=null)TempData["Mensaje"]="Contrato liquidado: quedó inactivo desde este momento. Si fue un error, usa «Revertir liquidación».";
        return r;
    }
    private async Task<int?> Calcular(PrestacionEntrada x)
    {
        static object? F(DateOnly? d)=>d?.ToDateTime(TimeOnly.MinValue);
        var r=await Sql.Ejecutar("usp_Nm_CalcularPrestaciones",NominaSp.P("@EmpresaId",SqlDbType.Int,x.EmpresaId),NominaSp.P("@Tipo",SqlDbType.NVarChar,x.Tipo,20),NominaSp.P("@Hasta",SqlDbType.Date,F(x.Hasta)),NominaSp.P("@Desde",SqlDbType.Date,F(x.Desde)),NominaSp.P("@ContratoId",SqlDbType.Int,x.ContratoId),NominaSp.P("@Causa",SqlDbType.NVarChar,x.Causa,30),NominaSp.P("@Variable",SqlDbType.Decimal,x.Variable),NominaSp.P("@DiasVacaciones",SqlDbType.Decimal,x.DiasVacaciones),NominaSp.P("@DesdePrima",SqlDbType.Date,F(x.DesdePrima)),NominaSp.P("@DesdeCesantias",SqlDbType.Date,F(x.DesdeCesantias)),NominaSp.P("@Soporte",SqlDbType.NVarChar,x.Soporte,1000),NominaSp.P("@Solicitud",SqlDbType.UniqueIdentifier,x.Solicitud),NominaSp.P("@IncluyeDias",SqlDbType.Bit,x.IncluyeDias??false));
        return (int?)r.Tables[^1].Rows[0]["Id"];
    }
    [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Ajustar(int empleadoId,byte[] version,decimal? baseRevisada,int? conceptoId,decimal? valor,string motivo)=>Procesar(async()=>{var r=await Sql.Ejecutar("usp_Nm_AjustarPrestacion",NominaSp.P("@EmpleadoId",SqlDbType.Int,empleadoId),NominaSp.P("@Version",SqlDbType.Binary,version,8),NominaSp.P("@Base",SqlDbType.Decimal,baseRevisada),NominaSp.P("@ConceptoId",SqlDbType.Int,conceptoId),NominaSp.P("@Valor",SqlDbType.Decimal,valor),NominaSp.P("@Motivo",SqlDbType.NVarChar,motivo,1000));return (int?)r.Tables[0].Rows[0]["Id"];},"Prestaciones");
    [HttpPost,Permiso(AccionPermiso.Aprobar)]public Task<IActionResult> Accion(int id,byte[] version,string operacion,string motivo)=>Procesar(async()=>{await Sql.Ejecutar("usp_Nm_AccionPrestacion",NominaSp.P("@Id",SqlDbType.Int,id),NominaSp.P("@Version",SqlDbType.Binary,version,8),NominaSp.P("@Accion",SqlDbType.NVarChar,operacion,20),NominaSp.P("@Motivo",SqlDbType.NVarChar,motivo,1000));return id;},"Prestaciones");
    [HttpGet,Permiso(AccionPermiso.Exportar)]public async Task<IActionResult> Exportar(int id)
    {try{return Csv((await Sql.Ejecutar("usp_Nm_ConsultarPrestaciones",NominaSp.P("@Id",SqlDbType.Int,id))).Tables[5],$"prestaciones-{id}.csv");}catch(ReglaNominaException){return NotFound();}}
}

[Modulo("nom.pagos")]
public class PagosController(NominaSp sql,ILogger<PagosController> logger):GestionSqlController(sql,logger)
{
    [HttpGet]public async Task<IActionResult> Index()=>View("Index",await Sql.Ejecutar("usp_Nm_ConsultarPagos"));
    [HttpGet,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Registrar()=>Index();
    [HttpGet]public async Task<IActionResult> Detalle(int id)
    {try{return View(await Sql.Ejecutar("usp_Nm_ConsultarPagos",NominaSp.P("@Id",SqlDbType.Int,id)));}catch(ReglaNominaException){return NotFound();}}
    [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Registrar(string origen,int origenId,string forma,DateOnly fecha,string cuentaBanco,string soporte,Guid solicitud)=>Procesar(async()=>{var r=await Sql.Ejecutar("usp_Nm_PrepararPago",NominaSp.P("@Origen",SqlDbType.NVarChar,origen,20),NominaSp.P("@OrigenId",SqlDbType.Int,origenId),NominaSp.P("@Forma",SqlDbType.NVarChar,forma,20),Fecha("@Fecha",fecha),NominaSp.P("@CuentaBanco",SqlDbType.NVarChar,cuentaBanco,30),NominaSp.P("@Soporte",SqlDbType.NVarChar,soporte,1000),NominaSp.P("@Solicitud",SqlDbType.UniqueIdentifier,solicitud));return (int?)r.Tables[0].Rows[0]["Id"];},"Pagos");
    [HttpPost,Permiso(AccionPermiso.Aprobar)]public Task<IActionResult> Accion(int id,byte[] version,string operacion,DateOnly? fecha,string? referencia,string motivo)=>Procesar(async()=>{await Sql.Ejecutar("usp_Nm_AccionPago",NominaSp.P("@Id",SqlDbType.Int,id),NominaSp.P("@Version",SqlDbType.Binary,version,8),NominaSp.P("@Accion",SqlDbType.NVarChar,operacion,20),NominaSp.P("@Fecha",SqlDbType.Date,fecha?.ToDateTime(TimeOnly.MinValue)),NominaSp.P("@Referencia",SqlDbType.NVarChar,referencia,60),NominaSp.P("@Motivo",SqlDbType.NVarChar,motivo,1000));return id;},"Pagos");
    [HttpGet,Permiso(AccionPermiso.Exportar)]public async Task<IActionResult> Exportar(int id)
    {try{return Csv((await Sql.Ejecutar("usp_Nm_ConsultarPagos",NominaSp.P("@Id",SqlDbType.Int,id))).Tables[1],$"pago-nomina-{id}.csv");}catch(ReglaNominaException){return NotFound();}}
    /// <summary>Archivo plano para subir al banco. La estructura y las validaciones viven en usp_Nm_ArchivoBanco.</summary>
    [HttpGet,Permiso(AccionPermiso.Exportar)]public async Task<IActionResult> ArchivoBanco(int id,string? secuencia)
    {
        if(!ModelState.IsValid)return BadRequest();
        try
        {
            var d=await Sql.Ejecutar("usp_Nm_ArchivoBanco",NominaSp.P("@PagoId",SqlDbType.Int,id),NominaSp.P("@Secuencia",SqlDbType.NVarChar,secuencia??"A1",5));
            var texto=string.Concat(d.Tables[1].Rows.Cast<DataRow>().Select(r=>r["Linea"]+"\r\n"));
            return File(System.Text.Encoding.ASCII.GetBytes(texto),"text/plain",(string)d.Tables[0].Rows[0]["Nombre"]);
        }
        catch(ReglaNominaException ex){TempData["Error"]=ex.Message;return RedirectToAction(nameof(Detalle),new{id});}
    }
    [HttpPost,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> FormatoBanco(int id,string? numeroCuenta,string? tipoCuenta,string? claseTransaccion,string? descripcion,string? referencia,bool fechaPrimero)
    {
        try{await Sql.Ejecutar("usp_Nm_GuardarFormatoBanco",NominaSp.P("@PagoId",SqlDbType.Int,id),NominaSp.P("@NumeroCuenta",SqlDbType.NVarChar,numeroCuenta,30),NominaSp.P("@TipoCuenta",SqlDbType.NVarChar,tipoCuenta,20),NominaSp.P("@ClaseTransaccion",SqlDbType.NVarChar,claseTransaccion,10),NominaSp.P("@Descripcion",SqlDbType.NVarChar,descripcion,30),NominaSp.P("@Referencia",SqlDbType.NVarChar,referencia,40),NominaSp.P("@FechaPrimero",SqlDbType.Bit,fechaPrimero));TempData["Mensaje"]="Datos del archivo del banco guardados.";}
        catch(ReglaNominaException ex){TempData["Error"]=ex.Message;}
        return RedirectToAction(nameof(Detalle),new{id});
    }
}

public abstract class ConsultaMesController(NominaSp sql,ILogger logger,string procedimiento):GestionSqlController(sql,logger)
{
    protected async Task<ConsultaMesVista?> Leer(int? empresaId,string? mes)
    {
        var hoy=DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(-5));var fecha=new DateOnly(hoy.Year,hoy.Month,1);
        if(mes!=null&&!DateOnly.TryParseExact(mes+"-01","yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out fecha)||fecha.Year is <2000 or >2100)return null;
        empresaId??=(await Sql.Ejecutar(procedimiento)).Tables[0].Rows.Cast<DataRow>().Select(r=>(int?)r["Id"]).FirstOrDefault();
        var datos=await Sql.Ejecutar(procedimiento,NominaSp.P("@EmpresaId",SqlDbType.Int,empresaId),NominaSp.P("@Anio",SqlDbType.Int,fecha.Year),NominaSp.P("@Mes",SqlDbType.Int,fecha.Month));
        return new(empresaId??0,fecha,datos);
    }
    [HttpGet]public async Task<IActionResult> Index(int? empresaId,string? mes){if(!ModelState.IsValid)return BadRequest();var v=await Leer(empresaId,mes);return v==null?BadRequest():View(v);}
    [HttpGet,Permiso(AccionPermiso.Exportar)]public async Task<IActionResult> Exportar(int empresaId,string mes,int tabla)
    {var v=await Leer(empresaId,mes);return v==null||tabla<1||tabla>=v.Datos.Tables.Count?BadRequest():Csv(v.Datos.Tables[tabla],$"{ControllerContext.ActionDescriptor.ControllerName}-{mes}-{tabla}.csv");}
}
[Modulo("nom.aportes")]public class AportesController(NominaSp sql,ILogger<AportesController> logger):ConsultaMesController(sql,logger,"usp_Nm_ConsultarAportes");
[Modulo("nom.comparativos")]public class ComparativosController(NominaSp sql,ILogger<ComparativosController> logger):ConsultaMesController(sql,logger,"usp_Nm_ConsultarComparativo");
