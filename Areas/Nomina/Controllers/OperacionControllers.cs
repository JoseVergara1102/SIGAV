using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.Nomina.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services.Nomina;
namespace Sigav.Areas.Nomina.Controllers;

[Modulo("nom.periodos")]
public class PeriodosController(SigavNominaContext db,NominaService s,NominaSp sql,ILogger<PeriodosController> l):BaseNominaController<NmPeriodo>(db,s,l)
{
    protected override string Titulo=>"Periodos de nómina";protected override string Descripcion=>"Prepara el calendario y abre la captura de novedades. Bloquear la captura no equivale a liquidar ni a pagar la nómina.";
    protected override string[] Columnas=>["Código","Periodo","Empresa","Fechas","Pago previsto","Estado"];
    protected override IQueryable<NmPeriodo> Consulta(string? q,string? tipo)=>Db.Periodos.AsNoTracking().Include(x=>x.Empresa).Where(x=>q==null||x.Codigo.Contains(q)||x.Nombre.Contains(q)||x.Empresa.Nombre.Contains(q));
    protected override FilaNm Fila(NmPeriodo x)=>new(x.Id,[x.Codigo,x.Nombre,x.Empresa.Nombre,x.Inicio.ToString("dd/MM/yyyy")+" · "+x.Fin.ToString("dd/MM/yyyy"),x.Pago.ToString("dd/MM/yyyy"),x.Estado],x.Version,x.Estado);
    protected override async Task<List<CampoNm>> Campos(NmPeriodo x)
    {
        const string seccion="Fechas del periodo";
        var campos=new List<CampoNm>{(await Empresas()) with{Grupo=seccion},Elegir("Periodicidad","Periodicidad",CatalogoNomina.Periodicidades,seccion),Campo("Inicio","Inicio","date",seccion),Campo("Fin","Fin","date",seccion),Campo("Pago","Fecha prevista de pago","date",seccion)};
        // El grupo solo se pregunta si la institución los usa.
        var grupos=await Catalogo("GrupoId","Grupo de nómina (vacío: colaboradores sin grupo)","grupos");if(grupos.Opciones?.Count>0)campos.Add(grupos with{Grupo=seccion});
        return campos;
    }
    // El código y el nombre los asigna la base según las fechas; nunca se escriben a mano.
    public override void OnActionExecuting(ActionExecutingContext contexto)
    {
        base.OnActionExecuting(contexto);
        if(!contexto.ActionArguments.TryGetValue("x",out var dato)||dato is not NmPeriodo periodo)return;
        periodo.Codigo=periodo.Nombre="";ModelState.Remove(nameof(NmPeriodo.Codigo));ModelState.Remove(nameof(NmPeriodo.Nombre));
    }
    private static Microsoft.Data.SqlClient.SqlParameter[] Datos(int empresaId,DateOnly mes,int parte)=>[NominaSp.P("@EmpresaId",SqlDbType.Int,empresaId),NominaSp.P("@Anio",SqlDbType.Int,mes.Year),NominaSp.P("@Mes",SqlDbType.Int,mes.Month),NominaSp.P("@Parte",SqlDbType.TinyInt,parte)];
    /// <summary>Apertura rápida: con el mes basta; las quincenas, códigos y fechas salen de los contratos.</summary>
    [HttpGet,Permiso(AccionPermiso.Crear)]
    public async Task<IActionResult> Abrir(string? mes,int? empresaId,int parte=0)
    {
        var empresas=await Db.Empresas.AsNoTracking().Where(e=>e.Activa).OrderBy(e=>e.Nombre).ToListAsync();
        if(empresas.Count==0)return RedirectToAction("Index","Empresas");
        var empresa=empresaId??empresas[0].Id;if(!ModelState.IsValid||parte is <0 or >2||empresas.All(e=>e.Id!=empresa))return BadRequest();
        DateOnly fecha;
        if(string.IsNullOrWhiteSpace(mes))
        {
            // Propone el mes que sigue al último periodo, o el actual si es el primero.
            var ultimo=await Db.Periodos.Where(p=>p.EmpresaId==empresa).MaxAsync(p=>(DateOnly?)p.Fin);
            fecha=ultimo?.AddDays(1)??DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(-5)).DateTime);
        }
        else if(!DateOnly.TryParseExact(mes+"-01","yyyy-MM-dd",out fecha)||fecha.Year is <2000 or >2100)return BadRequest();
        var vista=new AbrirPeriodoVista{Mes=fecha,EmpresaId=empresa,Parte=parte,Empresas=empresas};
        try{vista.Plan=(await sql.Ejecutar("usp_Nm_CrearCalendarioMes",[..Datos(empresa,fecha,parte),NominaSp.P("@Simular",SqlDbType.Bit,true)])).Tables[0];}
        catch(ReglaNominaException ex){vista.Aviso=ex.Message;}
        return View(vista);
    }
    [HttpPost,Permiso(AccionPermiso.Crear)]
    public async Task<IActionResult> Abrir(string mes,int empresaId,int parte,bool abrir)
    {
        if(!ModelState.IsValid||parte is <0 or >2||!DateOnly.TryParseExact(mes+"-01","yyyy-MM-dd",out var fecha))return BadRequest();
        try
        {
            var r=(await sql.Ejecutar("usp_Nm_CrearCalendarioMes",[..Datos(empresaId,fecha,parte),NominaSp.P("@Abrir",SqlDbType.Bit,abrir)])).Tables[0].Rows[0];
            int creados=(int)r["Creados"],abiertos=(int)r["Abiertos"];
            TempData["Mensaje"]=abiertos>0?abiertos==1?"Periodo abierto. Ya puedes registrar novedades.":$"{abiertos} periodos abiertos. Ya puedes registrar novedades.":creados>0?creados==1?"Periodo creado en borrador.":$"{creados} periodos creados en borrador.":"Los periodos de ese mes ya existían; no se cambió nada.";
            return RedirectToAction(nameof(Index));
        }
        catch(ReglaNominaException ex){TempData["Error"]=ex.Message;return RedirectToAction(nameof(Abrir),new{mes,empresaId,parte});}
    }
    [HttpPost,Permiso(AccionPermiso.Aprobar)]
    public async Task<IActionResult> Cambiar(int id,string version,string operacion)
    {
        try {byte[] bytes;try{bytes=Convert.FromBase64String(version);}catch(Exception ex)when(ex is FormatException or ArgumentNullException){return BadRequest();}await Servicio.CambiarPeriodo(id,bytes,operacion);TempData["Mensaje"]="Estado del periodo actualizado.";}
        catch(ReglaNominaException ex){TempData["Error"]=ex.Message;}
        catch(DbUpdateConcurrencyException){TempData["Error"]="El periodo cambió en otra sesión. Recarga la página.";}
        return RedirectToAction(nameof(Index));
    }
}

[Modulo("nom.novedades")]
public class NovedadesController(SigavNominaContext db,NominaService s,ILogger<NovedadesController> l):BaseNominaController<NmNovedad>(db,s,l)
{
    protected override string Titulo=>"Novedades";protected override string Descripcion=>"Captura cantidades y valores soportados. El cálculo por reglas se ejecuta por separado en Liquidación de nómina.";
    protected override string[] Columnas=>["Periodo","Empleado / contrato","Concepto","Fecha","Cantidad","Valor registrado","Referencia"];
    protected override IQueryable<NmNovedad> Consulta(string? q,string? tipo)=>Db.Novedades.AsNoTracking().Include(x=>x.Periodo).Include(x=>x.Contrato).ThenInclude(c=>c.Empleado).Include(x=>x.Concepto).Where(x=>q==null||x.Referencia.Contains(q)||x.Contrato.Empleado.Identificacion.Contains(q)||x.Contrato.Empleado.Nombres.Contains(q)||x.Contrato.Empleado.Apellidos.Contains(q)||x.Periodo.Codigo.Contains(q));
    protected override FilaNm Fila(NmNovedad x)=>new(x.Id,[x.Periodo.Codigo,x.Contrato.Empleado.NombreCompleto+" · "+x.Contrato.Numero,x.Concepto.Nombre,x.Fecha.ToString("dd/MM/yyyy"),x.Cantidad.ToString("0.####"),x.Valor.ToString("N0"),x.Referencia],x.Version);
    protected override async Task<List<CampoNm>> Campos(NmNovedad x)=>[
        new("PeriodoId","Periodo abierto","select",(await Db.Periodos.AsNoTracking().OrderByDescending(p=>p.Inicio).ToListAsync()).Select(p=>new OpcionNm(p.Id.ToString(),p.Codigo+" · "+p.Nombre+" ("+p.Estado+")")).ToList()),
        new("ContratoId","Contrato","select",(await Db.Contratos.AsNoTracking().Include(c=>c.Empleado).OrderBy(c=>c.Numero).ToListAsync()).Select(c=>new OpcionNm(c.Id.ToString(),c.Numero+" · "+c.Empleado.NombreCompleto)).ToList()),
        new("ConceptoId","Concepto","select",(await Db.Conceptos.AsNoTracking().OrderBy(c=>c.Codigo).ToListAsync()).Select(c=>new OpcionNm(c.Id.ToString(),c.Codigo+" · "+c.Nombre+(c.Activo?"":" (inactivo)"))).ToList()),
        Campo("Fecha","Fecha de la novedad","date"),Campo("Cantidad","Cantidad","decimal"),Campo("Valor","Valor total registrado","decimal"),Campo("Referencia","Referencia / soporte"),Campo("Observaciones","Observaciones","textarea")];
}

[Area("Nomina"),Modulo("nom.guia")]
public class GuiaController:Controller
{
    [HttpGet]public IActionResult Index()=>View();
}

[Area("Nomina"),Modulo("nom.reportes")]
public class ReportesController(SigavNominaContext db):Controller
{
    [HttpGet]public async Task<IActionResult> Index()=>View(await db.Auditoria.AsNoTracking().OrderByDescending(x=>x.Fecha).Take(30).ToListAsync());
    [HttpGet,Permiso(AccionPermiso.Exportar)]
    public async Task<IActionResult> Exportar(string conjunto,int? periodoId)
    {
        var filas=new List<string[]>();string[] encabezados;
        switch(conjunto)
        {
            case "empleados":encabezados=["Identificación","Nombres","Apellidos","Correo","Activo","Dirección","Municipio de residencia","Departamento de residencia","Fecha de nacimiento","Municipio de nacimiento","Departamento de nacimiento","EPS","Fondo de pensiones","Fondo de cesantías","ARL","Caja de compensación","Profesión","Nivel de estudio","Género","Estado civil","Número de hijos","Personas a cargo"];
                var afiliaciones=(await db.Contratos.AsNoTracking().Include(c=>c.Eps).Include(c=>c.Pension).Include(c=>c.Cesantias).Include(c=>c.Arl).Include(c=>c.Caja).Where(c=>c.Activo).OrderByDescending(c=>c.Inicio).ThenByDescending(c=>c.Id).ToListAsync()).GroupBy(c=>c.EmpleadoId).ToDictionary(g=>g.Key,g=>g.First());
                filas=(await db.Empleados.AsNoTracking().Include(x=>x.Profesion).Include(x=>x.NivelEstudio).Include(x=>x.Genero).Include(x=>x.EstadoCivil).Include(x=>x.MunicipioResidencia).Include(x=>x.MunicipioNacimiento).OrderBy(x=>x.Id).Take(10001).ToListAsync()).Select(x=>{var c=afiliaciones.GetValueOrDefault(x.Id);return new[]{x.Identificacion,x.Nombres,x.Apellidos,x.Correo??"",x.Activo?"Sí":"No",x.Direccion??"",x.MunicipioResidencia?.Nombre??"",x.MunicipioResidencia?.Departamento??"",x.Nacimiento?.ToString("yyyy-MM-dd")??"",x.MunicipioNacimiento?.Nombre??"",x.MunicipioNacimiento?.Departamento??"",c?.Eps?.Nombre??"",c?.Pension?.Nombre??"",c?.Cesantias?.Nombre??"",c?.Arl?.Nombre??"",c?.Caja?.Nombre??"",x.Profesion?.Nombre??"",x.NivelEstudio?.Nombre??"",x.Genero?.Nombre??"",x.EstadoCivil?.Nombre??"",x.NumeroHijos?.ToString()??"",x.PersonasACargo?.ToString()??""};}).ToList();break;
            case "contratos":encabezados=["Empresa","Contrato","Identificación","Empleado","Inicio","Fin","Salario","Periodicidad","Activo","Salario vigente desde","Salario anterior"];var salarios=await db.SalariosVigentesAsync();filas=(await db.Contratos.AsNoTracking().Include(x=>x.Empresa).Include(x=>x.Empleado).OrderBy(x=>x.Id).Take(10001).ToListAsync()).Select(x=>{var s=salarios.GetValueOrDefault(x.Id);return new[]{x.Empresa.Nombre,x.Numero,x.Empleado.Identificacion,x.Empleado.NombreCompleto,x.Inicio.ToString("yyyy-MM-dd"),x.Fin?.ToString("yyyy-MM-dd")??"",(s?.Salario??x.Salario).ToString(System.Globalization.CultureInfo.InvariantCulture),x.Periodicidad,x.Activo?"Sí":"No",(s?.Desde??x.Inicio).ToString("yyyy-MM-dd"),s?.Anterior.ToString(System.Globalization.CultureInfo.InvariantCulture)??""};}).ToList();break;
            case "periodos":encabezados=["Empresa","Código","Nombre","Inicio","Fin","Pago previsto","Estado"];filas=(await db.Periodos.AsNoTracking().Include(x=>x.Empresa).OrderBy(x=>x.Id).Take(10001).ToListAsync()).Select(x=>new[]{x.Empresa.Nombre,x.Codigo,x.Nombre,x.Inicio.ToString("yyyy-MM-dd"),x.Fin.ToString("yyyy-MM-dd"),x.Pago.ToString("yyyy-MM-dd"),x.Estado}).ToList();break;
            case "novedades":encabezados=["Periodo","Contrato","Empleado","Concepto","Naturaleza","Cantidad","Valor registrado","Referencia"];filas=(await db.Novedades.AsNoTracking().Include(x=>x.Periodo).Include(x=>x.Contrato).ThenInclude(x=>x.Empleado).Include(x=>x.Concepto).Where(x=>!periodoId.HasValue||x.PeriodoId==periodoId).OrderBy(x=>x.Id).Take(10001).ToListAsync()).Select(x=>new[]{x.Periodo.Codigo,x.Contrato.Numero,x.Contrato.Empleado.NombreCompleto,x.Concepto.Nombre,x.Concepto.Naturaleza,x.Cantidad.ToString(System.Globalization.CultureInfo.InvariantCulture),x.Valor.ToString(System.Globalization.CultureInfo.InvariantCulture),x.Referencia}).ToList();break;
            default:return NotFound();
        }
        if(filas.Count>10000)return BadRequest("El reporte supera 10.000 registros. Reduce el conjunto de datos antes de exportar.");
        static string Celda(string valor){if("=+-@\t\r\n".Contains(valor.TrimStart().FirstOrDefault())||valor.StartsWith('\t')||valor.StartsWith('\r')||valor.StartsWith('\n'))valor="'"+valor;return "\""+valor.Replace("\"","\"\"")+"\"";}
        var csv=string.Join("\r\n",new[]{encabezados}.Concat(filas).Select(f=>string.Join(";",f.Select(Celda))));
        return File(System.Text.Encoding.UTF8.GetPreamble().Concat(System.Text.Encoding.UTF8.GetBytes(csv)).ToArray(),"text/csv; charset=utf-8","nomina-"+conjunto+".csv");
    }
}
