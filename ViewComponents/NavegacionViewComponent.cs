using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Services;
namespace Sigav.ViewComponents;
public class NavegacionViewComponent(NavegacionService nav, NavegacionActividadService actividad, ILogger<NavegacionViewComponent> logger) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        try { var vista=await nav.EntornoAsync();await actividad.CargarAsync(vista);return View(vista); }
        catch (Exception ex) when (ErroresDatos.EsError(ex)) { logger.LogError(ex, "Error al cargar menú."); return View(new EntornoVista { Error = "No se pudo cargar la navegación." }); }
    }
}
public class TopbarViewComponent(NavegacionService nav, ILogger<TopbarViewComponent> logger,NotificacionesService notificaciones) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        try {
            var model=await nav.EntornoAsync();
            var pendientes=await notificaciones.Pendientes();model.TotalNotificacionesPendientes=pendientes.Count;model.NotificacionesPendientes=pendientes.Take(12).ToList();
            // El diseño general muestra al pie las que llevan varios días sin leerse, sin volver a consultarlas.
            var ahora=DateTimeOffset.UtcNow;HttpContext.Items["Sigav.NotificacionesAtrasadas"]=pendientes.Where(n=>n.Atrasada(ahora)).OrderBy(n=>n.Desde).ToList();
            return View(model);
        }
        catch (Exception ex) when (ErroresDatos.EsError(ex)) { logger.LogError(ex, "Error al cargar barra superior."); return View(new EntornoVista()); }
    }
}
