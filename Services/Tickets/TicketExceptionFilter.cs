using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Sigav.Data;
namespace Sigav.Services.Tickets;
public class TicketExceptionFilter(ILogger<TicketExceptionFilter> logger):IExceptionFilter
{
    public record ErrorOperacion(int Codigo,string Mensaje,string Referencia);
    private static IActionResult Error(ExceptionContext c,int status,string mensaje)
    {
        if(c.HttpContext.Request.Headers.Accept.Any(a=>a?.Contains("text/html",StringComparison.OrdinalIgnoreCase)==true))
            return new ViewResult{StatusCode=status,ViewName="~/Areas/Tickets/Views/Shared/OperacionNoCompletada.cshtml",ViewData=new Microsoft.AspNetCore.Mvc.ViewFeatures.ViewDataDictionary(new Microsoft.AspNetCore.Mvc.ModelBinding.EmptyModelMetadataProvider(),c.ModelState){Model=new ErrorOperacion(status,mensaje,c.HttpContext.TraceIdentifier)}};
        return new ObjectResult(new ProblemDetails{Status=status,Title=mensaje,Instance=c.HttpContext.TraceIdentifier}){StatusCode=status};
    }
    public void OnException(ExceptionContext c)
    {
        if(c.Exception is TicketException e){c.Result=Error(c,e.Status,e.Message);c.ExceptionHandled=true;}
        else if((c.RouteData.Values["area"]?.ToString()=="Tickets"||c.RouteData.Values["area"]?.ToString()=="Configuracion")&&ErroresDatos.EsError(c.Exception))
        {logger.LogError(c.Exception,"Error en mesa de servicio/configuración. Referencia {Referencia}",c.HttpContext.TraceIdentifier);c.Result=Error(c,503,"No se pudo completar la operación. Intenta nuevamente en unos momentos.");c.ExceptionHandled=true;}
    }
}
