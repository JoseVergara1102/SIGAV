using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Sigav.Areas.TalentoHumano.Models;
namespace Sigav.Services.TalentoHumano;
public class PdfInstitucionalFilter(IRazorViewEngine vistas,ITempDataProvider temporales,PdfInstitucionalService pdf,ILogger<PdfInstitucionalFilter> logger):IAsyncResultFilter
{
 public async Task OnResultExecutionAsync(ResultExecutingContext contexto,ResultExecutionDelegate siguiente)
 {
  if(contexto.HttpContext.Request.Query["pdf"]=="1"&&contexto.Result is ViewResult resultado&&resultado.ViewData.Model is ReporteInstitucional or CertificadoImpresion)
  {
   try
   {
    var nombre=resultado.ViewName??contexto.RouteData.Values["action"]?.ToString()??"Index";
    var vista=vistas.GetView(null,nombre,true);if(!vista.Success)vista=vistas.FindView(contexto,nombre,true);
    if(!vista.Success)throw new ReglaThException("No se encontró el formato institucional de impresión.");
    using var texto=new StringWriter();
    var render=new ViewContext(contexto,vista.View,resultado.ViewData,resultado.TempData??new TempDataDictionary(contexto.HttpContext,temporales),texto,new HtmlHelperOptions());await vista.View.RenderAsync(render);
    var bytes=await pdf.Generar(texto.ToString(),contexto.HttpContext.RequestAborted);
    contexto.HttpContext.Response.Headers.CacheControl="private, no-store";contexto.HttpContext.Response.Headers.ContentDisposition="inline; filename=\"documento-institucional.pdf\"";
    contexto.Result=new FileContentResult(bytes,"application/pdf");
   }
   catch(Exception ex)when(ex is ReglaThException or IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
   {
    logger.LogError(ex,"Error generando PDF institucional.");contexto.Result=new ContentResult{StatusCode=503,ContentType="text/plain; charset=utf-8",Content=ex is ReglaThException?ex.Message:"No fue posible generar el PDF. Intenta nuevamente o contacta al administrador."};
   }
  }
  await siguiente();
 }
}
