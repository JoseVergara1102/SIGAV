using Microsoft.AspNetCore.Mvc;
using Sigav.Areas.Inventario.Models;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services.Inventario;

namespace Sigav.Areas.Inventario.Controllers;

[Modulo("inv.alertas")]
public class AlertasController(InventarioService s,ILogger<AlertasController> logger):InventarioController(s,logger)
{
 [HttpGet]public async Task<IActionResult> Index(string? q=null,string? tipo=null,string? estado=null,int? bodegaId=null,int pagina=1)
 {
  if(q?.Length>150||tipo is not (null or "" or "Vencimiento" or "Reposicion" or "Registro" or "Ambiental")||estado is not (null or "" or "Critica" or "Alta" or "Media"))return BadRequest();
  return View(new ListaIv{Vista="Alertas",Titulo="Centro de alertas",Descripcion="Prioriza vencimientos, abastecimiento y condiciones de almacenamiento.",Q=q,Tipo=tipo,Estado=estado,BodegaId=bodegaId,Pagina=Math.Max(1,pagina),Datos=await S.Seguimiento("Alertas",q:q,tipo:tipo,estado:estado,bodegaId:bodegaId,pagina:pagina),Opciones=await S.Consultar("Opciones")});
 }
}

[Modulo("inv.ambiental")]
public class AmbientalController(InventarioService s,ILogger<AmbientalController> logger):InventarioController(s,logger)
{
 [HttpGet]public async Task<IActionResult> Index(string? q=null,string? estado=null,int? bodegaId=null,DateOnly? desde=null,DateOnly? hasta=null,int pagina=1)
 {
  if(q?.Length>150||estado is not (null or "" or "EnRango" or "Pendiente" or "Resuelta" or "Anulada"))return BadRequest();
  desde??=DateOnly.FromDateTime(DateTime.Today.AddDays(-30));hasta??=DateOnly.FromDateTime(DateTime.Today);if(desde>hasta){ModelState.AddModelError("","La fecha inicial no puede superar la final.");desde=hasta;}
  return View(new ListaIv{Vista="Lecturas",Titulo="Control ambiental",Q=q,Estado=estado,BodegaId=bodegaId,Desde=desde,Hasta=hasta,Pagina=Math.Max(1,pagina),Datos=await S.Seguimiento("Lecturas",q:q,estado:estado,bodegaId:bodegaId,desde:desde,hasta:hasta,pagina:pagina),Opciones=await S.Consultar("Opciones")});
 }
 [HttpGet]public async Task<IActionResult> Rangos(string? q=null,string? estado=null,int? bodegaId=null,int pagina=1)
 {
  if(q?.Length>150||estado is not (null or "" or "activo" or "inactivo"))return BadRequest();
  return View(new ListaIv{Vista="Rangos",Titulo="Puntos de control",Q=q,Estado=estado,BodegaId=bodegaId,Pagina=Math.Max(1,pagina),Datos=await S.Seguimiento("Rangos",q:q,estado:estado,bodegaId:bodegaId,pagina:pagina),Opciones=await S.Consultar("Opciones")});
 }
 [HttpGet,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> RegistrarRango()=>await FormularioRango(new());
 [HttpGet,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> EditarRango(int id)
 {var ds=await S.Seguimiento("Rango",id:id);return ds.Tables[0].Rows.Count==0?NotFound():await FormularioRango(Iv.Map<RangoAmbientalIv>(ds.Tables[0].Rows[0]));}
 [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult> RegistrarRango(RangoAmbientalIv x){x.Id=0;x.Version=null;return GuardarRango(x);}
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> EditarRango(RangoAmbientalIv x)=>GuardarRango(x);
 private async Task<IActionResult> GuardarRango(RangoAmbientalIv x)
 {if(ModelState.IsValid&&await Intentar(async()=>await S.Rango(x))){Mensaje("Punto de control guardado.");return RedirectToAction(nameof(Rangos));}return await FormularioRango(x);}
 private async Task<IActionResult> FormularioRango(RangoAmbientalIv x){x.Opciones=await S.Consultar("Opciones");return View("Rango",x);}
 [HttpGet,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Registrar(int? rangoId=null)=>await FormularioLectura(new(){RangoId=rangoId??0});
 [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Registrar(LecturaAmbientalIv x)
 {int id=0;if(x.Solicitud==Guid.Empty)ModelState.AddModelError("","La solicitud no es válida. Abre nuevamente el formulario.");if(ModelState.IsValid&&await Intentar(async()=>id=await S.Lectura(x))){Mensaje("Lectura registrada. Las desviaciones quedan pendientes de seguimiento.");return RedirectToAction(nameof(Detalle),new{id});}return await FormularioLectura(x);}
 private async Task<IActionResult> FormularioLectura(LecturaAmbientalIv x){x.Puntos=(await S.Seguimiento("Puntos")).Tables[0];return View("Registrar",x);}
 [HttpGet]public async Task<IActionResult> Detalle(int id){var ds=await S.Seguimiento("Lectura",id:id);return ds.Tables[0].Rows.Count==0?NotFound():View(new DetalleIv{Datos=ds});}
 [HttpPost,Permiso(AccionPermiso.Aprobar)]public Task<IActionResult> Resolver(GestionAmbientalIv x)=>Gestionar("Resolver",x);
 [HttpPost,Permiso(AccionPermiso.Anular)]public Task<IActionResult> Anular(GestionAmbientalIv x)=>Gestionar("Anular",x);
 private async Task<IActionResult> Gestionar(string accion,GestionAmbientalIv x)
 {if(ModelState.IsValid&&await Intentar(async()=>await S.GestionAmbiental(accion,x)))Mensaje(accion=="Resolver"?"Seguimiento documentado; desviación resuelta.":"Lectura anulada; se conserva su historial.");else ErrorAccion();return RedirectToAction(nameof(Detalle),new{x.Id});}
}
