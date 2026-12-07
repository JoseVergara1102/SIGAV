using Microsoft.AspNetCore.Mvc;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services;
using Sigav.Services.ActivoFijo;
using Sigav.Services.TalentoHumano;
namespace Sigav.Areas.ActivoFijo.Controllers;

[Modulo("af.sistemas.plan")]
public class PlanCoordinadorController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,PlanCoordinadorService plan,ILogger<PlanCoordinadorController> log):AfController(db,nav,af,r,log)
{
 [HttpGet]public async Task<IActionResult> Index(int? anio,int? mes,EstadoGi? estado,ProcesoGi? eje,bool vencidos=false,int pagina=1)
 {if(!ModelState.IsValid)return BadRequest();return View(await plan.Consultar(anio??PlanCoordinadorService.AnioInicial,mes,estado,eje,vencidos,pagina));}
 [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Activar(int anio,string responsable,int? mes)
 {if(!ModelState.IsValid)return Task.FromResult<IActionResult>(BadRequest());return Ejecutar(async()=>{var n=await plan.Activar(anio,responsable,mes);TempData["DetallePlan"]=$"{n} actividades nuevas. Las actividades existentes y sus avances se conservaron.";},"Plan de trabajo generado para seguimiento.",nameof(Index),new{anio,mes});}
 [HttpGet,Permiso(AccionPermiso.Crear)]public IActionResult Nueva(int? anio)
 {var a=anio??PlanCoordinadorService.AnioInicial;PlanCoordinadorService.ValidarAnio(a);return View("Editar",new ActividadPlanEntrada{Anio=a,Inicio=new(a,1,1),Limite=new(a,12,31)});}
 [HttpGet,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Editar(int id)=>View(PlanCoordinadorService.Entrada(await plan.Obtener(id)));
 [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Nueva(ActividadPlanEntrada x){x.Id=0;return Guardar(x);}
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Editar(ActividadPlanEntrada x)=>Guardar(x);
 private async Task<IActionResult> Guardar(ActividadPlanEntrada x)
 {if(ModelState.IsValid)try{await plan.Guardar(x);TempData["Mensaje"]="Actividad y metas del plan guardadas.";return RedirectToAction(nameof(Index),new{anio=x.Anio});}catch(Exception ex)when(Controlado(ex)){Error(ex);}return View("Editar",x);}
 [HttpGet,Permiso(AccionPermiso.Imprimir)]public async Task<IActionResult> Imprimir(int? anio,int? mes)
 {
  if(!ModelState.IsValid)return BadRequest();var m=await plan.Consultar(anio??PlanCoordinadorService.AnioInicial,mes,null,null,false,completo:true);
  ViewBag.Reporte=await Reporte("Plan de trabajo · Coordinación de Sistemas",m.Periodo);return View(m);
 }
}
