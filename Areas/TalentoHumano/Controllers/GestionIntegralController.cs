using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services;
using Sigav.Services.TalentoHumano;
namespace Sigav.Areas.TalentoHumano.Controllers;
[AccesoSesion] // Cada operación exige el módulo y la acción del proceso en el servicio.
public class GestionIntegralController(SigavSeguridadContext db,NavegacionService nav,TalentoHumanoService th,GestionIntegralThService servicio,ILogger<GestionIntegralController> logger):ThController(db,nav,th,logger)
{
 [HttpGet,Modulo("th.formacion")]public Task<IActionResult> Formacion()=>Index("formacion",null,null);
 [HttpGet,Modulo("th.asistencia")]public Task<IActionResult> Asistencia()=>Index("asistencia",null,null);
 [HttpGet,Modulo("th.nomina")]public Task<IActionResult> Nomina()=>Index("nomina",null,null);
 [HttpGet,Modulo("th.sst")]public Task<IActionResult> Sst()=>Index("sst",null,null);
 [HttpGet,Modulo("th.bienestar")]public Task<IActionResult> Bienestar()=>Index("bienestar",null,null);
 [HttpGet,Modulo("th.disciplinarios")]public Task<IActionResult> Disciplinarios()=>Index("disciplinarios",null,null);
 [HttpGet,Modulo("th.retiros")]public Task<IActionResult> Retiros()=>Index("retiros",null,null);
 [HttpGet,Modulo("th.privilegios")]public Task<IActionResult> Privilegios()=>Index("privilegios",null,null);
 [HttpGet,Modulo("th.dimensionamiento")]public Task<IActionResult> Dimensionamiento()=>Index("dimensionamiento",null,null);
 [HttpGet]public async Task<IActionResult> Index(string? proceso,string? q,EstadoGestionTh? estado,int pagina=1)
 {
  var permitidos=new List<ProcesoIntegralTh>();foreach(var p in ProcesosTalentoIntegral.Todos)if(await Nav.PuedeAsync(p.Modulo))permitidos.Add(p);ViewBag.Procesos=permitidos;
  if(proceso==null)return View("Index",new List<ThGestionIntegral>());
  var actual=await servicio.Exigir(proceso);ViewBag.Proceso=actual;HttpContext.Items["Sigav.ModuloActual"]=actual.Modulo;
  if(!ModelState.IsValid||estado.HasValue&&!Enum.IsDefined(estado.Value))return BadRequest();
  var query=Db.Set<ThGestionIntegral>().AsNoTracking().Include(g=>g.Empleado).Where(g=>g.Proceso==proceso);
  if(estado.HasValue)query=query.Where(g=>g.Estado==estado);if(!string.IsNullOrWhiteSpace(q))query=query.Where(g=>g.Titulo.Contains(q)||g.Responsable.Contains(q));
  var total=await query.CountAsync();pagina=Math.Clamp(pagina,1,Math.Max(1,(total+14)/15));ViewBag.Total=total;ViewBag.Pagina=pagina;ViewBag.Q=q;ViewBag.Estado=estado;
  return View("Index",await query.OrderBy(g=>g.Estado==EstadoGestionTh.Finalizado||g.Estado==EstadoGestionTh.Anulado).ThenBy(g=>g.Limite).ThenBy(g=>g.Id).Skip((pagina-1)*15).Take(15).ToListAsync());
 }
 private async Task Combos(string proceso){var p=await servicio.Exigir(proceso);ViewBag.Proceso=p;HttpContext.Items["Sigav.ModuloActual"]=p.Modulo;}
 [HttpGet,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Nueva(string proceso){var p=await servicio.Exigir(proceso,AccionPermiso.Crear);await Combos(proceso);return View("Editar",new GestionIntegralEntrada{Proceso=proceso,Responsable=p.Modulo.StartsWith("af.")?"Sistemas":"Talento Humano",Titulo=proceso.StartsWith("fmt-")?p.Nombre:"",Descripcion=proceso.StartsWith("fmt-")?"Diligenciamiento del formato institucional y conservación de sus soportes.":"",Datos=proceso.StartsWith("fmt-")?new(FormatosInstitucionalesTh.Obtener(proceso[4..]).Iniciales):[]});}
 [HttpGet,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Editar(int id){var g=await servicio.Obtener(id);await servicio.Exigir(g.Proceso,AccionPermiso.Editar);await Combos(g.Proceso);return View(GestionIntegralThService.Entrada(g));}
 [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Nueva(GestionIntegralEntrada x){x.Id=0;return Guardar(x);}
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Editar(GestionIntegralEntrada x)=>Guardar(x);
 private async Task<IActionResult> Guardar(GestionIntegralEntrada x){if(ModelState.IsValid)try{var id=await servicio.Guardar(x);TempData["Mensaje"]="Registro y trazabilidad guardados.";return RedirectToAction(nameof(Detalle),new{id});}catch(Exception ex)when(Controlado(ex)){Error(ex);}await Combos(x.Proceso);return View("Editar",x);}
 [HttpGet]public async Task<IActionResult> Detalle(int id){var g=await servicio.Obtener(id);HttpContext.Items["Sigav.ModuloActual"]=ProcesosTalentoIntegral.Obtener(g.Proceso).Modulo;return View(g);}
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Seguimiento(int id,string? version,EstadoGestionTh estado,string nota)=>Ejecutar(()=>servicio.Seguimiento(id,version,estado,nota),"Actuación registrada.",nameof(Detalle),new{id});
 [HttpPost,Permiso(AccionPermiso.Aprobar)]public Task<IActionResult> Aprobar(int id,string? version,string nota)=>Ejecutar(()=>servicio.Seguimiento(id,version,EstadoGestionTh.Aprobado,nota),"Decisión de aprobación registrada.",nameof(Detalle),new{id});
 [HttpPost,Permiso(AccionPermiso.Anular)]public Task<IActionResult> Anular(int id,string? version,string nota)=>Ejecutar(()=>servicio.Seguimiento(id,version,EstadoGestionTh.Anulado,nota),"Registro anulado con trazabilidad.",nameof(Detalle),new{id});
 [HttpPost,Permiso(AccionPermiso.Editar),RequestSizeLimit(11*1024*1024)]public Task<IActionResult> Cargar(int id,string? version,IFormFile? archivo)=>Ejecutar(async()=>{if(archivo==null)throw new ReglaThException("Selecciona un soporte.");await servicio.Cargar(id,version,archivo);},"Evidencia incorporada al expediente.",nameof(Detalle),new{id});
 [HttpGet]public async Task<IActionResult> Descargar(int id){var f=await servicio.Descargar(id);var archivos=HttpContext.RequestServices.GetRequiredService<ArchivoThService>();Response.Headers["X-Content-Type-Options"]="nosniff";return PhysicalFile(archivos.Ruta(new(){ClaveArchivo=f.ClaveArchivo}),f.TipoContenido,f.NombreOriginal);}
 [HttpGet,Permiso(AccionPermiso.Exportar)]public async Task<IActionResult> Exportar(string proceso)
 {
  var p=await servicio.Exigir(proceso,AccionPermiso.Exportar);var filas=await Db.Set<ThGestionIntegral>().AsNoTracking().Include(g=>g.Empleado).Where(g=>g.Proceso==proceso).OrderByDescending(g=>g.Fecha).Take(10001).ToListAsync();
  if(filas.Count>10000)throw new ReglaThException("El consolidado supera diez mil registros.");
  var r=await Th.Reporte(p.Nombre);r.Columnas=["Registro","Colaborador","Identificación","Actividad","Responsable","Fecha","Límite","Estado",..p.Campos.Select(c=>c.Nombre)];
  r.Filas=filas.Select(g=>new List<string>(new[]{g.Id.ToString(),g.Empleado?.NombreCompleto??"Institucional",g.Empleado?.NumeroIdentificacion??"",g.Titulo,g.Responsable,g.Fecha.ToString("yyyy-MM-dd"),g.Limite.ToString("yyyy-MM-dd"),ProcesosTalentoIntegral.Estado(g.Estado)}.Concat(p.Campos.Select(c=>g.Datos.GetValueOrDefault(c.Clave)??"")))).ToList();
  await HttpContext.RequestServices.GetRequiredService<TalentoIntegralService>().Auditar("ThGestionIntegral","Exportacion",proceso);return await Excel(r,"TalentoHumano-"+proceso);
 }
}
