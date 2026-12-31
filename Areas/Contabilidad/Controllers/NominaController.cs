using System.Data;
using Microsoft.AspNetCore.Mvc;
using Sigav.Areas.Contabilidad.Models;
using Sigav.Areas.Inventario.Models;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services.Contabilidad;

namespace Sigav.Areas.Contabilidad.Controllers;

/// <summary>Contabilización de nómina. Las consultas viven en usp_Cn_Nomina; recibir y contabilizar usan los procedimientos de integración.</summary>
[Modulo("con.nomina")]
public class NominaController(ContabilidadService s,ILogger<NominaController> l):ContabilidadController(s,l)
{
 [HttpGet]public Task<IActionResult> Index(FiltroNominaCn f)=>Ver("Recepcion",f);
 [HttpGet]public Task<IActionResult> Movimientos(FiltroNominaCn f)=>Ver("Movimientos",f);
 [HttpGet]public Task<IActionResult> Resumen(FiltroNominaCn f)=>Ver("Resumen",f);
 [HttpGet]public Task<IActionResult> Costos(FiltroNominaCn f)=>Ver("Costos",f);
 [HttpGet]public Task<IActionResult> Saldos(FiltroNominaCn f)=>Ver("Saldos",f);
 [HttpGet]public Task<IActionResult> Revision(FiltroNominaCn f)=>Ver("Revision",f);
 private async Task<IActionResult> Ver(string vista,FiltroNominaCn f)
 {
  if(!ModelState.IsValid||f.Q?.Length>100)return BadRequest("Revisa los filtros enviados.");
  f.Pagina=Math.Max(1,f.Pagina);var v=NominaCn.Vistas.First(x=>x.Vista==vista);
  var m=new NominaCn{Vista=vista,Filtro=f,Titulo="Contabilización de nómina",Seccion="NÓMINA",Descripcion=v.Descripcion,Q=f.Q,Pagina=f.Pagina,Tamano=100};
  // Un filtro inválido se explica y la pantalla se muestra con los filtros iniciales.
  if(!await Intentar(async()=>m.Datos=await S.Nomina(vista,f))){m.Filtro=f=new();m.Q=null;m.Pagina=1;m.Datos=await S.Nomina(vista,f);}
  if(vista=="Recepcion")m.Tamano=Math.Max(1,m.Total);
  m.CuentaTexto=await Texto("BuscarCuenta",f.CuentaId);m.TerceroTexto=await Texto("BuscarTercero",f.TerceroId);
  return View(vista=="Recepcion"?"Index":"Consulta",m);
 }
 [HttpGet,Permiso(AccionPermiso.Exportar)]public async Task<IActionResult> Exportar(string vista,FiltroNominaCn f)
 {
  if(!ModelState.IsValid||f.Q?.Length>100||NominaCn.Vistas.All(x=>x.Vista!=vista))return BadRequest("Revisa los filtros enviados.");
  DataSet? ds=null;if(await Intentar(async()=>ds=await S.Nomina(vista,f,true)))return Csv(ds!.Tables[0],"nomina-"+vista.ToLowerInvariant()+"-"+ds.Tables[3].Rows[0].I("Desde")+"-"+ds.Tables[3].Rows[0].I("Hasta"));
  ErrorAccion();return RedirectToAction(NominaCn.Vistas.First(x=>x.Vista==vista).Accion);
 }
 [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Recibir()
 {
  DataSet? r=null;if(await Intentar(async()=>r=await S.TraerHechos("Nomina"))){var n=r!.Tables[0].Rows[0].I("Afectados");Mensaje(n==0?"No hay documentos nuevos ni cambios en Nómina.":n+" documento(s) de Nómina recibidos o actualizados.");}else ErrorAccion();
  return RedirectToAction(nameof(Index));
 }
 [HttpPost,Permiso(AccionPermiso.Aprobar)]public async Task<IActionResult> Contabilizar(int id,int? desde,int? hasta)
 {
  if(!ModelState.IsValid||id<=0)return BadRequest();
  DataSet? r=null,d=null;
  if(await Intentar(async()=>{r=await S.ProcesarHechos("Contabilizar",id,null,null);d=await S.Consultar("Hecho",id:id);}))
  {
   var h=d!.Tables[0].Rows.Count>0?d.Tables[0].Rows[0]:null;
   if(h==null)TempData["Error"]="El documento no existe.";
   else if(h.S("Estado")=="Contabilizado")Mensaje($"{h.S("Nombre")} {h.S("Clave")} quedó en el comprobante {h.S("Comprobante")}.");
   else TempData["Error"]=h.S("Mensaje")!=""?h.S("Mensaje"):"El documento no se contabilizó. Revisa su estado.";
  }
  else ErrorAccion();
  return RedirectToAction(nameof(Index),new{desde,hasta});
 }
}
