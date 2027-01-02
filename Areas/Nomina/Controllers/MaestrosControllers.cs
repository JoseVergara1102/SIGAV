using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Sigav.Areas.Nomina.Models;
using Sigav.Data;
using Sigav.Models;
using Sigav.Services;
using Sigav.Security;
using Sigav.Services.Nomina;
namespace Sigav.Areas.Nomina.Controllers;

[Area("Nomina"), Modulo("nom.empresas")]
public class EmpresasController(SigavNominaContext db):Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()=>View(await db.Empresas.AsNoTracking().Where(e=>e.InstitucionId!=null).OrderBy(e=>e.Nombre).ToListAsync());
    [HttpGet] public IActionResult Registrar()=>RedirectToAction(nameof(Index));
    [HttpGet] public IActionResult Editar(int id)=>RedirectToAction(nameof(Index));
    [HttpPost,Permiso(Sigav.Models.Navegacion.AccionPermiso.Crear)]
    public IActionResult Registrar(NmEmpresa x)=>StatusCode(410,"La empresa se administra en Configuración / Organización institucional.");
    [HttpPost,Permiso(Sigav.Models.Navegacion.AccionPermiso.Editar)]
    public IActionResult Editar(NmEmpresa x)=>StatusCode(410,"La empresa se administra en Configuración / Organización institucional.");
}

[Modulo("nom.empleados")]
public class EmpleadosController(SigavNominaContext db,NominaService s,ILogger<EmpleadosController> l):BaseNominaController<NmEmpleado>(db,s,l)
{
    [HttpGet]
    public override async Task<IActionResult> Index(string? q,string? tipo,int pagina=1)
    {
        q=q?.Trim();if(q?.Length>150)return BadRequest();
        var estado=Request.Query["estado"].ToString();
        if(estado is not ("" or "activo" or "inactivo" or "sin-contrato"))return BadRequest();
        int? cargoId=int.TryParse(Request.Query["cargoId"],out var cargo)?cargo:null;
        var consulta=Consulta(q,tipo);
        if(estado=="activo")consulta=consulta.Where(e=>e.Activo);
        if(estado=="inactivo")consulta=consulta.Where(e=>!e.Activo);
        if(estado=="sin-contrato")consulta=consulta.Where(e=>!Db.Contratos.Any(c=>c.EmpleadoId==e.Id&&c.Activo));
        if(cargoId.HasValue)consulta=consulta.Where(e=>Db.Contratos.Any(c=>c.EmpleadoId==e.Id&&c.Activo&&c.CargoId==cargoId));
        var total=await consulta.CountAsync();pagina=Math.Clamp(pagina,1,Math.Max(1,(total+14)/15));
        var empleados=await consulta.Include(e=>e.MunicipioResidencia).Include(e=>e.MunicipioNacimiento).OrderBy(e=>e.Apellidos).ThenBy(e=>e.Nombres).ThenBy(e=>e.Id).Skip((pagina-1)*15).Take(15).ToListAsync();
        var ids=empleados.Select(e=>e.Id).ToArray();
        var contratos=await Db.Contratos.AsNoTracking().Include(c=>c.Cargo).Include(c=>c.CentroCosto).Include(c=>c.Eps).Include(c=>c.Pension).Include(c=>c.Cesantias).Where(c=>ids.Contains(c.EmpleadoId)&&c.Activo).OrderByDescending(c=>c.Inicio).ThenByDescending(c=>c.Id).ToListAsync();
        return View("~/Areas/Nomina/Views/Empleados/Index.cshtml",new ColaboradoresNominaVista{Q=q,Estado=estado,CargoId=cargoId,Total=total,Pagina=pagina,Activos=await Db.Empleados.CountAsync(e=>e.Activo),ConContrato=await Db.Empleados.CountAsync(e=>Db.Contratos.Any(c=>c.EmpleadoId==e.Id&&c.Activo)),SinContrato=await Db.Empleados.CountAsync(e=>!Db.Contratos.Any(c=>c.EmpleadoId==e.Id&&c.Activo)),Cargos=await Db.Catalogos.AsNoTracking().Where(c=>c.Tipo=="cargos"&&c.Activo).OrderBy(c=>c.Nombre).ToListAsync(),Filas=empleados.Select(e=>new ColaboradorNominaFila(e,contratos.FirstOrDefault(c=>c.EmpleadoId==e.Id))).ToList()});
    }
    protected override string Titulo=>"Colaboradores";protected override string Descripcion=>"Datos personales y contacto del maestro compartido de colaboradores.";
    protected override string[] Columnas=>["Identificación","Empleado","Correo","Estado"];
    /// <summary>Resumen del colaborador para la ventana flotante. Los datos del contrato exigen permiso sobre Contratos.</summary>
    [HttpGet,ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
    public async Task<IActionResult> Resumen(int id,[FromServices]NavegacionService nav)
    {
        var e=await Db.Empleados.AsNoTracking().Include(x=>x.MunicipioResidencia).Include(x=>x.MunicipioNacimiento).Include(x=>x.Profesion).Include(x=>x.NivelEstudio).Include(x=>x.Genero).Include(x=>x.EstadoCivil).Include(x=>x.TipoSangre).SingleOrDefaultAsync(x=>x.Id==id);
        if(e==null)return NotFound();
        var edad=e.Nacimiento is {} n?DateTime.Today.Year-n.Year-(DateOnly.FromDateTime(DateTime.Today)<n.AddYears(DateTime.Today.Year-n.Year)?1:0):(int?)null;
        var grupos=new List<GrupoFicha>{
            new("Contacto",("Teléfono",e.Telefono),("Correo",e.Correo),("Dirección",e.Direccion),("Municipio de residencia",e.MunicipioResidencia?.NombreCompleto??e.Municipio)),
            new("Datos personales",("Fecha de nacimiento",e.Nacimiento==null?null:$"{FichaRapida.Dia(e.Nacimiento)} · {edad} años"),("Lugar de nacimiento",e.MunicipioNacimiento?.NombreCompleto),("Género",e.Genero?.Nombre),("Estado civil",e.EstadoCivil?.Nombre),("Tipo de sangre",e.TipoSangre?.Nombre),("Profesión",e.Profesion?.Nombre),("Nivel de estudio",e.NivelEstudio?.Nombre))};
        var acciones=new List<AccionFicha>();
        if(await nav.PuedeAsync("nom.contratos"))
        {
            var c=await Db.Contratos.AsNoTracking().Include(x=>x.TipoContrato).Include(x=>x.Cargo).Include(x=>x.CentroCosto).Include(x=>x.Eps).Include(x=>x.Pension).Where(x=>x.EmpleadoId==id&&x.Activo).OrderByDescending(x=>x.Inicio).ThenByDescending(x=>x.Id).FirstOrDefaultAsync();
            grupos.Insert(0,c==null?new("Contrato activo",("Estado","Sin contrato activo")):new("Contrato activo",("Número",c.Numero),("Cargo",c.Cargo.Nombre),("Centro de costo",c.CentroCosto.Nombre),("Tipo de contrato",c.TipoContrato.Nombre),("Vigencia",FichaRapida.Dia(c.Inicio)+" – "+(FichaRapida.Dia(c.Fin)??"sin fecha final")),("EPS",c.Eps?.Nombre),("Pensión",c.Pension?.Nombre)));
            acciones.Add(new("Ver contratos",Url.Action("Index","Contratos",new{q=e.Identificacion})!));
        }
        if(await nav.PuedeAsync("nom.empleados",Sigav.Models.Navegacion.AccionPermiso.Editar))acciones.Add(new("Editar ficha",Url.Action(nameof(Editar),new{id})!,true));
        return PartialView("_FichaRapida",new FichaRapida(e.NombreCompleto,e.TipoIdentificacion+" "+e.Identificacion,e.Activo?"Activo":"Inactivo",e.Activo,grupos,acciones));
    }
    protected override IQueryable<NmEmpleado> Consulta(string? q,string? tipo)=>Db.Empleados.AsNoTracking().Where(x=>q==null||x.Identificacion.Contains(q)||x.Nombres.Contains(q)||x.Apellidos.Contains(q));
    protected override FilaNm Fila(NmEmpleado x)=>new(x.Id,[x.TipoIdentificacion+" "+x.Identificacion,x.NombreCompleto,x.Correo??"—",x.Activo?"Activo":"Inactivo"],x.Version);
    protected override async Task<List<CampoNm>> Campos(NmEmpleado x)
    {
        var residencia=await Municipio("MunicipioResidenciaId","Municipio de residencia");
        return [Elegir("TipoIdentificacion","Tipo de identificación",CatalogoNomina.Identificaciones),Campo("Identificacion","Identificación"),Campo("Nombres","Nombres"),Campo("Apellidos","Apellidos"),Campo("Nacimiento","Fecha de nacimiento","date"),Campo("Correo","Correo","email"),Campo("Telefono","Teléfono"),Campo("Direccion","Dirección"),residencia,residencia with{Nombre="MunicipioNacimientoId",Etiqueta="Municipio de nacimiento"},
            await Catalogo("GeneroId","Género","generos"),await Catalogo("EstadoCivilId","Estado civil","estados-civiles"),await Catalogo("TipoSangreId","Tipo de sangre","tipos-sangre"),Campo("NumeroHijos","Número de hijos","number"),Campo("PersonasACargo","Personas a cargo","number"),
            await Catalogo("NivelEstudioId","Nivel de estudio","niveles-estudio"),await Catalogo("ProfesionId","Profesión","profesiones"),Campo("Activo","Empleado activo","checkbox")];
    }
}

[Modulo("nom.catalogos")]
public class CatalogosController(SigavNominaContext db,NominaService s,ILogger<CatalogosController> l):BaseNominaController<NmCatalogo>(db,s,l)
{
    protected override string Titulo=>"Catálogos y entidades";protected override string Descripcion=>"Selecciona un catálogo para administrar los datos de referencia.";
    protected override string[] Columnas=>["Código","Nombre","Descripción","Estado"];
    protected override bool TipoValido(string? tipo)=>tipo==null||CatalogoNomina.Catalogos.Any(c=>c.Codigo==tipo);
    protected override NmCatalogo Nuevo(string? tipo)=>new(){Tipo=tipo??"cargos"};
    protected override string? TipoRegistro(NmCatalogo x)=>x.Tipo;
    protected override IQueryable<NmCatalogo> Consulta(string? q,string? tipo)=>Db.Catalogos.AsNoTracking().Where(x=>x.Tipo==(tipo??"cargos")&&(q==null||x.Codigo.Contains(q)||x.Nombre.Contains(q)));
    protected override FilaNm Fila(NmCatalogo x)=>new(x.Id,[x.Codigo,x.Nombre,CatalogoNomina.Entidades.Contains(x.Tipo)&&(x.Nit??x.CodigoExterno)!=null?string.Join(" · ",new[]{x.Nit==null?null:"NIT "+x.Nit,x.CodigoExterno==null?null:"Código oficial "+x.CodigoExterno}.OfType<string>()):x.Descripcion??"—",x.Activo?"Activo":"Inactivo"],x.Version);
    protected override Task<List<CampoNm>> Campos(NmCatalogo x)=>Task.FromResult<List<CampoNm>>([Campo("Tipo","Catálogo","hidden"),Campo("Codigo","Código"),Campo("Nombre","Nombre"),Campo("CodigoExterno","Código oficial",CatalogoNomina.Entidades.Contains(x.Tipo)?"text":"hidden"),Campo("Nit","NIT",CatalogoNomina.Entidades.Contains(x.Tipo)?"text":"hidden"),Campo("Descripcion","Descripción","textarea"),Campo("Activo","Registro activo","checkbox")]);
}

[Modulo("nom.conceptos")]
public class ConceptosController(SigavNominaContext db,NominaService s,ILogger<ConceptosController> l):BaseNominaController<NmConcepto>(db,s,l)
{
    protected override string Titulo=>"Conceptos de nómina";protected override string Descripcion=>"Clasifica los devengos, deducciones, aportes y provisiones que se utilizan en las reglas de liquidación.";
    protected override string[] Columnas=>["Código","Concepto","Naturaleza","Unidad","Estado"];
    protected override IQueryable<NmConcepto> Consulta(string? q,string? tipo)=>Db.Conceptos.AsNoTracking().Where(x=>q==null||x.Codigo.Contains(q)||x.Nombre.Contains(q));
    protected override FilaNm Fila(NmConcepto x)=>new(x.Id,[x.Codigo,x.Nombre,x.Naturaleza,x.Unidad,x.Activo?"Activo":"Inactivo"],x.Version);
    protected override Task<List<CampoNm>> Campos(NmConcepto x)=>Task.FromResult<List<CampoNm>>([Campo("Codigo","Código"),Campo("Nombre","Nombre"),Elegir("Naturaleza","Naturaleza",CatalogoNomina.Naturalezas),Elegir("Unidad","Unidad de captura",CatalogoNomina.Unidades),Campo("Salarial","Constituye salario","checkbox"),Campo("BaseSeguridadSocial","Integra base de seguridad social","checkbox"),Campo("BasePrestaciones","Integra base de prestaciones","checkbox"),Campo("Descripcion","Criterio de aplicación","textarea"),Campo("Activo","Concepto activo","checkbox")]);
}

[Modulo("nom.parametros")]
public class ParametrosController(SigavNominaContext db,NominaService s,ILogger<ParametrosController> l):BaseNominaController<NmParametroAnual>(db,s,l)
{
    protected override string Titulo=>"Parámetros anuales";protected override string Descripcion=>"Administra los valores, porcentajes y fuentes de revisión de cada vigencia.";
    protected override string[] Columnas=>["Vigencia","Salario de referencia","UVT","Descuenta en ambos periodos","Fuente"];
    protected override IQueryable<NmParametroAnual> Consulta(string? q,string? tipo)=>Db.Parametros.AsNoTracking().Where(x=>q==null||x.Fuente.Contains(q));
    protected override FilaNm Fila(NmParametroAnual x)=>new(x.Id,[x.Anio.ToString(),x.SalarioMinimo.ToString("N0"),x.Uvt?.ToString("N0")??"Pendiente de publicación oficial",x.DescuentaAmbosPeriodos=="S"?"S · En las dos quincenas":"N · Todo en la segunda",x.Fuente],x.Version);
    protected override Task<List<CampoNm>> Campos(NmParametroAnual x)=>Task.FromResult<List<CampoNm>>([Campo("Anio","Vigencia","number"),Campo("SalarioMinimo","Salario mínimo de referencia","decimal"),Campo("AuxilioTransporte","Auxilio de transporte","decimal"),Campo("Uvt","Valor UVT","decimal"),Campo("SaludEmpleado","Salud empleado (%)","decimal"),Campo("SaludEmpleador","Salud empleador (%)","decimal"),Campo("PensionEmpleado","Pensión empleado (%)","decimal"),Campo("PensionEmpleador","Pensión empleador (%)","decimal"),new("DescuentaAmbosPeriodos","Se descuenta en ambos periodos","select",[new("N","N · Primera quincena plena; todo se descuenta en la segunda"),new("S","S · Se descuenta en las dos quincenas")]),new("PermiteAjusteMinimo","Mostrar el botón de subir salario mínimo","select",[new("S","S · Se muestra"),new("N","N · Se oculta")]),Campo("Fuente","Fuente de los valores / soporte de revisión","textarea")]);
}

[Modulo("nom.contratos")]
public class ContratosController(SigavNominaContext db,NominaService s,ILogger<ContratosController> l):BaseNominaController<NmContrato>(db,s,l)
{
    /// <summary>La misma lista de contratos para Talento Humano, cuando el parámetro general «Maneja Nómina en contratos» está en S.</summary>
    [NonAction]
    public Task<ListaNominaVista> ListaParaTalento(string? q,string estado,int pagina)=>Listar(q,null,estado,pagina);
    /// <summary>Resumen del contrato para la ventana flotante del listado.</summary>
    [HttpGet,ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
    public async Task<IActionResult> Resumen(int id,[FromServices]NavegacionService nav,[FromServices]NominaSp sql)
    {
        var c=await Db.Contratos.AsNoTracking().AsSplitQuery().Include(x=>x.Empresa).Include(x=>x.Empleado).Include(x=>x.TipoContrato).Include(x=>x.Vinculacion).Include(x=>x.Cargo).Include(x=>x.CentroCosto).Include(x=>x.CentroTrabajo).Include(x=>x.Unidad).Include(x=>x.Grupo).Include(x=>x.Municipio).Include(x=>x.Eps).Include(x=>x.Pension).Include(x=>x.Cesantias).Include(x=>x.Arl).Include(x=>x.Caja).Include(x=>x.Banco).Include(x=>x.MedioPago).SingleOrDefaultAsync(x=>x.Id==id);
        if(c==null)return NotFound();
        var hoy=DateOnly.FromDateTime(DateTime.Today);
        var salario=(await Db.SalariosVigentesAsync([id])).GetValueOrDefault(id)?.Salario??c.Salario;
        var acciones=new List<AccionFicha>();
        if(c.RetiroId==null&&await nav.PuedeAsync("nom.contratos",Sigav.Models.Navegacion.AccionPermiso.Editar))acciones.Add(new("Editar contrato",Url.Action(nameof(Editar),new{id})!,true));
        acciones.Add(new("Conceptos del contrato",Url.Action(nameof(Conceptos),new{id})!));
        if(c.Activo&&await nav.PuedeAsync("nom.contratos",Sigav.Models.Navegacion.AccionPermiso.Editar)){acciones.Add(new("Registrar aumento",Url.Action(nameof(Aumento),new{id})!,Ventana:true));acciones.Add(new("Actualizar contrato",Url.Action(nameof(Actualizar),new{id})!,Ventana:true));}
        if(c.Activo&&await nav.PuedeAsync("nom.liquidaciones",Sigav.Models.Navegacion.AccionPermiso.Crear))acciones.Add(new("Simular pago del mes",Url.Action(nameof(Simular),new{id})!,Ventana:true));
        if(c.Activo&&await nav.PuedeAsync("nom.retiro"))acciones.Add(new("Liquidar contrato",Url.Action(nameof(Liquidar),new{id})!,Ventana:true));
        if(c.RetiroId!=null&&await nav.PuedeAsync("nom.retiro"))acciones.Add(new("Revertir liquidación",Url.Action(nameof(Liquidar),new{id})!,Ventana:true));
        var conceptos=(await sql.Ejecutar("usp_Nm_ConceptosContrato",NominaSp.P("@ContratoId",System.Data.SqlDbType.Int,id))).Tables[1].Rows.Cast<System.Data.DataRow>().Where(r=>(bool)r["Activo"]).Select(r=>((string)r["Nombre"],(string?)(r["Valor"] is decimal v?FichaRapida.Cop(v)+((string)r["Naturaleza"]=="Deduccion"?" de descuento":""):(string)r["Detalle"]))).ToArray();
        var vencido=c.Activo&&c.Fin<hoy;
        return PartialView("_FichaRapida",new FichaRapida("Contrato "+c.Numero,c.Empleado.NombreCompleto+" · "+c.Empleado.TipoIdentificacion+" "+c.Empleado.Identificacion,vencido?"Activo con fecha vencida":c.Activo?"Activo":c.RetiroId!=null?"Inactivo · liquidado":"Inactivo",c.Activo&&!vencido,[
            new("Vinculación",("Empresa",c.Empresa.Nombre),("Tipo de contrato",c.TipoContrato.Nombre),("Tipo de vinculación",c.Vinculacion?.Nombre),("Fecha de inicio",FichaRapida.Dia(c.Inicio)),("Fecha de terminación",FichaRapida.Dia(c.Fin)??"Sin fecha final"),("Municipio de trabajo",c.Municipio?.NombreCompleto)),
            new("Cargo y ubicación",("Cargo",c.Cargo.Nombre),("Centro de costo",c.CentroCosto.Nombre),("Centro de trabajo",c.CentroTrabajo?.Nombre),("Unidad funcional",c.Unidad?.Nombre)),
            new("Salario y jornada",("Salario vigente",FichaRapida.Cop(salario)),("Tipo de salario",c.TipoSalario),("Periodicidad",c.Periodicidad),("Horas por mes",c.HorasMes.ToString("0.##")),("Grupo de nómina",c.Grupo?.Nombre)),
            new("Conceptos que se le pagan y descuentan",conceptos),
            new("Afiliaciones",("EPS",c.Eps?.Nombre),("Pensión",c.Pension?.Nombre),("Cesantías",c.Cesantias?.Nombre),("ARL",c.Arl?.Nombre),("Caja de compensación",c.Caja?.Nombre)),
            new("Pago",("Medio de pago",c.MedioPago?.Nombre),("Banco",c.Banco?.Nombre),("Tipo de cuenta",c.TipoCuenta),("Cuenta",FichaRapida.Cuenta(c.Cuenta)))],acciones));
    }
    /// <summary>Conceptos que se pagan y descuentan en cada nómina del contrato.</summary>
    [HttpGet,ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
    public async Task<IActionResult> Conceptos(int id,[FromServices]NominaSp sql)
    {
        try{return View(await sql.Ejecutar("usp_Nm_ConceptosContrato",NominaSp.P("@ContratoId",System.Data.SqlDbType.Int,id)));}
        catch(ReglaNominaException){return NotFound();}
    }
    [HttpPost,Permiso(Sigav.Models.Navegacion.AccionPermiso.Editar)]
    public async Task<IActionResult> GuardarConcepto(int id,int conceptoId,decimal? valor,string? aplica,bool activo,byte[]? version,[FromServices]NominaSp sql)
    {
        if(!ModelState.IsValid)TempData["Error"]="Revisa el concepto y su valor. No se guardó ningún cambio.";
        else try
        {
            await sql.Ejecutar("usp_Nm_GuardarConceptoContrato",NominaSp.P("@ContratoId",System.Data.SqlDbType.Int,id),NominaSp.P("@ConceptoId",System.Data.SqlDbType.Int,conceptoId),NominaSp.P("@Valor",System.Data.SqlDbType.Decimal,valor),NominaSp.P("@Aplica",System.Data.SqlDbType.NVarChar,aplica??"Todos",10),NominaSp.P("@Activo",System.Data.SqlDbType.Bit,activo),NominaSp.P("@Version",System.Data.SqlDbType.Binary,version is {Length:8}?version:null,8));
            TempData["Mensaje"]="Conceptos del contrato actualizados. Se aplican al preparar los periodos abiertos.";
        }
        catch(ReglaNominaException ex){TempData["Error"]=ex.Message;}
        return RedirectToAction(nameof(Conceptos),new{id});
    }
    /// <summary>Registra un salario fechado sin tocar el original del contrato.</summary>
    [HttpGet,Permiso(Sigav.Models.Navegacion.AccionPermiso.Editar),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
    public Task<IActionResult> Aumento(int id,[FromServices]NominaSp sql)=>VentanaAumento(id,sql);
    [HttpPost,Permiso(Sigav.Models.Navegacion.AccionPermiso.Editar)]
    public async Task<IActionResult> Aumento(int id,decimal? salario,DateOnly? desde,string? motivo,bool reemplazar,[FromServices]NominaSp sql)
    {
        if(!ModelState.IsValid||motivo?.Length>500)return await VentanaAumento(id,sql,error:"Revisa el salario, la fecha y el motivo. No se guardó ningún cambio.");
        try
        {
            var r=(await sql.Ejecutar("usp_Nm_RegistrarAumento",NominaSp.P("@ContratoId",System.Data.SqlDbType.Int,id),Fecha("@Desde",desde),NominaSp.P("@Salario",System.Data.SqlDbType.Decimal,salario),NominaSp.P("@Motivo",System.Data.SqlDbType.NVarChar,motivo,500),NominaSp.P("@Reemplazar",System.Data.SqlDbType.Bit,reemplazar))).Tables[0].Rows[0];
            return await VentanaAumento(id,sql,$"Aumento registrado: {FichaRapida.Cop((decimal)r["Salario"])} desde el {(DateTime)r["Desde"]:dd/MM/yyyy}. {((string)r["Talento"] switch{"Actualizado"=>"El salario base de Talento Humano también quedó actualizado. ","Programado"=>"El salario base de Talento Humano se actualizará al llegar esa fecha. ",_=>""})}Si ya preparaste la nómina de esa fecha, vuelve a prepararla.");
        }
        catch(ReglaNominaException ex){return await VentanaAumento(id,sql,error:ex.Message);}
    }
    async Task<IActionResult> VentanaAumento(int id,NominaSp sql,string? mensaje=null,string? error=null)
    {
        try{return PartialView("_RegistrarAumento",new ContratoFechasVista(await sql.Ejecutar("usp_Nm_ConsultarSalarios",NominaSp.P("@ContratoId",System.Data.SqlDbType.Int,id)),mensaje,error));}
        catch(ReglaNominaException){return NotFound();}
    }
    /// <summary>Fechas ya pagadas del contrato: prima, cesantías, vacaciones y aumento.</summary>
    [HttpGet,Permiso(Sigav.Models.Navegacion.AccionPermiso.Editar),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
    public Task<IActionResult> Actualizar(int id,[FromServices]NominaSp sql)=>Ventana("_ActualizarContrato",id,sql);
    [HttpPost,Permiso(Sigav.Models.Navegacion.AccionPermiso.Editar)]
    public async Task<IActionResult> Actualizar(int id,DateOnly? ultimaPrima,DateOnly? ultimaCesantia,DateOnly? vacacionesHasta,DateOnly? ultimoAumento,decimal? provision,bool generar,byte[]? version,[FromServices]NominaSp sql)
    {
        if(!ModelState.IsValid)return await Ventana("_ActualizarContrato",id,sql,error:"Revisa las fechas y el valor. No se guardó ningún cambio.");
        try
        {
            var r=(await sql.Ejecutar("usp_Nm_GuardarContratoFechas",NominaSp.P("@ContratoId",System.Data.SqlDbType.Int,id),Fecha("@UltimaPrima",ultimaPrima),Fecha("@UltimaCesantia",ultimaCesantia),Fecha("@VacacionesHasta",vacacionesHasta),Fecha("@UltimoAumento",ultimoAumento),NominaSp.P("@Provision",System.Data.SqlDbType.Decimal,provision),NominaSp.P("@Generar",System.Data.SqlDbType.Bit,generar),NominaSp.P("@Version",System.Data.SqlDbType.Binary,version is {Length:8}?version:null,8))).Tables[0].Rows[0];
            return await Ventana(generar?"_PeriodosVacaciones":"_ActualizarContrato",id,sql,generar?$"Fechas guardadas. Periodos generados: {r["Creados"]}.":"Fechas guardadas. La liquidación del contrato ya las usa.");
        }
        catch(ReglaNominaException ex){return await Ventana("_ActualizarContrato",id,sql,error:ex.Message);}
    }
    [HttpGet,ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
    public Task<IActionResult> PeriodosVacaciones(int id,int? editar,[FromServices]NominaSp sql)=>Ventana("_PeriodosVacaciones",id,sql,editar:editar);
    [HttpPost,Permiso(Sigav.Models.Navegacion.AccionPermiso.Editar)]
    public async Task<IActionResult> GuardarPeriodo(int id,int periodoId,decimal dias,decimal disfrutados,decimal compensados,byte[] version,[FromServices]NominaSp sql)
    {
        if(!ModelState.IsValid)return await Ventana("_PeriodosVacaciones",id,sql,error:"Revisa los días. No se guardó ningún cambio.",editar:periodoId);
        try{await sql.Ejecutar("usp_Nm_GuardarPeriodoVacacional",NominaSp.P("@ContratoId",System.Data.SqlDbType.Int,id),NominaSp.P("@Id",System.Data.SqlDbType.Int,periodoId),NominaSp.P("@Dias",System.Data.SqlDbType.Decimal,dias),NominaSp.P("@Disfrutados",System.Data.SqlDbType.Decimal,disfrutados),NominaSp.P("@Compensados",System.Data.SqlDbType.Decimal,compensados),NominaSp.P("@Version",System.Data.SqlDbType.Binary,version,8));return await Ventana("_PeriodosVacaciones",id,sql,"Periodo actualizado.");}
        catch(ReglaNominaException ex){return await Ventana("_PeriodosVacaciones",id,sql,error:ex.Message,editar:periodoId);}
    }
    /// <summary>Cuánto recibiría la persona en un mes, con el cálculo real y sin guardar nada.</summary>
    [HttpGet,ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
    public async Task<IActionResult> Simular(int id,string? mes,string? extras,[FromServices]NominaSp sql,[FromServices]Sigav.Services.TalentoHumano.TurnosService turnos)
    {
        System.Data.DataSet datos;try{datos=await sql.Ejecutar("usp_Nm_ConsultarContratoFechas",NominaSp.P("@ContratoId",System.Data.SqlDbType.Int,id));}catch(ReglaNominaException){return NotFound();}
        var hoy=DateOnly.FromDateTime(DateTime.Today);var texto=mes??hoy.ToString("yyyy-MM");var sinExtras=extras=="sin";
        if(!DateOnly.TryParseExact(texto+"-01","yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out var inicio))return PartialView("_SimularPago",new SimulacionPagoVista(datos,hoy.ToString("yyyy-MM"),Error:"Selecciona un mes válido.",SinExtras:sinExtras));
        try
        {
            var c=await Db.Contratos.AsNoTracking().Where(x=>x.Id==id).Select(x=>new{x.EmpleadoId,x.Periodicidad}).SingleAsync();var fin=inicio.AddMonths(1).AddDays(-1);
            (DateOnly,DateOnly)[] tramos=c.Periodicidad=="Quincenal"?[(inicio,inicio.AddDays(14)),(inicio.AddDays(15),fin)]:[(inicio,fin)];
            var filas=new List<HoraPendiente>();var sinCuadro=false;
            if(!sinExtras)foreach(var (a,b) in tramos)if(await turnos.ParaSimular(a,b,c.EmpleadoId) is {} h)filas.AddRange(h);else sinCuadro=true;
            var pago=await sql.Ejecutar("usp_Nm_SimularMes",NominaSp.P("@ContratoId",System.Data.SqlDbType.Int,id),NominaSp.P("@Anio",System.Data.SqlDbType.Int,inicio.Year),NominaSp.P("@Mes",System.Data.SqlDbType.Int,inicio.Month),NominaSp.P("@Turnos",System.Data.SqlDbType.NVarChar,filas.Count==0?null:System.Text.Json.JsonSerializer.Serialize(filas),-1),NominaSp.P("@Horas",System.Data.SqlDbType.NVarChar,sinExtras?"Sin":"Con",3));
            return PartialView("_SimularPago",new SimulacionPagoVista(datos,texto,pago,SinExtras:sinExtras,SinCuadro:sinCuadro));
        }
        catch(ReglaNominaException ex){return PartialView("_SimularPago",new SimulacionPagoVista(datos,texto,Error:ex.Message,SinExtras:sinExtras));}
    }
    /// <summary>Calcula la liquidación definitiva sin registrarla. Si el contrato ya está liquidado, muestra su liquidación y la opción de revertirla.</summary>
    [HttpGet,ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
    public async Task<IActionResult> Liquidar(int id,RetiroRapidoEntrada x,string? volver,[FromServices]NominaSp sql)
    {
        ViewData["Volver"]=Url.IsLocalUrl(volver)?volver:null;
        System.Data.DataSet datos;try{datos=await sql.Ejecutar("usp_Nm_ConsultarContratoFechas",NominaSp.P("@ContratoId",System.Data.SqlDbType.Int,id));}catch(ReglaNominaException){return NotFound();}
        if(!ModelState.IsValid)return PartialView("_LiquidarContrato",new ContratoFechasVista(datos,Error:"Revisa las fechas y los valores.",Retiro:x));
        var hoy=DateOnly.FromDateTime(DateTime.Today);var c=datos.Tables[0].Rows[0];var fin=c["Fin"] is DateTime f?DateOnly.FromDateTime(f):(DateOnly?)null;
        // Un contrato vencido se propone a su fecha final.
        if(c["RetiroId"] is int)return PartialView("_LiquidarContrato",new ContratoFechasVista(datos,Retiro:x));
        x.Fecha??=fin<hoy?fin:hoy;x.Causa??=fin.HasValue&&fin<=hoy?"Vencimiento":"Voluntario";
        if(!(bool)c["Activo"])return PartialView("_LiquidarContrato",new ContratoFechasVista(datos,Error:"El contrato está inactivo: ya no se puede liquidar.",Retiro:x));
        // Sin respuesta sobre los días laborados no se calcula: cambia lo que recibe la persona.
        if(x.IncluyeDias==null)return PartialView("_LiquidarContrato",new ContratoFechasVista(datos,Retiro:x));
        try{return PartialView("_LiquidarContrato",new ContratoFechasVista(datos,Retiro:x,Calculo:await sql.Ejecutar("usp_Nm_SimularRetiro",NominaSp.P("@ContratoId",System.Data.SqlDbType.Int,id),Fecha("@Retiro",x.Fecha),NominaSp.P("@Causa",System.Data.SqlDbType.NVarChar,x.Causa,30),NominaSp.P("@Variable",System.Data.SqlDbType.Decimal,x.SinExtras?0m:x.Variable),NominaSp.P("@DiasVacaciones",System.Data.SqlDbType.Decimal,x.DiasVacaciones),Fecha("@DesdePrima",x.DesdePrima),Fecha("@DesdeCesantias",x.DesdeCesantias),NominaSp.P("@IncluyeDias",System.Data.SqlDbType.Bit,x.IncluyeDias),NominaSp.P("@SinExtras",System.Data.SqlDbType.Bit,x.SinExtras))));}
        catch(ReglaNominaException ex){return PartialView("_LiquidarContrato",new ContratoFechasVista(datos,Error:ex.Message,Retiro:x));}
    }
    /// <summary>Deshace la liquidación definitiva: el contrato vuelve a quedar activo, con la fecha final que tenía.</summary>
    [HttpPost,Permiso(Sigav.Models.Navegacion.AccionPermiso.Aprobar)]
    public async Task<IActionResult> RevertirLiquidacion(int retiroId,byte[] version,string motivo,string? volver,[FromServices]NominaSp sql)
    {
        if(!ModelState.IsValid)TempData["Error"]="Escribe el motivo de la reversión. No se hizo ningún cambio.";
        else try
        {
            await sql.Ejecutar("usp_Nm_AccionPrestacion",NominaSp.P("@Id",System.Data.SqlDbType.Int,retiroId),NominaSp.P("@Version",System.Data.SqlDbType.Binary,version,8),NominaSp.P("@Accion",System.Data.SqlDbType.NVarChar,"Anular",20),NominaSp.P("@Motivo",System.Data.SqlDbType.NVarChar,motivo,1000));
            TempData["Mensaje"]="Liquidación revertida. El contrato quedó activo y con las condiciones que tenía antes de liquidarlo.";
        }
        catch(ReglaNominaException ex){TempData["Error"]=ex.Message;}
        return Url.IsLocalUrl(volver)?LocalRedirect(volver!):RedirectToAction(nameof(Index));
    }
    static Microsoft.Data.SqlClient.SqlParameter Fecha(string nombre,DateOnly? valor)=>NominaSp.P(nombre,System.Data.SqlDbType.Date,valor?.ToDateTime(TimeOnly.MinValue));
    async Task<IActionResult> Ventana(string vista,int id,NominaSp sql,string? mensaje=null,string? error=null,int? editar=null)
    {
        try{return PartialView(vista,new ContratoFechasVista(await sql.Ejecutar("usp_Nm_ConsultarContratoFechas",NominaSp.P("@ContratoId",System.Data.SqlDbType.Int,id)),mensaje,error,editar));}
        catch(ReglaNominaException){return NotFound();}
    }
    [HttpGet, Permiso(Sigav.Models.Navegacion.AccionPermiso.Editar)]
    public async Task<IActionResult> DesdeTalento(int empleadoId,int contratoId)
    {
        if(empleadoId<=0||contratoId<=0)return BadRequest();
        if(!await Db.Contratos.AnyAsync(c=>c.Id==contratoId&&c.EmpleadoId==empleadoId))return NotFound();
        return RedirectToAction(nameof(Editar),new{id=contratoId});
    }
    protected override string Titulo=>"Contratos";protected override string Descripcion=>"Relaciona empleado, empresa, salario, afiliaciones y datos de pago. Los contratos con novedades conservan su información histórica.";
    protected override string[] Columnas=>["Colaborador","Cargo","Vigencia","Salario","Estado"];
    protected override IQueryable<NmContrato> Consulta(string? q,string? tipo)=>Db.Contratos.AsNoTracking().Include(x=>x.Empresa).Include(x=>x.Empleado).Include(x=>x.Cargo).Include(x=>x.CentroCosto).Where(x=>q==null||x.Numero.Contains(q)||x.Empleado.Nombres.Contains(q)||x.Empleado.Apellidos.Contains(q)||x.Empleado.Identificacion.Contains(q));
    private Dictionary<int,SalarioVigente> salarios=[];
    protected override async Task PrepararFilas(List<NmContrato> registros)=>salarios=await Db.SalariosVigentesAsync(registros.Select(c=>c.Id).ToArray());
    private string[] DetalleSalario(int id)=>salarios.GetValueOrDefault(id) is {} s&&s.Salario!=s.Anterior?[s.Anterior.ToString("N0"),s.Desde.ToString("dd/MM/yyyy")]:["",""];
    protected override FilaNm Fila(NmContrato x)=>new(x.Id,[x.Numero,x.Empleado.NombreCompleto,x.Cargo.Nombre,x.CentroCosto.Nombre,x.Inicio.ToString("dd/MM/yyyy"),x.Fin?.ToString("dd/MM/yyyy")??"",(salarios.GetValueOrDefault(x.Id)?.Salario??x.Salario).ToString("N0"),!x.Activo?"Inactivo":x.Fin<DateOnly.FromDateTime(DateTime.Today)?"Vencido":"Activo",VariasEmpresas?x.Empresa.Nombre:"",..DetalleSalario(x.Id)],x.Version,x.RetiroId!=null?"Liquidado":null);
    private bool? variasEmpresas;private bool VariasEmpresas=>variasEmpresas??=Db.Contratos.Select(c=>c.EmpresaId).Distinct().Count()>1;
    private async Task<string?> AvisoSalario(int id)=>id>0&&(await Db.SalariosVigentesAsync([id])).GetValueOrDefault(id) is {} s?$"Este es el salario original del contrato. El salario vigente es $ {s.Salario:N0} desde el {s.Desde:dd/MM/yyyy} y es el que usa la nómina: cambiar este valor no lo modifica. Para subirlo usa «Registrar aumento» en el listado de contratos.":null;
    protected override async Task<List<CampoNm>> Campos(NmContrato x)=>[
        await Empresas(),new("EmpleadoId","Empleado","select",(await Db.Empleados.AsNoTracking().OrderBy(e=>e.Apellidos).ToListAsync()).Select(e=>new OpcionNm(e.Id.ToString(),e.Identificacion+" · "+e.NombreCompleto+(e.Activo?"":" (inactivo)"))).ToList()),
        Campo("Numero","Número de contrato"),await Catalogo("TipoContratoId","Tipo de contrato","tipos-contrato"),await Catalogo("VinculacionId","Tipo de vinculación","vinculaciones"),await Catalogo("CargoId","Cargo","cargos"),await Catalogo("CentroCostoId","Centro de costo","centros-costo"),await Catalogo("CentroTrabajoId","Centro de trabajo","centros-trabajo"),await Catalogo("UnidadId","Unidad funcional","unidades"),await Municipio("MunicipioId","Municipio de trabajo"),await Catalogo("GrupoId","Grupo de nómina","grupos"),
        Campo("Inicio","Fecha de inicio","date"),Campo("Fin","Fecha de terminación","date"),Campo("Salario","Salario básico","decimal") with{Aviso=await AvisoSalario(x.Id)},Campo("HorasMes","Horas pactadas por mes","decimal"),Elegir("TipoSalario","Tipo de salario",["Ordinario","Integral"]),Elegir("Periodicidad","Periodicidad",CatalogoNomina.Periodicidades),
        await Catalogo("EpsId","EPS","eps"),await Catalogo("PensionId","Fondo de pensiones","pensiones"),await Catalogo("CesantiasId","Fondo de cesantías","cesantias"),await Catalogo("ArlId","ARL","arl"),await Catalogo("CajaId","Caja de compensación","cajas"),await Catalogo("BancoId","Banco","bancos"),await Catalogo("MedioPagoId","Medio de pago","medios-pago"),Elegir("TipoCuenta","Tipo de cuenta",["Ahorros","Corriente"]),Campo("Cuenta","Cuenta bancaria"),Campo("Observaciones","Observaciones","textarea"),Campo("Activo","Contrato activo","checkbox")];
}
