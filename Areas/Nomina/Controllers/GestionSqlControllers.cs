using Microsoft.AspNetCore.Mvc;
using Sigav.Areas.Nomina.Models;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services.Nomina;
using System.Data;
using System.Text;

namespace Sigav.Areas.Nomina.Controllers;

[Area("Nomina"),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public abstract class GestionSqlController(NominaSp sql,ILogger logger):Controller
{
    protected NominaSp Sql=>sql;
    protected static Microsoft.Data.SqlClient.SqlParameter Fecha(string nombre,DateOnly valor)=>NominaSp.P(nombre,SqlDbType.Date,valor.ToDateTime(TimeOnly.MinValue));
    protected async Task<IActionResult> Listar(string vista,int? id=null,int? contratoId=null,DateOnly? corte=null,string? plantilla=null)
    {
        if(!ModelState.IsValid)return BadRequest("Revisa los filtros y las fechas de consulta.");
        try{return View(plantilla??"~/Areas/Nomina/Views/Gestion/Index.cshtml",new ProcesoSqlVista{Tipo=vista,Seleccionado=id,Datos=await sql.Ejecutar("usp_Nm_ConsultarGestion",NominaSp.P("@Vista",SqlDbType.NVarChar,vista,30),NominaSp.P("@Id",SqlDbType.Int,id),NominaSp.P("@ContratoId",SqlDbType.Int,contratoId),NominaSp.P("@Corte",SqlDbType.Date,corte?.ToDateTime(TimeOnly.MinValue)))});}
        catch(ReglaNominaException){return NotFound();}
    }
    protected async Task<IActionResult> Procesar(Func<Task<int?>> ejecutar,string? destino=null)
    {
        if(!ModelState.IsValid){TempData["Error"]="Revisa los campos y el formato de los valores.";return RedirectToAction("Index");}
        try{var id=await ejecutar();TempData["Mensaje"]="Operación registrada correctamente.";return destino!=null&&id.HasValue?RedirectToAction("Detalle",destino,new{id=id.Value}):RedirectToAction("Index");}
        catch(ReglaNominaException ex){TempData["Error"]=ex.Message;}
        catch(Exception ex)when(Sigav.Data.ErroresDatos.EsError(ex)){logger.LogError(ex,"No fue posible ejecutar la gestión de Nómina.");TempData["Error"]="No se pudo completar la operación. Revisa los datos y vuelve a consultar.";}
        return RedirectToAction("Index");
    }
    protected FileContentResult Csv(DataTable tabla,string nombre)
    {
        static string Celda(object valor){var s=Convert.ToString(valor,System.Globalization.CultureInfo.InvariantCulture)??"";if(s.Length>0&&(s[0] is '\t' or '\r' or '\n'||"=+-@".Contains(s.TrimStart().FirstOrDefault())))s="'"+s;return "\""+s.Replace("\"","\"\"")+"\"";}
        var filas=new[]{string.Join(";",tabla.Columns.Cast<DataColumn>().Select(c=>Celda(c.ColumnName)))}.Concat(tabla.Rows.Cast<DataRow>().Select(r=>string.Join(";",r.ItemArray.Select(v=>Celda(v??"")))));
        var texto=string.Join("\r\n",filas);return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(texto)).ToArray(),"text/csv; charset=utf-8",nombre);
    }
}

[Modulo("nom.obligaciones")]
public class ObligacionesController(NominaSp sql,ILogger<ObligacionesController> logger):GestionSqlController(sql,logger)
{
    [HttpGet]public Task<IActionResult> Index()=>Listar("Obligaciones");
    [HttpGet,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Registrar()=>Index();
    [HttpGet]public Task<IActionResult> Detalle(int id)=>Listar("DetalleObligacion",id,plantilla:"~/Areas/Nomina/Views/Gestion/Obligacion.cshtml");
    [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Registrar(ObligacionEntrada x)=>Procesar(async()=>{var d=await Sql.Ejecutar("usp_Nm_RegistrarObligacion",NominaSp.P("@ContratoId",SqlDbType.Int,x.ContratoId),NominaSp.P("@ConceptoId",SqlDbType.Int,x.ConceptoId),NominaSp.P("@Tipo",SqlDbType.NVarChar,x.Tipo,20),NominaSp.P("@Tercero",SqlDbType.NVarChar,x.Tercero,150),NominaSp.P("@Referencia",SqlDbType.NVarChar,x.Referencia,100),NominaSp.P("@Capital",SqlDbType.Decimal,x.Capital),NominaSp.P("@Cuota",SqlDbType.Decimal,x.Cuota),Fecha("@Desde",x.Desde),NominaSp.P("@Hasta",SqlDbType.Date,x.Hasta?.ToDateTime(TimeOnly.MinValue)),NominaSp.P("@Soporte",SqlDbType.NVarChar,x.Soporte,1000));return (int?)d.Tables[0].Rows[0]["Id"];},"Obligaciones");
    [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Programar(int obligacionId,int periodoId,byte[] version,Guid solicitud)=>Procesar(async()=>{await Sql.Ejecutar("usp_Nm_ProgramarCuota",NominaSp.P("@ObligacionId",SqlDbType.Int,obligacionId),NominaSp.P("@PeriodoId",SqlDbType.Int,periodoId),NominaSp.P("@Version",SqlDbType.Binary,version,8),NominaSp.P("@Solicitud",SqlDbType.UniqueIdentifier,solicitud));return obligacionId;},"Obligaciones");
    [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Abonar(int obligacionId,int? cuotaId,DateOnly fecha,decimal valor,string referencia,string soporte,Guid solicitud)=>Procesar(async()=>{await Sql.Ejecutar("usp_Nm_AbonarObligacion",NominaSp.P("@ObligacionId",SqlDbType.Int,obligacionId),NominaSp.P("@CuotaId",SqlDbType.Int,cuotaId),Fecha("@Fecha",fecha),NominaSp.P("@Valor",SqlDbType.Decimal,valor),NominaSp.P("@Referencia",SqlDbType.NVarChar,referencia,100),NominaSp.P("@Soporte",SqlDbType.NVarChar,soporte,1000),NominaSp.P("@Solicitud",SqlDbType.UniqueIdentifier,solicitud));return obligacionId;},"Obligaciones");
    [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> CancelarCuota(int id,int obligacionId,byte[] version,string motivo)=>Procesar(async()=>{await Sql.Ejecutar("usp_Nm_CancelarCuota",NominaSp.P("@Id",SqlDbType.Int,id),NominaSp.P("@Version",SqlDbType.Binary,version,8),NominaSp.P("@Motivo",SqlDbType.NVarChar,motivo,1000));return obligacionId;},"Obligaciones");
}

[Modulo("nom.saldos")]
public class SaldosController(NominaSp sql,ILogger<SaldosController> logger):GestionSqlController(sql,logger)
{
    [HttpGet]public Task<IActionResult> Index(int? contratoId,DateOnly? corte)=>Listar("Saldos",contratoId:contratoId,corte:corte);
    [HttpGet,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Registrar()=>Index(null,null);
    [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Registrar(MovimientoSaldoEntrada x)=>Procesar(async()=>{await Sql.Ejecutar("usp_Nm_RegistrarSaldo",NominaSp.P("@ContratoId",SqlDbType.Int,x.ContratoId),NominaSp.P("@Tipo",SqlDbType.NVarChar,x.Tipo,30),Fecha("@Fecha",x.Fecha),NominaSp.P("@Valor",SqlDbType.Decimal,x.Valor),NominaSp.P("@Referencia",SqlDbType.NVarChar,x.Referencia,100),NominaSp.P("@Soporte",SqlDbType.NVarChar,x.Soporte,1000),NominaSp.P("@Solicitud",SqlDbType.UniqueIdentifier,x.Solicitud));return null;});
    [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Reversar(int id,DateOnly fecha,string motivo,Guid solicitud)=>Procesar(async()=>{await Sql.Ejecutar("usp_Nm_ReversarSaldo",NominaSp.P("@Id",SqlDbType.Int,id),Fecha("@Fecha",fecha),NominaSp.P("@Motivo",SqlDbType.NVarChar,motivo,1000),NominaSp.P("@Solicitud",SqlDbType.UniqueIdentifier,solicitud));return null;});
}

[Modulo("nom.vacaciones")]
public class VacacionesController(NominaSp sql,ILogger<VacacionesController> logger):GestionSqlController(sql,logger)
{
    [HttpGet]public Task<IActionResult> Index()=>Listar("Vacaciones");
    [HttpGet,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Registrar()=>Index();
    [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Registrar(VacacionEntrada x)=>Procesar(async()=>{await Sql.Ejecutar("usp_Nm_SolicitarVacaciones",NominaSp.P("@ContratoId",SqlDbType.Int,x.ContratoId),Fecha("@Inicio",x.Inicio),Fecha("@Fin",x.Fin),NominaSp.P("@Dias",SqlDbType.Decimal,x.Dias),NominaSp.P("@Soporte",SqlDbType.NVarChar,x.Soporte,1000),NominaSp.P("@Solicitud",SqlDbType.UniqueIdentifier,x.Solicitud));return null;});
    [HttpPost,Permiso(AccionPermiso.Aprobar)]public Task<IActionResult> Accion(int id,byte[] version,string operacion,string motivo,Guid solicitud)=>Procesar(async()=>{await Sql.Ejecutar("usp_Nm_AccionVacaciones",NominaSp.P("@Id",SqlDbType.Int,id),NominaSp.P("@Version",SqlDbType.Binary,version,8),NominaSp.P("@Accion",SqlDbType.NVarChar,operacion,20),NominaSp.P("@Motivo",SqlDbType.NVarChar,motivo,1000),NominaSp.P("@Solicitud",SqlDbType.UniqueIdentifier,solicitud));return null;});
}

[Modulo("nom.contabilidad")]
public class ContabilidadController(NominaSp sql,ILogger<ContabilidadController> logger):GestionSqlController(sql,logger)
{
    [HttpGet]public Task<IActionResult> Index(int? editar)=>Listar("Contabilidad",editar);
    [HttpGet,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Registrar()=>Index(null);
    [HttpGet]public Task<IActionResult> Detalle(int id)=>Listar("DetalleAsiento",id,plantilla:"~/Areas/Nomina/Views/Gestion/Asiento.cshtml");
    [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Registrar(MapaContableEntrada x)=>Procesar(async()=>{await Sql.Ejecutar("usp_Nm_GuardarMapaContable",NominaSp.P("@Id",SqlDbType.Int,x.Id),NominaSp.P("@Version",SqlDbType.Binary,x.Version,8),NominaSp.P("@EmpresaId",SqlDbType.Int,x.EmpresaId),NominaSp.P("@ConceptoId",SqlDbType.Int,x.ConceptoId),NominaSp.P("@CuentaDebito",SqlDbType.NVarChar,x.CuentaDebito,30),NominaSp.P("@CuentaCredito",SqlDbType.NVarChar,x.CuentaCredito,30),NominaSp.P("@Soporte",SqlDbType.NVarChar,x.Soporte,1000));return null;});
    [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Generar(int liquidacionId,byte[] version)=>Procesar(async()=>{var d=await Sql.Ejecutar("usp_Nm_GenerarAsiento",NominaSp.P("@LiquidacionId",SqlDbType.Int,liquidacionId),NominaSp.P("@Version",SqlDbType.Binary,version,8));return (int?)d.Tables[0].Rows[0]["Id"];},"Contabilidad");
    [HttpGet,Permiso(AccionPermiso.Exportar)]public async Task<IActionResult> Exportar(int id){try{var d=await Sql.Ejecutar("usp_Nm_ConsultarGestion",NominaSp.P("@Vista",SqlDbType.NVarChar,"DetalleAsiento",30),NominaSp.P("@Id",SqlDbType.Int,id));return Csv(d.Tables[1],"asiento-interno-"+id+".csv");}catch(ReglaNominaException){return NotFound();}}
}

[Modulo("nom.comprobantes")]
public class ComprobantesController(NominaSp sql,ILogger<ComprobantesController> logger):GestionSqlController(sql,logger)
{
    [HttpGet]public Task<IActionResult> Index()=>Listar("Comprobantes");
    [HttpGet]public async Task<IActionResult> Detalle(int liquidacionId,int? empleadoLiquidacionId)
    {try{return View(new ProcesoSqlVista{Tipo="Comprobante",Datos=await Sql.Ejecutar("usp_Nm_Comprobante",NominaSp.P("@LiquidacionId",SqlDbType.Int,liquidacionId),NominaSp.P("@EmpleadoLiquidacionId",SqlDbType.Int,empleadoLiquidacionId))});}catch(ReglaNominaException){return NotFound();}}
    [HttpGet,Permiso(AccionPermiso.Exportar)]public async Task<IActionResult> Exportar(int liquidacionId,int? empleadoLiquidacionId)
    {try{var d=await Sql.Ejecutar("usp_Nm_Comprobante",NominaSp.P("@LiquidacionId",SqlDbType.Int,liquidacionId),NominaSp.P("@EmpleadoLiquidacionId",SqlDbType.Int,empleadoLiquidacionId));return Csv(d.Tables[1],"resultado-interno-"+liquidacionId+".csv");}catch(ReglaNominaException){return NotFound();}}
}
