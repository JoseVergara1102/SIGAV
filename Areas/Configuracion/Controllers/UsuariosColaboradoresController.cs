using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.Configuracion.Models;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services.TalentoHumano;
namespace Sigav.Areas.Configuracion.Controllers;
/// <summary>Creación individual y masiva de cuentas a partir de las fichas de los colaboradores.</summary>
[Area("Configuracion"),Modulo("cfg.usuarios")]
public class UsuariosColaboradoresController(SigavSeguridadContext db,GeneracionUsuariosService cuentas):Controller
{
 [HttpGet,Permiso(AccionPermiso.Crear)]
 public async Task<IActionResult> Index(string? q,string estado="activos")
 {
  q=q?.Trim();if(q?.Length>150)return BadRequest();if(estado is not("activos" or "inactivos" or "todos"))estado="activos";
  var todos=await cuentas.Pendientes();var parametros=await db.ParametrosSistema.AsNoTracking().SingleAsync();
  bool Coincide(ColaboradorSinCuenta f)=>string.IsNullOrEmpty(q)||q.Split(' ',StringSplitOptions.RemoveEmptyEntries).All(p=>new[]{f.Nombre,f.Documento,f.Cargo,f.Usuario,f.CuentaExistente}.Any(t=>t!=null&&System.Globalization.CultureInfo.InvariantCulture.CompareInfo.IndexOf(t,p,System.Globalization.CompareOptions.IgnoreCase|System.Globalization.CompareOptions.IgnoreNonSpace)>=0));
  var roles=await db.Roles.AsNoTracking().Where(r=>r.estado&&r.nombre!="Administrador").OrderBy(r=>r.nombre).Select(r=>new{r.idRol,r.nombre}).ToListAsync();
  return View(new CuentasColaboradoresVista{Q=q,Estado=estado,Activos=todos.Count(f=>f.Activo),Inactivos=todos.Count(f=>!f.Activo),Filas=todos.Where(f=>(estado=="todos"||f.Activo==(estado=="activos"))&&Coincide(f)).ToList(),
   Roles=roles.Select(r=>(r.idRol,r.nombre)).ToList(),RolId=roles.FirstOrDefault(r=>r.nombre=="Usuario")?.idRol??0,Masivo=parametros.GenerarUsuariosMasivo});
 }
 [HttpPost,Permiso(AccionPermiso.Crear)]
 public async Task<IActionResult> Crear(List<CuentaNueva> cuentasNuevas)
 {
  try{return Json(new{filas=await cuentas.Crear(cuentasNuevas??[])});}
  catch(ReglaThException ex){return BadRequest(new{mensaje=ex.Message});}
 }
 /// <summary>Listado para entregar los accesos: cuentas que aún no han cambiado su contraseña inicial.</summary>
 [HttpGet,Permiso(AccionPermiso.Consultar)]
 public async Task<IActionResult> Excel([FromServices]TalentoHumanoService reportero,[FromServices]ExcelThService excel)
 {
  var filas=await db.ThEmpleados.AsNoTracking().Where(e=>e.Usuario!=null&&e.Usuario.DebeCambiarClave&&e.Usuario.estado).OrderBy(e=>e.Usuario!.nombre).Select(e=>new{e.Usuario!.nombre,e.NumeroIdentificacion,Cargo=e.Cargo!.Nombre,e.Usuario.usuario,Rol=e.Usuario.Rol.nombre}).ToListAsync();
  var r=await reportero.Reporte("Usuarios pendientes de primer ingreso");r.Columnas=["Colaborador","Identificación","Cargo","Usuario","Rol"];r.Filas=filas.Select(f=>new List<string>{f.nombre??"",f.NumeroIdentificacion,f.Cargo??"",f.usuario,f.Rol}).ToList();
  return File(await excel.Crear(r),"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet","Usuarios-primer-ingreso.xlsx");
 }
}
