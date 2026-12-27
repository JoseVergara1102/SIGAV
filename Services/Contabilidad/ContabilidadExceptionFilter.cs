using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Sigav.Data;
namespace Sigav.Services.Contabilidad;
public class ContabilidadExceptionFilter(ILogger<ContabilidadExceptionFilter> logger):IExceptionFilter,IActionFilter
{
 public void OnActionExecuting(ActionExecutingContext c)
 {
  if(c.RouteData.Values["area"]?.ToString()=="Contabilidad"&&HttpMethods.IsGet(c.HttpContext.Request.Method)&&!c.ModelState.IsValid)c.Result=new BadRequestObjectResult(new ValidationProblemDetails(c.ModelState){Title="Revisa el formato de los filtros enviados."});
 }
 public void OnActionExecuted(ActionExecutedContext c){}
 public void OnException(ExceptionContext c)
 {
  if(c.RouteData.Values["area"]?.ToString()!="Contabilidad")return;
  var estado=400;string texto;
  if(c.Exception is ReglaContabilidadException e){estado=e.Estado;texto=e.Message;}
  else if(ErroresDatos.EsError(c.Exception)){estado=503;texto="No fue posible completar la consulta contable. Intenta nuevamente. Si estabas guardando, consulta el registro antes de repetirlo.";logger.LogError(c.Exception,"Error de Contabilidad. Referencia {Referencia}",c.HttpContext.TraceIdentifier);}
  else return;
  c.Result=c.HttpContext.Request.Headers.Accept.Any(x=>x?.Contains("text/html",StringComparison.OrdinalIgnoreCase)==true)
   ?new ViewResult{StatusCode=estado,ViewName="~/Areas/Contabilidad/Views/Shared/OperacionNoCompletada.cshtml",ViewData=new ViewDataDictionary(new EmptyModelMetadataProvider(),c.ModelState){Model=texto}}
   :new ObjectResult(new ProblemDetails{Status=estado,Title=texto,Instance=c.HttpContext.TraceIdentifier}){StatusCode=estado};
  c.ExceptionHandled=true;
 }
}
