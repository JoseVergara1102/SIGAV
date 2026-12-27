using Microsoft.AspNetCore.Mvc;
using Sigav.Models.Navegacion;
using Sigav.Areas.Nomina.Models;
using Sigav.Security;
using Sigav.Services.Nomina;
using System.Data;
using Microsoft.EntityFrameworkCore;
using Sigav.Data;
using System.Globalization;

namespace Sigav.Areas.Nomina.Controllers;

[Area("Nomina"),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public abstract class ProcesoSqlController(NominaSp sql,ILogger logger):Controller
{
    protected NominaSp Sql=>sql;
    protected async Task<IActionResult> Consultar(string vista,int? id=null,int? seleccionado=null)
    {
        try{return View("~/Areas/Nomina/Views/Procesos/Index.cshtml",new ProcesoSqlVista{Tipo=vista,Seleccionado=seleccionado,Datos=await sql.Ejecutar("usp_Nm_ConsultarProceso",NominaSp.P("@Vista",SqlDbType.NVarChar,vista,30),NominaSp.P("@Id",SqlDbType.Int,id))});}
        catch(ReglaNominaException ex){TempData["Error"]=ex.Message;return NotFound();}
    }
    protected async Task<IActionResult> Ejecutar(Func<Task<int?>> proceso)
    {
        if(!ModelState.IsValid){TempData["Error"]="Revisa los datos y el formato de los campos.";return RedirectToAction("Index");}
        try{var id=await proceso();TempData["Mensaje"]="Proceso ejecutado correctamente.";return id.HasValue?RedirectToAction("Detalle","Liquidaciones",new{id=id.Value}):RedirectToAction("Index");}
        catch(ReglaNominaException ex){TempData["Error"]=ex.Message;}
        catch(Exception ex)when(Sigav.Data.ErroresDatos.EsError(ex)){logger.LogError(ex,"Error ejecutando procesos de Nómina.");TempData["Error"]="No fue posible ejecutar el proceso. Revisa los datos y vuelve a consultar.";}
        return RedirectToAction("Index");
    }
}

[Modulo("nom.reglas")]
public class ReglasController(NominaSp sql,ILogger<ReglasController> logger):ProcesoSqlController(sql,logger)
{
    [HttpGet]public Task<IActionResult> Index()=>Consultar("Reglas");
    [HttpGet,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Registrar()=>Index();
    [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Finalizar(int id,byte[] version,DateOnly hasta,string motivo)=>Ejecutar(async()=>{await Sql.Ejecutar("usp_Nm_FinalizarRegla",NominaSp.P("@Id",SqlDbType.Int,id),NominaSp.P("@Version",SqlDbType.Binary,version is {Length:8}?version:null,8),NominaSp.P("@Hasta",SqlDbType.Date,hasta.ToDateTime(TimeOnly.MinValue)),NominaSp.P("@Motivo",SqlDbType.NVarChar,motivo,1000));return null;});
    [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Registrar(ReglaCalculoEntrada x)=>Ejecutar(async()=>{
        await Sql.Ejecutar("usp_Nm_GuardarRegla",NominaSp.P("@EmpresaId",SqlDbType.Int,x.EmpresaId),NominaSp.P("@ConceptoId",SqlDbType.Int,x.ConceptoId),NominaSp.P("@Desde",SqlDbType.Date,x.Desde.ToDateTime(TimeOnly.MinValue)),NominaSp.P("@Hasta",SqlDbType.Date,x.Hasta?.ToDateTime(TimeOnly.MinValue)),NominaSp.P("@Metodo",SqlDbType.NVarChar,x.Metodo,40),NominaSp.P("@Factor",SqlDbType.Decimal,x.Factor),NominaSp.P("@Divisor",SqlDbType.Decimal,x.Divisor),NominaSp.P("@Fuente",SqlDbType.NVarChar,x.Fuente,1000));return null;});
}

[Modulo("nom.bases")]
public class BasesController(NominaSp sql,ILogger<BasesController> logger):ProcesoSqlController(sql,logger)
{
    [HttpGet]public Task<IActionResult> Index(int? editar)=>Consultar("Bases",editar,editar);
    [HttpGet,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Registrar()=>Index(null);
    [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Registrar(BaseCalculoEntrada x)=>Ejecutar(async()=>{
        await Sql.Ejecutar("usp_Nm_GuardarBase",NominaSp.P("@Id",SqlDbType.Int,x.Id),NominaSp.P("@Version",SqlDbType.Binary,x.Version is {Length:8}?x.Version:null,8),NominaSp.P("@PeriodoId",SqlDbType.Int,x.PeriodoId),NominaSp.P("@ContratoId",SqlDbType.Int,x.ContratoId),NominaSp.P("@DiasSalario",SqlDbType.Decimal,x.DiasSalario),NominaSp.P("@IBC",SqlDbType.Decimal,x.IBC),NominaSp.P("@BasePrestaciones",SqlDbType.Decimal,x.BasePrestaciones),NominaSp.P("@Fuente",SqlDbType.NVarChar,x.Fuente,1000));return null;});
}

[Modulo("nom.liquidaciones")]
public class LiquidacionesController(NominaSp sql,SigavNominaContext db,ILogger<LiquidacionesController> logger):ProcesoSqlController(sql,logger)
{
    [HttpGet]public async Task<IActionResult> Index(int? periodoId=null,int? empresaId=null,string? mes=null)
    {
        var hoy=DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(-5));
        var fecha=new DateOnly(hoy.Year,hoy.Month,1);
        if(mes!=null&&!DateOnly.TryParseExact(mes+"-01","yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out fecha))return BadRequest();
        if(periodoId.HasValue){var p=await db.Periodos.AsNoTracking().SingleOrDefaultAsync(p=>p.Id==periodoId);if(p==null)return NotFound();empresaId=p.EmpresaId;fecha=new(p.Pago.Year,p.Pago.Month,1);}
        empresaId??=await db.Empresas.Where(e=>e.Activa).Select(e=>(int?)e.Id).FirstOrDefaultAsync();
        if(!empresaId.HasValue)return RedirectToAction("Index","Empresas");
        if(fecha.Year is <2000 or >2100)return BadRequest();
        try{return View("Index",new MesNominaVista{Anio=fecha.Year,Mes=fecha.Month,EmpresaId=empresaId.Value,Datos=await Mes(empresaId.Value,fecha.Year,fecha.Month)});}
        catch(ReglaNominaException ex){return BadRequest(ex.Message);}
    }
    private Task<DataSet> Mes(int empresaId,int anio,int mes)=>Sql.Ejecutar("usp_Nm_ConsultarMes",NominaSp.P("@EmpresaId",SqlDbType.Int,empresaId),NominaSp.P("@Anio",SqlDbType.Int,anio),NominaSp.P("@Mes",SqlDbType.Int,mes));
    [HttpGet]public Task<IActionResult> Historial()=>Consultar("Liquidaciones");
    [HttpGet,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Registrar()=>Index(null);
    [HttpGet]public async Task<IActionResult> Preparar(int periodoId)
    {
        try{return View(new PreparacionPeriodoVista{Datos=await Sql.Ejecutar("usp_Nm_PrepararPeriodo",NominaSp.P("@PeriodoId",SqlDbType.Int,periodoId))});}
        catch(ReglaNominaException ex){TempData["Error"]=ex.Message;return RedirectToAction(nameof(Index));}
    }
    [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> GuardarBases(BasesLoteEntrada x)
    {
        if(!ModelState.IsValid){TempData["Error"]="Revisa los días, los importes y el criterio de preparación. No se guardó ninguna fila.";return RedirectToAction(nameof(Preparar),new{periodoId=x.PeriodoId});}
        try{var r=await Sql.Ejecutar("usp_Nm_GuardarBasesLote",NominaSp.P("@PeriodoId",SqlDbType.Int,x.PeriodoId),NominaSp.P("@Version",SqlDbType.Binary,x.Version is {Length:8}?x.Version:null,8),NominaSp.P("@Filas",SqlDbType.NVarChar,NominaSp.Json(x.Filas),-1),NominaSp.P("@Fuente",SqlDbType.NVarChar,x.Fuente,1000));TempData["Mensaje"]=$"Se guardaron {r.Tables[0].Rows[0]["Guardadas"]} bases revisadas.";}
        catch(ReglaNominaException ex){TempData["Error"]=ex.Message;}
        catch(Exception ex)when(ErroresDatos.EsError(ex)){logger.LogError(ex,"Error preparando bases de nómina.");TempData["Error"]="No fue posible guardar el lote. Recarga la preparación y revisa los datos.";}
        return RedirectToAction(nameof(Preparar),new{periodoId=x.PeriodoId});
    }
    [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> CrearCalendario(int empresaId,int anio,int mes)
    {
        if(!ModelState.IsValid||anio is <2000 or >2100||mes is <1 or >12)return BadRequest();
        try{var r=await Sql.Ejecutar("usp_Nm_CrearCalendarioMes",NominaSp.P("@EmpresaId",SqlDbType.Int,empresaId),NominaSp.P("@Anio",SqlDbType.Int,anio),NominaSp.P("@Mes",SqlDbType.Int,mes));TempData["Mensaje"]=$"Calendario preparado: {r.Tables[0].Rows[0]["Creados"]} periodos nuevos en borrador.";}
        catch(ReglaNominaException ex){TempData["Error"]=ex.Message;}
        return RedirectToAction(nameof(Index),new{empresaId,mes=$"{anio:D4}-{mes:D2}"});
    }
    [HttpPost,Permiso(AccionPermiso.Aprobar)]public async Task<IActionResult> EstadoPeriodo(int periodoId,byte[] version,string operacion)
    {
        if(!ModelState.IsValid)return BadRequest();
        try{await Sql.Ejecutar("usp_Nm_CambiarPeriodo",NominaSp.P("@Id",SqlDbType.Int,periodoId),NominaSp.P("@Version",SqlDbType.Binary,version is {Length:8}?version:null,8),NominaSp.P("@Accion",SqlDbType.NVarChar,operacion,20));TempData["Mensaje"]="Estado del periodo actualizado.";}
        catch(ReglaNominaException ex){TempData["Error"]=ex.Message;}
        return RedirectToAction(nameof(Index),new{periodoId});
    }
    [HttpGet,Permiso(AccionPermiso.Exportar)]public async Task<IActionResult> ExportarMes(int empresaId,int anio,int mes)
    {
        if(anio is <2000 or >2100||mes is <1 or >12)return BadRequest();
        var tabla=(await Mes(empresaId,anio,mes)).Tables[2];
        static string Celda(string s)=>"\""+((s.TrimStart().FirstOrDefault() is '=' or '+' or '-' or '@' or '\t' or '\r' or '\n'?"'":"")+s).Replace("\"","\"\"")+"\"";
        var lineas=new List<string>{"Identificación;Colaborador;Periodos;Devengos;Deducciones;Neto calculado;Neto aprobado"};
        foreach(DataRow r in tabla.Rows)lineas.Add(string.Join(";",new[]{Celda((string)r["Identificacion"]),Celda((string)r["Nombre"]),r["Periodos"].ToString()!,((decimal)r["Devengos"]).ToString("0.00",CultureInfo.InvariantCulture),((decimal)r["Deducciones"]).ToString("0.00",CultureInfo.InvariantCulture),((decimal)r["Neto"]).ToString("0.00",CultureInfo.InvariantCulture),((decimal)r["NetoAprobado"]).ToString("0.00",CultureInfo.InvariantCulture)}));
        return File(System.Text.Encoding.UTF8.GetPreamble().Concat(System.Text.Encoding.UTF8.GetBytes(string.Join("\r\n",lineas))).ToArray(),"text/csv; charset=utf-8",$"Nomina-{anio:D4}-{mes:D2}.csv");
    }
    [HttpGet]public async Task<IActionResult> Detalle(int id)
    {
        try{return View(new ProcesoSqlVista{Tipo="Detalle",Datos=await Sql.Ejecutar("usp_Nm_ConsultarProceso",NominaSp.P("@Vista",SqlDbType.NVarChar,"Detalle",30),NominaSp.P("@Id",SqlDbType.Int,id))});}
        catch(ReglaNominaException){return NotFound();}
    }
    [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Calcular(int periodoId,byte[] version,Guid solicitud)=>Ejecutar(async()=>{
        var r=await Sql.Ejecutar("usp_Nm_Liquidar",NominaSp.P("@PeriodoId",SqlDbType.Int,periodoId),NominaSp.P("@Version",SqlDbType.Binary,version is {Length:8}?version:null,8),NominaSp.P("@Solicitud",SqlDbType.UniqueIdentifier,solicitud),NominaSp.P("@EsPrueba",SqlDbType.Bit,true));return (int?)r.Tables[0].Rows[0]["Id"];});
    [HttpPost,Permiso(AccionPermiso.Aprobar)]public Task<IActionResult> Accion(int id,byte[] version,string operacion,string motivo,Guid solicitud)=>Aplicar(id,version,operacion,motivo,solicitud);
    [HttpPost,Permiso(AccionPermiso.Anular)]public Task<IActionResult> Reversar(int id,byte[] version,string motivo,Guid solicitud)=>Aplicar(id,version,"Reversar",motivo,solicitud);
    private Task<IActionResult> Aplicar(int id,byte[] version,string operacion,string motivo,Guid solicitud)=>Ejecutar(async()=>{
        await Sql.Ejecutar("usp_Nm_AccionLiquidacion",NominaSp.P("@Id",SqlDbType.Int,id),NominaSp.P("@Version",SqlDbType.Binary,version is {Length:8}?version:null,8),NominaSp.P("@Accion",SqlDbType.NVarChar,operacion,20),NominaSp.P("@Motivo",SqlDbType.NVarChar,motivo,1000),NominaSp.P("@Solicitud",SqlDbType.UniqueIdentifier,solicitud));return id;});
}
