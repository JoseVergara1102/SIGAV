using Microsoft.AspNetCore.Mvc;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services;
using Sigav.Services.TalentoHumano;
namespace Sigav.Areas.TalentoHumano.Controllers;
[Modulo("th.salarios")]
public class SalariosController(SigavSeguridadContext db,NavegacionService nav,TalentoHumanoService th,SalariosTalentoService salarios,ILogger<SalariosController> logger):ThController(db,nav,th,logger)
{
 [HttpGet]public async Task<IActionResult> Index(string? q,int pagina=1)=>View(await salarios.Lista(q,pagina));
 [HttpGet]public async Task<IActionResult> Detalle(int id)=>View(await salarios.Detalle(id));
 [HttpGet,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Editar(int id)
 {
  var detalle=await salarios.Detalle(id);ViewBag.Colaborador=detalle.Empleado.NombreCompleto;
  return View(new SalarioEntrada{EmpleadoId=id,SalarioBase=detalle.Salario?.SalarioBase,VigenteDesde=detalle.Salario?.VigenteDesde??RelojTh.Hoy,Version=detalle.Salario==null?null:Convert.ToBase64String(detalle.Salario.Version)});
 }
 [HttpPost,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Editar(SalarioEntrada x)
 {
  if(ModelState.IsValid)try{await salarios.Guardar(x);TempData["Mensaje"]="Salario actualizado. El cambio quedó registrado en el historial.";return RedirectToAction(nameof(Detalle),new{id=x.EmpleadoId});}catch(Exception ex)when(Controlado(ex)){Error(ex);}
  ViewBag.Colaborador=(await salarios.Detalle(x.EmpleadoId)).Empleado.NombreCompleto;return View(x);
 }
 [HttpPost,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Sincronizar()
 {
  try{var resultado=await salarios.Sincronizar();TempData["Mensaje"]=$"Consulta terminada: {resultado.Actualizados} salarios actualizados, {resultado.ConSalario} colaboradores con salario, {resultado.SinCoincidencia} sin coincidencia en nómina y {resultado.DatosPorRevisar} datos por revisar. Se conservaron {resultado.ConservadosManuales} registros hechos en SIGAV.";}
  catch(Exception ex)when(Controlado(ex)){Error(ex);TempData["Error"]=ViewData["Error"];}
  return RedirectToAction(nameof(Index));
 }
}
