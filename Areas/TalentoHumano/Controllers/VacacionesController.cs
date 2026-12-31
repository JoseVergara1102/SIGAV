using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services;
using Sigav.Services.TalentoHumano;
namespace Sigav.Areas.TalentoHumano.Controllers;
[Modulo("th.vacaciones")]
public class VacacionesController(SigavSeguridadContext db,NavegacionService nav,TalentoHumanoService th,GestionLaboralService gestion,ILogger<VacacionesController> logger):ThController(db,nav,th,logger)
{
 [HttpGet]public async Task<IActionResult> Index(int? empleadoId){await Opciones();ViewBag.EmpleadoId=empleadoId;return View(await Db.ThVacaciones.AsNoTracking().Include(v=>v.Empleado).Where(v=>empleadoId==null||v.EmpleadoId==empleadoId).OrderByDescending(v=>v.Inicio).Take(500).ToListAsync());}
 [HttpGet,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Registrar(int? empleadoId){var id=await ColaboradorInicial(empleadoId);await Opciones();return View(await gestion.Proponer(new ThVacacion{EmpleadoId=id,CausacionInicio=RelojTh.Hoy.AddYears(-1),CausacionFin=RelojTh.Hoy.AddDays(-1),Inicio=RelojTh.Hoy}));}
 [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Registrar([Bind("EmpleadoId,CausacionInicio,CausacionFin,Inicio,Fin,Reintegro,SabadoLaboral,Observaciones")]ThVacacion x){ModelState.Remove(nameof(x.DiasHabiles));if(ModelState.IsValid)try{await gestion.GuardarVacacion(x);TempData["Mensaje"]="Período registrado y pendiente de aprobación.";return RedirectToAction(nameof(Index));}catch(Exception ex)when(Controlado(ex)){Error(ex);}await Opciones();return View(x);}
 [HttpPost,Permiso(AccionPermiso.Aprobar)]public async Task<IActionResult> Aprobar(int id,string version)
 {
  var turnos=await gestion.TurnosEnVacacion(id);
  return await Ejecutar(()=>gestion.EstadoVacacion(id,version,true),"Vacaciones aprobadas: ya aparecen en el cuadro de turnos y en el portal del colaborador."+(turnos==0?"":$" Tiene {(turnos==1?"1 turno programado":$"{turnos} turnos programados")} en esas fechas: quítalos en el cuadro.")+" Si la nómina de esas fechas ya está calculada, recalcúlala en Liquidación de nómina.");
 }
 [HttpPost,Permiso(AccionPermiso.Anular)]public Task<IActionResult> Anular(int id,string version)=>Ejecutar(()=>gestion.EstadoVacacion(id,version,false),"Período anulado.");
 [HttpGet,Permiso(AccionPermiso.Imprimir)]public async Task<IActionResult> Aviso(int id)
 {
  var v=await Db.ThVacaciones.AsNoTracking().Include(v=>v.Empleado).SingleOrDefaultAsync(v=>v.Id==id&&v.Estado==EstadoNovedad.Aprobada);if(v==null)return NotFound();
  var r=await Th.Reporte("Comunicación de vacaciones",$"Registro VAC-{v.Id:D6}");
  r.Parrafos=[$"Se informa a {v.Empleado.NombreCompleto}, identificado(a) con número {v.Empleado.NumeroIdentificacion}, el período de vacaciones aprobado del {v.Inicio:dd/MM/yyyy} al {v.Fin:dd/MM/yyyy}.",$"Período de causación registrado: {v.CausacionInicio:dd/MM/yyyy} a {v.CausacionFin:dd/MM/yyyy}. Días hábiles autorizados: {v.DiasHabiles:0.##}.",$"Fecha de reintegro: {v.Reintegro:dd/MM/yyyy}."];
  r.Nota=v.Observaciones;return Imprimir(r);
 }
}
