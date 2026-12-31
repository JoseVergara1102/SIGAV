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
public class GestionIntegralController(SigavSeguridadContext db,NavegacionService nav,TalentoHumanoService th,GestionIntegralThService servicio,FormatosSistemasService formatos,ILogger<GestionIntegralController> logger):ThController(db,nav,th,logger)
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
 /// <summary>Los formatos de Sistemas se diligencian sobre su hoja y se eligen de las listas de la base.</summary>
 private async Task<IActionResult> Formulario(GestionIntegralEntrada x,bool nuevo=false)
 {
  await Combos(x.Proceso);var f=x.Proceso.StartsWith("fmt-")?FormatosInstitucionalesTh.Obtener(x.Proceso[4..]):null;if(f!=null&&ClavesFormatos.Lleva(f))Response.Headers.CacheControl="private, no-store";if(f?.ConDatos!=true)return View("Editar",x);
  var datos=await formatos.Datos(x.Id==0?AccionPermiso.Crear:AccionPermiso.Editar,f.Modulo);if(nuevo)x.Datos=FormatosSistemasService.Iniciales(f,datos);
  if(x.Id==0)FormatosSistemasService.Firmar(f,x.Datos??=[],datos.Firmante!);
  if(f.Id=="desempeno-biomedica"&&string.IsNullOrEmpty(x.Datos?.GetValueOrDefault("mediciones"))){var parametros=FormatosSistemasService.ParametrosDesempeno(datos);FormatosInstitucionalesTh.AplicarPlantilla(x.Datos??=[],parametros,Request.Query["plantilla"].FirstOrDefault()??parametros.FirstOrDefault()?[0]);}
  ViewBag.Hoja=new HojaFormato(f,x.Datos??[],true,datos);return View(f.Hoja==null?"Editar":"EditarHoja",x);
 }
 [HttpGet,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Nueva(string proceso,int? desde)
 {
  var p=await servicio.Exigir(proceso,AccionPermiso.Crear);
  // Duplicar: se copia lo diligenciado en otro registro del mismo formato, con fecha de hoy.
  if(desde is int origen){var g=await servicio.Obtener(origen);if(g.Proceso!=proceso||!proceso.StartsWith("fmt-"))return NotFound();var f=FormatosInstitucionalesTh.Obtener(proceso[4..]);var copia=FormatosInstitucionalesTh.Compatibles(f,g.Datos,g.Fecha);foreach(var c in f.Campos.Where(c=>c.Hoy))copia[c.Clave]=RelojTh.Hoy.ToString("yyyy-MM-dd");ClavesFormatos.Quitar(f,copia,"");
   return await Formulario(new(){Proceso=proceso,EmpleadoId=g.EmpleadoId,Titulo=g.Titulo,Descripcion=g.Descripcion,Responsable=g.Responsable,Datos=copia});}
  return await Formulario(new GestionIntegralEntrada{Proceso=proceso,Responsable=proceso.StartsWith("fmt-")?FormatosInstitucionalesTh.Obtener(proceso[4..]).NombreArea:"Talento Humano",Titulo=proceso.StartsWith("fmt-")?p.Nombre:"",Descripcion=proceso.StartsWith("fmt-")?"Diligenciamiento del formato institucional y conservación de sus soportes.":"",Datos=proceso.StartsWith("fmt-")?new(FormatosInstitucionalesTh.Obtener(proceso[4..]).Iniciales):[]},true);
 }
 [HttpGet,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Editar(int id){var g=await servicio.Obtener(id);await servicio.Exigir(g.Proceso,AccionPermiso.Editar);return await Formulario(GestionIntegralThService.Entrada(g));}
 [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Nueva(GestionIntegralEntrada x,string? despues){x.Id=0;return Guardar(x,despues);}
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Editar(GestionIntegralEntrada x,string? despues)=>Guardar(x,despues);
 private async Task<IActionResult> Guardar(GestionIntegralEntrada x,string? despues){if(ModelState.IsValid)try{var id=await servicio.Guardar(x);TempData["Mensaje"]="Registro y trazabilidad guardados.";if(despues=="imprimir"&&x.Proceso.StartsWith("fmt-"))return RedirectToAction("Imprimir","Formatos",new{id=x.Proceso[4..],registro=id,auto=1});return RedirectToAction(nameof(Detalle),new{id});}catch(Exception ex)when(Controlado(ex)){Error(ex);}return await Formulario(x);}
 [HttpGet]public async Task<IActionResult> Detalle(int id){var g=await servicio.Obtener(id);HttpContext.Items["Sigav.ModuloActual"]=ProcesosTalentoIntegral.Obtener(g.Proceso).Modulo;if(g.Proceso.StartsWith("fmt-")&&ClavesFormatos.Lleva(FormatosInstitucionalesTh.Obtener(g.Proceso[4..])))Response.Headers.CacheControl="private, no-store";return View(g);}
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Seguimiento(int id,string? version,EstadoGestionTh estado,string nota)=>Ejecutar(()=>servicio.Seguimiento(id,version,estado,nota),"Actuación registrada.",nameof(Detalle),new{id});
 [HttpPost,Permiso(AccionPermiso.Aprobar)]public Task<IActionResult> Aprobar(int id,string? version,string nota)=>Ejecutar(()=>servicio.Seguimiento(id,version,EstadoGestionTh.Aprobado,nota),"Decisión de aprobación registrada.",nameof(Detalle),new{id});
 [HttpPost,Permiso(AccionPermiso.Anular)]public Task<IActionResult> Anular(int id,string? version,string nota)=>Ejecutar(()=>servicio.Seguimiento(id,version,EstadoGestionTh.Anulado,nota),"Registro anulado con trazabilidad.",nameof(Detalle),new{id});
 [HttpPost,Permiso(AccionPermiso.Editar),RequestSizeLimit(11*1024*1024)]public Task<IActionResult> Cargar(int id,string? version,IFormFile? archivo)=>Ejecutar(async()=>{if(archivo==null)throw new ReglaThException("Selecciona un soporte.");await servicio.Cargar(id,version,archivo);},"Evidencia incorporada al expediente.",nameof(Detalle),new{id});
 [HttpGet]public async Task<IActionResult> Descargar(int id){var f=await servicio.Descargar(id);var archivos=HttpContext.RequestServices.GetRequiredService<ArchivoThService>();Response.Headers["X-Content-Type-Options"]="nosniff";return PhysicalFile(archivos.Ruta(new(){ClaveArchivo=f.ClaveArchivo}),f.TipoContenido,f.NombreOriginal);}
 [HttpGet,Permiso(AccionPermiso.Exportar)]public async Task<IActionResult> Exportar(string proceso)
 {
  var p=await servicio.Exigir(proceso,AccionPermiso.Exportar);var filas=await Db.Set<ThGestionIntegral>().AsNoTracking().Include(g=>g.Empleado).Where(g=>g.Proceso==proceso).OrderByDescending(g=>g.Fecha).Take(10001).ToListAsync();
  if(filas.Count>10000)throw new ReglaThException("El consolidado supera diez mil registros.");
  if(proceso.StartsWith("fmt-")&&FormatosInstitucionalesTh.Obtener(proceso[4..]) is var f&&ClavesFormatos.Lleva(f))foreach(var g in filas){var d=g.Datos;ClavesFormatos.Quitar(f,d);g.DatosJson=System.Text.Json.JsonSerializer.Serialize(d);}
  var r=await Th.Reporte(p.Nombre);r.Columnas=["Registro","Colaborador","Identificación","Actividad","Responsable","Fecha","Límite","Estado",..p.Campos.Select(c=>c.Nombre)];
  r.Filas=filas.Select(g=>new List<string>(new[]{g.Id.ToString(),g.Empleado?.NombreCompleto??"Institucional",g.Empleado?.NumeroIdentificacion??"",g.Titulo,g.Responsable,g.Fecha.ToString("yyyy-MM-dd"),g.Limite.ToString("yyyy-MM-dd"),ProcesosTalentoIntegral.Estado(g.Estado)}.Concat(p.Campos.Select(c=>g.Datos.GetValueOrDefault(c.Clave)??"")))).ToList();
  await HttpContext.RequestServices.GetRequiredService<TalentoIntegralService>().Auditar("ThGestionIntegral","Exportacion",proceso);return await Excel(r,"TalentoHumano-"+proceso);
 }
}
