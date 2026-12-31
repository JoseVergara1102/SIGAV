using System.Data;
using Microsoft.AspNetCore.Mvc;
using Sigav.Areas.Inventario.Models;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services.Inventario;

namespace Sigav.Areas.Inventario.Controllers;

public abstract class GestionInventarioController(InventarioService s,ILogger logger):InventarioController(s,logger)
{
 protected async Task<GestionListadoIv> Listado(string vista,string titulo,DataSet datos,string? q=null,string? tipo=null,string? estado=null,int? bodegaId=null,int? proveedorId=null,int? categoriaId=null,DateOnly? desde=null,DateOnly? hasta=null,int pagina=1)=>new(){Vista=vista,Titulo=titulo,Datos=datos,Opciones=await S.Consultar("Opciones"),Q=q,Tipo=tipo,Estado=estado,BodegaId=bodegaId,ProveedorId=proveedorId,CategoriaId=categoriaId,Desde=desde,Hasta=hasta,Pagina=Math.Max(1,pagina)};
 protected void Fechas(ref DateOnly? desde,ref DateOnly? hasta,bool corte=false)
 {hasta??=DateOnly.FromDateTime(DateTime.Today);desde??=new DateOnly(hasta.Value.Year,hasta.Value.Month,1);if(corte&&hasta>DateOnly.FromDateTime(DateTime.Today)){hasta=DateOnly.FromDateTime(DateTime.Today);ModelState.AddModelError("","La fecha de corte se ajustó a hoy.");}if(desde>hasta){desde=hasta;ModelState.AddModelError("","La fecha inicial se ajustó a la final.");}}
}

[Modulo("inv.consignacion"),RequestFormLimits(ValueCountLimit=25000)]
public class ConsignacionController(InventarioService s,ILogger<ConsignacionController> logger):GestionInventarioController(s,logger)
{
 [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Identificar([FromBody]string[]? codigos)
 {if(codigos==null||codigos.Length is <1 or >1000||codigos.Any(c=>string.IsNullOrWhiteSpace(c)||c.Length>80))return BadRequest();var ds=await S.ResolverArticulos(codigos);return Json(ds.Tables[0].Rows.Cast<DataRow>().Select(r=>r.Table.Columns.Cast<DataColumn>().ToDictionary(c=>c.ColumnName,c=>r[c] is DBNull?null:r[c])));}
 [HttpGet]public async Task<IActionResult> Index(string? q=null,string? tipo=null,string? estado=null,int? bodegaId=null,int? proveedorId=null,DateOnly? desde=null,DateOnly? hasta=null,int pagina=1)
 {if(q?.Length>150||tipo is not(null or "" or "Entrada" or "Devolucion")||estado is not(null or "" or "Borrador" or "Aplicado" or "Anulado" or "Revertido"))return BadRequest();if(desde>hasta)return BadRequest();return View(await Listado("Consignaciones","Mercancía en consignación",await S.Abastecimiento("Consignaciones",q:q,tipo:tipo,estado:estado,bodegaId:bodegaId,proveedorId:proveedorId,desde:desde,hasta:hasta,pagina:pagina),q,tipo,estado,bodegaId,proveedorId,desde:desde,hasta:hasta,pagina:pagina));}
 [HttpGet]public async Task<IActionResult> Existencias(string? q=null,int? bodegaId=null,int? proveedorId=null,int pagina=1)
 {if(q?.Length>150)return BadRequest();return View(await Listado("ConsignacionSaldos","Existencias en consignación",await S.Abastecimiento("ConsignacionSaldos",q:q,bodegaId:bodegaId,proveedorId:proveedorId,pagina:pagina),q,bodegaId:bodegaId,proveedorId:proveedorId,pagina:pagina));}
 [HttpGet]public async Task<IActionResult> Detalle(int id){var ds=await S.Abastecimiento("Consignacion",id:id);return ds.Tables[0].Rows.Count==0?NotFound():View(new DetalleIv{Datos=ds});}
 [HttpGet,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Registrar(int? referenciaId=null,int? historicoId=null)
 {
  var x=new ConsignacionIv();
  if(historicoId.HasValue)
  {
   var ds=await S.Historico("Consignacion",historicoId);if(ds.Tables[0].Rows.Count==0)return NotFound();var h=ds.Tables[0].Rows[0];var filas=ds.Tables[1].Rows.Cast<DataRow>().ToList();var activas=filas.Where(r=>r.B("Activo")).ToList();if(activas.Count==0){TempData["Error"]="Esa remisión no conserva artículos activos.";return RedirectToAction(nameof(Index));}
   x.ProveedorId=h.I("ProveedorId");x.BodegaId=activas[0].I("BodegaId");x.Remision=h.S("Factura")!=""?h.S("Factura"):h.S("Numero");x.Observacion="Productos tomados de la remisión "+x.Remision+".";
   x.Items=activas.Select(r=>new LineaIv{ArticuloId=r.I("ArticuloId"),Articulo=r.S("Articulo"),Lote=r.S("Lote")=="-"?null:r.S("Lote"),Vence=r["FechaVence"]==DBNull.Value?null:DateOnly.FromDateTime((DateTime)r["FechaVence"]),Cantidad=r.D("Cantidad"),Costo=r.D("Costo")}).ToList();
   ViewData["Historico"]=$"Se trajeron {activas.Count} producto(s) de la remisión {x.Remision}."+(filas.Count>activas.Count?$" {filas.Count-activas.Count} artículo(s) inactivo(s) no se incluyeron.":"")+" Verifica el número de remisión, los lotes y las cantidades antes de guardar.";
  }
  if(referenciaId.HasValue){var ds=await S.Abastecimiento("Consignacion",id:referenciaId);if(ds.Tables[0].Rows.Count==0)return NotFound();var h=ds.Tables[0].Rows[0];if(h.S("Tipo")!="Entrada"||h.S("Estado")!="Aplicado")return BadRequest();x.Tipo="Devolucion";x.ReferenciaId=referenciaId;x.ProveedorId=h.I("ProveedorId");x.BodegaId=h.I("BodegaId");x.Items=ds.Tables[1].Rows.Cast<DataRow>().Where(r=>r.D("Disponible")>0).Select(r=>new LineaIv{ArticuloId=r.I("ArticuloId"),Articulo=r.S("Articulo"),ReferenciaDetalleId=r.I("Id"),Lote=r.S("Lote"),Vence=r["FechaVence"]==DBNull.Value?null:DateOnly.FromDateTime((DateTime)r["FechaVence"]),Cantidad=r.D("Disponible"),Costo=r.D("CostoReferencia")}).ToList();if(x.Items.Count==0)return RedirectToAction(nameof(Detalle),new{id=referenciaId});}
  return await Formulario(x);
 }
 [HttpGet,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Editar(int id)
 {var ds=await S.Abastecimiento("Consignacion",id:id);if(ds.Tables[0].Rows.Count==0)return NotFound();var h=ds.Tables[0].Rows[0];if(h.S("Estado")!="Borrador")return RedirectToAction(nameof(Detalle),new{id});var x=Iv.Map<ConsignacionIv>(h);x.Items=ds.Tables[1].Rows.Cast<DataRow>().Select(r=>{var l=Iv.Map<LineaIv>(r);l.Vence=r["FechaVence"]==DBNull.Value?null:DateOnly.FromDateTime((DateTime)r["FechaVence"]);return l;}).ToList();return await Formulario(x);}
 [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Registrar(ConsignacionIv x){x.Id=0;x.Version=null;return Guardar(x);}
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Editar(ConsignacionIv x)=>Guardar(x);
 private async Task<IActionResult> Guardar(ConsignacionIv x)
 {if(x.Items.Count is <1 or >1000||x.Solicitud==Guid.Empty||x.Tipo is not("Entrada" or "Devolucion"))ModelState.AddModelError("","Revisa la solicitud y agrega entre uno y mil renglones.");if(x.Items.Any(i=>decimal.Round(i.Cantidad,4)!=i.Cantidad||decimal.Round(i.Costo,6)!=i.Costo))ModelState.AddModelError("","Usa hasta cuatro decimales en cantidades y seis en valores de referencia.");int id=0;if(ModelState.IsValid&&await Intentar(async()=>id=await S.GuardarConsignacion(x))){Mensaje("Remisión guardada en borrador. Revisa todos los productos antes de confirmar.");return RedirectToAction(nameof(Detalle),new{id});}return await Formulario(x);}
 private async Task<IActionResult> Formulario(ConsignacionIv x){x.Opciones=await S.Consultar("Opciones");return View("Formulario",x);}
 [HttpPost,Permiso(AccionPermiso.Aprobar)]public Task<IActionResult> Confirmar(int id,string? version)=>Procesar(id,version,"Confirmar",null);
 [HttpPost,Permiso(AccionPermiso.Anular)]public Task<IActionResult> Anular(int id,string? version,string motivo)=>Procesar(id,version,"Anular",motivo);
 [HttpPost,Permiso(AccionPermiso.Anular)]public Task<IActionResult> Revertir(int id,string? version,string motivo)=>Procesar(id,version,"Revertir",motivo);
 private async Task<IActionResult> Procesar(int id,string? version,string accion,string? motivo){if(await Intentar(async()=>await S.ProcesarConsignacion(id,version,accion,motivo)))Mensaje("Operación de consignación registrada.");else ErrorAccion();return RedirectToAction(nameof(Detalle),new{id});}
}

[Modulo("inv.presupuesto")]
public class PresupuestoController(InventarioService s,ILogger<PresupuestoController> logger):GestionInventarioController(s,logger)
{
 [HttpGet]public async Task<IActionResult> Index(string? q=null,int? bodegaId=null,DateOnly? desde=null,DateOnly? hasta=null,int pagina=1)
 {if(q?.Length>150||desde>hasta)return BadRequest();return View(await Listado("Presupuestos","Control del presupuesto",await S.Abastecimiento("Presupuestos",q:q,bodegaId:bodegaId,desde:desde,hasta:hasta,pagina:pagina),q,bodegaId:bodegaId,desde:desde,hasta:hasta,pagina:pagina));}
 [HttpGet,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Registrar()=>Formulario(new());
 [HttpGet,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Preparar(PreparacionPresupuestoIv x){if(ModelState.IsValid)await Intentar(async()=>x.Datos=await S.PrepararPresupuesto(x,false));return View(x);}
 [HttpPost,Permiso(AccionPermiso.Crear),ActionName("Preparar")]public async Task<IActionResult> PrepararCupos(PreparacionPresupuestoIv x)
 {DataSet? ds=null;if(ModelState.IsValid&&await Intentar(async()=>ds=await S.PrepararPresupuesto(x,true))){Mensaje($"Se asignaron {ds!.Tables[1].Rows[0].I("Bodegas")} cupos.");return RedirectToAction(nameof(Index));}await Intentar(async()=>x.Datos=await S.PrepararPresupuesto(x,false));return View("Preparar",x);}
 [HttpGet,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Editar(int id)
 {var ds=await S.Abastecimiento("Presupuesto",id:id);if(ds.Tables[0].Rows.Count==0)return NotFound();var x=Iv.Map<PresupuestoIv>(ds.Tables[0].Rows[0]);x.Mes=Convert.ToDateTime(ds.Tables[0].Rows[0]["Periodo"]).ToString("yyyy-MM");return await Formulario(x);}
 [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Registrar(PresupuestoIv x){x.Id=0;x.Version=null;return Guardar(x);}
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Editar(PresupuestoIv x)=>Guardar(x);
 private async Task<IActionResult> Guardar(PresupuestoIv x){if(ModelState.IsValid&&await Intentar(async()=>await S.GuardarPresupuesto(x))){Mensaje("Presupuesto guardado. El cupo se verifica al aprobar compras y confirmar entradas.");return RedirectToAction(nameof(Index));}return await Formulario(x);}
 private async Task<IActionResult> Formulario(PresupuestoIv x){x.Opciones=await S.Consultar("Opciones");return View("Formulario",x);}
}

[Modulo("inv.proveedores")]
public class EvaluacionProveedoresController(InventarioService s,ILogger<EvaluacionProveedoresController> logger):GestionInventarioController(s,logger)
{
 [HttpGet]public async Task<IActionResult> Index(string? q=null,string? estado=null,int pagina=1)
 {if(q?.Length>150||estado is not(null or "" or "activo" or "inactivo"))return BadRequest();return View(await Listado("Proveedores","Evaluación de proveedores",await S.Abastecimiento("Proveedores",q:q,estado:estado,pagina:pagina),q,estado:estado,pagina:pagina));}
 [HttpGet]public async Task<IActionResult> Detalle(int id,int pagina=1){ViewData["Pagina"]=Math.Max(1,pagina);var ds=await S.Abastecimiento("Proveedor",id:id,pagina:pagina);if(ds.Tables[0].Rows.Count==0)return NotFound();ViewData["Historico"]=await S.Historico("Proveedor",id);return View(new DetalleIv{Datos=ds});}
 [HttpGet]public async Task<IActionResult> Evaluacion(int id){var ds=await S.Abastecimiento("Evaluacion",id:id);return ds.Tables[0].Rows.Count==0?NotFound():View(new DetalleIv{Datos=ds});}
 [HttpGet,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Registrar(int? proveedorId=null,int? ordenId=null)
 {var x=new EvaluacionProveedorIv{ProveedorId=proveedorId??0,OrdenId=ordenId};if(ordenId.HasValue){var ds=await S.Consultar("Orden","Compra",ordenId);if(ds.Tables[0].Rows.Count==0)return NotFound();x.ProveedorId=ds.Tables[0].Rows[0].I("ProveedorId");x.Referencia="Evaluación de OC #"+ordenId;}return await Formulario(x);}
 [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Registrar(EvaluacionProveedorIv x)
 {if(x.Solicitud==Guid.Empty)ModelState.AddModelError("","La solicitud no es válida.");int id=0;if(ModelState.IsValid&&await Intentar(async()=>id=await S.EvaluarProveedor(x))){Mensaje("Evaluación registrada.");return RedirectToAction(nameof(Evaluacion),new{id});}return await Formulario(x);}
 private async Task<IActionResult> Formulario(EvaluacionProveedorIv x){x.Opciones=await S.Consultar("Opciones");x.Ordenes=(await S.Abastecimiento("EvaluacionOpciones")).Tables[0];if(x.ProveedorId>0)ViewData["Historico"]=await S.Historico("Proveedor",x.ProveedorId);return View("Formulario",x);}
 [HttpPost,Permiso(AccionPermiso.Anular)]public async Task<IActionResult> Anular(int id,string? version,string motivo)
 {if(await Intentar(async()=>await S.AnularEvaluacion(id,version,motivo)))Mensaje("Evaluación anulada; se conserva el registro original.");else ErrorAccion();return RedirectToAction(nameof(Evaluacion),new{id});}
}

[Modulo("inv.consulta")]
public class ConsultaIntegralController(InventarioService s,ILogger<ConsultaIntegralController> logger):GestionInventarioController(s,logger)
{
 [HttpGet]public async Task<IActionResult> Index(string? q=null,string? tipo=null,string? estado="activo",int? bodegaId=null,int? categoriaId=null,int? proveedorId=null,int pagina=1)
 {if(!Valida(q,tipo,estado))return BadRequest();return View(await Listado("Integral","Consulta integral de artículos",await S.Analitica("Integral",bodegaId:bodegaId,categoriaId:categoriaId,q:q,tipo:tipo,estado:estado,pagina:pagina,proveedorId:proveedorId),q,tipo,estado,bodegaId,proveedorId,categoriaId,pagina:pagina));}
 [HttpGet,Permiso(AccionPermiso.Exportar)]public async Task<IActionResult> Exportar(string? q=null,string? tipo=null,string? estado=null,int? bodegaId=null,int? categoriaId=null,int? proveedorId=null)
 {if(!Valida(q,tipo,estado))return BadRequest();return Csv((await S.Analitica("Integral",bodegaId:bodegaId,categoriaId:categoriaId,q:q,tipo:tipo,estado:estado,proveedorId:proveedorId,exportar:true)).Tables[0],"Articulos");}
 private static bool Valida(string? q,string? tipo,string? estado)=>!(q?.Length>150)&&tipo is null or "" or "Propio" or "Consignacion" or "Cargado"&&estado is null or "" or "activo" or "inactivo" or "conSaldo" or "sinSaldo" or "vencido" or "agotado";
}

[Modulo("inv.indicadores")]
public class IndicadoresController(InventarioService s,ILogger<IndicadoresController> logger):GestionInventarioController(s,logger)
{
 [HttpGet]public async Task<IActionResult> Index(DateOnly? desde=null,DateOnly? hasta=null,int? bodegaId=null,int? categoriaId=null,string? origen=null)
 {if(origen is not(null or "" or "SIGAV" or "Historico"))return BadRequest();Fechas(ref desde,ref hasta,true);var datos=await S.Analitica("Indicadores",desde,hasta,bodegaId,categoriaId,origen:origen);return View(Periodo(await Listado("Indicadores","Indicadores de inventario",datos,bodegaId:bodegaId,categoriaId:categoriaId,desde:desde,hasta:hasta),datos.Tables[4].Rows[0]));}
 // El historial llega hasta su fecha de corte: la pantalla muestra el periodo que realmente se calculó.
 private static GestionListadoIv Periodo(GestionListadoIv x,DataRow r){x.Origen=r.S("Origen");x.Desde=DateOnly.FromDateTime((DateTime)r["Desde"]);x.Hasta=DateOnly.FromDateTime((DateTime)r["Hasta"]);return x;}
 [HttpGet]public async Task<IActionResult> Pareto(string tipo="Consumo",DateOnly? desde=null,DateOnly? hasta=null,int? bodegaId=null,int? categoriaId=null,string? q=null,string? origen=null,int pagina=1)
 {if(origen is not(null or "" or "SIGAV" or "Historico")||q?.Length>150||tipo is not("Consumo" or "Compras" or "Existencias"))return BadRequest();Fechas(ref desde,ref hasta,true);var datos=await S.Analitica("Pareto",desde,hasta,bodegaId,categoriaId,q,tipo,pagina:pagina,origen:origen);return View(Periodo(await Listado("Pareto","Pareto de costos",datos,q,tipo,bodegaId:bodegaId,categoriaId:categoriaId,desde:desde,hasta:hasta,pagina:pagina),datos.Tables[5].Rows[0]));}
}
