using System.Data;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Sigav.Areas.Inventario.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services.Inventario;

namespace Sigav.Areas.Inventario.Controllers;

[Area("Inventario")]
[RequestFormLimits(ValueCountLimit=5000)]
public abstract class InventarioController(InventarioService service,ILogger logger):Controller
{
 protected InventarioService S=>service;
 protected async Task<bool> Intentar(Func<Task> accion)
 {
  try{await accion();return true;}
  catch(ReglaInventarioException ex){ModelState.AddModelError("",ex.Message);}
  catch(Exception ex)when(ErroresDatos.EsError(ex)){logger.LogError(ex,"No se pudo completar una operación de Inventario.");ModelState.AddModelError("","No fue posible completar la operación. Consulta el documento antes de volver a intentarlo.");}
  return false;
 }
 protected FileContentResult Csv(DataTable table,string nombre)
 {
  static string Celda(string value,bool proteger=true){if(proteger&&(value.TrimStart().StartsWith('=')||value.TrimStart().StartsWith('+')||value.TrimStart().StartsWith('-')||value.TrimStart().StartsWith('@')))value="'"+value;return "\""+value.Replace("\"","\"\"")+"\"";}
  var text=new StringBuilder();text.AppendLine(string.Join(';',table.Columns.Cast<DataColumn>().Select(c=>Celda(c.ColumnName))));foreach(DataRow r in table.Rows)text.AppendLine(string.Join(';',table.Columns.Cast<DataColumn>().Select(c=>Celda(r.S(c.ColumnName),c.DataType==typeof(string)))));
  return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(text.ToString())).ToArray(),"text/csv; charset=utf-8",$"Inventario-{nombre}-{DateTime.Now:yyyyMMdd}.csv");
 }
 protected void Mensaje(string texto)=>TempData["Mensaje"]=texto;
 protected void ErrorAccion()=>TempData["Error"]=string.Join(" ",ModelState.Values.SelectMany(v=>v.Errors).Select(e=>e.ErrorMessage));
 protected async Task<ListaIv> Lista(string vista,string titulo,string descripcion,string? tipo,string? q,string? estado,int pagina,int? bodega=null,int? articulo=null,DateOnly? desde=null,DateOnly? hasta=null)
 {
  q=q?.Trim();if(q?.Length>150)throw new ReglaInventarioException("La búsqueda admite hasta 150 caracteres.");
  var ds=await S.Consultar(vista,tipo,q:q,estado:estado,bodegaId:bodega,articuloId:articulo,desde:desde,hasta:hasta,pagina:Math.Max(1,pagina));
  return new(){Vista=vista,Titulo=titulo,Descripcion=descripcion,Tipo=tipo,Q=q,Estado=estado,Pagina=Math.Max(1,pagina),BodegaId=bodega,ArticuloId=articulo,Desde=desde,Hasta=hasta,Datos=ds,Opciones=await S.Consultar("Opciones")};
 }
 protected static List<LineaIv> Lineas(DataTable table)=>table.Rows.Cast<DataRow>().Select(r=>{var x=Iv.Map<LineaIv>(r);if(x.Vence==new DateOnly(1900,1,1))x.Vence=null;if(x.VenceDestino==new DateOnly(1900,1,1))x.VenceDestino=null;return x;}).ToList();
}

[Modulo("inv.panel")]
public class PanelController(InventarioService s,ILogger<PanelController> l):InventarioController(s,l)
{
 [HttpGet]public async Task<IActionResult> Index(){var ds=await S.Consultar("Panel");var seguimiento=await S.Seguimiento("Resumen");foreach(DataTable t in seguimiento.Tables){var copia=t.Copy();copia.TableName="Seguimiento"+ds.Tables.Count;ds.Tables.Add(copia);}return View(ds);}
}

[Modulo("inv.catalogos")]
public class CatalogosController(InventarioService s,ILogger<CatalogosController> l):InventarioController(s,l)
{
 [HttpGet]public async Task<IActionResult> Detalle(int id){var ds=await S.Seguimiento("Articulo",id:id);if(ds.Tables[0].Rows.Count==0)return NotFound();var consignado=(await S.Abastecimiento("ConsignacionArticulo",articuloId:id)).Tables[0].Copy();consignado.TableName="Consignacion";ds.Tables.Add(consignado);ViewData["Historico"]=await S.Historico("Articulo",id);return View(new DetalleIv{Datos=ds});}
 [HttpGet]public async Task<IActionResult> Precios(string? q=null,int pagina=1)=>View(await Lista("Precios","Precios de referencia","Referencias conservadas por artículo, fabricante y proveedor. Su fecha de captura no determina vigencia comercial.",null,q,null,pagina));
 [HttpGet]public async Task<IActionResult> Index(string tipo="Articulo",string? q=null,string? estado=null,int pagina=1)
 {if(!Iv.Maestros.ContainsKey(tipo))return NotFound();return View(await Lista("Maestros",Iv.Maestros[tipo],"Datos de referencia para compras, almacenamiento y consumo.",tipo,q,estado,pagina));}
 [HttpGet,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Registrar(string tipo="Articulo")
 {if(!Iv.Maestros.ContainsKey(tipo))return NotFound();return await Formulario(new(){Tipo=tipo});}
 [HttpGet,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Editar(int id,string tipo="Articulo")
 {if(!Iv.Maestros.ContainsKey(tipo))return NotFound();var ds=await S.Consultar("Maestro",tipo,id);if(ds.Tables[0].Rows.Count==0)return NotFound();var x=Iv.Map<MaestroIv>(ds.Tables[0].Rows[0]);x.Tipo=tipo;return await Formulario(x);}
 [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Registrar(MaestroIv x){x.Id=0;x.Version=null;return Guardar(x);}
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Editar(MaestroIv x)=>Guardar(x);
 private async Task<IActionResult> Guardar(MaestroIv x)
 {if(!Iv.Maestros.ContainsKey(x.Tipo))return BadRequest();if(ModelState.IsValid&&await Intentar(async()=>{await S.Maestro(x);})){Mensaje("Registro guardado.");return RedirectToAction(nameof(Index),new{tipo=x.Tipo});}return await Formulario(x);}
 private async Task<IActionResult> Formulario(MaestroIv x){x.Opciones=await S.Consultar("Opciones");return View("Formulario",x);}
}

public abstract class OrdenesController(InventarioService s,ILogger l):InventarioController(s,l)
{
 protected abstract string Tipo{get;}
 [HttpGet]public async Task<IActionResult> Index(string? q=null,string? estado=null,int pagina=1)=>View("~/Areas/Inventario/Views/Ordenes/Index.cshtml",await Lista("Ordenes",Tipo=="Compra"?"Órdenes de compra":"Solicitudes internas",Tipo=="Compra"?"Prepara compras y controla sus recepciones parciales.":"Solicita artículos para una dependencia y controla su entrega.",Tipo,q,estado,pagina));
 [HttpGet,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Registrar()=>Formulario(new(){Tipo=Tipo});
 [HttpGet,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Editar(int id)
 {var ds=await S.Consultar("Orden",Tipo,id);if(ds.Tables[0].Rows.Count==0)return NotFound();if(ds.Tables[0].Rows[0].S("Estado")!="Borrador")return RedirectToAction(nameof(Detalle),new{id});var x=Iv.Map<OrdenIv>(ds.Tables[0].Rows[0]);x.Items=Lineas(ds.Tables[1]);return await Formulario(x);}
 [HttpGet]public async Task<IActionResult> Detalle(int id){var ds=await S.Consultar("Orden",Tipo,id);return ds.Tables[0].Rows.Count==0?NotFound():View("~/Areas/Inventario/Views/Ordenes/Detalle.cshtml",new DetalleIv{Tipo=Tipo,Datos=ds});}
 [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Registrar(OrdenIv x){x.Id=0;x.Version=null;return Guardar(x);}
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Editar(OrdenIv x)=>Guardar(x);
 private async Task<IActionResult> Guardar(OrdenIv x)
 {x.Tipo=Tipo;if(x.Items.Count is <1 or >200)ModelState.AddModelError("","Agrega entre 1 y 200 artículos.");if(x.Items.Any(i=>decimal.Round(i.Cantidad,4)!=i.Cantidad||decimal.Round(i.Costo,6)!=i.Costo))ModelState.AddModelError("","Usa hasta 4 decimales en cantidades y 6 en costos.");int id=0;if(ModelState.IsValid&&await Intentar(async()=>id=await S.Orden(x))){Mensaje("Borrador guardado.");return RedirectToAction(nameof(Detalle),new{id});}return await Formulario(x);}
 private async Task<IActionResult> Formulario(OrdenIv x){x.Opciones=await S.Consultar("Opciones");return View("~/Areas/Inventario/Views/Ordenes/Formulario.cshtml",x);}
 [HttpPost,Permiso(AccionPermiso.Aprobar)]public async Task<IActionResult> Aprobar(int id,string? version){if(await Intentar(async()=>{await S.Orden(new(){Id=id,Version=version,Tipo=Tipo},"Aprobar");}))Mensaje("Orden aprobada.");else ErrorAccion();return RedirectToAction(nameof(Detalle),new{id});}
 [HttpPost,Permiso(AccionPermiso.Anular)]public async Task<IActionResult> Anular(int id,string? version){if(await Intentar(async()=>{await S.Orden(new(){Id=id,Version=version,Tipo=Tipo},"Anular");}))Mensaje("Orden anulada.");else ErrorAccion();return RedirectToAction(nameof(Detalle),new{id});}
}
[Modulo("inv.compras")]
public class ComprasController(InventarioService s,ILogger<ComprasController> l):OrdenesController(s,l)
{
 protected override string Tipo=>"Compra";
 [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Clonar(int id,string? version,Guid solicitud)
 {if(solicitud==Guid.Empty)return BadRequest();int nuevo=0;if(await Intentar(async()=>nuevo=await S.ClonarOrden(id,version,solicitud))){Mensaje("Copia creada como borrador nuevo, sin aprobaciones ni recepciones.");return RedirectToAction("Detalle",new{id=nuevo});}ErrorAccion();return RedirectToAction("Detalle",new{id});}
}
[Modulo("inv.solicitudes")]
public class SolicitudesController(InventarioService s,ILogger<SolicitudesController> l):OrdenesController(s,l){protected override string Tipo=>"Solicitud";}

[Modulo("inv.movimientos")]
public class MovimientosController(InventarioService s,ILogger<MovimientosController> l):InventarioController(s,l)
{
 [HttpGet]public async Task<IActionResult> Index(string? q=null,string? estado=null,string? tipo=null,int? bodegaId=null,int pagina=1)=>View(await Lista("Documentos","Documentos y movimientos","Prepara documentos, confirma existencias y conserva cada reversión.",tipo,q,estado,pagina,bodegaId));
 [HttpGet]public async Task<IActionResult> Prestamos(string? q=null,string? tipo=null,int? bodegaId=null,int pagina=1){if(tipo is not(null or "" or "PrestamoEntregado" or "PrestamoRecibido")||q?.Length>150)return BadRequest();return View(await Lista("Prestamos","Préstamos pendientes","Artículos entregados a terceros por recuperar y recibidos en préstamo por devolver.",string.IsNullOrEmpty(tipo)?null:tipo,q,null,pagina,bodegaId));}
 [HttpGet]public async Task<IActionResult> Detalle(int id){var ds=await S.Consultar("Documento",id:id);return ds.Tables[0].Rows.Count==0?NotFound():View(new DetalleIv{Datos=ds});}
 [HttpGet,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Registrar(string tipo="Entrada",int? ordenId=null,string? clase=null,int? referenciaId=null)
 {
  if(!Iv.Tipos.ContainsKey(tipo)||Iv.EsDerivado(tipo))return BadRequest();var x=new DocumentoIv{Tipo=tipo};
  if(ordenId.HasValue)
  {
   if(clase is not ("Compra" or "Solicitud"))return BadRequest();var ds=await S.Consultar("Orden",clase,ordenId);if(ds.Tables[0].Rows.Count==0)return NotFound();var r=ds.Tables[0].Rows[0];if(r.S("Estado") is not ("Aprobada" or "Parcial"))return BadRequest();
   x.Tipo=clase=="Compra"?"Entrada":"Salida";x.OrdenId=ordenId;x.BodegaId=r.I("BodegaId");x.ProveedorId=r.I("ProveedorId") is >0? r.I("ProveedorId"):null;x.Observacion="Atención de "+(clase=="Compra"?"orden de compra":"solicitud interna")+" #"+ordenId;
   x.Items=ds.Tables[1].Rows.Cast<DataRow>().Where(i=>i.D("Pendiente")>0).Select(i=>new LineaIv{ArticuloId=i.I("ArticuloId"),Articulo=i.S("Articulo"),OrdenDetalleId=i.I("Id"),Cantidad=i.D("Pendiente"),Costo=i.D("Costo")}).ToList();
  }
  if(referenciaId.HasValue)
  {
   var ds=await S.Consultar("Documento",id:referenciaId);if(ds.Tables[0].Rows.Count==0)return NotFound();var r=ds.Tables[0].Rows[0];if(r.S("Estado")!="Aplicado"||!Iv.Devolucion.TryGetValue(r.S("Tipo"),out var devolucion))return BadRequest();
   x.Tipo=devolucion;x.ReferenciaId=referenciaId;x.BodegaId=r.I("BodegaId");x.ProveedorId=r.I("ProveedorId") is >0?r.I("ProveedorId"):null;x.Observacion="Devolución del documento #"+referenciaId;
   x.Items=ds.Tables[1].Rows.Cast<DataRow>().Where(i=>i.D("PendienteDevolver")>0).Select(i=>{var line=Iv.Map<LineaIv>(i);line.ReferenciaDetalleId=line.Id;line.OrdenDetalleId=null;line.Cantidad=i.D("PendienteDevolver");if(line.Vence==new DateOnly(1900,1,1))line.Vence=null;return line;}).ToList();
  }
  return await Formulario(x);
 }
 [HttpGet,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Editar(int id)
 {var ds=await S.Consultar("Documento",id:id);if(ds.Tables[0].Rows.Count==0)return NotFound();if(ds.Tables[0].Rows[0].S("Estado")!="Borrador")return RedirectToAction(nameof(Detalle),new{id});var x=Iv.Map<DocumentoIv>(ds.Tables[0].Rows[0]);x.Items=Lineas(ds.Tables[1]);return await Formulario(x);}
 [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Registrar(DocumentoIv x){x.Id=0;x.Version=null;return Guardar(x);}
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Editar(DocumentoIv x)=>Guardar(x);
 private async Task<IActionResult> Guardar(DocumentoIv x)
 {if(x.Items.Count is <1 or >200)ModelState.AddModelError("","Agrega entre 1 y 200 líneas.");if(x.Items.Any(i=>decimal.Round(i.Cantidad,4)!=i.Cantidad||decimal.Round(i.Costo,6)!=i.Costo))ModelState.AddModelError("","Usa hasta 4 decimales en cantidades y 6 en costos.");int id=0;if(ModelState.IsValid&&await Intentar(async()=>id=await S.Documento(x))){Mensaje("Borrador guardado. Confírmalo para actualizar las existencias.");return RedirectToAction(nameof(Detalle),new{id});}return await Formulario(x);}
 private async Task<IActionResult> Formulario(DocumentoIv x){x.Opciones=await S.Consultar("Opciones");return View("Formulario",x);}
 [HttpPost,Permiso(AccionPermiso.Aprobar)]public Task<IActionResult> Confirmar(int id,string? version)=>Procesar(id,version,"Confirmar",null);
 [HttpPost,Permiso(AccionPermiso.Anular)]public Task<IActionResult> Anular(int id,string? version,string? motivo)=>Procesar(id,version,"Anular",motivo);
 [HttpPost,Permiso(AccionPermiso.Anular)]public Task<IActionResult> Revertir(int id,string? version,string? motivo)=>Procesar(id,version,"Revertir",motivo);
 private async Task<IActionResult> Procesar(int id,string? version,string accion,string? motivo){if(await Intentar(async()=>{await S.Procesar(id,version,accion,motivo);}))Mensaje(accion=="Confirmar"?"Documento confirmado. Existencias y kardex actualizados.":accion=="Revertir"?"Documento revertido. Se conservó el movimiento original y su contrapartida.":"Borrador anulado.");else ErrorAccion();return RedirectToAction(nameof(Detalle),new{id});}
}

[Modulo("inv.existencias")]
public partial class ExistenciasController(InventarioService s,ILogger<ExistenciasController> l):InventarioController(s,l)
{
 [HttpGet]public async Task<IActionResult> Index(string? q=null,int? bodegaId=null,string? estado=null,int pagina=1,string origen="cargado",[FromQuery]FiltroExistenciasIv? filtro=null)
 {
  if(origen=="cargado")return await ConsultarCargadas(filtro??new());
  if(origen!="local")return BadRequest();
  var modelo=await Lista("Existencias","Existencias","Saldos de los movimientos confirmados en SIGAV.",null,q,estado,pagina,bodegaId);modelo.Origen="local";return View(modelo);
 }
 [HttpGet]public async Task<IActionResult> Kardex(string? q=null,int? bodegaId=null,int? articuloId=null,DateOnly? desde=null,DateOnly? hasta=null,int pagina=1){if(desde>hasta)return BadRequest("El rango de fechas es inválido.");return View(await Lista("Kardex","Kardex de inventario","Entradas, salidas y saldo después de cada movimiento; orden de registro descendente.",null,q,null,pagina,bodegaId,articuloId,desde,hasta));}
 [HttpGet,Permiso(AccionPermiso.Exportar)]public async Task<IActionResult> Exportar(string vista="Existencias",string? q=null,int? bodegaId=null,int? articuloId=null,string? estado=null,DateOnly? desde=null,DateOnly? hasta=null)
 {
  if(vista is not ("Existencias" or "Kardex"))return BadRequest();var ds=await S.Consultar(vista,q:q,estado:estado,bodegaId:bodegaId,articuloId:articuloId,desde:desde,hasta:hasta,exportar:true);if(ds.Tables[1].Rows[0].I("Total")>50000)return BadRequest("Filtra el reporte a un máximo de 50.000 filas.");
  return Csv(ds.Tables[0],vista);
 }
}

[Modulo("inv.conteos")]
public class ConteosController(InventarioService s,ILogger<ConteosController> l):InventarioController(s,l)
{
 [HttpGet]public async Task<IActionResult> Index(string? q=null,string? estado=null,int pagina=1)=>View(await Lista("Conteos","Conteos físicos","Compara el inventario físico con una fotografía de las existencias.",null,q,estado,pagina));
 [HttpGet,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Registrar()=>View(new ConteoNuevoIv{Opciones=await S.Consultar("Opciones")});
 [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Registrar(ConteoNuevoIv x){int id=0;if(ModelState.IsValid&&await Intentar(async()=>id=await S.Conteo("Crear",bodegaId:x.BodegaId,observacion:x.Observacion,solicitud:x.Solicitud)))return RedirectToAction(nameof(Detalle),new{id});x.Opciones=await S.Consultar("Opciones");return View(x);}
 [HttpGet]public async Task<IActionResult> Detalle(int id){var ds=await S.Consultar("Conteo",id:id);return ds.Tables[0].Rows.Count==0?NotFound():View(new DetalleIv{Datos=ds});}
 [HttpPost,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Guardar(int id,string? version,string? resultados)
 {
  List<ContadoIv>? items=null;
  try{items=System.Text.Json.JsonSerializer.Deserialize<List<ContadoIv>>(resultados??"");}catch(System.Text.Json.JsonException){ModelState.AddModelError("","Los resultados del conteo no son válidos.");}
  if(items==null||items.Count is <1 or >10000||items.Any(x=>x.Id<=0||x.Contado<0||x.Contado>999999999||x.Contado.HasValue&&decimal.Round(x.Contado.Value,4)!=x.Contado.Value))ModelState.AddModelError("","Revisa las cantidades del conteo; usa hasta cuatro decimales.");
  if(ModelState.IsValid&&await Intentar(async()=>{await S.Conteo("Guardar",id,version,items:items);}))Mensaje("Conteo guardado. Revisa las diferencias antes de aplicarlo.");else ErrorAccion();return RedirectToAction(nameof(Detalle),new{id});
 }
 [HttpPost,Permiso(AccionPermiso.Aprobar)]public async Task<IActionResult> Aplicar(int id,string? version){if(await Intentar(async()=>{await S.Conteo("Aplicar",id,version);}))Mensaje("Conteo aplicado. Diferencias registradas en el kardex.");else ErrorAccion();return RedirectToAction(nameof(Detalle),new{id});}
 [HttpPost,Permiso(AccionPermiso.Anular)]public async Task<IActionResult> Anular(int id,string? version){if(await Intentar(async()=>{await S.Conteo("Anular",id,version);}))Mensaje("Conteo anulado.");else ErrorAccion();return RedirectToAction(nameof(Detalle),new{id});}
}
[Modulo("inv.auditoria")]
public class AuditoriaController(InventarioService s,ILogger<AuditoriaController> l):InventarioController(s,l){[HttpGet]public async Task<IActionResult> Index(string? q=null,int pagina=1)=>View(await Lista("Auditoria","Auditoría de inventario","Quién registró, aprobó, anuló o revirtió cada operación.",null,q,null,pagina));
 [HttpGet]public async Task<IActionResult> Errores(string? q=null,string? tipo=null,string? estado=null,DateOnly? desde=null,DateOnly? hasta=null,int pagina=1)
 {if(q?.Length>150||desde>hasta||tipo is not(null or "" or "Sistema" or "Validación")||estado is not(null or "" or "pendiente" or "revisado"))return BadRequest();return View(new GestionListadoIv{Vista="Errores",Titulo="Errores de los procesos",Datos=await S.Errores(q,tipo,estado,desde,hasta,pagina),Q=q,Tipo=tipo,Estado=estado,Desde=desde,Hasta=hasta,Pagina=Math.Max(1,pagina)});}
 [HttpPost,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Revisar(long id,string? solucion){if(await Intentar(async()=>await S.RevisarError(id,solucion)))Mensaje("Error marcado como atendido.");else ErrorAccion();return RedirectToAction(nameof(Errores));}
}
[Modulo("inv.movimientos")]
public class BusquedaController(InventarioService s,ILogger<BusquedaController> l):InventarioController(s,l)
{
 private static object[] Filas(DataSet ds)=>ds.Tables[0].Rows.Cast<DataRow>().Select(r=>(object)r.Table.Columns.Cast<DataColumn>().ToDictionary(c=>c.ColumnName,c=>r[c] is DBNull?null:r[c])).ToArray();
 [HttpGet]public async Task<IActionResult> Articulos(string? q){if(q?.Length>150)return BadRequest();return Json(Filas(await S.Consultar("BuscarArticulos",q:q)));}
 [HttpGet]public async Task<IActionResult> Lotes(int articuloId,int bodegaId,string? tipo=null)=>Json(Filas(await S.Consultar("Lotes",estado:tipo=="AjusteSalida"?"todos":null,bodegaId:bodegaId,articuloId:articuloId)));
}
[Modulo("inv.guia")]
public class GuiaController:Controller{[Area("Inventario"),HttpGet]public IActionResult Index()=>View();}
