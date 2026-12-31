using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services;
using Sigav.Services.TalentoHumano;
namespace Sigav.Areas.TalentoHumano.Controllers;
[Modulo("th.dashboard")]
public class PanelController(SigavSeguridadContext db,NavegacionService nav,TalentoHumanoService th,ILogger<PanelController> logger):ThController(db,nav,th,logger)
{
 [HttpGet]public async Task<IActionResult>Index()
 {
  ViewBag.TicketsArea=await HttpContext.RequestServices.GetRequiredService<Sigav.Services.Tickets.TicketsService>().PendientesArea("TH");
  var model=new PanelTh();if(await Nav.PuedeAsync("th.empleados"))model.EmpleadosActivos=await Db.ThEmpleados.CountAsync(e=>e.Activo);
  if(await Nav.PuedeAsync("th.contratos")){var hoy=RelojTh.Hoy;var limite=hoy.AddDays((await Nav.ParametrosAsync()).DiasContratosPorVencer);model.ContratosPorVencer=await Db.ThContratos.CountAsync(c=>c.Estado==EstadoContrato.Activo&&c.Fin>=hoy&&c.Fin<=limite);}
  if(await Nav.PuedeAsync("th.candidatos"))model.VacantesAbiertas=await Db.ThVacantes.CountAsync(v=>v.Abierta&&(v.Cierre==null||v.Cierre>=RelojTh.Hoy));
  if(await Nav.PuedeAsync("th.evaluaciones"))model.EvaluacionesPendientes=await Db.ThAsignacionesEvaluacion.CountAsync(a=>a.Completada==null&&a.Evaluacion.Estado==EstadoProceso.Abierto);
  if(await Nav.PuedeAsync("th.induccion"))model.InduccionesPendientes=await Db.ThAsignacionesInduccion.CountAsync(a=>a.Completada==null&&a.Ruta.Activa);
  if(await Nav.PuedeAsync("th.contratos"))model.ContratosActivos=await Db.ThContratos.CountAsync(c=>c.Estado==EstadoContrato.Activo);
  if(await Nav.PuedeAsync("th.documentos"))model.DocumentosPendientes=await Db.ThDocumentos.CountAsync(d=>d.Estado==EstadoDocumento.Pendiente);
  if(await Nav.PuedeAsync("th.candidatos"))model.CandidatosActivos=await Db.ThCandidatos.CountAsync(c=>c.Etapa!=EtapaCandidato.Contratado&&c.Etapa!=EtapaCandidato.Descartado);
  if(await Nav.PuedeAsync("th.alertas"))model.Alertas=await Th.Alertas();if(await Nav.PuedeAsync("th.ausentismo"))model.Indicadores=await Th.Indicadores(RelojTh.Hoy);return View(model);
 }
}
[Area("TalentoHumano"),Modulo("th.reportes")]
public class ReportesController:Controller
{
 [HttpGet]public IActionResult Index()=>View();
}
