using Microsoft.AspNetCore.Mvc;
using Sigav.Data;
using Sigav.Services;
using Sigav.Services.ActivoFijo;
using Sigav.Services.TalentoHumano;
using Sigav.Security;
using Sigav.Models.Navegacion;
namespace Sigav.Areas.ActivoFijo.Controllers;
[Modulo("af.sistemas.importacion")]
public class ImportacionesController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,ImportacionActivoService importador,ILogger<ImportacionesController> log):AfController(db,nav,af,r,log)
{
 [HttpGet]public IActionResult Index()=>View();
 [HttpGet,Permiso(AccionPermiso.Exportar)]public async Task<IActionResult> Plantilla()=>File(await importador.Plantilla(),"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet","Plantilla-Equipos-"+Af.EspecialidadNombre+".xlsx");
 [HttpGet,Permiso(AccionPermiso.Exportar)]public async Task<IActionResult> Referencias()=>File(await importador.Referencias(),"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet","Referencias-"+Af.EspecialidadNombre+".xlsx");
 [HttpPost,Permiso(AccionPermiso.Crear),RequestSizeLimit(6*1024*1024)]public async Task<IActionResult> Previa(IFormFile? archivo){try{if(archivo==null)throw new ReglaThException("Selecciona la plantilla diligenciada.");var x=await importador.Previsualizar(archivo);return RedirectToAction(nameof(Previa),new{id=x.Lote.Id});}catch(Exception ex)when(Controlado(ex)){Error(ex);return View("Index");}}
 [HttpGet]public async Task<IActionResult> Previa(Guid id)=>View(await importador.Obtener(id));
 [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Confirmar(Guid id)=>Ejecutar(()=>importador.Confirmar(id),"Carga completa: equipos creados con sus códigos y registros de alta.",nameof(Previa),new{id});
}
