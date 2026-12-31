using System.Data;
using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Sigav.Areas.Contabilidad.Models;
using Sigav.Areas.Inventario.Models;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services.Contabilidad;

namespace Sigav.Areas.Contabilidad.Controllers;

/// <summary>Programación de pagos. Las reglas viven en ContabilidadPagos.sql.</summary>
[Modulo("con.pagos")]
public class PagosController(ContabilidadService s,ILogger<PagosController> l):ContabilidadController(s,l)
{
 [HttpGet]public Task<IActionResult> Index(DateOnly? desde,DateOnly? hasta,string? estado,string? q,int pagina=1)=>Ver("Lista","Cada lote reúne los documentos que se pagarán en una fecha y desde un mismo banco.",50,desde,hasta,estado,null,q,pagina);
 [HttpGet]public Task<IActionResult> PorPagar(DateOnly? desde,DateOnly? hasta,string? estado,int? terceroId,string? q,int pagina=1)=>Ver("PorPagar","Documentos con saldo, su vencimiento y lo que ya está programado.",200,desde,hasta,estado,terceroId,q,pagina);
 private async Task<IActionResult> Ver(string vista,string descripcion,int tamano,DateOnly? desde,DateOnly? hasta,string? estado,int? terceroId,string? q,int pagina)
 {
  if(!ModelState.IsValid||q?.Length>100)return BadRequest("Revisa los filtros enviados.");
  var m=new PagosCn{Titulo="Programación de pagos",Seccion="TESORERÍA",Descripcion=descripcion,Tipo=vista,Desde=desde,Hasta=hasta,Estado=estado,TerceroId=terceroId,Q=q,Pagina=Math.Max(1,pagina),Tamano=tamano};
  // Un filtro inválido se explica y la pantalla se muestra sin filtros.
  if(!await Intentar(async()=>m.Datos=await S.Pagos(vista,desde:desde,hasta:hasta,estado:estado,terceroId:terceroId,q:q,pagina:m.Pagina))){m.Desde=m.Hasta=null;m.Estado=m.Q=null;m.TerceroId=null;m.Pagina=1;m.Datos=await S.Pagos(vista);}
  m.TerceroTexto=await Texto("BuscarTercero",m.TerceroId);return View(vista=="Lista"?"Index":"PorPagar",m);
 }
 [HttpGet,Permiso(AccionPermiso.Exportar)]public async Task<IActionResult> Exportar(string vista,int? id,DateOnly? desde,DateOnly? hasta,string? estado,int? terceroId,string? q)
 {
  if(!ModelState.IsValid||q?.Length>100||vista is not("Lista" or "PorPagar" or "Detalle"))return BadRequest("Revisa los filtros enviados.");
  DataSet? ds=null;if(await Intentar(async()=>ds=await S.Pagos(vista,id,desde,hasta,estado,terceroId,q,1,true)))return Csv(ds!.Tables[vista=="Detalle"?2:0],vista switch{"Lista"=>"programaciones-de-pago","PorPagar"=>"documentos-por-pagar",_=>"programacion-"+id});
  ErrorAccion();return RedirectToAction(nameof(Index));
 }
 [HttpGet]public async Task<IActionResult> Detalle(int id){var d=await S.Pagos("Detalle",id);return d.Tables[0].Rows.Count==0?NotFound():View(d);}
 [HttpGet,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Registrar()=>Editor(new());
 [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Registrar(ProgramacionCn x){x.Id=0;x.Version=null;return Guardar(x);}
 [HttpGet,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Editar(int id)
 {
  var d=await S.Pagos("Detalle",id);if(d.Tables[0].Rows.Count==0)return NotFound();var r=d.Tables[0].Rows[0];
  if(r.S("Estado")!="Preparacion"){TempData["Error"]="Solo se modifica una programación en preparación.";return RedirectToAction(nameof(Detalle),new{id});}
  return await Editor(new(){Id=id,Version=r.Version(),Nombre=r.S("Nombre"),Fecha=DateOnly.FromDateTime(Convert.ToDateTime(r["Fecha"])),CuentaBancariaId=r.I("CuentaBancariaId"),MedioPago=r.S("MedioPago"),Tope=r["Tope"]==DBNull.Value?null:r.D("Tope").ToString("0.##",CultureInfo.InvariantCulture),Observacion=r.S("Observacion"),
   Items=JsonSerializer.Serialize(d.Tables[2].Rows.Cast<DataRow>().Select(i=>new{TerceroId=i.I("_TerceroId"),CuentaId=i.I("_CuentaId"),DocRef=i.S("Documento"),Valor=i.D("Valor"),Tercero=i.S("Proveedor")}))});
 }
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Editar(ProgramacionCn x)=>x.Id>0?Guardar(x):Task.FromResult<IActionResult>(BadRequest());
 private async Task<IActionResult> Guardar(ProgramacionCn x)
 {
  int id=0;if(ModelState.IsValid&&await Intentar(async()=>id=await S.GuardarProgramacion(x.Id,x.Version,x.Solicitud,new{x.Nombre,Fecha=x.Fecha.ToString("yyyy-MM-dd"),x.CuentaBancariaId,x.MedioPago,x.Tope,x.Observacion},x.Items))){Mensaje("Programación guardada. Revísala y apruébala para poder pagar.");return RedirectToAction(nameof(Detalle),new{id});}
  return await Editor(x);
 }
 private async Task<IActionResult> Editor(ProgramacionCn x){x.Opciones=await S.Consultar("Opciones");return View("Editor",x);}
 /// <summary>Documentos disponibles para el editor. Lo ya incluido en la programación que se edita no cuenta como comprometido.</summary>
 [HttpGet,ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]public async Task<IActionResult> Disponibles(int? id,DateOnly? hasta,string? q)
 {
  if(!ModelState.IsValid||q?.Length>100)return BadRequest();var d=await S.Pagos("PorPagar",id is >0?id:null,hasta:hasta,estado:"Sin programar",q:q);
  return Json(new{Total=d.Tables[1].Rows[0].I("Total"),Filas=d.Tables[0].Rows.Cast<DataRow>().Select(r=>new{TerceroId=r.I("_TerceroId"),CuentaId=r.I("_CuentaId"),Tercero=r.S("Proveedor"),Identificacion=r.S("Identificación"),DocRef=r.S("Documento"),Cuenta=r.S("Cuenta"),Vence=r.Fecha("Vence"),Vencido=r.I("Días vencido"),Saldo=r.D("Saldo"),Disponible=r.D("Disponible")})},new JsonSerializerOptions());
 }
 [HttpPost,Permiso(AccionPermiso.Aprobar)]public Task<IActionResult> Aprobar(int id,string? version)=>Hacer(id,version,"Aprobar","Programación aprobada. Ya puedes registrar los pagos.");
 [HttpPost,Permiso(AccionPermiso.Anular)]public Task<IActionResult> Devolver(int id,string? version,string? motivo)=>Hacer(id,version,"Devolver","La programación volvió a preparación.",motivo);
 [HttpPost,Permiso(AccionPermiso.Anular)]public Task<IActionResult> Anular(int id,string? version,string? motivo)=>Hacer(id,version,"Anular","Programación anulada. Sus documentos quedaron libres.",motivo);
 [HttpPost,Permiso(AccionPermiso.Anular)]public Task<IActionResult> Retirar(int id,string? version,int terceroId,string? motivo)=>Hacer(id,version,"Retirar","Proveedor retirado de la programación.",motivo,terceroId);
 [HttpPost,Permiso(AccionPermiso.Aprobar)]public Task<IActionResult> Pagar(int id,string? version,DateOnly? fecha,string? pagos)=>Hacer(id,version,"Pagar","",null,null,fecha,pagos);
 private async Task<IActionResult> Hacer(int id,string? version,string accion,string mensaje,string? motivo=null,int? terceroId=null,DateOnly? fecha=null,string? pagos=null)
 {
  DataSet? r=null;if(ModelState.IsValid&&await Intentar(async()=>r=await S.ProcesarProgramacion(id,version,accion,motivo,terceroId,fecha,pagos)))Mensaje(accion=="Pagar"?r!.Tables[0].Rows[0].I("Afectados")+" pago(s) registrados y contabilizados.":mensaje);else ErrorAccion();
  return RedirectToAction(nameof(Detalle),new{id});
 }
}
