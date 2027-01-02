using System.Data;
using Microsoft.AspNetCore.Mvc;
using Sigav.Areas.Nomina.Models;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services.Nomina;

namespace Sigav.Areas.Nomina.Controllers;

[Area("Nomina"),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public abstract class AutomatizacionController(NominaSp sql,ILogger logger):Controller
{
    protected NominaSp Sql=>sql;
    protected static Microsoft.Data.SqlClient.SqlParameter Fecha(string nombre,DateOnly? valor)=>NominaSp.P(nombre,SqlDbType.Date,valor?.ToDateTime(TimeOnly.MinValue));
    protected static byte[]? Marca(byte[]? version)=>version is {Length:8}?version:null;
    protected async Task Guardar(Func<Task<string>> accion)
    {
        if(!ModelState.IsValid){TempData["Error"]="Revisa los campos y el formato de los valores. No se guardó ningún cambio.";return;}
        try{TempData["Mensaje"]=await accion();}
        catch(ReglaNominaException ex){TempData["Error"]=ex.Message;}
        catch(Exception ex)when(Sigav.Data.ErroresDatos.EsError(ex)){logger.LogError(ex,"No fue posible completar la operación de Nómina.");TempData["Error"]="No se pudo completar la operación. Recarga la página y revisa los datos.";}
    }
}

[Modulo("nom.liquidaciones")]
public class AutomaticaController(NominaSp sql,ILogger<AutomaticaController> logger):AutomatizacionController(sql,logger)
{
    [HttpGet]public async Task<IActionResult> Index(int periodoId)
    {
        if(!ModelState.IsValid)return BadRequest();
        try{return View(await Sql.Ejecutar("usp_Nm_PropuestaPeriodo",NominaSp.P("@PeriodoId",SqlDbType.Int,periodoId)));}
        catch(ReglaNominaException ex){TempData["Error"]=ex.Message;return RedirectToAction("Index","Liquidaciones");}
    }
    [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Aplicar(int periodoId,byte[] version,string huella,string fuente)
    {
        await Guardar(async()=>{var r=(await Sql.Ejecutar("usp_Nm_PropuestaPeriodo",NominaSp.P("@PeriodoId",SqlDbType.Int,periodoId),NominaSp.P("@Aplicar",SqlDbType.Bit,true),NominaSp.P("@Version",SqlDbType.Binary,Marca(version),8),NominaSp.P("@Huella",SqlDbType.VarChar,huella,64),NominaSp.P("@Fuente",SqlDbType.NVarChar,fuente,1000))).Tables[0].Rows[0];return $"Periodo preparado: {r["Contratos"]} contratos y {r["Novedades"]} novedades automáticas. Revisa y bloquea la captura para calcular.";});
        return RedirectToAction(nameof(Index),new{periodoId});
    }
    /// <summary>Copia las novedades de la quincena cerrada del sistema anterior para comprobar el cálculo.</summary>
    [HttpPost,Modulo("nom.novedades"),Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Traer(int periodoId)
    {
        await Guardar(async()=>{var r=(await Sql.Ejecutar("usp_Nm_TraerNovedadesOrigen",NominaSp.P("@PeriodoId",SqlDbType.Int,periodoId))).Tables[0].Rows[0];return $"Se trajeron {r["Novedades"]} novedades y {r["Ausencias"]} ausencias del sistema anterior. Revisa la propuesta y aplícala.";});
        return RedirectToAction(nameof(Index),new{periodoId});
    }
}

[Modulo("nom.condiciones")]
public class CondicionesController(NominaSp sql,ILogger<CondicionesController> logger):AutomatizacionController(sql,logger)
{
    [HttpGet]public async Task<IActionResult> Index(int? empresaId)=>ModelState.IsValid?View(await Sql.Ejecutar("usp_Nm_ConsultarCondiciones",NominaSp.P("@EmpresaId",SqlDbType.Int,empresaId))):BadRequest();
    [HttpPost,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Contrato(int empresaId,int contratoId,bool cotizaPension,byte riesgoArl,bool altoRiesgo,string fuente,byte[]? version)
    {
        await Guardar(async()=>{await Sql.Ejecutar("usp_Nm_GuardarCondicion",NominaSp.P("@ContratoId",SqlDbType.Int,contratoId),NominaSp.P("@CotizaPension",SqlDbType.Bit,cotizaPension),NominaSp.P("@RiesgoArl",SqlDbType.TinyInt,riesgoArl),NominaSp.P("@AltoRiesgo",SqlDbType.Bit,altoRiesgo),NominaSp.P("@Fuente",SqlDbType.NVarChar,fuente,1000),NominaSp.P("@Version",SqlDbType.Binary,Marca(version),8));return "Condiciones del contrato guardadas.";});
        return RedirectToAction(nameof(Index),new{empresaId});
    }
    [HttpPost,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Concepto(int empresaId,int conceptoId,decimal ibc,decimal parafiscal,decimal prestaciones,decimal vacaciones,decimal arl,string fuente,byte[]? version)
    {
        await Guardar(async()=>{await Sql.Ejecutar("usp_Nm_GuardarConceptoBase",NominaSp.P("@ConceptoId",SqlDbType.Int,conceptoId),NominaSp.P("@Ibc",SqlDbType.Decimal,ibc),NominaSp.P("@Parafiscal",SqlDbType.Decimal,parafiscal),NominaSp.P("@Prestaciones",SqlDbType.Decimal,prestaciones),NominaSp.P("@Vacaciones",SqlDbType.Decimal,vacaciones),NominaSp.P("@Arl",SqlDbType.Decimal,arl),NominaSp.P("@Fuente",SqlDbType.NVarChar,fuente,1000),NominaSp.P("@Version",SqlDbType.Binary,Marca(version),8));return "Bases del concepto guardadas.";});
        return RedirectToAction(nameof(Index),new{empresaId});
    }
    [HttpPost,Modulo("nom.reglas"),Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Reglas(int empresaId)
    {
        await Guardar(async()=>$"Reglas de 2027 completas: {(await Sql.Ejecutar("usp_Nm_CompletarReglas2027",NominaSp.P("@EmpresaId",SqlDbType.Int,empresaId))).Tables[0].Rows[0]["Creadas"]} nuevas. Las existentes se conservaron.");
        return RedirectToAction(nameof(Index),new{empresaId});
    }
    [HttpPost,Modulo("nom.reglas"),Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Reglas2026(int empresaId)
    {
        await Guardar(async()=>{var n=(int)(await Sql.Ejecutar("usp_Nm_PrepararReglas2026",NominaSp.P("@EmpresaId",SqlDbType.Int,empresaId))).Tables[0].Rows[0]["Creadas"];return n==0?"Las reglas de 2026 ya estaban completas.":$"Se crearon {n} reglas de 2026. Ya puedes calcular cualquier mes de ese año.";});
        return RedirectToAction(nameof(Index),new{empresaId});
    }
}

[Modulo("nom.ausencias")]
public class AusenciasController(NominaSp sql,ILogger<AusenciasController> logger):AutomatizacionController(sql,logger)
{
    [HttpGet]public async Task<IActionResult> Index(DateOnly? desde)=>ModelState.IsValid?View(await Sql.Ejecutar("usp_Nm_ConsultarAusencias",Fecha("@Desde",desde))):BadRequest();
    [HttpGet,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Registrar()=>View(nameof(Index),await Sql.Ejecutar("usp_Nm_ConsultarAusencias"));
    [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Registrar(int contratoId,string tipo,DateOnly inicio,DateOnly fin,int diasPrevios,string soporte,Guid solicitud)
    {
        await Guardar(async()=>{await Sql.Ejecutar("usp_Nm_RegistrarAusencia",NominaSp.P("@ContratoId",SqlDbType.Int,contratoId),NominaSp.P("@Tipo",SqlDbType.NVarChar,tipo,30),Fecha("@Inicio",inicio),Fecha("@Fin",fin),NominaSp.P("@DiasPrevios",SqlDbType.Int,diasPrevios),NominaSp.P("@Soporte",SqlDbType.NVarChar,soporte,1000),NominaSp.P("@Solicitud",SqlDbType.UniqueIdentifier,solicitud));return "Ausencia registrada. Se incluirá al preparar los periodos que toque.";});
        return RedirectToAction(nameof(Index));
    }
    /// <summary>Define cómo entra a la nómina un motivo de ausencia de Talento Humano.</summary>
    [HttpPost,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Motivo(int motivoId,string? tipo)
    {
        await Guardar(async()=>{await Sql.Ejecutar("usp_Nm_GuardarMotivoAusencia",NominaSp.P("@MotivoId",SqlDbType.Int,motivoId),NominaSp.P("@Tipo",SqlDbType.NVarChar,string.IsNullOrWhiteSpace(tipo)?null:tipo,30));return "Motivo actualizado. Aplica al preparar o recalcular un periodo.";});
        return RedirectToAction(nameof(Index));
    }
    [HttpPost,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Anular(int id,byte[] version,string motivo)
    {
        await Guardar(async()=>{await Sql.Ejecutar("usp_Nm_AnularAusencia",NominaSp.P("@Id",SqlDbType.Int,id),NominaSp.P("@Version",SqlDbType.Binary,Marca(version),8),NominaSp.P("@Motivo",SqlDbType.NVarChar,motivo,1000));return "Ausencia anulada. Vuelve a preparar los periodos abiertos que la incluían.";});
        return RedirectToAction(nameof(Index));
    }
}

[Modulo("nom.historial")]
public class HistorialController(NominaSp sql,ILogger<HistorialController> logger):AutomatizacionController(sql,logger)
{
    [HttpGet]public async Task<IActionResult> Index()=>View(await Sql.Ejecutar("usp_Nm_ConsultarHistorial"));
    [HttpGet]public async Task<IActionResult> Detalle(int id)
    {
        try{return View(await Sql.Ejecutar("usp_Nm_ConsultarHistorial",NominaSp.P("@NominaId",SqlDbType.Int,id)));}
        catch(ReglaNominaException){return NotFound();}
    }
    /// <summary>Ventana flotante con lo pagado a una persona en una quincena importada.</summary>
    [HttpGet]public async Task<IActionResult> Empleado(int id,int contrato)
    {
        if(!ModelState.IsValid)return BadRequest();
        try{return PartialView("_PagoAnterior",await Sql.Ejecutar("usp_Nm_ConsultarHistorial",NominaSp.P("@NominaId",SqlDbType.Int,id),NominaSp.P("@Contrato",SqlDbType.Int,contrato)));}
        catch(ReglaNominaException){return NotFound();}
    }
    /// <summary>Ventana flotante que compara los conceptos de una persona en SIGAV y en el sistema anterior.</summary>
    [HttpGet]public async Task<IActionResult> Comparar(int empresaId,int anio,int mes,int? contratoId,int? origen)
    {
        if(!ModelState.IsValid||contratoId==null&&origen==null)return BadRequest();
        try{return PartialView("_CompararEmpleado",await Sql.Ejecutar("usp_Nm_ValidarMes",NominaSp.P("@EmpresaId",SqlDbType.Int,empresaId),NominaSp.P("@Anio",SqlDbType.Int,anio),NominaSp.P("@Mes",SqlDbType.Int,mes),NominaSp.P("@ContratoId",SqlDbType.Int,contratoId),NominaSp.P("@Origen",SqlDbType.Int,origen)));}
        catch(ReglaNominaException){return NotFound();}
    }
    /// <summary>Compara el mes calculado en SIGAV con lo pagado en el sistema anterior.</summary>
    [HttpGet]public async Task<IActionResult> Validar(int? empresaId,DateOnly? mes)
    {
        if(!ModelState.IsValid)return BadRequest();
        var fecha=mes??DateOnly.FromDateTime(DateTime.Today);
        try{ViewData["Mes"]=fecha;return View(await Sql.Ejecutar("usp_Nm_ValidarMes",NominaSp.P("@EmpresaId",SqlDbType.Int,empresaId),NominaSp.P("@Anio",SqlDbType.Int,fecha.Year),NominaSp.P("@Mes",SqlDbType.Int,fecha.Month)));}
        catch(ReglaNominaException ex){TempData["Error"]=ex.Message;return RedirectToAction(nameof(Index));}
    }
}

[Modulo("nom.retiro")]
public class RetiroController(NominaSp sql,ILogger<RetiroController> logger):AutomatizacionController(sql,logger)
{
    [HttpGet]public async Task<IActionResult> Index(int? contratoId,DateOnly? retiro,string? causa,decimal? variable,decimal? diasVacaciones,DateOnly? desdePrima,DateOnly? desdeCesantias,string? dias)
    {
        if(ModelState.IsValid&&contratoId.HasValue)
            try{return View(await Sql.Ejecutar("usp_Nm_SimularRetiro",NominaSp.P("@ContratoId",SqlDbType.Int,contratoId),Fecha("@Retiro",retiro),NominaSp.P("@Causa",SqlDbType.NVarChar,causa,30),NominaSp.P("@Variable",SqlDbType.Decimal,variable),NominaSp.P("@DiasVacaciones",SqlDbType.Decimal,diasVacaciones),Fecha("@DesdePrima",desdePrima),Fecha("@DesdeCesantias",desdeCesantias),NominaSp.P("@IncluyeDias",SqlDbType.Bit,dias=="si")));}
            catch(ReglaNominaException ex){ModelState.AddModelError("",ex.Message);}
        return View(await Sql.Ejecutar("usp_Nm_SimularRetiro"));
    }
}
