using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Data;
using Sigav.Security;
using Sigav.Models.Navegacion;
using Sigav.Services;
using Sigav.Services.ActivoFijo;
using Sigav.Services.TalentoHumano;
namespace Sigav.Areas.ActivoFijo.Controllers;
[Modulo("af.sistemas.salidas")]
public class SalidasController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,ILogger<SalidasController> log):AfController(db,nav,af,r,log)
{
 [HttpGet]public async Task<IActionResult> Index(EstadoSalidaAf? estado,int? equipoId,int pagina=1)
 {
  pagina=Math.Clamp(pagina,1,100000);var q=Db.AfSalidas.AsNoTracking().Include(s=>s.Equipo).Include(s=>s.Proveedor).Where(s=>(estado==null||s.Estado==estado)&&(equipoId==null||s.EquipoId==equipoId));ViewBag.Total=await q.CountAsync();ViewBag.Pagina=pagina;ViewBag.Estado=estado;ViewBag.EquipoId=equipoId;return View(await q.OrderByDescending(s=>s.Id).Skip((pagina-1)*15).Take(15).ToListAsync());
 }
 private async Task OpcionesSalida(int equipoId){await Opciones();ViewBag.Equipo=equipoId>0?await Af.Equipo(equipoId):null;ViewBag.Ordenes=await Db.AfMantenimientos.AsNoTracking().Where(o=>o.EquipoId==equipoId&&o.Estado==EstadoMantenimientoAf.EnCurso&&o.ProveedorId!=null).ToListAsync();}
 [HttpGet,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Registrar(int equipoId=0){await OpcionesSalida(equipoId);return View(new SalidaEntradaAf{EquipoId=equipoId,VersionEquipo=ViewBag.Equipo is AfEquipo e?Convert.ToBase64String(e.Version):"",FechaSalida=ActivoFijoService.Hoy,RetornoPrevisto=ActivoFijoService.Hoy.AddDays(7)});}
 [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Registrar(SalidaEntradaAf x){if(ModelState.IsValid)try{var id=await Af.SalidaExterna(x);return RedirectToAction(nameof(Detalle),new{id});}catch(Exception ex)when(Controlado(ex)){Error(ex);}await OpcionesSalida(x.EquipoId);return View(x);}
 [HttpGet]public async Task<IActionResult> Detalle(int id){var s=await Db.AfSalidas.AsNoTracking().Include(s=>s.Equipo).Include(s=>s.Proveedor).Include(s=>s.Usuario).Include(s=>s.UsuarioRetorno).SingleOrDefaultAsync(s=>s.Id==id);return s==null?NotFound():View(s);}
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Recibir(int id,string version,DateOnly fecha,string recibidoPor,string condiciones)=>Ejecutar(()=>Af.RecibirSalida(id,version,fecha,recibidoPor,condiciones),"Retorno registrado. Verifica técnicamente el equipo antes de liberarlo.",nameof(Detalle),new{id});
 [HttpGet,Permiso(AccionPermiso.Imprimir)]public async Task<IActionResult> Acta(int id){var s=await Db.AfSalidas.AsNoTracking().Include(s=>s.Equipo).Include(s=>s.Proveedor).SingleOrDefaultAsync(s=>s.Id==id);if(s==null)return NotFound();var reporte=await Reporte("Acta de salida y retorno de equipo",s.Codigo);reporte.Parrafos=[$"Equipo: {s.Equipo.Codigo} · {s.Equipo.Nombre}. Serie: {s.Equipo.Serie??"Sin serie"}.",$"Proveedor: {s.Proveedor.Nombre}. NIT: {s.Proveedor.Nit}. Destino: {s.Destino}.",$"Salida: {s.FechaSalida:dd/MM/yyyy}. Retorno previsto: {s.RetornoPrevisto:dd/MM/yyyy}. Estado: {s.Estado}.","Motivo: "+s.Motivo,"Condiciones de salida: "+s.CondicionesSalida,"Accesorios: "+s.Accesorios,$"Entrega: {s.EntregadoPor}. Recibe proveedor: {s.RecibidoPorProveedor}."];if(s.FechaRetorno!=null)reporte.Parrafos.Add($"Retorno: {s.FechaRetorno:dd/MM/yyyy}. Recibe clínica: {s.RecibidoPorClinica}. Condiciones: {s.CondicionesRetorno}.");reporte.Parrafos.Add("Firma entrega: ____________________    Firma recibe: ____________________");return Imprimir(reporte);}
}
[Modulo("af.mantenimiento.salidas")]
public class SalidasMantenimientoController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,ILogger<SalidasController> log):SalidasController(db,nav,af,r,log){}
[Modulo("af.biomedica.salidas")]
public class SalidasBiomedicaController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,ILogger<SalidasController> log):SalidasController(db,nav,af,r,log){}
