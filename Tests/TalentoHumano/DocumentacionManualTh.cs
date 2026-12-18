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
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
using Sigav.Services.TalentoHumano;

public static class DocumentacionManualTh
{
 public static async Task Validar()
 {
  void Check(bool ok,string text){if(!ok)throw new Exception(text);Console.WriteLine("OK: "+text);}
  var temas=DocumentacionTalentoHumano.Temas();
  Check(temas.Count==41&&temas.Select(t=>t.Id).Distinct().Count()==41,"41 temas sin identificadores duplicados");
  Check(temas.Select(t=>t.Grupo).Distinct().Count()==7&&temas.SequenceEqual(temas.OrderBy(t=>t.Grupo,StringComparer.Ordinal)),"Siete grupos ordenados");
  foreach(var t in temas)
   Check(new[]{t.Objetivo,t.Responsables,t.Preparacion,t.Datos,t.Estados,t.Evidencias,t.Verificacion,t.Errores,t.Ejemplo,t.Alcance}.All(s=>!string.IsNullOrWhiteSpace(s))&&t.Funciones.Length>0&&t.Pasos.Length>0,"Contenido completo: "+t.Id);
  Check(DocumentacionTalentoHumano.Consultar("REINDUCCION").Temas.Select(t=>t.Id).SequenceEqual(DocumentacionTalentoHumano.Consultar("reinducción").Temas.Select(t=>t.Id)),"Búsqueda sin distinción de acentos o mayúsculas");
  Check(DocumentacionTalentoHumano.Consultar("zzzzinexistente").Temas.Count==0,"Búsqueda sin coincidencias");
  Check(DocumentacionTalentoHumano.Consultar(colaborador:true).Temas.All(t=>t.Colaborador),"Filtro del colaborador");
  foreach(var t in temas)Check(DocumentacionTalentoHumano.Consultar(tema:t.Id).Temas.Single().Id==t.Id,"Selección individual: "+t.Id);
  foreach(var p in ProcesosTalentoIntegral.Todos)Check(temas.Any(t=>t.Id==p.Codigo&&t.Campos.Length==p.Campos.Length),"Campos documentados del proceso "+p.Codigo);
  foreach(var g in temas.Select(t=>t.Grupo).Distinct())Check(DocumentacionTalentoHumano.Consultar(grupo:g).Temas.All(t=>t.Grupo==g),"Filtro "+g);
  try{DocumentacionTalentoHumano.Consultar(new string('x',121));throw new Exception("Sin validación de longitud");}catch(ReglaThException){}
  try{DocumentacionTalentoHumano.Consultar(grupo:"inexistente");throw new Exception("Sin validación de grupo");}catch(ReglaThException){}
  var root=Directory.GetCurrentDirectory();
  var builder=WebApplication.CreateBuilder(new WebApplicationOptions{ContentRootPath=root,WebRootPath=Path.Combine(root,"wwwroot"),ApplicationName=typeof(Sigav.Controllers.CuentaController).Assembly.GetName().Name,EnvironmentName="Development"});
  builder.Logging.ClearProviders();builder.Configuration["ConnectionStrings:SigavSeguridadContext"]="Server=localhost;Database=PruebaSinConexion;Integrated Security=True;TrustServerCertificate=True";
  builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();builder.Services.AddSeguridadSigav(builder.Configuration);
  await using var app=builder.Build();app.MapRutasSigav();
  var output=Path.Combine(root,"artifacts","manual-talento-humano");Directory.CreateDirectory(output);
  foreach(var tema in new string?[]{null,"documentos"})
  {
   await using var scope=app.Services.CreateAsyncScope();var http=new DefaultHttpContext{RequestServices=scope.ServiceProvider};
   http.SetEndpoint(new Endpoint(_=>Task.CompletedTask,new EndpointMetadataCollection(),"Manual de Talento Humano"));
   http.Request.Method="GET";http.Request.Scheme="http";http.Request.Host=new HostString("localhost");http.Request.Path="/TalentoHumano/Documentacion/Imprimir";http.Request.QueryString=new QueryString("?pdf=1&descargar=1");
   var route=new RouteData();route.Values["area"]="TalentoHumano";route.Values["controller"]="Documentacion";route.Values["action"]="Imprimir";
   var action=new ActionContext(http,route,new ActionDescriptor());
   var data=new ViewDataDictionary(new EmptyModelMetadataProvider(),new ModelStateDictionary()){Model=DocumentacionTalentoHumano.Consultar(tema:tema)};
   data["Reporte"]=new ReporteInstitucional{Institucion=new(){Nombre="SIGAVCCV"},Usuario="Coordinación de Talento Humano"};
   var view=new ViewResult{ViewName="~/Areas/TalentoHumano/Views/Documentacion/Imprimir.cshtml",ViewData=data};
   var context=new ResultExecutingContext(action,[],view,new object());
   await scope.ServiceProvider.GetRequiredService<PdfInstitucionalFilter>().OnResultExecutionAsync(context,()=>Task.FromResult(new ResultExecutedContext(action,[],context.Result,new object())));
   if(context.Result is not FileContentResult file)throw new Exception("No se generó PDF: "+(context.Result as ContentResult)?.Content);
   Check(System.Text.Encoding.ASCII.GetString(file.FileContents,0,5)=="%PDF-","PDF válido: "+(tema??"manual completo"));
   Check(file.FileDownloadName=="Manual-Talento-Humano-v1.0.pdf","Nombre de descarga correcto");
   await using var body=new MemoryStream();http.Response.Body=body;await file.ExecuteResultAsync(action);
   Check(http.Response.StatusCode==200&&http.Response.Headers.ContentDisposition.ToString().StartsWith("attachment")&&body.Length==file.FileContents.Length,"Descarga HTTP íntegra");
   await File.WriteAllBytesAsync(Path.Combine(output,tema==null?"Manual-Talento-Humano.pdf":"Guia-Expediente-Digital.pdf"),body.ToArray());
  }
  Console.WriteLine("RESULTADO: catálogo y PDF completo e individual aprobados sin modificar SQL Server.");
 }
}
