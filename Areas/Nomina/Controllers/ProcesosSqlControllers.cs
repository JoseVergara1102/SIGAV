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
        try{ViewData["Contable"]=await Contable(empresaId,fecha.Year,fecha.Month);return View("Index",new MesNominaVista{Anio=fecha.Year,Mes=fecha.Month,EmpresaId=empresaId.Value,Datos=await Mes(empresaId.Value,fecha.Year,fecha.Month)});}
        catch(ReglaNominaException ex){return BadRequest(ex.Message);}
    }
    private Task<DataSet> Mes(int empresaId,int anio,int mes)=>Sql.Ejecutar("usp_Nm_ConsultarMes",NominaSp.P("@EmpresaId",SqlDbType.Int,empresaId),NominaSp.P("@Anio",SqlDbType.Int,anio),NominaSp.P("@Mes",SqlDbType.Int,mes));
    private async Task<EstadoContableVista> Contable(int? empresaId,int? anio,int? mes,int? liquidacionId=null)=>new(await Sql.Ejecutar("usp_Nm_EstadoContable",NominaSp.P("@EmpresaId",SqlDbType.Int,empresaId),NominaSp.P("@Anio",SqlDbType.Int,anio),NominaSp.P("@Mes",SqlDbType.Int,mes),NominaSp.P("@LiquidacionId",SqlDbType.Int,liquidacionId)));
    /// <summary>Contabiliza una sola parte: nómina, provisiones o parafiscales. El proceso vive en usp_Nm_ContabilizarParte.</summary>
    [HttpPost,Permiso(AccionPermiso.Aprobar)]public async Task<IActionResult> Contabilizar(string parte,int empresaId,int anio,int mes,int? liquidacionId)
    {
        var elegida=EstadoContableVista.Partes.FirstOrDefault(p=>p.Hecho==parte);
        if(!ModelState.IsValid||elegida.Hecho==null)return BadRequest();
        try
        {
            var filas=(await Sql.Ejecutar("usp_Nm_ContabilizarParte",NominaSp.P("@Parte",SqlDbType.NVarChar,parte,20),NominaSp.P("@EmpresaId",SqlDbType.Int,empresaId),NominaSp.P("@Anio",SqlDbType.Int,anio),NominaSp.P("@Mes",SqlDbType.Int,mes),NominaSp.P("@LiquidacionId",SqlDbType.Int,liquidacionId))).Tables.Cast<DataTable>().Last().Rows.Cast<DataRow>().ToList();
            var hechas=filas.Where(f=>(bool)f["Contabilizado"]).Select(f=>$"{f["Periodo"]} en el comprobante {f["Documento"]}").ToList();
            var fallas=filas.Where(f=>!(bool)f["Contabilizado"]).Select(f=>$"{f["Periodo"]}: {f["Mensaje"]}").ToList();
            if(hechas.Count>0)TempData["Mensaje"]=$"{elegida.Titulo} en el libro contable: {string.Join(", ",hechas)}.";
            if(fallas.Count>0)TempData["Error"]=$"{elegida.Titulo} sin contabilizar. {string.Join(" ",fallas)}";
        }
        catch(ReglaNominaException ex){TempData["Error"]=ex.Message;}
        catch(Exception ex)when(ErroresDatos.EsError(ex)){logger.LogError(ex,"Error contabilizando la nómina.");TempData["Error"]="No fue posible completar la contabilización. Consulta el estado de cada periodo antes de repetirla.";}
        return liquidacionId.HasValue?RedirectToAction(nameof(Detalle),null,new{id=liquidacionId},"panel-"+elegida.Pestana):RedirectToAction(nameof(Index),null,new{empresaId,mes=$"{anio:D4}-{mes:D2}"},"panel-"+elegida.Pestana);
    }
    /// <summary>Quita del libro los comprobantes de una sola parte. El proceso vive en usp_Nm_RevertirContabilizacion.</summary>
    [HttpPost,Permiso(AccionPermiso.Anular)]public async Task<IActionResult> RevertirContabilizacion(string parte,int empresaId,int anio,int mes,int? liquidacionId,string? motivo)
    {
        var elegida=EstadoContableVista.Partes.FirstOrDefault(p=>p.Hecho==parte);
        if(!ModelState.IsValid||elegida.Hecho==null||motivo?.Length>500)return BadRequest();
        try
        {
            var filas=(await Sql.Ejecutar("usp_Nm_RevertirContabilizacion",NominaSp.P("@Parte",SqlDbType.NVarChar,parte,20),NominaSp.P("@Motivo",SqlDbType.NVarChar,motivo,500),NominaSp.P("@EmpresaId",SqlDbType.Int,empresaId),NominaSp.P("@Anio",SqlDbType.Int,anio),NominaSp.P("@Mes",SqlDbType.Int,mes),NominaSp.P("@LiquidacionId",SqlDbType.Int,liquidacionId))).Tables.Cast<DataTable>().Last().Rows.Cast<DataRow>();
            TempData["Mensaje"]=$"{elegida.Titulo} fuera del libro contable: {string.Join(", ",filas.Select(f=>$"{f["Periodo"]}, comprobante {f["Documento"]}"))}. Ya se puede contabilizar de nuevo.";
        }
        catch(ReglaNominaException ex){TempData["Error"]=ex.Message;}
        catch(Exception ex)when(ErroresDatos.EsError(ex)){logger.LogError(ex,"Error revirtiendo la contabilización de la nómina.");TempData["Error"]="No fue posible revertir la contabilización. Consulta el estado de cada periodo antes de repetirla.";}
        return liquidacionId.HasValue?RedirectToAction(nameof(Detalle),null,new{id=liquidacionId},"panel-"+elegida.Pestana):RedirectToAction(nameof(Index),null,new{empresaId,mes=$"{anio:D4}-{mes:D2}"},"panel-"+elegida.Pestana);
    }
    /// <summary>Un solo reporte con las cuentas de nómina, provisiones y parafiscales.</summary>
    [HttpGet]public async Task<IActionResult> ReporteContable(int? empresaId,int? anio,int? mes,int? liquidacionId)
    {
        if(!ModelState.IsValid)return BadRequest();
        try{return View(await Contable(empresaId,anio,mes,liquidacionId));}catch(ReglaNominaException){return NotFound();}
    }
    [HttpGet,Permiso(AccionPermiso.Exportar)]public async Task<IActionResult> ExportarReporteContable(int? empresaId,int? anio,int? mes,int? liquidacionId)
    {
        if(!ModelState.IsValid)return BadRequest();
        try
        {
            var estado=await Contable(empresaId,anio,mes,liquidacionId);var lineas=new List<string>{"Parte;Comprobantes;Cuenta;Nombre;Débito;Crédito"};
            static string Celda(string s)=>"\""+((s.TrimStart().FirstOrDefault() is '=' or '+' or '-' or '@'?"'":"")+s).Replace("\"","\"\"")+"\"";
            foreach(var (hecho,titulo,_) in EstadoContableVista.Partes)
            {
                var documentos=string.Join(", ",estado.De(hecho).Where(f=>(string)f["Estado"]=="Contabilizado").Select(f=>f["Documento"]));
                foreach(var r in estado.Cuentas(hecho))lineas.Add(string.Join(";",Celda(titulo),Celda(documentos),Celda((string)r["Cuenta"]),Celda((string)r["Nombre"]),((decimal)r["Debito"]).ToString("0",CultureInfo.InvariantCulture),((decimal)r["Credito"]).ToString("0",CultureInfo.InvariantCulture)));
            }
            return File(System.Text.Encoding.UTF8.GetPreamble().Concat(System.Text.Encoding.UTF8.GetBytes(string.Join("\r\n",lineas))).ToArray(),"text/csv; charset=utf-8",$"Reporte-contable-nomina-{estado.Cabecera["Anio"]:0000}-{estado.Cabecera["Mes"]:00}.csv");
        }
        catch(ReglaNominaException){return NotFound();}
    }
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
        var lineas=new List<string>{"Identificación;Colaborador;Periodos;Devengos;Descuentos;Neto calculado;Neto aprobado"};
        foreach(DataRow r in tabla.Rows)lineas.Add(string.Join(";",new[]{Celda((string)r["Identificacion"]),Celda((string)r["Nombre"]),r["Periodos"].ToString()!,((decimal)r["Devengos"]).ToString("0",CultureInfo.InvariantCulture),((decimal)r["Deducciones"]).ToString("0",CultureInfo.InvariantCulture),((decimal)r["Neto"]).ToString("0",CultureInfo.InvariantCulture),((decimal)r["NetoAprobado"]).ToString("0",CultureInfo.InvariantCulture)}));
        return File(System.Text.Encoding.UTF8.GetPreamble().Concat(System.Text.Encoding.UTF8.GetBytes(string.Join("\r\n",lineas))).ToArray(),"text/csv; charset=utf-8",$"Nomina-{anio:D4}-{mes:D2}.csv");
    }
    /// <summary>Ventana flotante con lo devengado y descontado a una persona en un periodo.</summary>
    /// <summary>Nómina en Excel para validarla: una fila por persona (horizontal) o una por persona y concepto (vertical).</summary>
    [HttpGet,Permiso(AccionPermiso.Exportar)]public async Task<IActionResult> Archivo(string formato,int? liquidacionId,int? empresaId,int? anio,int? mes,[FromServices]Sigav.Services.TalentoHumano.TalentoHumanoService reportero,[FromServices]Sigav.Services.TalentoHumano.ExcelThService excel)
    {
        if(!ModelState.IsValid)return BadRequest();
        try
        {
            var d=await Sql.Ejecutar("usp_Nm_ArchivoNomina",NominaSp.P("@Formato",SqlDbType.NVarChar,formato,20),NominaSp.P("@LiquidacionId",SqlDbType.Int,liquidacionId),NominaSp.P("@EmpresaId",SqlDbType.Int,empresaId),NominaSp.P("@Anio",SqlDbType.Int,anio),NominaSp.P("@Mes",SqlDbType.Int,mes));
            var c=d.Tables[0].Rows[0];var reporte=await reportero.Reporte("Nómina "+c["Periodos"],$"{(DateTime)c["Inicio"]:dd/MM/yyyy} al {(DateTime)c["Fin"]:dd/MM/yyyy} · {c["Estado"]} · {c["Personas"]} colaboradores · neto $ {((decimal)c["Neto"]).ToString("N0",CultureInfo.GetCultureInfo("es-CO"))}{((int)c["Manuales"]>0?" · en amarillo, los valores cambiados a mano":"")}");
            ArchivoNomina.Llenar(reporte,d.Tables[1]);
            return File(await excel.Crear(reporte),"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",$"nomina-{formato.ToLowerInvariant()}-{(liquidacionId.HasValue?c["Periodos"]:$"{anio:D4}{mes:D2}")}.xlsx");
        }
        catch(Exception ex)when(ex is ReglaNominaException or Sigav.Services.TalentoHumano.ReglaThException){TempData["Error"]=ex.Message;return liquidacionId.HasValue?RedirectToAction(nameof(Detalle),new{id=liquidacionId}):RedirectToAction(nameof(Index),new{empresaId,mes=anio.HasValue?$"{anio:D4}-{mes:D2}":null});}
    }
    [HttpGet]public Task<IActionResult> Empleado(int id)=>Pago(NominaSp.P("@Id",SqlDbType.Int,id));
    /// <summary>Ventana flotante con todos los periodos del mes de una persona.</summary>
    [HttpGet]public async Task<IActionResult> EmpleadoMes(int empleadoId,int empresaId,int anio,int mes)=>await Pago(NominaSp.P("@EmpleadoId",SqlDbType.Int,empleadoId),NominaSp.P("@EmpresaId",SqlDbType.Int,empresaId),NominaSp.P("@Anio",SqlDbType.Int,anio),NominaSp.P("@Mes",SqlDbType.Int,mes));
    private async Task<IActionResult> Pago(params Microsoft.Data.SqlClient.SqlParameter[] filtro)
    {
        if(!ModelState.IsValid)return BadRequest();
        try{return PartialView("_PagoEmpleado",await Sql.Ejecutar("usp_Nm_PagoEmpleado",filtro));}
        catch(ReglaNominaException){return NotFound();}
    }
    /// <summary>Compara el periodo con las ausencias, las vacaciones y los turnos de Talento Humano.</summary>
    private async Task<RecalculoVista> Alineacion(int periodoId,Sigav.Services.TalentoHumano.TurnosService turnos)
    {
        var d=await Sql.Ejecutar("usp_Nm_ConsultarAlineacion",NominaSp.P("@PeriodoId",SqlDbType.Int,periodoId));var p=d.Tables[0].Rows[0];
        return new(d,await turnos.ParaNomina(DateOnly.FromDateTime((DateTime)p["Inicio"]),DateOnly.FromDateTime((DateTime)p["Fin"])));
    }
    [HttpGet,Permiso(AccionPermiso.Anular)]public async Task<IActionResult> Recalcular(int periodoId,[FromServices]Sigav.Services.TalentoHumano.TurnosService turnos)
    {
        if(!ModelState.IsValid)return BadRequest();
        try{return PartialView("_Recalcular",await Alineacion(periodoId,turnos));}catch(ReglaNominaException){return NotFound();}
    }
    /// <summary>Reversa, prepara y calcula otra vez en una sola operación. Con soloReabrir deja la captura abierta.</summary>
    [HttpPost,Permiso(AccionPermiso.Anular)]public async Task<IActionResult> Recalcular(int periodoId,byte[] version,string motivo,Guid solicitud,string? turnos,bool soloReabrir,[FromServices]Sigav.Services.TalentoHumano.TurnosService cuadro)
    {
        if(!ModelState.IsValid){TempData["Error"]="Escribe el motivo del recálculo.";return RedirectToAction(nameof(Index),new{periodoId});}
        try
        {
            string? horas=null;
            if(turnos!=null&&!soloReabrir)
            {
                var pendientes=(await Alineacion(periodoId,cuadro)).Turnos;
                if(pendientes?.Huella!=turnos){TempData["Error"]="El cuadro de turnos cambió desde que abriste la ventana. Revisa las horas y vuelve a recalcular.";return RedirectToAction(nameof(Index),new{periodoId});}
                horas=System.Text.Json.JsonSerializer.Serialize(pendientes.Filas);
            }
            var r=(await Sql.Ejecutar("usp_Nm_RecalcularPeriodo",NominaSp.P("@PeriodoId",SqlDbType.Int,periodoId),NominaSp.P("@Version",SqlDbType.Binary,version is {Length:8}?version:null,8),NominaSp.P("@Motivo",SqlDbType.NVarChar,motivo,1000),NominaSp.P("@Solicitud",SqlDbType.UniqueIdentifier,solicitud),NominaSp.P("@SoloReabrir",SqlDbType.Bit,soloReabrir),NominaSp.P("@Turnos",SqlDbType.NVarChar,horas,-1))).Tables.Cast<DataTable>().Last().Rows[0];
            if(soloReabrir){TempData["Mensaje"]=$"{r["Codigo"]} quedó con la captura abierta. Corrige lo que falte, prepáralo y calcúlalo de nuevo.";return RedirectToAction(nameof(Index),new{periodoId});}
            string M(object v)=>"$ "+((decimal)v).ToString("N0",CultureInfo.GetCultureInfo("es-CO"));var personas=(int)r["Personas"];
            TempData["Mensaje"]=$"{r["Codigo"]} recalculado: neto {((decimal)r["Anterior"]==0?"":"de "+M(r["Anterior"])+" a ")}{M(r["Neto"])}. "+(personas==0?"Ningún pago cambió. ":personas==1?"Cambió el pago de una persona. ":$"Cambió el pago de {personas} personas. ")+"Revísalo y apruébalo.";
            return RedirectToAction(nameof(Detalle),new{id=r["Id"]});
        }
        catch(ReglaNominaException ex){TempData["Error"]=ex.Message;}
        catch(Exception ex)when(ErroresDatos.EsError(ex)){logger.LogError(ex,"Error recalculando la nómina.");TempData["Error"]="No fue posible recalcular. No se cambió nada: revisa los datos y vuelve a intentarlo.";}
        return RedirectToAction(nameof(Index),new{periodoId});
    }
    [HttpGet]public async Task<IActionResult> Detalle(int id,[FromServices]Sigav.Services.TalentoHumano.TurnosService turnos)
    {
        try
        {
            var datos=await Sql.Ejecutar("usp_Nm_ConsultarProceso",NominaSp.P("@Vista",SqlDbType.NVarChar,"Detalle",30),NominaSp.P("@Id",SqlDbType.Int,id));var c=datos.Tables[0].Rows[0];
            if((string)c["Estado"] is not("Reversada" or "Sustituida"))ViewData["Alineacion"]=await Alineacion((int)c["PeriodoId"],turnos);
            if((string)c["Estado"] is not("Reversada" or "Sustituida"))ViewData["Contable"]=await Contable(null,null,null,id);
            return View(new ProcesoSqlVista{Tipo="Detalle",Datos=datos});
        }
        catch(ReglaNominaException){return NotFound();}
    }
    [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Calcular(int periodoId,byte[] version,Guid solicitud)=>Ejecutar(async()=>{
        var r=await Sql.Ejecutar("usp_Nm_Liquidar",NominaSp.P("@PeriodoId",SqlDbType.Int,periodoId),NominaSp.P("@Version",SqlDbType.Binary,version is {Length:8}?version:null,8),NominaSp.P("@Solicitud",SqlDbType.UniqueIdentifier,solicitud));return (int?)r.Tables[0].Rows[0]["Id"];});
    [HttpPost,Permiso(AccionPermiso.Aprobar)]public Task<IActionResult> Accion(int id,byte[] version,string operacion,string motivo,Guid solicitud)=>Aplicar(id,version,operacion,motivo,solicitud);
    [HttpPost,Permiso(AccionPermiso.Anular)]public Task<IActionResult> Reversar(int id,byte[] version,string motivo,Guid solicitud)=>Aplicar(id,version,"Reversar",motivo,solicitud);
    private Task<IActionResult> Aplicar(int id,byte[] version,string operacion,string motivo,Guid solicitud)=>Ejecutar(async()=>{
        await Sql.Ejecutar("usp_Nm_AccionLiquidacion",NominaSp.P("@Id",SqlDbType.Int,id),NominaSp.P("@Version",SqlDbType.Binary,version is {Length:8}?version:null,8),NominaSp.P("@Accion",SqlDbType.NVarChar,operacion,20),NominaSp.P("@Motivo",SqlDbType.NVarChar,motivo,1000),NominaSp.P("@Solicitud",SqlDbType.UniqueIdentifier,solicitud));return id;});
}
