using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services;
using Sigav.Services.TalentoHumano;
namespace Sigav.Areas.TalentoHumano.Controllers;
[Modulo("th.novedades")]
public class NovedadesController(SigavSeguridadContext db,NavegacionService nav,TalentoHumanoService th,ILogger<NovedadesController> logger):ThController(db,nav,th,logger)
{
 [HttpGet]public async Task<IActionResult> Index(int? empleadoId,EstadoNovedad? estado,int? motivoId)
 {
  await Opciones();ViewBag.EmpleadoId=empleadoId;ViewBag.Estado=estado;ViewBag.MotivoId=motivoId;
  return View(await Db.ThAusencias.AsNoTracking().Include(a=>a.Empleado).Include(a=>a.Motivo).Where(a=>(empleadoId==null||a.EmpleadoId==empleadoId)&&(estado==null||a.Estado==estado)&&(motivoId==null||a.MotivoId==motivoId)).OrderByDescending(a=>a.Inicio).Take(500).ToListAsync());
 }
 [HttpGet,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Registrar(){await Opciones();ViewBag.Novedades=true;return View("~/Areas/TalentoHumano/Views/Ausentismo/Registrar.cshtml",new AusenciaEntrada{Inicio=RelojTh.Hoy.ToDateTime(new(7,0)),Fin=RelojTh.Hoy.ToDateTime(new(15,0)),Horas=8});}
 [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Registrar(AusenciaEntrada x)
 {
  if(ModelState.IsValid)try{await Th.GuardarAusencia(x);TempData["Mensaje"]="Novedad registrada, pendiente de aprobación.";return RedirectToAction(nameof(Index));}catch(Exception ex)when(Controlado(ex)){Error(ex);}
  await Opciones();ViewBag.Novedades=true;return View("~/Areas/TalentoHumano/Views/Ausentismo/Registrar.cshtml",x);
 }
 [HttpPost,Permiso(AccionPermiso.Aprobar)]public Task<IActionResult> Aprobar(int id,string version)=>Ejecutar(async()=>{var a=await Db.ThAusencias.SingleOrDefaultAsync(a=>a.Id==id&&a.Estado==EstadoNovedad.Pendiente)??throw new ReglaThException("La novedad ya fue procesada.");Th.Version(a,version);await Th.ExigirEmpleado(a.EmpleadoId);a.Estado=EstadoNovedad.Aprobada;await Db.SaveChangesAsync();},"Novedad aprobada.");
 [HttpPost,Permiso(AccionPermiso.Anular)]public Task<IActionResult> Anular(int id,string version)=>Ejecutar(async()=>{var a=await Db.ThAusencias.SingleOrDefaultAsync(a=>a.Id==id)??throw new ReglaThException("Novedad no encontrada.");Th.Version(a,version);a.Estado=EstadoNovedad.Anulada;await Db.SaveChangesAsync();},"Novedad anulada; se conserva el historial.");
 [HttpGet,Permiso(AccionPermiso.Imprimir)]public async Task<IActionResult> Reporte(int? empleadoId)
 {
  var r=await Th.Reporte("Permisos, incapacidades y novedades");r.Columnas=["Colaborador","Identificación","Motivo","Inicio","Fin","Horas","Estado"];
  r.Filas=(await Db.ThAusencias.AsNoTracking().Include(a=>a.Empleado).Include(a=>a.Motivo).Where(a=>empleadoId==null||a.EmpleadoId==empleadoId).OrderByDescending(a=>a.Inicio).Take(10000).ToListAsync()).Select(a=>new List<string>{a.Empleado.NombreCompleto,a.Empleado.NumeroIdentificacion,a.Motivo.Nombre,RelojTh.Fecha(a.Inicio),RelojTh.Fecha(a.Fin),a.Horas.ToString("0.00"),a.Estado.ToString()}).ToList();return Imprimir(r);
 }
}
