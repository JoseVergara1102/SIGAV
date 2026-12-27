using Microsoft.AspNetCore.Mvc;
using Sigav.Security;
using Sigav.Services.Calidad;
using Sigav.Areas.Calidad.Models;
using Microsoft.EntityFrameworkCore;
namespace Sigav.Areas.Calidad.Controllers;
[Area("Calidad"), Modulo("cal.dashboard")]
public class PanelController(ConsultaCalidad consulta,Sigav.Data.SigavSeguridadContext db) : Controller
{
    [HttpGet] public async Task<IActionResult> Index()
    {
        ViewBag.TicketsArea=await HttpContext.RequestServices.GetRequiredService<Sigav.Services.Tickets.TicketsService>().PendientesArea("CAL");
        var q=await consulta.Autorizados(); var hoy=RelojCalidad.Hoy;
        var config=await db.CalConfiguraciones.AsNoTracking().SingleAsync();var limite=hoy.AddDays(config.DiasAlerta+1);
        var abiertos=q.Where(x=>x.Estado!="Cerrado"&&x.Estado!="Anulado");
        var resumen=await q.GroupBy(x=>x.Tipo).Select(g=>new CalResumen(g.Key,g.Count(),g.Count(x=>x.Estado!="Cerrado"&&x.Estado!="Anulado"),g.Count(x=>x.Estado!="Cerrado"&&x.Estado!="Anulado"&&x.Vencimiento<hoy))).ToListAsync();
        var compromisos=await db.CalCompromisos.CountAsync(x=>!x.Completado&&x.Vencimiento<hoy&&q.Any(r=>r.Id==x.RegistroId&&r.Estado!="Cerrado"&&r.Estado!="Anulado"));
        return View(new CalPanel(await q.CountAsync(),await abiertos.CountAsync(),await abiertos.CountAsync(x=>x.Vencimiento<hoy),await abiertos.CountAsync(x=>x.Prioridad=="Crítica"),await abiertos.Where(x=>x.Vencimiento<limite).OrderBy(x=>x.Vencimiento).Take(12).ToListAsync(),config.DiasAlerta,resumen,compromisos));
    }
}

