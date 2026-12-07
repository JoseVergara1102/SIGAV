using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
namespace Sigav.Areas.Configuracion.Controllers;
[Area("Configuracion"),Modulo("cfg.avisos")]
public class AvisosController(SigavSeguridadContext db):Controller
{
    [HttpGet] public async Task<IActionResult> Index()=>View(await db.Avisos.AsNoTracking().OrderByDescending(x=>x.Fecha).ToListAsync());
    [HttpGet,Permiso(AccionPermiso.Crear)] public IActionResult Registrar()=>View("Editar",new AvisoInstitucional());
    [HttpGet,Permiso(AccionPermiso.Editar)] public async Task<IActionResult> Editar(int id){var x=await db.Avisos.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id);return x==null?NotFound():View(x);}
    [HttpPost,Permiso(AccionPermiso.Crear)] public Task<IActionResult> Registrar(AvisoInstitucional entrada)=>Guardar(entrada,false);
    [HttpPost,Permiso(AccionPermiso.Editar)] public Task<IActionResult> Editar(AvisoInstitucional entrada)=>Guardar(entrada,true);
    private async Task<IActionResult> Guardar(AvisoInstitucional e,bool editar)
    {
        if(!editar)e.Id=0;if(editar&&e.Version is not{Length:8})ModelState.AddModelError("","Recarga el aviso antes de editar.");if(!ModelState.IsValid)return View("Editar",e);
        var x=editar?await db.Avisos.SingleOrDefaultAsync(x=>x.Id==e.Id):new AvisoInstitucional{Fecha=DateTimeOffset.UtcNow};if(x==null)return NotFound();if(editar){if(!x.Version.SequenceEqual(e.Version))return Conflict("El aviso cambió. Recarga la página.");db.Entry(x).Property(p=>p.Version).OriginalValue=e.Version;}else db.Avisos.Add(x);
        x.Titulo=e.Titulo.Trim();x.Contenido=e.Contenido.Trim();x.Activo=e.Activo;
        try{await db.SaveChangesAsync();}catch(DbUpdateConcurrencyException){return Conflict("El aviso cambió. Recarga la página.");}TempData["Mensaje"]="Aviso guardado.";return RedirectToAction(nameof(Index));
    }
}
