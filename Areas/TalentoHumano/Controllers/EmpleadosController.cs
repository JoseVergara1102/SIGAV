using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services;
using Sigav.Services.TalentoHumano;
namespace Sigav.Areas.TalentoHumano.Controllers;
[Modulo("th.empleados")]
public class EmpleadosController(SigavSeguridadContext db,NavegacionService nav,TalentoHumanoService th,ImportacionColaboradoresService importador,ILogger<EmpleadosController> logger,GeneracionUsuariosService usuarios):ThController(db,nav,th,logger)
{
 [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult> GenerarUsuario(int id,string version)=>Ejecutar(async()=>{await usuarios.Verificar();if(string.IsNullOrWhiteSpace(version))throw new ReglaThException("Recarga la ficha antes de generar la cuenta.");var resultado=await usuarios.GenerarOVincular(id,version);if(resultado.Estado=="Conflicto")throw new ReglaThException(resultado.Mensaje);TempData["ResultadoCuenta"]=resultado.Mensaje;},"Generación de cuenta procesada.");
 [HttpGet,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> GenerarUsuarios()
 {
  try{await usuarios.Verificar(true);}catch(ReglaThException ex){TempData["Error"]=ex.Message;return RedirectToAction(nameof(Index));}
  ViewBag.TotalPendientes=await Db.ThEmpleados.CountAsync(e=>e.UsuarioId==null);ViewBag.Inactivos=await Db.ThEmpleados.CountAsync(e=>e.UsuarioId==null&&!e.Activo);ViewBag.Hasta=await Db.ThEmpleados.Select(e=>(int?)e.Id).MaxAsync()??0;return View();
 }
 [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> GenerarLoteUsuarios(int ultimo,int hasta)
 {
  try{var filas=await usuarios.Lote(ultimo,hasta);var siguiente=filas.LastOrDefault()?.ColaboradorId??hasta;var mas=await Db.ThEmpleados.AnyAsync(e=>e.UsuarioId==null&&e.Id>siguiente&&e.Id<=hasta);return Json(new{filas,ultimo=siguiente,hayMas=mas});}
  catch(ReglaThException ex){return BadRequest(new{mensaje=ex.Message});}
 }
 private IQueryable<ThEmpleado> Consulta(string? q,int? cargoId=null,bool? cuentaVinculada=null){var consulta=Db.ThEmpleados.AsNoTracking().Include(e=>e.Cargo).Include(e=>e.TipoIdentificacion).Include(e=>e.Usuario).Include(e=>e.Dependencia).ThenInclude(d=>d!.Sede).AsQueryable();if(!string.IsNullOrWhiteSpace(q))consulta=consulta.Where(e=>e.Nombres.Contains(q)||e.Apellidos.Contains(q)||e.NumeroIdentificacion.Contains(q));if(cargoId.HasValue)consulta=consulta.Where(e=>e.CargoId==cargoId);if(cuentaVinculada.HasValue)consulta=consulta.Where(e=>cuentaVinculada.Value?e.UsuarioId!=null:e.UsuarioId==null);return consulta;}
 [HttpGet]public async Task<IActionResult>Index(string? q,int? cargoId,bool? cuentaVinculada,int pagina=1){pagina=Math.Clamp(pagina,1,100000);var consulta=Consulta(q,cargoId,cuentaVinculada);var total=await consulta.CountAsync();pagina=Math.Min(pagina,Math.Max(1,(total+14)/15));ViewBag.Total=total;ViewBag.Pagina=pagina;ViewBag.Q=q;ViewBag.CargoId=cargoId;ViewBag.CuentaVinculada=cuentaVinculada;ViewBag.CargosFiltro=new SelectList(await Db.ThCargos.AsNoTracking().OrderBy(c=>c.Nombre).Select(c=>new{c.Id,c.Nombre}).ToListAsync(),"Id","Nombre",cargoId);var filas=await consulta.OrderBy(e=>e.Nombres).ThenBy(e=>e.Apellidos).Skip((pagina-1)*15).Take(15).ToListAsync();ViewBag.CuentasExistentes=await usuarios.CuentasPorVincular(filas);return View(filas);}
 private IQueryable<Sigav.Models.Usuario> Cuentas(int tipoIdentificacionId,string? numeroIdentificacion,int empleadoId)=>Db.Usuarios.AsNoTracking().Where(u=>u.estado&&u.Rol.estado&&u.idTipoIdentificacion==tipoIdentificacionId&&u.numeroIdentificacion==(numeroIdentificacion??"").Trim()&&!Db.ThEmpleados.Any(e=>e.UsuarioId==u.idCliente&&e.Id!=empleadoId));
 [HttpGet,ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
 public async Task<IActionResult> CuentaPortal(int tipoIdentificacionId,string? numeroIdentificacion,int empleadoId=0)
 {
  if(!await Nav.PuedeAsync("th.empleados",empleadoId==0?AccionPermiso.Crear:AccionPermiso.Editar))return Forbid();
  if(tipoIdentificacionId<=0||string.IsNullOrWhiteSpace(numeroIdentificacion)||numeroIdentificacion.Trim().Length>30)return Json(Array.Empty<object>());
  return Json(await Cuentas(tipoIdentificacionId,numeroIdentificacion,empleadoId).OrderBy(u=>u.usuario).Select(u=>new{id=u.idCliente,nombre=u.usuario}).ToListAsync());
 }
 private async Task Combos(ThEmpleado? empleado=null){ViewBag.Usuarios=new SelectList(await Cuentas(empleado?.TipoIdentificacionId??0,empleado?.NumeroIdentificacion,empleado?.Id??0).OrderBy(u=>u.usuario).Select(u=>new{Id=u.idCliente,Nombre=u.usuario}).ToListAsync(),"Id","Nombre");ViewBag.Cargos=new SelectList(await Db.ThCargos.AsNoTracking().Where(c=>c.Activo).OrderBy(c=>c.Nombre).ToListAsync(),"Id","Nombre");ViewBag.Dependencias=new SelectList(await Db.Dependencias.AsNoTracking().Where(d=>d.Activa&&d.Sede.Activa).Select(d=>new{d.Id,Nombre=d.Sede.Nombre+" · "+d.Nombre}).ToListAsync(),"Id","Nombre");ViewBag.Tipos=new SelectList(await Db.TiposIdentificacion.AsNoTracking().Where(t=>t.estado).ToListAsync(),"idTipoIdentificacion","nombre");ViewBag.FirmaActual=FirmasUsuario.DataUrl(empleado?.FirmaImagen,empleado?.FirmaTipo);}
 [HttpGet,Permiso(AccionPermiso.Crear)]public async Task<IActionResult>Registrar(){await Combos();return View("Editar",new ThEmpleado{FechaIngreso=RelojTh.Hoy});}
 [HttpGet,Permiso(AccionPermiso.Editar)]public async Task<IActionResult>Editar(int id){var e=await Db.ThEmpleados.AsNoTracking().SingleOrDefaultAsync(e=>e.Id==id);if(e==null)return NotFound();await Combos(e);return View(e);}
 [HttpPost,Permiso(AccionPermiso.Crear),RequestSizeLimit(2*1024*1024)]public Task<IActionResult>Registrar([Bind("TipoIdentificacionId,NumeroIdentificacion,Nombres,Apellidos,FechaNacimiento,FechaIngreso,Email,Telefono,Direccion,CargoId,DependenciaId,UsuarioId,Activo")]ThEmpleado x,IFormFile? firma,string? continuar)=>Guardar(x,false,firma,continuar);
 [HttpPost,Permiso(AccionPermiso.Editar),RequestSizeLimit(2*1024*1024)]public Task<IActionResult>Editar([Bind("Id,Version,TipoIdentificacionId,Nombres,Apellidos,FechaNacimiento,FechaIngreso,Email,Telefono,Direccion,CargoId,DependenciaId,UsuarioId,Activo")]ThEmpleado x,IFormFile? firma,string? continuar)=>Guardar(x,true,firma,continuar);
 private async Task<IActionResult>Guardar(ThEmpleado x,bool editar,IFormFile? archivoFirma,string? continuar)
 {
  if(!editar)x.Id=0;
  // La identificación no se modifica al editar: se descarta lo que llegue y se conserva la registrada.
  else ModelState.Remove(nameof(ThEmpleado.NumeroIdentificacion));
  if(ModelState.IsValid)try{
   var firma=await FirmasUsuario.Leer(archivoFirma);await Th.GuardarEmpleado(x,editar,firma);TempData["Mensaje"]="Colaborador guardado correctamente.";
   if(continuar=="contrato"&&x.Activo&&await Nav.PuedeAsync("th.contratos",AccionPermiso.Crear))return RedirectToAction("Registrar","Contratos",new{empleadoId=x.Id});
   if(continuar=="documentos"&&x.Activo&&await Nav.PuedeAsync("th.documentos",AccionPermiso.Crear))return RedirectToAction("Cargar","Documentos",new{empleadoId=x.Id});
   if(continuar=="ficha")return RedirectToAction("Index","Ficha",new{id=x.Id});
   return RedirectToAction(nameof(Index));
  }catch(Exception ex)when(Controlado(ex)){Error(ex);}
  var actual=x.Id>0?await Db.ThEmpleados.AsNoTracking().SingleOrDefaultAsync(e=>e.Id==x.Id):null;if(actual!=null)x.NumeroIdentificacion=actual.NumeroIdentificacion;await Combos(actual??x);return View("Editar",x);
 }
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult>Deshabilitar(int id,string version)=>Ejecutar(async()=>{var e=await Db.ThEmpleados.SingleOrDefaultAsync(e=>e.Id==id)??throw new ReglaThException("No se encontró el colaborador.");Th.Version(e,version);if(!e.Activo)throw new ReglaThException("El colaborador ya está deshabilitado.");e.Activo=false;await Db.SaveChangesAsync();},"Colaborador deshabilitado. La cuenta del portal se conserva.");
 private async Task<ReporteInstitucional> Datos(string? q,int? cargoId=null,bool? cuentaVinculada=null){var r=await Th.Reporte("Listado de colaboradores");r.Columnas=["Identificación","Nombres","Cargo","Dependencia","Ingreso","Estado"];r.Filas=(await Consulta(q,cargoId,cuentaVinculada).OrderBy(e=>e.Nombres).Take(10001).ToListAsync()).Select(e=>new List<string>{e.TipoIdentificacion.codigo+" "+e.NumeroIdentificacion,e.NombreCompleto,e.Cargo?.Nombre??"Pendiente de asignación",e.Dependencia?.Nombre??"",e.FechaIngreso?.ToString("yyyy-MM-dd")??"Sin registrar",e.Activo?"Activo":"Inactivo"}).ToList();return r;}
 [HttpGet,Permiso(AccionPermiso.Imprimir)]public async Task<IActionResult>Reporte(string? q,int? cargoId,bool? cuentaVinculada)=>Imprimir(await Datos(q,cargoId,cuentaVinculada));
 [HttpGet,Permiso(AccionPermiso.Exportar)]public async Task<IActionResult>Exportar(string? q,int? cargoId,bool? cuentaVinculada)=>await Excel(await Datos(q,cargoId,cuentaVinculada),"Colaboradores");
 [HttpGet,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Plantilla()=>File(await importador.Plantilla(),"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet","Plantilla-colaboradores.xlsx");
 [HttpGet,Permiso(AccionPermiso.Crear)]public IActionResult Importar()=>View();
 [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> ImportarNomina(bool incluirInactivos=false){try{var vista=await importador.PrevisualizarNomina(incluirInactivos);TempData["Mensaje"]=$"Se consultaron {vista.Consultados} personas; {vista.Omitidos} ya existen en SIGAV y se omitieron. La vista previa muestra solo los nuevos.";return RedirectToAction(nameof(PreviaImportacion),new{id=vista.Lote.Id});}catch(Exception ex)when(Controlado(ex)){Error(ex);return View("Importar");}}
 [HttpPost,Permiso(AccionPermiso.Crear),RequestSizeLimit(6*1024*1024)]public async Task<IActionResult> Importar(IFormFile? archivo)
 {
  try{if(archivo==null)throw new ReglaThException("Selecciona la plantilla de colaboradores completada.");var vista=await importador.Previsualizar(archivo);return RedirectToAction(nameof(PreviaImportacion),new{id=vista.Lote.Id});}
  catch(Exception ex)when(Controlado(ex)){Error(ex);return View();}
 }
 [HttpGet,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> PreviaImportacion(Guid id){try{return View(await importador.Obtener(id));}catch(ReglaThException){return NotFound();}}
 [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult> ConfirmarImportacion(Guid id,int[]? seleccion)=>Ejecutar(()=>importador.Confirmar(id,seleccion),"Carga procesada. Se incorporaron únicamente las filas seleccionadas que no existían en SIGAV; las fichas existentes se conservaron.");
}
