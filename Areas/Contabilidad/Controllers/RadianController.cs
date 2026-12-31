using System.Data;
using Microsoft.AspNetCore.Mvc;
using Sigav.Areas.Contabilidad.Models;
using Sigav.Areas.Inventario.Models;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services.Contabilidad;

namespace Sigav.Areas.Contabilidad.Controllers;

/// <summary>Primera etapa: recibir, consultar y simular eventos en facturas ficticias. Ninguna acción envía eventos a la DIAN.</summary>
[Modulo("con.radian")]
public class RadianController(ContabilidadService s,RadianService radian,ILogger<RadianController> l):ContabilidadController(s,l)
{
 private const long MaximoCarga=30*1024*1024;
 [HttpGet]public Task<IActionResult> Index(DateOnly? desde,DateOnly? hasta,string? estado,string? clase,string? q,int pagina=1)=>Ver("Monitor","Facturas electrónicas de proveedor que llegaron al correo.",desde,hasta,estado,clase,q,pagina);
 [HttpGet]public Task<IActionResult> Correos(DateOnly? desde,DateOnly? hasta,string? estado,string? q,int pagina=1)=>Ver("Recepciones","Cada correo con adjuntos que se revisó y su resultado.",desde,hasta,estado,null,q,pagina);
 private async Task<IActionResult> Ver(string vista,string descripcion,DateOnly? desde,DateOnly? hasta,string? estado,string? clase,string? q,int pagina)
 {
  if(!ModelState.IsValid||q?.Length>100)return BadRequest("Revisa los filtros enviados.");
  var m=new RadianCn{Titulo="Monitor RADIAN",Seccion="CUENTAS POR PAGAR",Descripcion=descripcion,Tipo=vista,Desde=desde,Hasta=hasta,Estado=estado,Clase=clase,Q=q,Pagina=Math.Max(1,pagina)};
  // Un filtro inválido se explica y la pantalla se muestra sin filtros.
  if(!await Intentar(async()=>m.Datos=await S.Radian(vista,desde:desde,hasta:hasta,estado:estado,clase:clase,q:q,pagina:m.Pagina))){m.Desde=m.Hasta=null;m.Estado=m.Clase=m.Q=null;m.Pagina=1;m.Datos=await S.Radian(vista);}
  return View(vista=="Monitor"?"Index":"Correos",m);
 }
 [HttpGet,Permiso(AccionPermiso.Exportar)]public async Task<IActionResult> Exportar(string vista,DateOnly? desde,DateOnly? hasta,string? estado,string? clase,string? q)
 {
  if(!ModelState.IsValid||q?.Length>100||vista is not("Monitor" or "Recepciones"))return BadRequest("Revisa los filtros enviados.");
  DataSet? ds=null;if(await Intentar(async()=>ds=await S.Radian(vista,null,desde,hasta,estado,clase,q,1,true)))return Csv(ds!.Tables[0],vista=="Monitor"?"facturas-recibidas":"correos-de-facturas");
  ErrorAccion();return RedirectToAction(nameof(Index));
 }
 [HttpGet]public async Task<IActionResult> Detalle(int id){var d=await S.Radian("Factura",id);return d.Tables[0].Rows.Count==0?NotFound():View(d);}
 /// <summary>Solo para facturas ficticias; la base rechaza las reales. No se comunica con la DIAN.</summary>
 [HttpPost,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Simular(int id,string accion,string? motivo,string? nota)
 {
  if(!ModelState.IsValid||nota?.Length>500||motivo?.Length>80)return BadRequest("Revisa los datos enviados.");
  if(await Intentar(()=>S.RadianSimular(id,accion,motivo,nota)))Mensaje(accion=="Reiniciar"?"Simulación reiniciada.":"Evento simulado. No se envió nada a la DIAN.");else ErrorAccion();return RedirectToAction(nameof(Detalle),new{id});
 }
 // El PDF se abre en el navegador; el XML siempre se descarga para que no se ejecute como página.
 [HttpGet,ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]public async Task<IActionResult> Archivo(int id,bool descargar=false)
 {
  var t=(await S.Radian("Archivo",id)).Tables[0];if(t.Rows.Count==0)return NotFound();var r=t.Rows[0];var bytes=(byte[])r["Contenido"];Response.Headers.XContentTypeOptions="nosniff";
  if(r.S("Tipo")=="xml")return File(bytes,"application/octet-stream",r.S("Nombre"));
  return descargar?File(bytes,"application/pdf",r.S("Nombre")):File(bytes,"application/pdf");
 }
 [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Leer()
 {string? r=null;if(await Intentar(async()=>r=await radian.Leer(false,HttpContext.RequestAborted)))Mensaje(r!);else ErrorAccion();return RedirectToAction(nameof(Index));}
 [HttpPost,Permiso(AccionPermiso.Crear),RequestSizeLimit(MaximoCarga),RequestFormLimits(MultipartBodyLengthLimit=MaximoCarga)]public async Task<IActionResult> Cargar(List<IFormFile>? archivos)
 {
  if(archivos is not{Count:>0 and<=20}){TempData["Error"]="Selecciona entre 1 y 20 archivos ZIP, XML o PDF.";return RedirectToAction(nameof(Index));}
  DataRow? r=null;var lista=new List<(string,byte[])>();foreach(var a in archivos){using var m=new MemoryStream();await a.CopyToAsync(m);lista.Add((Path.GetFileName(a.FileName),m.ToArray()));}
  if(!await Intentar(async()=>r=await radian.Cargar(lista))){ErrorAccion();return RedirectToAction(nameof(Index));}
  if(r==null)return RedirectToAction(nameof(Index));var nuevas=r.I("Nuevas");if(r.S("Estado")=="Error"||nuevas==0&&r.I("Repetidas")==0)TempData["Error"]=(nuevas>0?$"Se registraron {nuevas} documento(s). ":"")+r.S("Detalle");else Mensaje(nuevas==0?"Ese documento ya estaba registrado; no se repitió.":$"Se registraron {nuevas} documento(s)."+(r.S("Detalle")==""?"":" "+r.S("Detalle")));
  return nuevas+r.I("Repetidas")==1&&r.I("FacturaId")>0?RedirectToAction(nameof(Detalle),new{id=r.I("FacturaId")}):RedirectToAction(nameof(Index));
 }
 [HttpGet,Permiso(AccionPermiso.Editar),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]public async Task<IActionResult> Buzon()
 {
  var t=(await S.Radian("Buzon")).Tables[0];if(t.Rows.Count==0)return View(new BuzonCn());var r=t.Rows[0];
  return View(new BuzonCn{Version=r.Version(),Activo=r.I("Activo")==1,Servidor=r.S("Servidor"),Puerto=r.I("Puerto"),Seguridad=r.S("Seguridad"),Usuario=r.S("Usuario"),Carpeta=r.S("Carpeta"),LeerDesde=DateOnly.FromDateTime(Convert.ToDateTime(r["LeerDesde"])),Minutos=r.I("Minutos"),TieneClave=true});
 }
 [HttpPost,Permiso(AccionPermiso.Editar),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]public async Task<IActionResult> Buzon(BuzonCn x)
 {
  // La contraseña nunca vuelve al HTML, tampoco cuando falla otra validación.
  var clave=x.Clave;x.Clave=null;ModelState.Remove(nameof(x.Clave));if(clave?.Length>500)ModelState.AddModelError("","La contraseña excede el tamaño permitido.");
  if(ModelState.IsValid&&await Intentar(()=>radian.Guardar(x.Version,clave,x.Activo,x.Servidor,x.Puerto,x.Seguridad,x.Usuario,x.Carpeta,x.LeerDesde,x.Minutos))){Mensaje("Buzón guardado. Comprueba la conexión antes de leer.");return RedirectToAction(nameof(Buzon));}
  x.TieneClave=(await S.Radian("Buzon")).Tables[0].Rows.Count>0;return View(x);
 }
 [HttpPost,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Probar()
 {if(await Intentar(()=>radian.Probar(HttpContext.RequestAborted)))Mensaje("Conexión correcta: SIGAV puede leer la carpeta. No se modificó ningún correo.");else ErrorAccion();return RedirectToAction(nameof(Buzon));}
}
