using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;
namespace Sigav.Services.TalentoHumano;
public class DecimalFormularioBinder:IModelBinder
{
 public Task BindModelAsync(ModelBindingContext context)
 {
  var value=context.ValueProvider.GetValue(context.ModelName);if(value==ValueProviderResult.None)return Task.CompletedTask;
  context.ModelState.SetModelValue(context.ModelName,value);var text=value.FirstValue?.Trim();
  if(string.IsNullOrEmpty(text)&&Nullable.GetUnderlyingType(context.ModelType)!=null){context.Result=ModelBindingResult.Success(null);return Task.CompletedTask;}
  if(text!=null&&text.Length<60&&!(text.Contains(',')&&text.Contains('.'))&&decimal.TryParse(text.Replace(',','.'),NumberStyles.AllowDecimalPoint|NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture,out var number))context.Result=ModelBindingResult.Success(number);
  else context.ModelState.TryAddModelError(context.ModelName,"Ingresa un número válido, sin separadores de miles.");
  return Task.CompletedTask;
 }
}
public class DecimalFormularioBinderProvider:IModelBinderProvider
{
 public IModelBinder? GetBinder(ModelBinderProviderContext context)=>context.Metadata.ModelType==typeof(decimal)||context.Metadata.ModelType==typeof(decimal?)?new DecimalFormularioBinder():null;
}
