using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Security;
using Sigav.Services.Calidad;
using Sigav.Areas.Calidad.Models;
using Sigav.Models.Navegacion;
namespace Sigav.Areas.Calidad.Controllers;
[Area("Calidad"),Modulo("cal.reportes")]
public class ReportesController(ConsultaCalidad consulta):Controller
{
    [HttpGet] public async Task<IActionResult> Index(string? tipo,DateTime? desde,DateTime? hasta)
    {
        if(desde>hasta)return BadRequest("La fecha inicial no puede superar la fecha final.");
        var q=await Filtrar(tipo,desde,hasta);
        ViewBag.Tipo=tipo;ViewBag.Desde=desde;ViewBag.Hasta=hasta;
        return View(await q.GroupBy(x=>new{x.Tipo,x.Estado}).Select(g=>new ResumenCalidad(g.Key.Tipo,g.Key.Estado,g.Count())).ToListAsync());
    }
    [HttpGet,Permiso(AccionPermiso.Exportar)] public async Task<IActionResult> Exportar(string? tipo,DateTime? desde,DateTime? hasta)
    {
        var q=await Filtrar(tipo,desde,hasta);
        if(desde>hasta)return BadRequest("La fecha inicial no puede superar la fecha final.");
        Response.ContentType="text/csv; charset=utf-8";
        Response.Headers.ContentDisposition="attachment; filename=Calidad-"+RelojCalidad.Hoy.ToString("yyyyMMdd")+".csv";
        Response.Headers.CacheControl="no-store";
        await using var writer=new StreamWriter(Response.Body,new UTF8Encoding(true),65536,leaveOpen:true);
        await writer.WriteLineAsync("Submódulo;Código;Título;Proceso;Responsable;Estado;Prioridad;Fecha;Vencimiento;Resultado %;Meta %;Valoración de riesgo");
        await foreach(var r in q.OrderBy(x=>x.Tipo).ThenBy(x=>x.Codigo).AsAsyncEnumerable().WithCancellation(HttpContext.RequestAborted))
            await writer.WriteLineAsync(string.Join(";",new[]{CatalogoCalidad.Modulos[r.Tipo].Nombre,r.Codigo,r.Titulo,r.Proceso,r.Responsable,r.Estado,r.Prioridad,r.Fecha.ToString("yyyy-MM-dd"),r.Vencimiento?.ToString("yyyy-MM-dd")??"",r.Resultado?.ToString("0.####",System.Globalization.CultureInfo.InvariantCulture)??"",r.Meta?.ToString(System.Globalization.CultureInfo.InvariantCulture)??"",r.NivelRiesgo?.ToString()??""}.Select(ConsultaCalidad.CeldaCsv)));
        return new EmptyResult();
    }
    private async Task<IQueryable<CalRegistro>> Filtrar(string? tipo,DateTime? desde,DateTime? hasta)
    {
        var q=await consulta.Autorizados();
        if(!string.IsNullOrEmpty(tipo))q=q.Where(x=>x.Tipo==tipo);
        if(desde.HasValue)q=q.Where(x=>x.Fecha>=desde.Value.Date);
        if(hasta.HasValue){var fin=hasta.Value.Date;q=q.Where(x=>x.Fecha<=fin);}
        return q;
    }
}
public record ResumenCalidad(string Tipo,string Estado,int Total);
