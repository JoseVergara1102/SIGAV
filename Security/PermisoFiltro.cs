using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Services;
namespace Sigav.Security;
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, Inherited = true)]
public class ModuloAttribute(string codigo) : Attribute { public string Codigo { get; } = codigo; }
[AttributeUsage(AttributeTargets.Method)]
public class PermisoAttribute(AccionPermiso accion) : Attribute { public AccionPermiso Accion { get; } = accion; }
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class AccesoSesionAttribute : Attribute { }
/// <summary>Acción que elimina registros: el rol Administrador solo la usa con el parámetro general «Puede eliminar el rol Administrador» en S.</summary>
[AttributeUsage(AttributeTargets.Method)]
public class EliminaAttribute : Attribute { }
public class PermisoFiltro(NavegacionService nav, ILogger<PermisoFiltro> logger) : IAsyncAuthorizationFilter
{
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var meta = context.ActionDescriptor.EndpointMetadata;
        if (meta.OfType<IAllowAnonymous>().Any()) return;
        if (context.HttpContext.User.Identity?.IsAuthenticated != true) { context.Result = new ChallengeResult(); return; }
        if(context.HttpContext.Items["Sigav.DebeCambiarClave"] is true)
        {
            var permitida=context.ActionDescriptor is ControllerActionDescriptor cuenta&&cuenta.ControllerTypeInfo.AsType()==typeof(Sigav.Controllers.CuentaController)&&cuenta.ActionName is "CambiarClave" or "Salir";
            if(!permitida){context.Result=new RedirectToActionResult("CambiarClave","Cuenta",new{area=""});return;}
        }
        try { if (meta.OfType<EliminaAttribute>().Any() && await nav.EliminacionBloqueadaAsync()) { context.Result = new ForbidResult(); return; } }
        catch (Exception ex) when (ErroresDatos.EsError(ex)) { SinValidar(context, ex); return; }
        if (meta.OfType<AccesoSesionAttribute>().Any()) return;
        if (context.ActionDescriptor is not ControllerActionDescriptor action) { context.Result = new ForbidResult(); return; }
        try
        {
            var code = meta.OfType<ModuloAttribute>().LastOrDefault()?.Codigo
                ?? await nav.ResolverCodigo((action.RouteValues.TryGetValue("area", out var area) ? area : null), action.ControllerName, action.ActionName);
            var declaracion = meta.OfType<PermisoAttribute>().LastOrDefault();
            if (declaracion == null && !HttpMethods.IsGet(context.HttpContext.Request.Method) && !HttpMethods.IsHead(context.HttpContext.Request.Method))
            { context.Result = new ForbidResult(); return; }
            var permiso = declaracion?.Accion ?? AccionPermiso.Consultar;
            if (code == null || !await nav.PuedeAsync(code, permiso)) context.Result = new ForbidResult();
        }
        catch (Exception ex) when (ErroresDatos.EsError(ex))
        { SinValidar(context, ex); }
    }
    private void SinValidar(AuthorizationFilterContext context, Exception ex)
    {
        logger.LogError(ex, "No fue posible verificar los permisos.");
        context.Result = new ContentResult { StatusCode = 503, Content = "No fue posible validar el acceso. Inténtalo nuevamente en unos momentos." };
    }
}

