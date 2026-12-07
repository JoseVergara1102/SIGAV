using Microsoft.EntityFrameworkCore;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Areas.TalentoHumano.Models;
namespace Sigav.Services;

// Un registro se cuenta una vez por proceso, aunque tenga varias actividades vencidas.
public class NavegacionActividadService(SigavSeguridadContext db,Sigav.Services.Tickets.TicketsService tickets,ILogger<NavegacionActividadService> logger)
{
    public async Task CargarAsync(EntornoVista vista)
    {
        var permitidos=vista.Disponibles.Select(m=>m.Codigo).ToHashSet();
        var hoy=Sigav.Services.Calidad.RelojCalidad.Hoy;
        try
        {
            if(permitidos.Contains("tk.mis")||permitidos.Contains("tk.bandeja"))
            {
                var finales=new[]{"Resuelto","Cerrado","Cancelado"};
                vista.Contadores["tk.total"]=await (await tickets.Consulta()).CountAsync(t=>!finales.Contains(t.Estado));
                if(permitidos.Contains("tk.mis"))vista.Contadores["tk.mis"]=await (await tickets.Consulta(propios:true)).CountAsync(t=>!finales.Contains(t.Estado));
                if(permitidos.Contains("tk.bandeja"))vista.Contadores["tk.bandeja"]=await (await tickets.Consulta(bandeja:true)).CountAsync(t=>!finales.Contains(t.Estado));
            }
            var tipos=Sigav.Areas.Calidad.Models.CatalogoCalidad.Modulos.Keys.Where(t=>permitidos.Contains("cal."+t)).ToArray();
            if(tipos.Length>0)
            {
                var contadores=await db.CalRegistros.AsNoTracking().Where(r=>tipos.Contains(r.Tipo)&&r.Estado!="Cerrado"&&r.Estado!="Anulado"&&(r.Estado=="En revisión"||r.Vencimiento<hoy||db.CalCompromisos.Any(c=>c.RegistroId==r.Id&&!c.Completado&&c.Vencimiento<hoy)))
                    .GroupBy(r=>r.Tipo).Select(g=>new{Tipo=g.Key,Total=g.Count()}).ToListAsync();
                foreach(var c in contadores)vista.Contadores["cal."+c.Tipo]=c.Total;
            }
            if(permitidos.Contains("th.documentos"))vista.Contadores["th.documentos"]=await db.ThDocumentos.CountAsync(x=>x.Estado==EstadoDocumento.Pendiente);
            if(permitidos.Contains("th.contratos")){var limite=DateOnly.FromDateTime(hoy.AddDays(30));vista.Contadores["th.contratos"]=await db.ThContratos.CountAsync(x=>x.Estado==EstadoContrato.Activo&&x.Fin!=null&&x.Fin<=limite);}
            if(permitidos.Contains("th.vencimientos")){var limite=DateOnly.FromDateTime(hoy.AddDays(30));vista.Contadores["th.vencimientos"]=await db.ThVencimientos.CountAsync(x=>x.Activo&&x.FechaVencimiento<=limite);}
            foreach(var especialidad in Enum.GetValues<EspecialidadAf>())
            {
                var codigo="af."+especialidad.ToString().ToLowerInvariant();
                if(permitidos.Contains(codigo+".incidencias"))vista.Contadores[codigo+".incidencias"]=await db.AfIncidencias.IgnoreQueryFilters().CountAsync(x=>x.Equipo.Especialidad==especialidad&&(x.Estado==EstadoIncidenciaAf.Abierta||x.Estado==EstadoIncidenciaAf.EnAtencion));
                if(permitidos.Contains(codigo+".mantenimientos")){var fecha=DateOnly.FromDateTime(hoy);vista.Contadores[codigo+".mantenimientos"]=await db.AfMantenimientos.IgnoreQueryFilters().CountAsync(x=>x.Equipo.Especialidad==especialidad&&(x.Estado==EstadoMantenimientoAf.Programado||x.Estado==EstadoMantenimientoAf.EnCurso)&&x.Programada<=fecha);}
            }
        }
        catch(Exception ex)when(ErroresDatos.EsError(ex))
        {
            logger.LogWarning(ex,"Contadores de navegación temporalmente no disponibles.");
            vista.Contadores.Clear();vista.ContadoresDisponibles=false;
        }
    }
}
