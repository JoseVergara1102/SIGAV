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
 /// <summary>Resumen del equipo para la ventana flotante del inventario.</summary>
 [HttpGet,ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]public async Task<IActionResult> Resumen(int id)
 {
  var e=await Af.Equipos().AsNoTracking().SingleOrDefaultAsync(e=>e.Id==id);if(e==null)return NotFound();
  var estado=!e.Activo?"Desactivado":e.Estado==EstadoEquipo.EnMantenimiento?"En mantenimiento":e.Estado==EstadoEquipo.FueraServicio?"Fuera de servicio":e.Estado.ToString();
  var grupos=new List<Sigav.Models.GrupoFicha>{
   new("Ubicación y custodia",("Ubicación",e.Ubicacion.Descripcion),("Responsable",e.ResponsableNombre??"Sin asignación"),("Propiedad",e.Propiedad.ToString())),
   new("Identificación",("Categoría",e.Categoria.Nombre),("Marca",e.Marca),("Modelo",e.Modelo),("Serie",e.Serie),("Placa anterior",e.CodigoAnterior),("Condición",e.Condicion.ToString()),("Criticidad",e.Criticidad.ToString()))};
  if(e.Especialidad==EspecialidadAf.Sistemas)grupos.Add(new("Configuración",("Nombre en red",e.Hostname),("Dirección IP",e.Ip),("Sistema operativo",e.SistemaOperativo),("Procesador",e.Procesador),("Memoria RAM",e.RamGb>0?e.RamGb+" GB":null),("Almacenamiento",e.AlmacenamientoGb>0?(e.AlmacenamientoGb+" GB "+e.TipoAlmacenamiento).Trim():null)));
  else grupos.Add(new("Datos técnicos",("Uso previsto",e.UsoPrevisto),("Fuente de energía",e.FuenteEnergia),("Potencia",e.Potencia),("Capacidad",e.Capacidad),("Requiere calibración",e.RequiereCalibracion?"Sí":"No")));
  var garantia=e.GarantiaHasta is {} g?Sigav.Models.FichaRapida.Dia(g)+(g<ActivoFijoService.Hoy?" · vencida":""):null;
  grupos.Add(new("Compra y garantía",("Proveedor",e.Proveedor?.Nombre),("Fecha de compra",Sigav.Models.FichaRapida.Dia(e.FechaCompra)),("Garantía hasta",garantia)));
  if(await Nav.PuedeAsync("af.sistemas.mantenimientos"))
  {
   var ordenes=Db.AfMantenimientos.AsNoTracking().Where(m=>m.EquipoId==id&&!m.Eliminado);
   var ultimo=await ordenes.Where(m=>m.Estado==EstadoMantenimientoAf.Finalizado&&m.Cierre!=null).MaxAsync(m=>m.Cierre);
   var proximo=await ordenes.Where(m=>m.Estado==EstadoMantenimientoAf.Programado||m.Estado==EstadoMantenimientoAf.EnCurso).MinAsync(m=>(DateOnly?)m.Programada);
   grupos.Add(new("Mantenimiento",("Último finalizado",Sigav.Models.FichaRapida.Dia(ultimo)??"Ninguno"),("Orden pendiente",Sigav.Models.FichaRapida.Dia(proximo)??"Ninguna")));
  }
  string? foto=null;
  if(await Nav.PuedeAsync("af.sistemas.documentos")&&await Db.AfAdjuntos.AsNoTracking().Where(a=>a.EquipoId==id&&!a.Anulado&&(a.TipoContenido=="image/png"||a.TipoContenido=="image/jpeg")).OrderByDescending(a=>a.Id).Select(a=>(int?)a.Id).FirstOrDefaultAsync() is {} imagen)foto=Url.Action("Visualizar","Documentos",new{id=imagen});
  var acciones=new List<Sigav.Models.AccionFicha>();
  if(e.Activo&&e.Estado!=EstadoEquipo.Baja&&await Nav.PuedeAsync("af.sistemas.inventario",AccionPermiso.Editar))acciones.Add(new("Editar",Url.Action(nameof(Editar),new{id})!));
  acciones.Add(new("Hoja de vida completa",Url.Action(nameof(Detalle),new{id})!,true));
  return PartialView("_FichaRapida",new Sigav.Models.FichaRapida(e.Nombre,e.Codigo,estado,e.Activo&&e.Estado!=EstadoEquipo.Baja&&e.Estado!=EstadoEquipo.FueraServicio,grupos,acciones,foto));
 }
 [HttpGet]public async Task<IActionResult> Detalle(int id,string? periodo=null){if(!CorteHojaVidaAf.Resolver(periodo,out var anio))return BadRequest("Selecciona un año entre 1900 y 2100 o todos los años.");return View(await Datos(id,anio));}
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Componente(int equipoId,[Bind("Tipo,Descripcion,Serie,Observacion")]AfComponente x)=>Ejecutar(async()=>{ActivoFijoService.Validar(x);await Af.Equipo(equipoId);Db.AfComponentes.Add(new(){EquipoId=equipoId,Tipo=x.Tipo.Trim(),Descripcion=x.Descripcion.Trim(),Serie=x.Serie,Observacion=x.Observacion,Fecha=ActivoFijoService.Ahora});await Db.SaveChangesAsync();},"Componente registrado.",nameof(Detalle),new{id=equipoId});
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> RetirarComponente(int id,string version)=>Ejecutar(async()=>{var c=await Db.AfComponentes.SingleOrDefaultAsync(c=>c.Id==id&&!c.Retirado)??throw new ReglaThException("Componente no disponible.");await Af.Equipo(c.EquipoId);Af.Version(c,version);c.Retirado=true;await Db.SaveChangesAsync();},"Componente retirado; se conserva su registro.");
 [HttpGet,Permiso(AccionPermiso.Imprimir)]public async Task<IActionResult> Hoja(int id,string? periodo=null){if(!CorteHojaVidaAf.Resolver(periodo,out var anio))return BadRequest("Selecciona un año entre 1900 y 2100 o todos los años.");var datos=await Datos(id,anio);var r=await Reporte("Hoja de vida del equipo",datos.Equipo.Codigo+" · "+datos.EtiquetaPeriodo);return View(new HojaVidaAf{Detalle=datos,Institucion=r.Institucion,Titulo=r.Titulo,Subtitulo=r.Subtitulo,Fecha=r.Fecha,Usuario=r.Usuario});}
}
