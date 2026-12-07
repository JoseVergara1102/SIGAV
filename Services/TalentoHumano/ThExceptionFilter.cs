using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
namespace Sigav.Services.TalentoHumano;
public class ThExceptionFilter:IExceptionFilter
{
 public void OnException(ExceptionContext context)
 {
  if(context.Exception is not ReglaThException ex)return;
  context.Result=new ViewResult{StatusCode=400,ViewName="~/Areas/TalentoHumano/Views/Shared/Error.cshtml",ViewData=new ViewDataDictionary(new EmptyModelMetadataProvider(),context.ModelState){Model=ex.Message}};context.ExceptionHandled=true;
 }
}
