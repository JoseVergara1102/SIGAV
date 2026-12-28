using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Data;
using Sigav.Security;
using Sigav.Models.Navegacion;
using Sigav.Services;
using Sigav.Services.ActivoFijo;
using Sigav.Services.TalentoHumano;
namespace Sigav.Areas.ActivoFijo.Controllers;
[Modulo("af.sistemas.inventario")]
public class EquiposController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService reportero,ILogger<EquiposController> logger):AfController(db,nav,af,reportero,logger)
{
 private IQueryable<AfEquipo> Consulta(string? q,EstadoEquipo? estado,int? categoriaId,int? ubicacionId,int? responsableId)=>Af.Equipos().AsNoTracking().Where(e=>(q==null||e.Codigo.Contains(q)||e.Nombre.Contains(q)||e.Serie!=null&&e.Serie.Contains(q)||e.Hostname!=null&&e.Hostname.Contains(q)||e.ResponsableGenerico!=null&&e.ResponsableGenerico.Contains(q))&&(estado==null||e.Estado==estado)&&(categoriaId==null||e.CategoriaId==categoriaId)&&(ubicacionId==null||e.UbicacionId==ubicacionId)&&(responsableId==null||e.ResponsableId==responsableId));
 [HttpGet]public async Task<IActionResult> Index(string? q,EstadoEquipo? estado,int? categoriaId,int? ubicacionId,int? responsableId,int pagina=1)
 {
  q=string.IsNullOrWhiteSpace(q)?null:q.Trim();pagina=Math.Clamp(pagina,1,100000);await Opciones();var consulta=Consulta(q,estado,categoriaId,ubicacionId,responsableId);
  var vigentes=consulta.Where(e=>e.Activo&&e.Estado!=EstadoEquipo.Baja&&e.Especialidad==EspecialidadAf.Sistemas);
  var teclados=await vigentes.CountAsync(e=>e.ManejaTeclado);var mouse=await vigentes.CountAsync(e=>e.ManejaMouse);
  var filas=await consulta.OrderBy(e=>e.Codigo).Skip((pagina-1)*15).Take(15).ToListAsync();
  var soportesVisibles=await Nav.PuedeAsync("af.sistemas.documentos");
  var soportes=new Dictionary<int,SoportesEquipoLista>();
  if(soportesVisibles)
  {
   var ids=filas.Select(e=>e.Id).ToList();
   var adjuntos=await Db.AfAdjuntos.AsNoTracking().Where(a=>ids.Contains(a.EquipoId)&&!a.Anulado).Select(a=>new{a.Id,a.EquipoId,a.TipoContenido}).ToListAsync();
   soportes=adjuntos.GroupBy(a=>a.EquipoId).ToDictionary(g=>g.Key,g=>new SoportesEquipoLista(g.Count(),g.Count(a=>a.TipoContenido=="image/png"||a.TipoContenido=="image/jpeg"),g.Where(a=>a.TipoContenido=="image/png"||a.TipoContenido=="image/jpeg").OrderByDescending(a=>a.Id).Select(a=>(int?)a.Id).FirstOrDefault()));
  }
  return View(new EquiposLista{SoportesVisibles=soportesVisibles,Soportes=soportes,TotalTeclados=teclados,TotalMouse=mouse,Q=q,Estado=estado,CategoriaId=categoriaId,UbicacionId=ubicacionId,ResponsableId=responsableId,Pagina=pagina,Total=await consulta.CountAsync(),Filas=filas});
 }
 [HttpGet,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Registrar(){await Opciones();return View("Editar",new EquipoEntrada());}
 [HttpGet,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Editar(int id){var e=await Af.Equipo(id);await Opciones();return View(ActivoFijoService.Entrada(e));}
 [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Registrar(EquipoEntrada x){x.Id=0;return Guardar(x,false);}
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Editar(EquipoEntrada x)=>Guardar(x,true);
 private async Task<IActionResult> Guardar(EquipoEntrada x,bool editar){if(ModelState.IsValid)try{var id=await Af.GuardarEquipo(x,editar);TempData["Mensaje"]="Equipo guardado; la operación quedó registrada en su historial.";return RedirectToAction(nameof(Detalle),new{id});}catch(Exception ex)when(Controlado(ex)){Error(ex);}await Opciones();return View("Editar",x);}
 private Task<EquipoDetalle> Datos(int id,int? anio)=>HttpContext.RequestServices.GetRequiredService<HojaVidaService>().Consultar(id,anio);
 [HttpGet]public async Task<IActionResult> Detalle(int id,string? periodo=null){if(!CorteHojaVidaAf.Resolver(periodo,out var anio))return BadRequest("Selecciona un año entre 1900 y 2100 o todos los años.");return View(await Datos(id,anio));}
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Componente(int equipoId,[Bind("Tipo,Descripcion,Serie,Observacion")]AfComponente x)=>Ejecutar(async()=>{ActivoFijoService.Validar(x);await Af.Equipo(equipoId);Db.AfComponentes.Add(new(){EquipoId=equipoId,Tipo=x.Tipo.Trim(),Descripcion=x.Descripcion.Trim(),Serie=x.Serie,Observacion=x.Observacion,Fecha=ActivoFijoService.Ahora});await Db.SaveChangesAsync();},"Componente registrado.",nameof(Detalle),new{id=equipoId});
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> RetirarComponente(int id,string version)=>Ejecutar(async()=>{var c=await Db.AfComponentes.SingleOrDefaultAsync(c=>c.Id==id&&!c.Retirado)??throw new ReglaThException("Componente no disponible.");await Af.Equipo(c.EquipoId);Af.Version(c,version);c.Retirado=true;await Db.SaveChangesAsync();},"Componente retirado; se conserva su registro.");
 [HttpGet,Permiso(AccionPermiso.Imprimir)]public async Task<IActionResult> Hoja(int id,string? periodo=null){if(!CorteHojaVidaAf.Resolver(periodo,out var anio))return BadRequest("Selecciona un año entre 1900 y 2100 o todos los años.");var datos=await Datos(id,anio);var r=await Reporte("Hoja de vida del equipo",datos.Equipo.Codigo+" · "+datos.EtiquetaPeriodo);return View(new HojaVidaAf{Detalle=datos,Institucion=r.Institucion,Titulo=r.Titulo,Subtitulo=r.Subtitulo,Fecha=r.Fecha,Usuario=r.Usuario});}
}
