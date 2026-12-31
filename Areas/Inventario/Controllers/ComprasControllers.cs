using System.Data;
using Microsoft.AspNetCore.Mvc;
using Sigav.Areas.Inventario.Models;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services.Inventario;

namespace Sigav.Areas.Inventario.Controllers;

[Modulo("inv.historico")]
public class HistoricoController(InventarioService s,ILogger<HistoricoController> logger):GestionInventarioController(s,logger)
{
 [HttpGet]public async Task<IActionResult> Index(string? q=null,string? estado=null,int? proveedorId=null,DateOnly? desde=null,DateOnly? hasta=null,int pagina=1)
 {if(q?.Length>150||desde>hasta||estado is not(null or "" or "Pendiente" or "Aprobada" or "Parcial" or "Completa" or "Anulada"))return BadRequest();return View(await Listado("HistoricoOrdenes","Historial de compras",await S.Historico("Ordenes",q:q,estado:estado,proveedorId:proveedorId,desde:desde,hasta:hasta,pagina:pagina),q,estado:estado,proveedorId:proveedorId,desde:desde,hasta:hasta,pagina:pagina));}
 [HttpGet]public async Task<IActionResult> Entradas(string? q=null,string? estado=null,int? bodegaId=null,int? proveedorId=null,DateOnly? desde=null,DateOnly? hasta=null,int pagina=1)
 {if(q?.Length>150||desde>hasta||estado is not(null or "" or "Factura" or "Remision" or "SinFacturar" or "Devuelta" or "Anulada"))return BadRequest();return View(await Listado("HistoricoEntradas","Facturas y remisiones",await S.Historico("Entradas",q:q,estado:estado,bodegaId:bodegaId,proveedorId:proveedorId,desde:desde,hasta:hasta,pagina:pagina),q,estado:estado,bodegaId:bodegaId,proveedorId:proveedorId,desde:desde,hasta:hasta,pagina:pagina));}
 [HttpGet]public async Task<IActionResult> Orden(int id){var ds=await S.Historico("Orden",id);if(ds.Tables[0].Rows.Count==0)return NotFound();ViewData["Bodegas"]=(await S.Consultar("Opciones")).Tables[1];return View(new DetalleIv{Datos=ds});}
 [HttpGet]public async Task<IActionResult> Entrada(int id){var ds=await S.Historico("Entrada",id);return ds.Tables[0].Rows.Count==0?NotFound():View(new DetalleIv{Datos=ds});}
 [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Clonar(int id,int bodegaId,Guid solicitud,bool ultimoCosto=false)
 {
  if(solicitud==Guid.Empty)return BadRequest();(int Id,int Omitidos) r=default;
  if(await Intentar(async()=>r=await S.ClonarOrdenHistorica(id,bodegaId,ultimoCosto,solicitud))){Mensaje("Orden copiada como borrador nuevo."+(r.Omitidos>0?$" Se omitieron {r.Omitidos} artículo(s) inactivo(s).":""));return RedirectToAction("Detalle","Compras",new{id=r.Id});}
  ErrorAccion();return RedirectToAction(nameof(Orden),new{id});
 }
}

[Modulo("inv.notas")]
public class NotasController(InventarioService s,ILogger<NotasController> logger):GestionInventarioController(s,logger)
{
 [HttpGet]public async Task<IActionResult> Index(string? q=null,string? tipo=null,string? estado=null,int? proveedorId=null,DateOnly? desde=null,DateOnly? hasta=null,int pagina=1)
 {if(q?.Length>150||desde>hasta||!string.IsNullOrEmpty(tipo)&&!NotaIv.Tipos.ContainsKey(tipo)||!string.IsNullOrEmpty(estado)&&estado!="ConSaldo"&&!NotaIv.Estados.Contains(estado))return BadRequest();return View(await Listado("Notas","Notas a proveedor",await S.Notas("Notas",q:q,tipo:tipo,estado:estado,proveedorId:proveedorId,desde:desde,hasta:hasta,pagina:pagina),q,tipo,estado,proveedorId:proveedorId,desde:desde,hasta:hasta,pagina:pagina));}
 [HttpGet,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Compras(string? q=null,int? proveedorId=null,DateOnly? desde=null,DateOnly? hasta=null,int pagina=1)
 {if(q?.Length>150||desde>hasta)return BadRequest();return View(await Listado("NotaCompras","Elegir la compra",await S.Notas("Compras",q:q,proveedorId:proveedorId,desde:desde,hasta:hasta,pagina:pagina),q,proveedorId:proveedorId,desde:desde,hasta:hasta,pagina:pagina));}
 [HttpGet]public async Task<IActionResult> Detalle(int id){var ds=await S.Notas("Nota",id);return ds.Tables[0].Rows.Count==0?NotFound():View(new DetalleIv{Datos=ds});}
 [HttpGet,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Registrar(string? origen,int compraId)=>origen is "SIGAV" or "Historico"?Formulario(new(){Origen=origen,CompraId=compraId}):Task.FromResult<IActionResult>(BadRequest());
 [HttpGet,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Editar(int id)
 {
  var ds=await S.Notas("Nota",id);if(ds.Tables[0].Rows.Count==0)return NotFound();if(ds.Tables[0].Rows[0].S("Estado")!="Borrador")return RedirectToAction(nameof(Detalle),new{id});
  var x=Iv.Map<NotaProveedorIv>(ds.Tables[0].Rows[0]);x.Items=ds.Tables[1].Rows.Cast<DataRow>().Select(r=>new LineaNotaIv{Incluir=true,LineaId=r.I("LineaId"),Cantidad=r.D("Cantidad"),ValorUnitario=r.D("ValorUnitario")}).ToList();return await Formulario(x);
 }
 [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Registrar(NotaProveedorIv x){x.Id=0;x.Version=null;return Guardar(x);}
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Editar(NotaProveedorIv x)=>Guardar(x);
 private async Task<IActionResult> Guardar(NotaProveedorIv x)
 {
  if(x.Solicitud==Guid.Empty||!x.Items.Any(i=>i.Incluir))ModelState.AddModelError("","Marca al menos un artículo de la compra.");int id=0;
  if(ModelState.IsValid&&await Intentar(async()=>id=await S.GuardarNota(x))){Mensaje("Nota guardada en borrador. Revísala y aplícala para que tenga efecto.");return RedirectToAction(nameof(Detalle),new{id});}
  return await Formulario(x);
 }
 private async Task<IActionResult> Formulario(NotaProveedorIv x)
 {
  x.Compra=await S.Notas("Compra",x.CompraId,x.Origen);if(x.Compra.Tables[0].Rows.Count==0)return NotFound();x.Opciones=await S.Consultar("Opciones");
  var previas=x.Items.ToDictionary(i=>i.LineaId);x.Items=x.Compra.Tables[1].Rows.Cast<DataRow>().Select(r=>previas.TryGetValue(r.I("LineaId"),out var p)?p:new LineaNotaIv{LineaId=r.I("LineaId"),Cantidad=Math.Max(0,r.D("Disponible")),ValorUnitario=r.D("Costo")}).ToList();
  foreach(var clave in ModelState.Keys.Where(k=>k.StartsWith("Items")).ToList())ModelState.Remove(clave);
  return View("Formulario",x);
 }
 [HttpPost,Permiso(AccionPermiso.Aprobar)]public Task<IActionResult> Confirmar(int id,string? version)=>Procesar(id,version,"Confirmar",null,"Nota aplicada. Su saldo queda a favor de la institución.");
 [HttpPost,Permiso(AccionPermiso.Anular)]public Task<IActionResult> Anular(int id,string? version,string? motivo)=>Procesar(id,version,"Anular",motivo,"Borrador anulado.");
 [HttpPost,Permiso(AccionPermiso.Anular)]public Task<IActionResult> Revertir(int id,string? version,string? motivo)=>Procesar(id,version,"Revertir",motivo,"Nota revertida. Se conserva su historial.");
 private async Task<IActionResult> Procesar(int id,string? version,string accion,string? motivo,string mensaje){if(await Intentar(async()=>await S.ProcesarNota(id,version,accion,motivo)))Mensaje(mensaje);else ErrorAccion();return RedirectToAction(nameof(Detalle),new{id});}
 [HttpPost,Permiso(AccionPermiso.Aprobar)]public async Task<IActionResult> Usar(UsoNotaIv x){if(ModelState.IsValid&&await Intentar(async()=>await S.UsarNota(x)))Mensaje("Uso del saldo registrado.");else ErrorAccion();return RedirectToAction(nameof(Detalle),new{id=x.NotaId});}
 [HttpPost,Permiso(AccionPermiso.Anular)]public async Task<IActionResult> AnularUso(int notaId,int id,string? motivo){if(await Intentar(async()=>await S.AnularUsoNota(notaId,id,motivo)))Mensaje("Uso anulado. El saldo volvió a quedar disponible.");else ErrorAccion();return RedirectToAction(nameof(Detalle),new{id=notaId});}
}
