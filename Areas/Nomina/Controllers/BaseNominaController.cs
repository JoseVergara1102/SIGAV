using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.Nomina.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services.Nomina;

namespace Sigav.Areas.Nomina.Controllers;

[Area("Nomina")]
public abstract class BaseNominaController<T>(SigavNominaContext db,NominaService servicio,ILogger logger):Controller where T:class,IRegistroNm,new()
{
    protected SigavNominaContext Db=>db;
    protected NominaService Servicio=>servicio;
    protected abstract string Titulo {get;}
    protected abstract string Descripcion {get;}
    protected abstract string[] Columnas {get;}
    protected abstract IQueryable<T> Consulta(string? q,string? tipo);
    protected abstract FilaNm Fila(T registro);
    /// <summary>Carga lo que necesiten las filas de la página antes de mostrarlas.</summary>
    protected virtual Task PrepararFilas(List<T> registros)=>Task.CompletedTask;
    protected abstract Task<List<CampoNm>> Campos(T registro);
    protected virtual bool TipoValido(string? tipo)=>true;
    protected virtual T Nuevo(string? tipo)=>new();
    protected virtual string? TipoRegistro(T dato)=>null;

    [HttpGet]
    public virtual async Task<IActionResult> Index(string? q,string? tipo,int pagina=1)
    {
        if(!TipoValido(tipo))return NotFound();
        q=q?.Trim();if(q?.Length>150)return BadRequest();
        var estado=Request.Query["estado"].ToString();if(estado is not ("" or "activo" or "inactivo")&&ConEstado)return BadRequest();
        return View("~/Areas/Nomina/Views/Shared/Lista.cshtml",await Listar(q,tipo,estado,pagina));
    }
    private static bool ConEstado=>typeof(T).GetProperty("Activo")?.PropertyType==typeof(bool);
    protected async Task<ListaNominaVista> Listar(string? q,string? tipo,string estado,int pagina)
    {
        var consulta=Consulta(q,tipo);var filtrar=ConEstado;
        if(filtrar&&estado!="")consulta=consulta.Where(x=>EF.Property<bool>(x,"Activo")== (estado=="activo"));
        var total=await consulta.CountAsync();pagina=Math.Clamp(pagina,1,Math.Max(1,(total+14)/15));
        var registros=await consulta.OrderByDescending(x=>x.Id).Skip((pagina-1)*15).Take(15).ToListAsync();await PrepararFilas(registros);
        return new ListaNominaVista{Titulo=Titulo,Descripcion=Descripcion,Columnas=Columnas,Total=total,Pagina=pagina,Q=q,Tipo=tipo,Estado=estado,FiltrarEstado=filtrar,Filas=registros.Select(Fila).ToList()};
    }
    [HttpGet,Permiso(AccionPermiso.Crear)]
    public async Task<IActionResult> Registrar(string? tipo,int? empleadoId=null)
    {
        if(!TipoValido(tipo))return NotFound();
        var nuevo=Nuevo(tipo);
        if(nuevo is NmContrato contrato&&empleadoId.HasValue)
        {
            if(!await Db.Empleados.AnyAsync(e=>e.Id==empleadoId&&e.Activo))return NotFound();
            contrato.EmpleadoId=empleadoId.Value;
        }
        return await Formulario(nuevo,false);
    }
    [HttpGet,Permiso(AccionPermiso.Editar)]
    public async Task<IActionResult> Editar(int id)
    {
        var x=await Db.Set<T>().AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id);if(x==null)return NotFound();return await Formulario(x,true);
    }
    [HttpPost,Permiso(AccionPermiso.Crear)]
    public Task<IActionResult> Registrar(T x)=>Guardar(x,false);
    [HttpPost,Permiso(AccionPermiso.Editar)]
    public Task<IActionResult> Editar(T x)=>Guardar(x,true);
    private async Task<IActionResult> Guardar(T x,bool editar)
    {
        if(!TipoValido(TipoRegistro(x)))return NotFound();
        if(ModelState.IsValid)
        {
            try{await servicio.Guardar(x,editar);TempData["Mensaje"]="Registro guardado correctamente.";return RedirectToAction(nameof(Index),new{tipo=TipoRegistro(x)});}
            catch(ReglaNominaException ex){ModelState.AddModelError("",ex.Message);}
            catch(DbUpdateConcurrencyException){ModelState.AddModelError("","El registro cambió en otra sesión. Recarga la página.");}
            catch(Exception ex)when(ErroresDatos.EsError(ex)){logger.LogError(ex,"Error guardando información de Nómina.");ModelState.AddModelError("","No fue posible guardar. Revisa si el código ya existe y vuelve a consultar el registro.");}
        }
        return await Formulario(x,editar);
    }
    protected async Task<IActionResult> Formulario(T x,bool editar)=>View("~/Areas/Nomina/Views/Shared/Formulario.cshtml",new FormularioNominaVista{Titulo=Titulo,Registro=x,Editar=editar,Tipo=TipoRegistro(x),Campos=await Campos(x)});
    protected static CampoNm Campo(string nombre,string etiqueta,string tipo="text",string? grupo=null)=>new(nombre,etiqueta,tipo,null,grupo);
    protected static CampoNm Elegir(string nombre,string etiqueta,IEnumerable<string> valores,string? grupo=null)=>new(nombre,etiqueta,"select",valores.Select(v=>new OpcionNm(v,v)).ToList(),grupo);
    protected async Task<CampoNm> Catalogo(string nombre,string etiqueta,string tipo)=>new(nombre,etiqueta,"select",(await Db.Catalogos.AsNoTracking().Where(c=>c.Tipo==tipo).OrderBy(c=>c.Nombre).ToListAsync()).Select(c=>new OpcionNm(c.Id.ToString(),c.Nombre+(c.Activo?"":" (inactivo)"))).ToList());
    protected async Task<CampoNm> Municipio(string nombre,string etiqueta)=>new(nombre,etiqueta,"select",(await Db.Municipios.AsNoTracking().OrderBy(m=>m.Nombre).ThenBy(m=>m.Departamento).ToListAsync()).Select(m=>new OpcionNm(m.Id.ToString(),m.NombreCompleto)).ToList());
    protected async Task<CampoNm> Empresas()=>new("EmpresaId","Empresa institucional","select",(await Db.Empresas.AsNoTracking().Where(e=>e.Activa).OrderBy(e=>e.Nombre).ToListAsync()).Select(e=>new OpcionNm(e.Id.ToString(),e.Nombre)).ToList());
}
