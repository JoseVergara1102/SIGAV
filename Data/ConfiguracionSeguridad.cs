using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace Sigav.Data;
public static class ConfiguracionSeguridad
{
    public static IServiceCollection AddSeguridadSigav(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddControllersWithViews(o => {
            o.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
            o.ModelBinderProviders.Insert(0,new Sigav.Services.TalentoHumano.DecimalFormularioBinderProvider());
            o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
            o.Filters.Add<Sigav.Security.PermisoFiltro>();
            o.Filters.Add<Sigav.Services.Calidad.CalidadExceptionFilter>();
            o.Filters.Add<Sigav.Services.Tickets.TicketExceptionFilter>();
            o.Filters.Add<Sigav.Services.Contabilidad.ContabilidadExceptionFilter>();
        });
        services.AddHttpContextAccessor();
        services.AddScoped<Sigav.Services.AccesosUsuarioService>();
        services.AddScoped<Sigav.Services.ActivoFijo.ContextoAf>();
        services.Configure<Microsoft.AspNetCore.Mvc.Razor.RazorViewEngineOptions>(o=>o.ViewLocationExpanders.Add(new Sigav.Services.ActivoFijo.VistasEspecialidadAf()));
        Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions.Replace(services,ServiceDescriptor.Singleton<Microsoft.AspNetCore.Mvc.Routing.IUrlHelperFactory,Sigav.Services.ActivoFijo.UrlEspecialidadAfFactory>());
        services.AddScoped<Sigav.Services.ActivoFijo.ActivoFijoService>();
        services.AddScoped<Sigav.Services.ActivoFijo.ControlSistemasService>();
        services.AddScoped<Sigav.Services.ActivoFijo.HojaVidaService>();
        services.AddScoped<Sigav.Services.ActivoFijo.PlanCoordinadorService>();
        services.AddScoped<Sigav.Services.ActivoFijo.IndicadoresSistemasService>();
        services.AddScoped<Sigav.Services.ProcesosSp>();
        services.AddScoped<Sigav.Services.ActivoFijo.GestionInformacionService>();
        services.AddScoped<Sigav.Services.ActivoFijo.AdministracionActivoService>();
        services.AddScoped<Sigav.Services.TalentoHumano.AdministracionThService>();
        services.AddScoped<Sigav.Services.TalentoHumano.TalentoIntegralService>();
        services.AddScoped<Sigav.Services.TalentoHumano.GestionIntegralThService>();
        services.AddScoped<Sigav.Services.TalentoHumano.FormatosSistemasService>();
        services.AddSingleton<Sigav.Services.TalentoHumano.ClavesFormatos>();
        services.AddScoped<Sigav.Services.ActivoFijo.ArchivoActivoService>();
        services.AddScoped<Sigav.Services.ActivoFijo.ImportacionActivoService>();
        services.AddScoped<Sigav.Services.ActivoFijo.PanelSistemasService>();
        services.AddScoped<Sigav.Services.ActivoFijo.GestionEspecialidadService>();
        services.AddScoped<Sigav.Services.ActivoFijo.RevisionTecnologicaService>();
        services.AddScoped<Sigav.Services.ActivoFijo.CostosActivosService>();
        services.AddScoped<Sigav.Services.NavegacionService>();
        services.AddScoped<Sigav.Services.NotificacionesService>();
        services.AddScoped<Sigav.Services.ConfiguracionBusqueda>();
        services.AddScoped<Sigav.Services.Tickets.TicketsService>();
        services.AddScoped<Sigav.Services.NavegacionActividadService>();
        services.AddScoped<Sigav.Services.Calidad.ConsultaCalidad>();
        services.AddScoped<Sigav.Services.Calidad.IntegracionCalidadService>();
        services.AddScoped<Sigav.Security.PermisoFiltro>();
        services.AddScoped<Sigav.Services.TalentoHumano.TalentoHumanoService>();
        services.AddScoped<Sigav.Services.TalentoHumano.GeneracionUsuariosService>();
        services.AddScoped<Sigav.Services.TalentoHumano.TurnosService>();
        services.AddScoped<Sigav.Services.TalentoHumano.ImportacionTurnosService>();
        services.AddScoped<Sigav.Services.TalentoHumano.GestionLaboralService>();
        services.AddScoped<Sigav.Services.TalentoHumano.BusquedaColaboradoresService>();
        services.AddScoped<Sigav.Services.TalentoHumano.PdfInstitucionalService>();
        services.AddScoped<Sigav.Services.TalentoHumano.CorreoTalentoService>();
        services.AddScoped<Sigav.Services.TalentoHumano.EnvioCertificadoService>();
        services.AddScoped<Sigav.Services.TalentoHumano.ComunicacionesTalentoService>();
        services.AddHostedService<Sigav.Services.TalentoHumano.ComunicacionesTalentoWorker>();
        services.AddHostedService<Sigav.Services.Nomina.AumentosTalentoWorker>();
        services.AddScoped<Sigav.Services.TalentoHumano.IPdfCertificado,Sigav.Services.TalentoHumano.PdfCertificadoService>();
        services.AddScoped<Sigav.Services.TalentoHumano.ITransporteCorreoTalento,Sigav.Services.TalentoHumano.TransporteCorreoTalento>();
        services.AddScoped<Sigav.Services.TalentoHumano.PdfInstitucionalFilter>();
        services.AddScoped<Sigav.Services.TalentoHumano.ArchivoThService>();
        services.AddScoped<Sigav.Services.TalentoHumano.ExcelThService>();
        services.AddScoped<Sigav.Services.TalentoHumano.ImportacionAusenciasService>();
        services.AddScoped<Sigav.Services.TalentoHumano.ImportacionColaboradoresService>();
        services.AddScoped<Sigav.Services.TalentoHumano.OrigenNominaService>();
        services.AddScoped<Sigav.Services.TalentoHumano.SalariosTalentoService>();
        services.AddScoped<Sigav.Services.TalentoHumano.PortalThService>();
        services.AddScoped<Sigav.Services.TalentoHumano.ThExceptionFilter>();
        services.AddDbContext<SigavSeguridadContext>(o => o.UseSqlServer(configuration.GetConnectionString("SigavSeguridadContext")));
        // Nómina y Talento Humano comparten la base SigavSeguridad.
        services.AddDbContext<SigavNominaContext>(o => o.UseSqlServer(configuration.GetConnectionString("SigavSeguridadContext")));
        services.AddDbContext<SigavInventarioContext>(o => o.UseSqlServer(configuration.GetConnectionString("SigavInventarioContext")));
        services.AddDbContext<SigavContabilidadContext>(o => o.UseSqlServer(configuration.GetConnectionString("SigavContabilidadContext")));
        services.AddScoped<Sigav.Services.Inventario.InventarioService>();
        services.AddScoped<Sigav.Services.Contabilidad.ContabilidadService>();
        services.AddScoped<Sigav.Services.Contabilidad.IBuzonRadian,Sigav.Services.Contabilidad.BuzonImap>();
        services.AddScoped<Sigav.Services.Contabilidad.RadianService>();
        services.AddScoped<Sigav.Services.Nomina.NominaService>();
        services.AddScoped<Sigav.Services.Nomina.NominaSp>();
        services.AddScoped<Sigav.Services.Nomina.EnvioComprobanteService>();
        services.AddScoped<Sigav.Services.Nomina.FirmaNominaService>();
        services.AddScoped<Sigav.Services.Nomina.ImportacionOrigenService>();
        services.AddScoped<Sigav.Services.Nomina.IntegracionTalentoService>();
        services.AddScoped<Sigav.Services.Nomina.PreparacionNominaService>();
        services.AddScoped<SesionEventos>();
        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o =>
        {
            o.LoginPath = "/Cuenta/Login"; o.AccessDeniedPath = "/Cuenta/AccesoDenegado";
            o.Cookie.Name = "Sigav.Sesion"; o.Cookie.HttpOnly = true;
            o.Cookie.SameSite = SameSiteMode.Lax; o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            o.ExpireTimeSpan = TimeSpan.FromMinutes(30); o.SlidingExpiration = true;
            o.EventsType = typeof(SesionEventos);
        });
        services.AddAuthorization(o => o.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
        return services;
    }
}
