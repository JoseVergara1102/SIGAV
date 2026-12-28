using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Sigav.Areas.Nomina.Models;
using Sigav.Data;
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
    protected override string[] Columnas=>["Vigencia","Salario de referencia","UVT","Fuente"];
    protected override IQueryable<NmParametroAnual> Consulta(string? q,string? tipo)=>Db.Parametros.AsNoTracking().Where(x=>q==null||x.Fuente.Contains(q));
    protected override FilaNm Fila(NmParametroAnual x)=>new(x.Id,[x.Anio.ToString(),x.SalarioMinimo.ToString("N2"),x.Uvt?.ToString("N2")??"Pendiente de publicación oficial",x.Fuente],x.Version);
    protected override Task<List<CampoNm>> Campos(NmParametroAnual x)=>Task.FromResult<List<CampoNm>>([Campo("Anio","Vigencia","number"),Campo("SalarioMinimo","Salario mínimo de referencia","decimal"),Campo("AuxilioTransporte","Auxilio de transporte","decimal"),Campo("Uvt","Valor UVT","decimal"),Campo("SaludEmpleado","Salud empleado (%)","decimal"),Campo("SaludEmpleador","Salud empleador (%)","decimal"),Campo("PensionEmpleado","Pensión empleado (%)","decimal"),Campo("PensionEmpleador","Pensión empleador (%)","decimal"),Campo("Fuente","Fuente de los valores / soporte de revisión","textarea")]);
}

[Modulo("nom.contratos")]
public class ContratosController(SigavNominaContext db,NominaService s,ILogger<ContratosController> l):BaseNominaController<NmContrato>(db,s,l)
{
    [HttpGet, Permiso(Sigav.Models.Navegacion.AccionPermiso.Editar)]
    public async Task<IActionResult> DesdeTalento(int empleadoId,int contratoId)
    {
        if(empleadoId<=0||contratoId<=0)return BadRequest();
        if(!await Db.Contratos.AnyAsync(c=>c.Id==contratoId&&c.EmpleadoId==empleadoId))return NotFound();
        return RedirectToAction(nameof(Editar),new{id=contratoId});
    }
    protected override string Titulo=>"Contratos";protected override string Descripcion=>"Relaciona empleado, empresa, salario, afiliaciones y datos de pago. Los contratos con novedades conservan su información histórica.";
    protected override string[] Columnas=>["Número","Empleado","Empresa","Vigencia","Salario","Estado"];
    protected override IQueryable<NmContrato> Consulta(string? q,string? tipo)=>Db.Contratos.AsNoTracking().Include(x=>x.Empresa).Include(x=>x.Empleado).Where(x=>q==null||x.Numero.Contains(q)||x.Empleado.Nombres.Contains(q)||x.Empleado.Apellidos.Contains(q)||x.Empleado.Identificacion.Contains(q));
    protected override FilaNm Fila(NmContrato x)=>new(x.Id,[x.Numero,x.Empleado.NombreCompleto,x.Empresa.Nombre,x.Inicio.ToString("dd/MM/yyyy")+" · "+(x.Fin?.ToString("dd/MM/yyyy")??"Sin fecha final"),x.Salario.ToString("N2"),x.Activo?"Activo":"Inactivo"],x.Version);
    protected override async Task<List<CampoNm>> Campos(NmContrato x)=>[
        await Empresas(),new("EmpleadoId","Empleado","select",(await Db.Empleados.AsNoTracking().OrderBy(e=>e.Apellidos).ToListAsync()).Select(e=>new OpcionNm(e.Id.ToString(),e.Identificacion+" · "+e.NombreCompleto+(e.Activo?"":" (inactivo)"))).ToList()),
        Campo("Numero","Número de contrato"),await Catalogo("TipoContratoId","Tipo de contrato","tipos-contrato"),await Catalogo("VinculacionId","Tipo de vinculación","vinculaciones"),await Catalogo("CargoId","Cargo","cargos"),await Catalogo("CentroCostoId","Centro de costo","centros-costo"),await Catalogo("CentroTrabajoId","Centro de trabajo","centros-trabajo"),await Catalogo("UnidadId","Unidad funcional","unidades"),await Municipio("MunicipioId","Municipio de trabajo"),await Catalogo("GrupoId","Grupo de nómina","grupos"),
        Campo("Inicio","Fecha de inicio","date"),Campo("Fin","Fecha de terminación","date"),Campo("Salario","Salario básico","decimal"),Campo("HorasMes","Horas pactadas por mes","decimal"),Elegir("TipoSalario","Tipo de salario",["Ordinario","Integral"]),Elegir("Periodicidad","Periodicidad",CatalogoNomina.Periodicidades),
        await Catalogo("EpsId","EPS","eps"),await Catalogo("PensionId","Fondo de pensiones","pensiones"),await Catalogo("CesantiasId","Fondo de cesantías","cesantias"),await Catalogo("ArlId","ARL","arl"),await Catalogo("CajaId","Caja de compensación","cajas"),await Catalogo("BancoId","Banco","bancos"),await Catalogo("MedioPagoId","Medio de pago","medios-pago"),Elegir("TipoCuenta","Tipo de cuenta",["Ahorros","Corriente"]),Campo("Cuenta","Cuenta bancaria"),Campo("Observaciones","Observaciones","textarea"),Campo("Activo","Contrato activo","checkbox")];
}
