using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
namespace Sigav.Areas.Configuracion.Controllers;
[Area("Configuracion"), Modulo("cfg.auditoria")]
public class AuditoriaController(SigavSeguridadContext db) : Controller
{
    [HttpGet, Permiso(AccionPermiso.Consultar)]
    public async Task<IActionResult> Index(int pagina=1,string? usuario=null)
    {
        pagina=Math.Clamp(pagina,1,100000);
        var query=db.Auditoria.AsNoTracking().AsQueryable();
        if(!string.IsNullOrWhiteSpace(usuario)) query=query.Where(a=>a.Usuario.Contains(usuario));
        ViewBag.Pagina=pagina;ViewBag.Usuario=usuario;ViewBag.Total=await query.CountAsync();
        return View(await query.OrderByDescending(a=>a.Id).Skip((pagina-1)*15).Take(15).ToListAsync());
    }
}
