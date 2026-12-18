using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.Calidad.Models;
using Sigav.Data;
using Sigav.Security;
using Sigav.Services.Calidad;
namespace Sigav.Areas.Calidad.Controllers;
[Area("Calidad"),Modulo("cal.integracion"),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public class IntegracionController(IntegracionCalidadService integracion):Controller
{
 [HttpGet]public async Task<IActionResult> Index()=>View(await integracion.Control());
}
[Area("Calidad"),Modulo("cal.agenda"),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public class AgendaController(SigavSeguridadContext db,ConsultaCalidad consulta):Controller
{
 [HttpGet]public async Task<IActionResult> Index(string? responsable,string? tipo,bool vencidos=false,int pagina=1)
 {
  if(!ModelState.IsValid||responsable?.Length>120||tipo!=null&&!CatalogoCalidad.Modulos.ContainsKey(tipo))return BadRequest("Revisa los filtros de la agenda.");
  var registros=await consulta.Autorizados();var hoy=RelojCalidad.Hoy;
  var q=db.CalCompromisos.AsNoTracking().Include(c=>c.Registro).Where(c=>!c.Completado&&c.Registro.Estado!="Cerrado"&&c.Registro.Estado!="Anulado"&&registros.Any(r=>r.Id==c.RegistroId));
  if(!string.IsNullOrWhiteSpace(responsable))q=q.Where(c=>c.Responsable.Contains(responsable));if(tipo!=null)q=q.Where(c=>c.Registro.Tipo==tipo);if(vencidos)q=q.Where(c=>c.Vencimiento<hoy);
  var total=await q.CountAsync();pagina=Math.Clamp(pagina,1,Math.Max(1,(total+14)/15));
  return View(new CalAgenda(await q.OrderBy(c=>c.Vencimiento).ThenBy(c=>c.Id).Skip((pagina-1)*15).Take(15).ToListAsync(),total,pagina,responsable,tipo,vencidos));
 }
}
