using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services;
using Sigav.Services.TalentoHumano;
namespace Sigav.Areas.TalentoHumano.Controllers;
[Modulo("th.prestamos")]
public class PrestamosController(SigavSeguridadContext db,NavegacionService nav,TalentoHumanoService th,GestionLaboralService gestion,ILogger<PrestamosController> logger):ThController(db,nav,th,logger)
{
 [HttpGet]public async Task<IActionResult> Index(int? empleadoId){await Opciones();ViewBag.EmpleadoId=empleadoId;return View(await Db.ThPrestamos.AsNoTracking().Include(p=>p.Empleado).Include(p=>p.Abonos).Where(p=>empleadoId==null||p.EmpleadoId==empleadoId).OrderByDescending(p=>p.Fecha).Take(500).ToListAsync());}
 [HttpGet,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Registrar(int? empleadoId){var id=await ColaboradorInicial(empleadoId);await Opciones();return View(new ThPrestamo{EmpleadoId=id,InicioDescuento=RelojTh.Hoy,Cuotas=1});}
 [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Registrar([Bind("EmpleadoId,Tipo,Entidad,Referencia,MontoTotal,Cuotas,ValorCuota,InicioDescuento,Observaciones")]ThPrestamo x){if(ModelState.IsValid)try{await gestion.GuardarPrestamo(x);TempData["Mensaje"]="Obligación registrada y pendiente de aprobación.";return RedirectToAction(nameof(Index));}catch(Exception ex)when(Controlado(ex)){Error(ex);}await Opciones();return View(x);}
 [HttpGet]public async Task<IActionResult> Detalle(int id){var p=await Db.ThPrestamos.AsNoTracking().Include(p=>p.Empleado).Include(p=>p.Abonos).SingleOrDefaultAsync(p=>p.Id==id);if(p==null)return NotFound();return View(p);}
 [HttpPost,Permiso(AccionPermiso.Aprobar)]public Task<IActionResult> Aprobar(int id,string version)=>Ejecutar(()=>gestion.EstadoPrestamo(id,version,true),"Obligación aprobada.");
 [HttpPost,Permiso(AccionPermiso.Anular)]public Task<IActionResult> Anular(int id,string version)=>Ejecutar(()=>gestion.EstadoPrestamo(id,version,false),"Obligación anulada.");
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Abonar(int id,[Bind("FechaPago,Valor,Referencia,Observacion")]ThAbonoPrestamo x)=>Ejecutar(async()=>{if(!ModelState.IsValid)throw new ReglaThException("Completa fecha, valor y referencia válidos.");await gestion.Abonar(id,x);},"Abono registrado.",nameof(Detalle),new{id});
 [HttpPost,Permiso(AccionPermiso.Anular)]public Task<IActionResult> AnularAbono(int id,string version)=>Ejecutar(async()=>{var a=await Db.ThAbonosPrestamo.SingleOrDefaultAsync(a=>a.Id==id&&!a.Anulado)??throw new ReglaThException("Abono no encontrado.");Th.Version(a,version);a.Anulado=true;await Db.SaveChangesAsync();},"Abono anulado; el saldo se actualizó.");
 [HttpGet,Permiso(AccionPermiso.Imprimir)]public async Task<IActionResult> Reporte(int id)
 {
  var p=await Db.ThPrestamos.AsNoTracking().Include(p=>p.Empleado).Include(p=>p.Abonos).SingleOrDefaultAsync(p=>p.Id==id);if(p==null)return NotFound();
  var r=await Th.Reporte("Estado de préstamo o libranza",$"{p.Tipo} · {p.Entidad} · Referencia {p.Referencia}");
  r.Parrafos=[$"Colaborador: {p.Empleado.NombreCompleto}. Identificación: {p.Empleado.NumeroIdentificacion}. Estado: {p.Estado}.",$"Total acordado: {p.MontoTotal:N2} COP. Abonado: {p.Pagado:N2} COP. Saldo: {p.Saldo:N2} COP.",$"Cuotas acordadas: {p.Cuotas}. Valor habitual: {p.ValorCuota:N2} COP. Inicio: {p.InicioDescuento:dd/MM/yyyy}."];
  r.Columnas=["Fecha","Referencia","Valor COP","Estado"];r.Filas=p.Abonos.OrderBy(a=>a.FechaPago).Select(a=>new List<string>{a.FechaPago.ToString("dd/MM/yyyy"),a.Referencia,a.Valor.ToString("N2"),a.Anulado?"Anulado":"Registrado"}).ToList();return Imprimir(r);
 }
}
