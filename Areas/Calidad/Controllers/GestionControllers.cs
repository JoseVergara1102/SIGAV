using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.Calidad.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services.Calidad;
using Sigav.Services.Tickets;
namespace Sigav.Areas.Calidad.Controllers;

[Area("Calidad")]
public abstract partial class GestionCalidadController(SigavSeguridadContext db, string tipo) : Controller
{
    protected const string Carpeta = "~/Areas/Calidad/Views/Gestion/";
    private IQueryable<CalRegistro> Consulta => db.CalRegistros.Where(x => x.Tipo == tipo);
    [HttpGet] public async Task<IActionResult> Index(string? buscar, string? estado, int pagina = 1,string? prioridad=null,bool soloVencidos=false,string orden="vencimiento")
    {
        var q = Consulta.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(buscar)) q = q.Where(x => x.Codigo.Contains(buscar) || x.Titulo.Contains(buscar) || x.Proceso.Contains(buscar) || x.Responsable.Contains(buscar));
        if (CatalogoCalidad.Estados.Contains(estado)) q = q.Where(x => x.Estado == estado);
        if(CatalogoCalidad.Prioridades.Contains(prioridad))q=q.Where(x=>x.Prioridad==prioridad);
        if(soloVencidos){var hoy=RelojCalidad.Hoy;q=q.Where(x=>x.Vencimiento<hoy&&x.Estado!="Cerrado"&&x.Estado!="Anulado");}
        q=orden switch{"recientes"=>q.OrderByDescending(x=>x.Actualizado).ThenByDescending(x=>x.Id),"codigo"=>q.OrderBy(x=>x.Codigo).ThenBy(x=>x.Id),_=>q.OrderBy(x=>x.Vencimiento==null).ThenBy(x=>x.Vencimiento).ThenByDescending(x=>x.Id)};
        q=await Preparar(q);
        var total = await q.CountAsync(); pagina = Math.Clamp(pagina, 1, Math.Max(1, (total + 14) / 15));
        return View(Carpeta + "Index.cshtml", new CalListado(tipo, await q.Skip((pagina-1)*15).Take(15).ToListAsync(), total, pagina, buscar, estado,prioridad,soloVencidos,orden));
    }
    /// <summary>Datos y filtros propios de un submódulo.</summary>
    protected virtual Task<IQueryable<CalRegistro>> Preparar(IQueryable<CalRegistro> q)=>Task.FromResult(q);
    protected virtual Task PrepararDetalle(int id)=>Task.CompletedTask;
    [HttpGet, Permiso(AccionPermiso.Crear)] public IActionResult Registrar() => View(Carpeta + "Editar.cshtml", new CalRegistro { Tipo = tipo });
    [HttpPost, Permiso(AccionPermiso.Crear)] public async Task<IActionResult> Registrar(CalRegistro entrada)
    {
        entrada.Tipo = tipo; entrada.Id = 0; entrada.Estado = "Borrador";
        ModelState.Remove(nameof(entrada.Tipo)); ModelState.Remove(nameof(entrada.Estado));
        if(tipo=="pqrsf"&&entrada.Vencimiento==null)
        {
            var dias=(await db.CalConfiguraciones.AsNoTracking().SingleAsync()).DiasPqrsf;
            if(entrada.Fecha.Date<=DateTime.MaxValue.Date.AddDays(-dias))entrada.Vencimiento=entrada.Fecha.AddDays(dias);
            else ModelState.AddModelError("Fecha","La fecha de radicación está fuera del rango permitido.");
        }
        await Validar(entrada);
        if (!ModelState.IsValid) return View(Carpeta + "Editar.cshtml", entrada);
        entrada.CreadoPor = User.Identity!.Name ?? "Usuario"; entrada.Creado = entrada.Actualizado = DateTimeOffset.UtcNow;
        db.CalRegistros.Add(entrada);
        db.CalSeguimientos.Add(new CalSeguimiento { Registro = entrada, Usuario = entrada.CreadoPor, Nota = "Registro creado.", Estado = entrada.Estado });
        try { await db.SaveChangesAsync(); }
        catch(DbUpdateException ex) when (Duplicado(ex)) { ModelState.AddModelError("Codigo", "Este código ya existe en el submódulo."); return View(Carpeta+"Editar.cshtml", entrada); }
        TempData["Mensaje"] = "Registro creado correctamente.";
        return RedirectToAction(nameof(Detalle), new { id = entrada.Id });
    }
    [HttpGet, Permiso(AccionPermiso.Editar)] public async Task<IActionResult> Editar(int id)
    {
        var r = await Consulta.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id);
        if (r == null) return NotFound(); if (r.Estado is "Cerrado" or "Anulado") return BadRequest("El registro ya está finalizado.");
        r.CargarCampos();
        return View(Carpeta+"Editar.cshtml", r);
    }
    [HttpPost, Permiso(AccionPermiso.Editar)] public async Task<IActionResult> Editar(int id, CalRegistro entrada)
    {
        var r = await Consulta.SingleOrDefaultAsync(x => x.Id == id); if (r == null) return NotFound();
        if (r.Estado is "Cerrado" or "Anulado") return BadRequest("El registro ya está finalizado.");
        entrada.Id=id; entrada.Tipo=tipo; await Validar(entrada);
        if (!ModelState.IsValid) return View(Carpeta+"Editar.cshtml", entrada);
        db.CalRevisiones.Add(new CalRevision{RegistroId=id,DatosJson=System.Text.Json.JsonSerializer.Serialize(r),Usuario=User.Identity!.Name??"Usuario"});
        db.Entry(r).Property(x=>x.Version).OriginalValue=entrada.Version;
        r.Codigo=entrada.Codigo; r.Titulo=entrada.Titulo; r.Proceso=entrada.Proceso; r.Responsable=entrada.Responsable;
        r.Prioridad=entrada.Prioridad; r.Fecha=entrada.Fecha; r.Vencimiento=entrada.Vencimiento; r.Descripcion=entrada.Descripcion;
        r.Analisis=entrada.Analisis; r.Control=entrada.Control; r.Revision=entrada.Revision; r.Enlace=entrada.Enlace;
        r.Numerador=entrada.Numerador; r.Denominador=entrada.Denominador; r.Meta=entrada.Meta; r.MetaMinima=entrada.MetaMinima;
        r.Probabilidad=entrada.Probabilidad; r.Impacto=entrada.Impacto; r.Actualizado=DateTimeOffset.UtcNow;
        r.DatosJson=entrada.DatosJson;
        db.CalSeguimientos.Add(new CalSeguimiento { RegistroId=id, Usuario=User.Identity!.Name??"Usuario", Nota="Información actualizada.", Estado=r.Estado });
        try { await db.SaveChangesAsync(); }
        catch(DbUpdateConcurrencyException) { return Conflict("Otro usuario modificó el registro. Recarga la página antes de continuar."); }
        catch(DbUpdateException ex) when (Duplicado(ex)) { ModelState.AddModelError("Codigo","Este código ya existe en el submódulo."); return View(Carpeta+"Editar.cshtml",entrada); }
        return RedirectToAction(nameof(Detalle),new{id});
    }
    [HttpGet] public async Task<IActionResult> Detalle(int id)
    {
        var r=await Consulta.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id); if(r==null)return NotFound();
        r.CargarCampos();await PrepararDetalle(id);
        ViewBag.Vinculos=await HttpContext.RequestServices.GetRequiredService<IntegracionCalidadService>().Vinculos(id);
        return View(Carpeta+"Detalle.cshtml",new CalDetalle(r,await db.CalSeguimientos.AsNoTracking().Where(x=>x.RegistroId==id).OrderByDescending(x=>x.Fecha).ThenByDescending(x=>x.Id).ToListAsync(),await db.CalCompromisos.AsNoTracking().Where(x=>x.RegistroId==id).OrderBy(x=>x.Completado).ThenBy(x=>x.Vencimiento).ToListAsync(),await db.CalEvidencias.AsNoTracking().Where(x=>x.RegistroId==id).OrderByDescending(x=>x.Fecha).ToListAsync(),await db.CalRevisiones.AsNoTracking().Where(x=>x.RegistroId==id).OrderByDescending(x=>x.Fecha).Select(x=>new CalRevision{Id=x.Id,RegistroId=x.RegistroId,Fecha=x.Fecha,Usuario=x.Usuario}).ToListAsync()));
    }
    [HttpPost, Permiso(AccionPermiso.Editar)] public Task<IActionResult> Seguimiento(int id,string nota,string estado,byte[] version) => Cambiar(id,nota,estado,version,false,false);
    [HttpPost, Permiso(AccionPermiso.Aprobar)] public Task<IActionResult> Cerrar(int id,string nota,byte[] version) => Cambiar(id,nota,"Cerrado",version,true,false);
    [HttpPost, Permiso(AccionPermiso.Anular)] public Task<IActionResult> Anular(int id,string nota,byte[] version) => Cambiar(id,nota,"Anulado",version,false,true);
    private async Task<IActionResult> Cambiar(int id,string nota,string estado,byte[] version,bool cierre,bool anulacion)
    {
        await using var tx=db.Database.CurrentTransaction==null?await db.Database.BeginTransactionAsync():null;await ControlDependenciasTicket.Bloquear(db);
        var r=await Consulta.SingleOrDefaultAsync(x=>x.Id==id); if(r==null)return NotFound();
        if(string.IsNullOrWhiteSpace(nota)||nota.Length>4000) return BadRequest("Escribe una observación de hasta 4000 caracteres.");
        if(r.Estado is "Cerrado" or "Anulado")return BadRequest("El registro ya está finalizado.");
        if(version==null||version.Length!=8)return BadRequest("Falta la versión del registro. Recarga la página.");
        if(!cierre&&!anulacion&&estado is not "Borrador" and not "En gestión" and not "En revisión")return BadRequest("Estado no válido.");
        if(cierre && (r.Estado!="En revisión" || string.IsNullOrWhiteSpace(r.Analisis) || string.IsNullOrWhiteSpace(r.Control)))return BadRequest("Para cerrar, envía a revisión y completa el análisis y las acciones o controles.");
        if(cierre)
        {
            if(FichaCalidadService.ImpedimentoCierre(r) is {} motivo)return BadRequest(motivo);
            if(FichaCalidadService.Validar(r).Count>0)return BadRequest("Completa la ficha del proceso antes de aprobar el cierre.");
            var config=await db.CalConfiguraciones.AsNoTracking().SingleAsync();
            if(config.ExigirCompromisosCerrados&&await db.CalCompromisos.AnyAsync(x=>x.RegistroId==id&&!x.Completado))return BadRequest("Completa los compromisos pendientes antes de cerrar el registro.");
        }
        db.Entry(r).Property(x=>x.Version).OriginalValue=version;
        r.Estado=estado; r.Actualizado=DateTimeOffset.UtcNow;
        db.CalSeguimientos.Add(new CalSeguimiento{RegistroId=id,Nota=nota.Trim(),Estado=estado,Usuario=User.Identity!.Name??"Usuario"});
        await SincronizacionGestion.DesdeCalidad(db,r,HttpContext.RequestServices.GetRequiredService<Sigav.Services.NavegacionService>().UsuarioId);
        try{await db.SaveChangesAsync();if(tx!=null)await tx.CommitAsync();}catch(DbUpdateConcurrencyException){return Conflict("Otro usuario modificó el registro. Recarga la página.");}
        return RedirectToAction(nameof(Detalle),new{id});
    }
    private async Task Validar(CalRegistro r)
    {
        r.Codigo=(r.Codigo??"").Trim(); r.Titulo=(r.Titulo??"").Trim();
        if(string.IsNullOrWhiteSpace(r.Codigo))ModelState.AddModelError("Codigo","Indica el código.");
        if(string.IsNullOrWhiteSpace(r.Titulo))ModelState.AddModelError("Titulo","Indica el título.");
        foreach(var error in FichaCalidadService.Validar(r))ModelState.AddModelError(error.Key,error.Value);
        if(r.Id>0&&(r.Version==null||r.Version.Length!=8))ModelState.AddModelError("Version","Recarga el formulario para obtener la versión vigente.");
        if(!CatalogoCalidad.Prioridades.Contains(r.Prioridad))ModelState.AddModelError("Prioridad","Selecciona una prioridad válida.");
        if(r.Vencimiento<r.Fecha)ModelState.AddModelError("Vencimiento","El vencimiento debe ser igual o posterior a la fecha inicial.");
        if(r.Fecha==default)ModelState.AddModelError("Fecha","Indica la fecha inicial.");
        if(await Consulta.AnyAsync(x=>x.Codigo==r.Codigo&&x.Id!=r.Id))ModelState.AddModelError("Codigo","Este código ya existe en el submódulo.");
        if(r.Enlace!=null&&(!Uri.TryCreate(r.Enlace,UriKind.Absolute,out var url)||url.Scheme is not "https" and not "http"))ModelState.AddModelError("Enlace","Utiliza una dirección HTTPS o HTTP válida.");
        if(tipo=="indicadores"&&(r.Numerador==null||r.Denominador==null||r.Meta==null))ModelState.AddModelError("","Completa numerador, denominador y meta del indicador.");
        if(tipo=="riesgos"&&(r.Probabilidad==null||r.Impacto==null))ModelState.AddModelError("","Completa probabilidad e impacto del riesgo.");
        if(tipo=="documentos"&&string.IsNullOrWhiteSpace(r.Revision))ModelState.AddModelError("Revision","Indica la versión documental.");
    }
    private static bool Duplicado(DbUpdateException e)=>e.InnerException is Microsoft.Data.SqlClient.SqlException sql && sql.Number is 2601 or 2627;
}
// Gestión documental: ver DocumentosController.cs.
[Modulo("cal.procesos")] public class ProcesosController(SigavSeguridadContext db):GestionCalidadController(db,"procesos");
[Modulo("cal.indicadores")] public class IndicadoresController(SigavSeguridadContext db):GestionCalidadController(db,"indicadores");
[Modulo("cal.auditorias")] public class AuditoriasController(SigavSeguridadContext db):GestionCalidadController(db,"auditorias");
[Modulo("cal.mejoramiento")] public class MejoramientoController(SigavSeguridadContext db):GestionCalidadController(db,"mejoramiento");
[Modulo("cal.riesgos")] public class RiesgosController(SigavSeguridadContext db):GestionCalidadController(db,"riesgos");
[Modulo("cal.seguridad")] public class SeguridadController(SigavSeguridadContext db):GestionCalidadController(db,"seguridad");
[Modulo("cal.habilitacion")] public class HabilitacionController(SigavSeguridadContext db):GestionCalidadController(db,"habilitacion");
[Modulo("cal.acreditacion")] public class AcreditacionController(SigavSeguridadContext db):GestionCalidadController(db,"acreditacion");
[Modulo("cal.pamec")] public class PamecController(SigavSeguridadContext db):GestionCalidadController(db,"pamec");
[Modulo("cal.pqrsf")] public class PqrsfController(SigavSeguridadContext db):GestionCalidadController(db,"pqrsf");
[Modulo("cal.humanizacion")] public class HumanizacionController(SigavSeguridadContext db):GestionCalidadController(db,"humanizacion");
[Modulo("cal.normativa")] public class NormativaController(SigavSeguridadContext db):GestionCalidadController(db,"normativa");
[Modulo("cal.guias")] public class GuiasController(SigavSeguridadContext db):GestionCalidadController(db,"guias");
[Modulo("cal.vigilancia")] public class VigilanciaController(SigavSeguridadContext db):GestionCalidadController(db,"vigilancia");
[Modulo("cal.capacitaciones")] public class CapacitacionesController(SigavSeguridadContext db):GestionCalidadController(db,"capacitaciones");
[Modulo("cal.comites")] public class ComitesController(SigavSeguridadContext db):GestionCalidadController(db,"comites");
[Modulo("cal.hallazgos")] public class HallazgosController(SigavSeguridadContext db):GestionCalidadController(db,"hallazgos");
[Modulo("cal.cambios")] public class CambiosController(SigavSeguridadContext db):GestionCalidadController(db,"cambios");
[Modulo("cal.continuidad")] public class ContinuidadController(SigavSeguridadContext db):GestionCalidadController(db,"continuidad");
[Modulo("cal.direccion")] public class DireccionController(SigavSeguridadContext db):GestionCalidadController(db,"direccion");
