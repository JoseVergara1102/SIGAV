using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Sigav.Data;
namespace Sigav.Services.Calidad;
public class CalidadExceptionFilter(ILogger<CalidadExceptionFilter> logger):IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        if(context.RouteData.Values["area"]?.ToString()!="Calidad"||!ErroresDatos.EsError(context.Exception))return;
        logger.LogError(context.Exception,"Error de datos en Calidad. Referencia {Referencia}",context.HttpContext.TraceIdentifier);
        context.Result=new ObjectResult(new ProblemDetails{Status=503,Title="No fue posible completar la operación.",Detail="Intenta nuevamente. Si el problema continúa, informa al administrador la referencia: "+context.HttpContext.TraceIdentifier}){StatusCode=503};
        context.ExceptionHandled=true;
    }
}
