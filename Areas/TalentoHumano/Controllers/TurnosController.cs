using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services;
using Sigav.Services.TalentoHumano;
namespace Sigav.Areas.TalentoHumano.Controllers;
[Modulo("th.turnos")]
public class TurnosController(SigavSeguridadContext db,NavegacionService nav,TalentoHumanoService th,ILogger<TurnosController> logger):ThController(db,nav,th,logger)
{
 private async Task<CuadroTurnos>Cuadro(DateOnly? fecha,int? dependenciaId)
 {
  var day=fecha??RelojTh.Hoy;var monday=day.AddDays(-((int)day.DayOfWeek+6)%7);var start=RelojTh.Inicio(monday);var end=start.AddDays(7);
  return new CuadroTurnos{Semana=monday,DependenciaId=dependenciaId,Empleados=await Db.ThEmpleados.AsNoTracking().Include(e=>e.Cargo).Where(e=>e.Activo&&(dependenciaId==null||e.DependenciaId==dependenciaId)).OrderBy(e=>e.Nombres).ToListAsync(),Turnos=await Db.ThTurnos.AsNoTracking().Include(t=>t.Empleado).Where(t=>!t.Anulado&&t.Inicio<end&&t.Fin>start&&(dependenciaId==null||t.Empleado.DependenciaId==dependenciaId)).OrderBy(t=>t.Inicio).ToListAsync()};
 }
 [HttpGet]public async Task<IActionResult>Index(DateOnly? fecha,int? dependenciaId){ViewBag.Dependencias=await Db.Dependencias.AsNoTracking().Where(d=>d.Activa).OrderBy(d=>d.Nombre).ToListAsync();return View(await Cuadro(fecha,dependenciaId));}
 [HttpGet,Permiso(AccionPermiso.Crear)]public async Task<IActionResult>Registrar(int? empleadoId){var id=await ColaboradorInicial(empleadoId);await Opciones();return View("Editar",new TurnoEntrada{EmpleadoId=id,Inicio=RelojTh.Hoy.ToDateTime(new TimeOnly(7,0)),Fin=RelojTh.Hoy.ToDateTime(new TimeOnly(15,0))});}
 [HttpGet,Permiso(AccionPermiso.Editar)]public async Task<IActionResult>Editar(int id){var t=await Db.ThTurnos.AsNoTracking().SingleOrDefaultAsync(t=>t.Id==id&&!t.Anulado);if(t==null)return NotFound();await Opciones();return View(new TurnoEntrada{Id=t.Id,EmpleadoId=t.EmpleadoId,Inicio=t.Inicio.ToOffset(TimeSpan.FromHours(-5)).DateTime,Fin=t.Fin.ToOffset(TimeSpan.FromHours(-5)).DateTime,DescansoMinutos=t.DescansoMinutos,Tipo=t.Tipo,Nota=t.Nota,Version=Convert.ToBase64String(t.Version)});}
 [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult>Registrar(TurnoEntrada x)=>Guardar(x,false);
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult>Editar(TurnoEntrada x)=>Guardar(x,true);
 private async Task<IActionResult>Guardar(TurnoEntrada x,bool editar){if(!editar)x.Id=0;if(ModelState.IsValid)try{await Th.GuardarTurno(x,editar);TempData["Mensaje"]="Turno guardado correctamente.";return RedirectToAction(nameof(Index),new{fecha=DateOnly.FromDateTime(x.Inicio).ToString("yyyy-MM-dd")});}catch(Exception ex)when(Controlado(ex)){Error(ex);}await Opciones();return View("Editar",x);}
 [HttpPost,Permiso(AccionPermiso.Anular)]public Task<IActionResult>Anular(int id,string version)=>Ejecutar(async()=>{var t=await Db.ThTurnos.SingleOrDefaultAsync(t=>t.Id==id)??throw new ReglaThException("Turno no encontrado.");Th.Version(t,version);t.Anulado=true;await Db.SaveChangesAsync();},"Turno anulado.");
 private async Task<ReporteInstitucional>Datos(DateOnly? fecha,int? dependenciaId){var model=await Cuadro(fecha,dependenciaId);var r=await Th.Reporte("Cuadro de turnos",$"Semana del {model.Semana:dd/MM/yyyy} al {model.Semana.AddDays(6):dd/MM/yyyy}. Hora de Colombia.");r.Columnas=["Colaborador","Identificación","Tipo","Inicio","Fin","Descanso (min)","Horas netas"];r.Filas=model.Turnos.Select(t=>new List<string>{t.Empleado.NombreCompleto,t.Empleado.NumeroIdentificacion,t.Tipo,RelojTh.Fecha(t.Inicio),RelojTh.Fecha(t.Fin),t.DescansoMinutos.ToString(),(((decimal)(t.Fin-t.Inicio).TotalMinutes-t.DescansoMinutos)/60).ToString("0.00",System.Globalization.CultureInfo.InvariantCulture)}).ToList();return r;}
 [HttpGet,Permiso(AccionPermiso.Imprimir)]public async Task<IActionResult>Reporte(DateOnly? fecha,int? dependenciaId)=>Imprimir(await Datos(fecha,dependenciaId));
 [HttpGet,Permiso(AccionPermiso.Exportar)]public async Task<IActionResult>Exportar(DateOnly? fecha,int? dependenciaId)=>await Excel(await Datos(fecha,dependenciaId),"Cuadro-turnos");
}
