using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sigav.Data;
using Sigav.Security;
using Sigav.Models.Navegacion;
using Sigav.Services;
using Sigav.Services.ActivoFijo;
using Sigav.Services.TalentoHumano;
namespace Sigav.Areas.ActivoFijo.Controllers;
[Authorize(Roles="Administrador"),Modulo("af.sistemas.catalogos")]
public class AdministracionController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,AdministracionActivoService admin,ILogger<AdministracionController> log):AfController(db,nav,af,r,log)
{
 [HttpGet]public async Task<IActionResult> Index(string tipo="AfEquipo",string? q=null,int pagina=1){ViewBag.Tipos=admin.Disponibles;return View(await admin.Lista(tipo,q,pagina));}
 [HttpGet]public async Task<IActionResult> Editar(string tipo,string id)=>View(await admin.Ficha(tipo,id));
 [HttpPost,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Editar(string tipo,string id,string huella,Dictionary<string,string> valores){try{await admin.Guardar(tipo,id,huella,valores);TempData["Mensaje"]="Registro actualizado.";return RedirectToAction(nameof(Index),new{tipo});}catch(Exception ex)when(Controlado(ex)){Error(ex);Db.ChangeTracker.Clear();return View(await admin.Ficha(tipo,id));}}
 [HttpGet,Elimina]public async Task<IActionResult> Eliminar(string tipo,string id)=>View(await admin.Ficha(tipo,id,true));
 [HttpPost,ActionName("Eliminar"),Permiso(AccionPermiso.Eliminar)]public Task<IActionResult> Confirmar(string tipo,string id,string huella,string confirmacion)=>Ejecutar(()=>admin.Eliminar(tipo,id,huella,confirmacion),"Registro eliminado. Se conserva la auditoría administrativa.",nameof(Index),new{tipo});
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Estado(string tipo,string id,string huella,bool desactivar)=>Ejecutar(()=>admin.EstadoRegistro(tipo,id,huella,desactivar),"Estado actualizado.",nameof(Editar),new{tipo,id});
}
[Modulo("af.mantenimiento.catalogos")]
public class AdministracionMantenimientoController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,AdministracionActivoService admin,ILogger<AdministracionController> log):AdministracionController(db,nav,af,r,admin,log){}
[Modulo("af.biomedica.catalogos")]
public class AdministracionBiomedicaController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,AdministracionActivoService admin,ILogger<AdministracionController> log):AdministracionController(db,nav,af,r,admin,log){}
