using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
using Sigav.Services.ActivoFijo;
using Sigav.Services.TalentoHumano;

public static class PdfPlanDescarga
{
 public static async Task Validar()
 {
  var root=Directory.GetCurrentDirectory();
  var builder=WebApplication.CreateBuilder(new WebApplicationOptions{ContentRootPath=root,WebRootPath=Path.Combine(root,"wwwroot"),ApplicationName=typeof(Sigav.Controllers.CuentaController).Assembly.GetName().Name,EnvironmentName="Development"});
  builder.Logging.ClearProviders();
  builder.Configuration["ConnectionStrings:SigavSeguridadContext"]="Server=localhost;Database=PruebaSinConexion;Integrated Security=True;TrustServerCertificate=True";
  builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
  builder.Services.AddSeguridadSigav(builder.Configuration);
  await using var app=builder.Build();
  var output=Path.Combine(root,"artifacts","validacion-pdf-plan");Directory.CreateDirectory(output);
  void Check(bool ok,string texto){if(!ok)throw new Exception(texto);Console.WriteLine("OK: "+texto);}
  foreach(var (anio,mes,download) in new[]{(2026,(int?)12,true),(2027,(int?)null,true),(2026,(int?)12,false)})
  {
   await using var scope=app.Services.CreateAsyncScope();
   var http=new DefaultHttpContext{RequestServices=scope.ServiceProvider};
   http.Request.Method="GET";http.Request.Scheme="http";http.Request.Host=new HostString("localhost");
   http.Request.Path="/ActivoFijo/PlanCoordinador/Imprimir";
   http.Request.QueryString=new QueryString($"?anio={anio}"+(mes.HasValue?$"&mes={mes}":"")+"&pdf=1"+(download?"&descargar=1":""));
   var route=new RouteData();route.Values["area"]="ActivoFijo";route.Values["controller"]="PlanCoordinador";route.Values["action"]="Imprimir";
   var action=new ActionContext(http,route,new ActionDescriptor());
   var model=new PlanCoordinadorVista{Anio=anio,Mes=mes,Lineas=PlanTrabajoSistemas.Programacion(mes).Select(p=>p.Linea).DistinctBy(l=>l.Codigo).ToList(),Programacion=PlanTrabajoSistemas.Preparar(anio,mes)};
   var data=new ViewDataDictionary(new EmptyModelMetadataProvider(),new ModelStateDictionary()){Model=model};
   data["Reporte"]=new ReporteInstitucional{Institucion=new(){Nombre="Institución de prueba"},Usuario="Coordinador de Sistemas"};
   var view=new ViewResult{ViewName="~/Areas/ActivoFijo/Views/PlanCoordinador/Imprimir.cshtml",ViewData=data};
   var context=new ResultExecutingContext(action,[],view,new object());
   var filter=scope.ServiceProvider.GetRequiredService<PdfInstitucionalFilter>();
   await filter.OnResultExecutionAsync(context,()=>Task.FromResult(new ResultExecutedContext(action,[],context.Result,new object())));
   Check(context.Result is FileContentResult,"El filtro convierte el modelo del plan en un archivo PDF");
   var file=(FileContentResult)context.Result;
   var name=$"Plan-Trabajo-Sistemas-{anio}"+(mes.HasValue?$"-{mes:D2}":"-Anual")+".pdf";
   Check(file.ContentType=="application/pdf"&&file.FileContents.AsSpan().StartsWith("%PDF-"u8),"Contenido PDF válido para "+name);
   Check(download?file.FileDownloadName==name:string.IsNullOrEmpty(file.FileDownloadName),"Nombre de descarga o vista en línea correcto");
   await using var body=new MemoryStream();http.Response.Body=body;
   await file.ExecuteResultAsync(action);
   Check(http.Response.StatusCode==200&&http.Response.Headers.ContentDisposition.ToString().StartsWith(download?"attachment":"inline",StringComparison.OrdinalIgnoreCase),"Respuesta HTTP permite "+(download?"descarga directa":"vista PDF en línea"));
   Check(body.Length==file.FileContents.Length,"Respuesta HTTP entrega el archivo completo");
   File.WriteAllBytes(Path.Combine(output,(download?"descarga-":"vista-")+name),body.ToArray());
   // La vista HTML sigue disponible sin solicitar conversión.
   http.Request.QueryString=new QueryString($"?anio={anio}");
   context.Result=view;
   await filter.OnResultExecutionAsync(context,()=>Task.FromResult(new ResultExecutedContext(action,[],context.Result,new object())));
   Check(ReferenceEquals(context.Result,view),"La vista previa conserva HTML sin pdf=1");
  }
  Console.WriteLine("RESULTADO: descarga mensual, anual y vista PDF verificadas sin consultar ni modificar SQL Server.");
 }
}
