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
public class PrestamosController(SigavSeguridadContext db,NavegacionService nav,TalentoHumanoService th,GestionLaboralService gestion,SigavNominaContext nomina,ILogger<PrestamosController> logger):ThController(db,nav,th,logger)
{
 [HttpGet]public async Task<IActionResult> Index(int? empleadoId){await Opciones();ViewBag.EmpleadoId=empleadoId;return View(await Db.ThPrestamos.AsNoTracking().Include(p=>p.Empleado).Include(p=>p.Abonos).Where(p=>empleadoId==null||p.EmpleadoId==empleadoId).OrderByDescending(p=>p.Fecha).Take(500).ToListAsync());}
 [HttpGet,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Registrar(int? empleadoId){var id=await ColaboradorInicial(empleadoId);await Listas();return View(new ThPrestamo{EmpleadoId=id,InicioDescuento=RelojTh.Hoy,Cuotas=1});}
 [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Registrar([Bind("EmpleadoId,Tipo,Entidad,Referencia,MontoTotal,Cuotas,ValorCuota,InicioDescuento,Frecuencia,ConceptoId,Observaciones")]ThPrestamo x){if(ModelState.IsValid)try{await gestion.GuardarPrestamo(x);TempData["Mensaje"]="Obligación registrada y pendiente de aprobación.";return RedirectToAction(nameof(Index));}catch(Exception ex)when(Controlado(ex)){Error(ex);}await Listas();return View(x);}
 private async Task Listas(){await Opciones();ViewBag.Conceptos=(await nomina.Conceptos.AsNoTracking().Where(c=>c.Activo&&c.Naturaleza=="Deduccion"&&(c.Nombre.Contains("libranza")||c.Nombre.Contains("prestamo")||c.Nombre.Contains("préstamo"))).OrderBy(c=>c.Nombre).Select(c=>new{c.Id,c.Codigo,c.Nombre}).ToListAsync()).Select(c=>new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem(c.Codigo+" · "+c.Nombre,c.Id.ToString())).ToList();}
 [HttpGet]public async Task<IActionResult> Detalle(int id){var p=await Db.ThPrestamos.AsNoTracking().Include(p=>p.Empleado).Include(p=>p.Abonos).SingleOrDefaultAsync(p=>p.Id==id);if(p==null)return NotFound();ViewBag.Descuento=await PrestamosNomina.Consultar(Db,id);ViewBag.Cuotas=await PrestamosNomina.Cuotas(Db,id);return View(p);}
 [HttpPost,Permiso(AccionPermiso.Aprobar)]public Task<IActionResult> Aprobar(int id,string version)=>Ejecutar(()=>gestion.EstadoPrestamo(id,version,true),"Obligación aprobada. Su cuota se descuenta en la nómina desde la fecha acordada.");
 [HttpPost,Permiso(AccionPermiso.Anular)]public Task<IActionResult> Anular(int id,string version)=>Ejecutar(()=>gestion.EstadoPrestamo(id,version,false),"Obligación anulada.");
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Abonar(int id,[Bind("FechaPago,Valor,Referencia,Observacion")]ThAbonoPrestamo x)=>Ejecutar(async()=>{if(!ModelState.IsValid)throw new ReglaThException("Completa fecha, valor y referencia válidos.");await gestion.Abonar(id,x);},"Abono registrado.",nameof(Detalle),new{id});
 [HttpPost,Permiso(AccionPermiso.Anular)]public Task<IActionResult> AnularAbono(int id,string version)=>Ejecutar(()=>gestion.AnularAbono(id,version),"Abono anulado; el saldo se actualizó.");
 [HttpGet,Permiso(AccionPermiso.Imprimir)]public async Task<IActionResult> Reporte(int id)
 {
  var p=await Db.ThPrestamos.AsNoTracking().Include(p=>p.Empleado).Include(p=>p.Abonos).SingleOrDefaultAsync(p=>p.Id==id);if(p==null)return NotFound();
  var r=await Th.Reporte("Estado de préstamo o libranza",$"{p.Tipo} · {p.Entidad} · Referencia {p.Referencia}");
  r.Parrafos=[$"Colaborador: {p.Empleado.NombreCompleto}. Identificación: {p.Empleado.NumeroIdentificacion}. Estado: {p.Estado}.",$"Total acordado: {p.MontoTotal:N0} COP. Abonado: {p.Pagado:N0} COP. Saldo: {p.Saldo:N0} COP.",$"Cuotas acordadas: {p.Cuotas}. Valor habitual: {p.ValorCuota:N0} COP. Inicio: {p.InicioDescuento:dd/MM/yyyy}."];
  r.Columnas=["Fecha","Referencia","Valor COP","Estado"];r.Filas=p.Abonos.OrderBy(a=>a.FechaPago).Select(a=>new List<string>{a.FechaPago.ToString("dd/MM/yyyy"),a.Referencia,a.Valor.ToString("N0"),a.Anulado?"Anulado":"Registrado"}).ToList();return Imprimir(r);
 }
}
