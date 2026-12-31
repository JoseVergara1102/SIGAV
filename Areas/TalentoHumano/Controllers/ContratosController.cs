using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services;
using Sigav.Services.TalentoHumano;
namespace Sigav.Areas.TalentoHumano.Controllers;
[Modulo("th.contratos")]
public class ContratosController(SigavSeguridadContext db,NavegacionService nav,TalentoHumanoService th,ILogger<ContratosController> logger):ThController(db,nav,th,logger)
{
 private IQueryable<ThContrato> Consulta(int? empleadoId,EstadoContrato? estado=null){var consulta=Db.ThContratos.AsNoTracking().Include(c=>c.Empleado).AsQueryable();if(empleadoId.HasValue)consulta=consulta.Where(c=>c.EmpleadoId==empleadoId);if(estado.HasValue)consulta=consulta.Where(c=>c.Estado==estado);return consulta;}
 [HttpGet]public async Task<IActionResult> Detalle(int id){var c=await Db.ThContratos.AsNoTracking().Include(c=>c.Empleado).ThenInclude(e=>e.Cargo).SingleOrDefaultAsync(c=>c.Id==id);if(c==null)return NotFound();await HttpContext.RequestServices.GetRequiredService<NotificacionesService>().MarcarRegistroTalento("th.contratos",id);return View(c);}
 [HttpGet]public async Task<IActionResult>Index(int? empleadoId,EstadoContrato? estado,int pagina=1,string? q=null){pagina=Math.Clamp(pagina,1,100000);if(await Nav.NominaEnContratosAsync())return await ListaNomina(empleadoId,q,pagina);if(estado.HasValue&&!Enum.IsDefined(estado.Value))estado=null;var consulta=Consulta(empleadoId,estado);var total=await consulta.CountAsync();pagina=Math.Min(pagina,Math.Max(1,(total+14)/15));ViewBag.Total=total;ViewBag.Pagina=pagina;ViewBag.EmpleadoId=empleadoId;ViewBag.Estado=estado;await Opciones();return View(await consulta.OrderByDescending(c=>c.Inicio).ThenByDescending(c=>c.Id).Skip((pagina-1)*15).Take(15).ToListAsync());}
 /// <summary>Parámetro general «Maneja Nómina en contratos» en S: la lista de contratos de Nómina, con sus mismas acciones y permisos.</summary>
 private async Task<IActionResult>ListaNomina(int? empleadoId,string? q,int pagina)
 {
  q=q?.Trim();if(q?.Length>150)return BadRequest();
  if(empleadoId is{ } id&&string.IsNullOrEmpty(q)){q=await Db.ThEmpleados.Where(e=>e.Id==id).Select(e=>e.NumeroIdentificacion).SingleOrDefaultAsync();if(q==null)return NotFound();}
  // Los enlaces guardados de la vista de Talento Humano traen sus propios estados.
  var estado=Request.Query["estado"].ToString().ToLowerInvariant() switch{"activo"=>"activo","inactivo" or "finalizado" or "anulado"=>"inactivo",_=>""};
  var contratos=ActivatorUtilities.CreateInstance<Sigav.Areas.Nomina.Controllers.ContratosController>(HttpContext.RequestServices);
  ModelState.Clear();ViewData["EstiloNomina"]=true;return View("~/Areas/Nomina/Views/Shared/Lista.cshtml",await contratos.ListaParaTalento(q,estado,pagina));
 }
 [HttpGet,Permiso(AccionPermiso.Crear)]public async Task<IActionResult>Registrar(int? empleadoId)=>await RegistrarCompartido(empleadoId);
 [HttpGet,Permiso(AccionPermiso.Editar)]public async Task<IActionResult>Editar(int id){var c=await Db.ThContratos.AsNoTracking().SingleOrDefaultAsync(c=>c.Id==id);if(c==null)return NotFound();await HttpContext.RequestServices.GetRequiredService<NotificacionesService>().MarcarRegistroTalento("th.contratos",id);await Opciones();return View(c);}
 [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult>Registrar([Bind("EmpleadoId,Tipo,Inicio,Fin,Objeto")]ThContrato x)=>RegistrarCompartido(x.EmpleadoId);
 private async Task<IActionResult>RegistrarCompartido(int? empleadoId)
 {
  if(await Nav.PuedeAsync("nom.contratos",AccionPermiso.Crear))return RedirectToAction("Registrar","Contratos",new{area="Nomina",empleadoId});
  TempData["Error"]="La creación del contrato completo corresponde al responsable de Nómina.";return RedirectToAction(nameof(Index));
 }
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult>Editar([Bind("Id,Version,EmpleadoId,Tipo,Inicio,Fin,Objeto")]ThContrato x)=>Guardar(x,true);
 private async Task<IActionResult>Guardar(ThContrato x,bool editar){if(!editar)x.Id=0;ModelState.Remove(nameof(ThContrato.Numero));if(ModelState.IsValid)try{await Th.GuardarContrato(x,editar);TempData["Mensaje"]="Contrato guardado correctamente.";return RedirectToAction(nameof(Index));}catch(Exception ex)when(Controlado(ex)){Error(ex);}await Opciones();return View("Editar",x);}
 [HttpPost,Permiso(AccionPermiso.Anular)]public Task<IActionResult>Anular(int id,string version)=>Ejecutar(async()=>{var c=await Db.ThContratos.SingleOrDefaultAsync(c=>c.Id==id)??throw new ReglaThException("Contrato no encontrado.");Th.Version(c,version);c.Estado=EstadoContrato.Anulado;await Db.SaveChangesAsync();},"Contrato anulado.");
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult>Finalizar(int id,string version)=>Ejecutar(async()=>{var c=await Db.ThContratos.SingleOrDefaultAsync(c=>c.Id==id)??throw new ReglaThException("Contrato no encontrado.");Th.Version(c,version);if(c.Estado!=EstadoContrato.Activo)throw new ReglaThException("El contrato no está activo.");c.Estado=EstadoContrato.Finalizado;await Db.SaveChangesAsync();},"Contrato finalizado.");
 private async Task<ReporteInstitucional>Datos(int? empleadoId,EstadoContrato? estado){var r=await Th.Reporte("Contratos laborales");r.Columnas=["Contrato","Colaborador","Tipo","Inicio","Fin","Estado"];r.Filas=(await Consulta(empleadoId,estado).OrderBy(c=>c.Empleado.Nombres).Take(10001).ToListAsync()).Select(c=>new List<string>{c.Numero,c.Empleado.NombreCompleto,c.Tipo.Texto(),c.Inicio.ToString("yyyy-MM-dd"),c.Fin?.ToString("yyyy-MM-dd")??"Sin fecha final",c.Estado.ToString()}).ToList();return r;}
 [HttpGet,Permiso(AccionPermiso.Imprimir)]public async Task<IActionResult>Reporte(int? empleadoId,EstadoContrato? estado)=>Imprimir(await Datos(empleadoId,estado));
 [HttpGet,Permiso(AccionPermiso.Exportar)]public async Task<IActionResult>Exportar(int? empleadoId,EstadoContrato? estado)=>await Excel(await Datos(empleadoId,estado),"Contratos");
}

