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
        static string Celda(object valor){if(valor is decimal d)valor=d/1.0000000000000000000000000000m;var s=Convert.ToString(valor,System.Globalization.CultureInfo.InvariantCulture)??"";if(s.Length>0&&(s[0] is '\t' or '\r' or '\n'||"=+-@".Contains(s.TrimStart().FirstOrDefault())))s="'"+s;return "\""+s.Replace("\"","\"\"")+"\"";}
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
    [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Registrar(ObligacionEntrada x)=>Procesar(async()=>{var d=await Sql.Ejecutar("usp_Nm_RegistrarObligacion",NominaSp.P("@ContratoId",SqlDbType.Int,x.ContratoId),NominaSp.P("@ConceptoId",SqlDbType.Int,x.ConceptoId),NominaSp.P("@Tipo",SqlDbType.NVarChar,x.Tipo,20),NominaSp.P("@Tercero",SqlDbType.NVarChar,x.Tercero,150),NominaSp.P("@Referencia",SqlDbType.NVarChar,x.Referencia,100),NominaSp.P("@Capital",SqlDbType.Decimal,x.Capital),NominaSp.P("@Cuota",SqlDbType.Decimal,x.Cuota),Fecha("@Desde",x.Desde),NominaSp.P("@Hasta",SqlDbType.Date,x.Hasta?.ToDateTime(TimeOnly.MinValue)),NominaSp.P("@Soporte",SqlDbType.NVarChar,x.Soporte,1000),NominaSp.P("@Frecuencia",SqlDbType.NVarChar,x.Frecuencia,20));return (int?)d.Tables[^1].Rows[0]["Id"];},"Obligaciones");
    [HttpPost,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> ProgramarPeriodo(int periodoId)
    {
        try{var r=await Sql.Ejecutar("usp_Nm_ProgramarCuotasPeriodo",NominaSp.P("@PeriodoId",SqlDbType.Int,periodoId));TempData["Mensaje"]=$"Cuotas programadas: {r.Tables[0].Rows[0]["Programadas"]}. Las que ya existían se conservaron.";}
        catch(ReglaNominaException ex){TempData["Error"]=ex.Message;}
        return RedirectToAction(nameof(Index));
    }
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
    [HttpGet]public async Task<IActionResult> Revision(int? empresaId)=>ModelState.IsValid?View("~/Areas/Nomina/Views/Gestion/Revision.cshtml",new ProcesoSqlVista{Tipo="Revision",Seleccionado=empresaId,Datos=await Sql.Ejecutar("usp_Nm_RevisarContabilidad",NominaSp.P("@EmpresaId",SqlDbType.Int,empresaId))}):BadRequest();
    [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Sugeridas(int empresaId,string soporte)=>Revisar(async()=>{var r=(await Sql.Ejecutar("usp_Nm_CargarCuentasSugeridas",NominaSp.P("@EmpresaId",SqlDbType.Int,empresaId),NominaSp.P("@Soporte",SqlDbType.NVarChar,soporte,1000))).Tables[0].Rows[0];return $"Se agregaron {r["Conceptos"]} conceptos y {r["Centros"]} cuentas por centro de costo.";});
    [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Centro(int mapaId,int centroCostoId,string? cuentaDebito,string motivo)=>Revisar(async()=>{await Sql.Ejecutar("usp_Nm_GuardarCuentaCentro",NominaSp.P("@MapaId",SqlDbType.Int,mapaId),NominaSp.P("@CentroCostoId",SqlDbType.Int,centroCostoId),NominaSp.P("@CuentaDebito",SqlDbType.NVarChar,cuentaDebito,30),NominaSp.P("@Motivo",SqlDbType.NVarChar,motivo,1000));return "Cuenta del centro de costo guardada.";});
    private async Task<IActionResult> Revisar(Func<Task<string>> accion)
    {
        if(!ModelState.IsValid)TempData["Error"]="Revisa los campos. No se guardó ningún cambio.";
        else try{TempData["Mensaje"]=await accion();}catch(ReglaNominaException ex){TempData["Error"]=ex.Message;}
        return RedirectToAction(nameof(Revision));
    }
    [HttpGet,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Registrar()=>Index(null);
    [HttpGet]public Task<IActionResult> Detalle(int id)=>Listar("DetalleAsiento",id,plantilla:"~/Areas/Nomina/Views/Gestion/Asiento.cshtml");
    [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Registrar(MapaContableEntrada x)=>Procesar(async()=>{await Sql.Ejecutar("usp_Nm_GuardarMapaContable",NominaSp.P("@Id",SqlDbType.Int,x.Id),NominaSp.P("@Version",SqlDbType.Binary,x.Version,8),NominaSp.P("@EmpresaId",SqlDbType.Int,x.EmpresaId),NominaSp.P("@ConceptoId",SqlDbType.Int,x.ConceptoId),NominaSp.P("@CuentaDebito",SqlDbType.NVarChar,x.CuentaDebito,30),NominaSp.P("@CuentaCredito",SqlDbType.NVarChar,x.CuentaCredito,30),NominaSp.P("@TerceroCredito",SqlDbType.NVarChar,x.TerceroCredito,20),NominaSp.P("@TerceroFijo",SqlDbType.NVarChar,x.TerceroFijo,30),NominaSp.P("@Soporte",SqlDbType.NVarChar,x.Soporte,1000));return null;});
    [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Generar(int liquidacionId,byte[] version)=>Procesar(async()=>{var d=await Sql.Ejecutar("usp_Nm_GenerarAsiento",NominaSp.P("@LiquidacionId",SqlDbType.Int,liquidacionId),NominaSp.P("@Version",SqlDbType.Binary,version,8));return (int?)d.Tables[0].Rows[0]["Id"];},"Contabilidad");
    [HttpGet,Permiso(AccionPermiso.Exportar)]public async Task<IActionResult> Exportar(int id){try{var d=await Sql.Ejecutar("usp_Nm_ConsultarGestion",NominaSp.P("@Vista",SqlDbType.NVarChar,"DetalleAsiento",30),NominaSp.P("@Id",SqlDbType.Int,id));return Csv(d.Tables[1],"asiento-nomina-"+id+".csv");}catch(ReglaNominaException){return NotFound();}}
}

[Modulo("nom.comprobantes")]
public class ComprobantesController(NominaSp sql,EnvioComprobanteService envios,FirmaNominaService firma,ILogger<ComprobantesController> logger):GestionSqlController(sql,logger)
{
    /// <summary>Colaboradores con resultados en el mes; sin mes, abre el último calculado.</summary>
    [HttpGet]public async Task<IActionResult> Index(int? empresaId,string? mes,string? estado,string? buscar)
    {
        DateOnly corte=default;
        if(!ModelState.IsValid||!string.IsNullOrEmpty(mes)&&(!DateOnly.TryParseExact(mes+"-01","yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out corte)||corte.Year is <2000 or >2100))return BadRequest("Revisa el periodo de consulta.");
        ViewData["Estado"]=estado;ViewData["Buscar"]=buscar;
        return View(await Sql.Ejecutar("usp_Nm_ComprobantesMes",NominaSp.P("@EmpresaId",SqlDbType.Int,empresaId),NominaSp.P("@Mes",SqlDbType.Date,corte==default?null:corte.ToDateTime(TimeOnly.MinValue)),NominaSp.P("@Estado",SqlDbType.NVarChar,string.IsNullOrEmpty(estado)?null:estado,20),NominaSp.P("@Buscar",SqlDbType.NVarChar,buscar,100)));
    }
    /// <summary>Documento soporte en XML de un colaborador, o de los elegidos o todo el mes en un ZIP. No lo transmite a la DIAN.</summary>
    [HttpPost,Permiso(AccionPermiso.Exportar)]public async Task<IActionResult> Xml(int empresaId,DateOnly mes,int? contratoId,int[]? contratos=null)
    {
        if(!ModelState.IsValid)return BadRequest();
        try
        {
            var filas=new List<DataRow>();
            foreach(var c in contratoId==null&&contratos?.Length>0?contratos.Distinct().Select(x=>(int?)x):[contratoId])filas.AddRange((await Sql.Ejecutar("usp_Nm_PrepararNominaElectronica",NominaSp.P("@EmpresaId",SqlDbType.Int,empresaId),Fecha("@Mes",mes),NominaSp.P("@ContratoId",SqlDbType.Int,c))).Tables[0].Rows.Cast<DataRow>());
            static byte[] Contenido(DataRow r)=>Encoding.UTF8.GetBytes("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n"+(r["XmlFirmado"] as string??(string)r["Xml"]));
            static string Nombre(DataRow r)=>$"{r["Numero"]}-{r["Identificacion"]}.xml";
            if(contratoId!=null){Response.Headers["X-Documento"]=(string)filas[0]["Numero"];if(filas[0]["XmlFirmado"] is string)Response.Headers["X-Firmado"]="1";return File(Contenido(filas[0]),"application/xml",Nombre(filas[0]));}
            using var destino=new MemoryStream();
            using(var zip=new System.IO.Compression.ZipArchive(destino,System.IO.Compression.ZipArchiveMode.Create,true))foreach(var r in filas){await using var entrada=zip.CreateEntry(Nombre(r)).Open();await entrada.WriteAsync(Contenido(r));}
            return File(destino.ToArray(),"application/zip",$"nomina-electronica-{mes:yyyy-MM}.zip");
        }
        catch(ReglaNominaException ex)
        {
            if(Request.Headers.Accept.ToString().Contains("application/json"))return BadRequest(new{mensaje=ex.Message});
            TempData["Error"]=ex.Message;return RedirectToAction(nameof(Index),new{empresaId,mes=mes.ToString("yyyy-MM")});
        }
    }
    /// <summary>Envía un comprobante. La pantalla llama una vez por colaborador para mostrar el avance.</summary>
    [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Enviar(int empresaId,DateOnly mes,int contratoId,Guid solicitud)
    {
        if(!ModelState.IsValid)return BadRequest(new{mensaje="Recarga la página antes de enviar."});
        try{return Json(new{correo=await envios.Enviar(ControllerContext,empresaId,mes,contratoId,solicitud,HttpContext.RequestAborted)});}
        catch(Exception ex)when(ex is ReglaNominaException or Sigav.Services.TalentoHumano.ReglaThException){return BadRequest(new{mensaje=ex.Message});}
    }
    [HttpGet]public async Task<IActionResult> Configuracion(int? empresaId)=>ModelState.IsValid&&await Sql.Ejecutar("usp_Nm_ConsultarNominaElectronica",NominaSp.P("@EmpresaId",SqlDbType.Int,empresaId)) is {} d&&d.Tables[0].Rows.Count>0?View(d):NotFound();
    [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Configuracion(ConfiguracionComprobantes x)=>Guardar(x.EmpresaId,async()=>{await Sql.Ejecutar("usp_Nm_GuardarNominaElectronica",NominaSp.P("@EmpresaId",SqlDbType.Int,x.EmpresaId),NominaSp.P("@Version",SqlDbType.Binary,x.Version,8),NominaSp.P("@Prefijo",SqlDbType.NVarChar,x.Prefijo,10),NominaSp.P("@Siguiente",SqlDbType.Int,x.Siguiente),NominaSp.P("@Ambiente",SqlDbType.NVarChar,x.Ambiente,1),NominaSp.P("@MunicipioId",SqlDbType.Int,x.MunicipioId),NominaSp.P("@ExigeAprobada",SqlDbType.NVarChar,x.ExigeAprobada,1),NominaSp.P("@Asunto",SqlDbType.NVarChar,x.Asunto,150),NominaSp.P("@Mensaje",SqlDbType.NVarChar,x.Mensaje,2000),NominaSp.P("@MetodoPago",SqlDbType.NVarChar,x.MetodoPago,3));return "Configuración guardada.";});
    [HttpPost,Permiso(AccionPermiso.Editar),RequestSizeLimit(1_000_000)]public Task<IActionResult> Firma(FirmaComprobantes x)=>Guardar(x.EmpresaId,async()=>{await firma.Configurar(x);return "Software y certificado guardados.";});
    /// <summary>Agrega CUNE, código QR y firma a los XML del mes. No los transmite.</summary>
    [HttpPost,Permiso(AccionPermiso.Aprobar)]public async Task<IActionResult> Firmar(int empresaId,DateOnly mes)
    {
        if(!ModelState.IsValid)return BadRequest();
        try{var n=await firma.FirmarMes(empresaId,mes);TempData["Mensaje"]=n==0?"Los XML del mes ya estaban firmados.":n==1?"Se firmó un XML. No se ha enviado a la DIAN.":$"Se firmaron {n} XML. No se han enviado a la DIAN.";}
        catch(ReglaNominaException ex){TempData["Error"]=ex.Message;}
        return RedirectToAction(nameof(Index),new{empresaId,mes=mes.ToString("yyyy-MM")});
    }
    [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Conceptos(int empresaId,int[] id,string?[] etiqueta)=>Guardar(empresaId,async()=>
    {
        if(id.Length==0||id.Length!=etiqueta.Length)throw new ReglaNominaException("Recarga la página antes de guardar la clasificación.");
        var n=(int)(await Sql.Ejecutar("usp_Nm_GuardarConceptosElectronicos",NominaSp.P("@Conceptos",SqlDbType.NVarChar,NominaSp.Json(id.Zip(etiqueta,(i,e)=>new{Id=i,Etiqueta=e??""})),-1))).Tables[0].Rows[0]["Cambios"];
        return n==0?"La clasificación no tenía cambios.":n==1?"Se cambió la clasificación de un concepto.":$"Se cambió la clasificación de {n} conceptos.";
    });
    private async Task<IActionResult> Guardar(int empresaId,Func<Task<string>> accion)
    {
        if(!ModelState.IsValid)TempData["Error"]="Revisa los campos. No se guardó ningún cambio.";
        else try{TempData["Mensaje"]=await accion();}catch(ReglaNominaException ex){TempData["Error"]=ex.Message;}
        return RedirectToAction(nameof(Configuracion),new{empresaId});
    }
    private Task<DataSet> Leer(int liquidacionId,int? empleadoLiquidacionId,bool delMes)=>Sql.Ejecutar("usp_Nm_Comprobante",NominaSp.P("@LiquidacionId",SqlDbType.Int,liquidacionId),NominaSp.P("@EmpleadoLiquidacionId",SqlDbType.Int,empleadoLiquidacionId),NominaSp.P("@DelMes",SqlDbType.Bit,delMes));
    [HttpGet]public async Task<IActionResult> Detalle(int liquidacionId,int? empleadoLiquidacionId)
    {
        try
        {
            var d=await Leer(liquidacionId,empleadoLiquidacionId,false);var c=d.Tables[0].Rows[0];
            return View("VisorComprobantes",new VisorComprobantes("Comprobantes de nómina",$"Periodo {c["Periodo"]} · {ComprobantePago.Rango((DateTime)c["Desde"],(DateTime)c["Hasta"])} · {c["Estado"]}",ComprobantePago.Nomina(d),Url.Action("Index",new{mes=((DateTime)c["Hasta"]).ToString("yyyy-MM")})!,Url.Action("Exportar",new{liquidacionId,empleadoLiquidacionId}),(string)c["Estado"] is "Reversada" or "Sustituida"?null:Url.Action("Mes",new{liquidacionId,empleadoLiquidacionId})));
        }
        catch(ReglaNominaException){return NotFound();}
    }
    /// <summary>Un solo comprobante por contrato con todas las quincenas del mes de esa liquidación.</summary>
    [HttpGet]public async Task<IActionResult> Mes(int liquidacionId,int? empleadoLiquidacionId,bool soloContrato=false,string? seleccion=null)
    {
        var elegidos=(seleccion??"").Split(',',StringSplitOptions.RemoveEmptyEntries).Select(x=>int.TryParse(x,out var n)?n:0).ToHashSet();
        try
        {
            var d=await Leer(liquidacionId,empleadoLiquidacionId,true);var c=d.Tables[0].Rows.Cast<DataRow>().ToList();
            // Desde el listado se abre un contrato; la persona puede tener otro en el mismo mes.
            var hojas=ComprobantePago.Nomina(d,true);if(soloContrato&&hojas.Where(h=>h.Id==empleadoLiquidacionId).ToList() is {Count:1} una)hojas=una;
            if(elegidos.Count>0){hojas=hojas.Where(h=>elegidos.Contains(h.Id)).ToList();if(hojas.Count==0)return NotFound();}
            return View("VisorComprobantes",new VisorComprobantes(hojas.Count==1?"Comprobante final del mes":"Comprobantes del mes",$"{ComprobantePago.Rango(c.Min(r=>(DateTime)r["Desde"]),c.Max(r=>(DateTime)r["Hasta"]))} · {string.Join(" y ",c.Select(r=>$"{r["Periodo"]} {((string)r["Estado"]).ToLower()}"))}",hojas,Url.Action("Index",new{mes=c.Max(r=>(DateTime)r["Hasta"]).ToString("yyyy-MM")})!,elegidos.Count>0?null:Url.Action("Exportar",new{liquidacionId,empleadoLiquidacionId,delMes=true})));
        }
        catch(ReglaNominaException){return NotFound();}
    }
    [HttpGet,Permiso(AccionPermiso.Exportar)]public async Task<IActionResult> Exportar(int liquidacionId,int? empleadoLiquidacionId,bool delMes=false)
    {
        try
        {
            var d=await Leer(liquidacionId,empleadoLiquidacionId,delMes);if(!delMes)return Csv(d.Tables[1],"comprobante-nomina-"+liquidacionId+".csv");
            var tabla=new DataTable();foreach(var n in new[]{"Identificacion","Nombre","Contrato","Periodo","Codigo","Concepto","Naturaleza","Cantidad"})tabla.Columns.Add(n);tabla.Columns.Add("Valor",typeof(decimal));
            foreach(var h in ComprobantePago.Nomina(d,true))foreach(var (tipo,lineas) in new[]{("Devengo",h.Devengos),("Deduccion",h.Deducciones)})foreach(var l in lineas)tabla.Rows.Add(h.Identificacion,h.Nombre,h.Datos.FirstOrDefault(x=>x.Nombre=="Contrato").Valor,h.Periodo,l.Codigo,l.Nombre,tipo,l.Cantidad,l.Valor);
            return Csv(tabla,$"comprobantes-mes-{d.Tables[0].Rows[0]["Hasta"]:yyyyMM}.csv");
        }
        catch(ReglaNominaException){return NotFound();}
    }
}
