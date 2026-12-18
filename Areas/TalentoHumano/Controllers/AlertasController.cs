using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services;
using Sigav.Services.TalentoHumano;
namespace Sigav.Areas.TalentoHumano.Controllers;
[Modulo("th.alertas")]
public class AlertasController(SigavSeguridadContext db,NavegacionService nav,TalentoHumanoService th,ILogger<AlertasController> logger,NotificacionesService notificaciones):ThController(db,nav,th,logger)
{
 [HttpGet]public async Task<IActionResult>Index(){ViewBag.Configuracion=await Db.ThConfiguracion.AsNoTracking().FirstOrDefaultAsync()??new ThParametros();var leidas=await notificaciones.Leidas();ViewBag.Leidas=leidas;return View(await AlertasVisibles(leidas));}
 private async Task<List<AlertaTh>> AlertasVisibles(HashSet<string>? leidas=null)
 {
  leidas??=await notificaciones.Leidas();
  return (await notificaciones.AlertasTalento()).Where(a=>a.Dias>=0||!leidas.Contains(NotificacionesService.ClaveTalentoHumano(a))).ToList();
 }
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult>Configurar([Bind("DiasContratos,DiasCumpleanos")]ThParametros x)=>Ejecutar(async()=>{if(!ModelState.IsValid)throw new ReglaThException("Revisa los días de anticipación.");var p=await Db.ThConfiguracion.FirstOrDefaultAsync();if(p==null){p=new ThParametros();Db.ThConfiguracion.Add(p);}p.DiasContratos=x.DiasContratos;p.DiasCumpleanos=x.DiasCumpleanos;await Db.SaveChangesAsync();},"Configuración de alertas actualizada.");
 [HttpGet,Permiso(AccionPermiso.Imprimir)]public async Task<IActionResult>Reporte(){var r=await Datos();return Imprimir(r);}
 [HttpGet,Permiso(AccionPermiso.Exportar)]public async Task<IActionResult>Exportar()=>await Excel(await Datos(),"Alertas-talento-humano");
 private async Task<ReporteInstitucional>Datos(){var r=await Th.Reporte("Alertas de Talento Humano");r.Columnas=["Tipo","Concepto","Colaborador","Fecha","Días","Estado"];r.Filas=(await AlertasVisibles()).Select(a=>new List<string>{a.Tipo,a.Titulo,a.Detalle,a.Fecha.ToString("yyyy-MM-dd"),a.Dias.ToString(),a.Estado}).ToList();return r;}
}
