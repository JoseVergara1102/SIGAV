using System.Reflection;
using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Sigav.Areas.TalentoHumano.Controllers;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Services;
using Sigav.Services.TalentoHumano;
public static class FormatosWeb
{
 public static async Task Validar(string root)
 {
  root=Path.GetFullPath(root);
  void Check(bool ok,string msg){if(!ok)throw new Exception(msg);Console.WriteLine("OK: "+msg);}
  var builder=WebApplication.CreateBuilder(new WebApplicationOptions{ContentRootPath=root,ApplicationName=typeof(FormatosController).Assembly.GetName().Name,EnvironmentName="Development"});
  builder.Logging.ClearProviders();builder.Configuration["ConnectionStrings:SigavSeguridadContext"]="Server=localhost;Database=SinConexion;Integrated Security=True";
  builder.Configuration["Impresion:DesactivarSandbox"]="true"; // Solo el host Development de pruebas, como EscenarioTh.
  builder.WebHost.UseUrls("http://127.0.0.1:0");
  builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();builder.Services.AddSeguridadSigav(builder.Configuration);
  await using var app=builder.Build();app.MapRutasSigav();await app.StartAsync();
  await using var scope=app.Services.CreateAsyncScope();var sp=scope.ServiceProvider;
  var http=new DefaultHttpContext{RequestServices=sp};http.Request.Method="GET";http.Request.Scheme="http";http.Request.Host=new HostString("localhost");
  http.SetEndpoint(new Endpoint(_=>Task.CompletedTask,new EndpointMetadataCollection(),"Formatos TH"));
  http.User=new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier,"1"),new Claim(ClaimTypes.Name,"Prueba")],"Prueba"));
  sp.GetRequiredService<IHttpContextAccessor>().HttpContext=http;
  var nav=sp.GetRequiredService<NavegacionService>();
  var modulos=FormatosInstitucionalesTh.Todos.Select(f=>f.Modulo).Distinct().Select((m,i)=>new Modulo{Id=i+1,Codigo=m,Nombre=m,Activo=true,Implementado=true}).ToList();
  var permisos=modulos.ToDictionary(m=>m.Id,m=>new PermisoRol{ModuloId=m.Id,Consultar=true,Crear=true,Editar=true,Imprimir=true,Exportar=true});
  void Cache(string name,object value)=>typeof(NavegacionService).GetField(name,BindingFlags.Instance|BindingFlags.NonPublic)!.SetValue(nav,value);
  Cache("catalogo",Task.FromResult(modulos));Cache("permisos",Task.FromResult(permisos));
  var route=new RouteData();route.Values["area"]="TalentoHumano";route.Values["controller"]="Formatos";route.Values["action"]="Index";
  var action=new ActionContext(http,route,new ControllerActionDescriptor{ControllerName="Formatos",ActionName="Index",ControllerTypeInfo=typeof(FormatosController).GetTypeInfo()});
  async Task<string> Render(string path,object model,Dictionary<string,object?>? extras=null)
  {
   var view=sp.GetRequiredService<IRazorViewEngine>().GetView(null,path,false);if(!view.Success)throw new Exception("Vista no encontrada: "+path);
   var data=new ViewDataDictionary(new EmptyModelMetadataProvider(),new ModelStateDictionary()){Model=model};if(extras!=null)foreach(var p in extras)data[p.Key]=p.Value;
   using var writer=new StringWriter();var context=new ViewContext(action,view.View,data,new TempDataDictionary(http,sp.GetRequiredService<ITempDataProvider>()),writer,new HtmlHelperOptions());await view.View.RenderAsync(context);return writer.ToString();
  }
  var catalogo=await Render("~/Areas/TalentoHumano/Views/Formatos/Index.cshtml",FormatosInstitucionalesTh.Todos.ToList(),new(){["Grupos"]=FormatosInstitucionalesTh.Todos.Select(f=>f.Grupo).Distinct().ToArray(),["Sistemas"]=false,["Originales"]=new HashSet<string>(),["Procedimientos"]=ProcedimientosTh.Todos.ToList()});
  var output=Path.Combine(root,"artifacts","validacion-formatos-th");Directory.CreateDirectory(output);await File.WriteAllTextAsync(Path.Combine(output,"catalogo.html"),catalogo);
  Check(catalogo.Contains("Diligenciar")&&catalogo.Contains("fmt-vacaciones")&&catalogo.Contains("fmt-ocupacional"),"Catálogo Razor con rutas de formularios y acciones autorizadas");
  foreach(var f in FormatosInstitucionalesTh.Todos){route.Values["controller"]="GestionIntegral";route.Values["action"]="Nueva";
   var html=await Render("~/Areas/TalentoHumano/Views/GestionIntegral/"+(f.Hoja==null?"Editar":"EditarHoja")+".cshtml",new GestionIntegralEntrada{Proceso=f.Proceso.Codigo,Titulo=f.Nombre},new(){["Proceso"]=f.Proceso,["Hoja"]=f.ConDatos?new HojaFormato(f,f.Iniciales,true):null});
   Check((f.Hoja!=null||html.Contains("colaborador-"))&&f.Campos.All(c=>html.Contains("Datos["+c.Clave+"]")),"Formulario y buscador renderizados: "+f.Id);
   if(f.Id=="evaluacion-induccion")Check(html.Contains("<select id=\"campo_item-0\"")&&!html.Contains("type=\"select:"),"Escala de evaluación renderizada como selector");
  }
  // Ninguna consulta SQL se necesita para comprobar la denegación previa al acceso a archivos o persistencia.
  permisos.Clear();var integral=sp.GetRequiredService<TalentoIntegralService>();
  try{await integral.Exigir("th.sst");throw new Exception("Se permitió SST sin permiso");}catch(ReglaThException){Check(true,"El módulo reservado exige permiso específico");}
  var controller=ActivatorUtilities.CreateInstance<FormatosController>(sp);controller.ControllerContext=new ControllerContext(action);
  Check(await controller.Index(null,null,null) is ForbidResult,"Catálogo denegado cuando no hay procesos autorizados");
  try{await controller.Original("ocupacional");throw new Exception("Se permitió descarga sin permiso");}catch(ReglaThException){Check(true,"No se descarga un original sin permiso de exportación");}
  foreach(var f in FormatosInstitucionalesTh.Todos)try{await sp.GetRequiredService<GestionIntegralThService>().Guardar(new(){Proceso=f.Proceso.Codigo});throw new Exception("Se permitió guardar sin permiso");}catch(ReglaThException ex){Check(ex.Message.Contains("autorización"),"Persistencia exige permiso del proceso: "+f.Id);}
  foreach(var m in modulos)permisos[m.Id]=new(){ModuloId=m.Id,Consultar=true,Imprimir=true};
  route.Values["controller"]="Formatos";route.Values["action"]="Imprimir";
  var formato=FormatosInstitucionalesTh.Obtener("vacaciones");
  var reporte=new ReporteInstitucional{Titulo=formato.Nombre,Subtitulo=formato.Codigo+" · "+formato.Version,Institucion=new(){Nombre="SIGAVCCV"},Usuario="Validación",Fecha=RelojTh.Ahora,Columnas=["Campo","Información"],Filas=formato.Campos.Select(c=>new List<string>{c.Nombre,"________________________________________"}).ToList()};
  var print=await Render("~/Areas/TalentoHumano/Views/Formatos/Imprimir.cshtml",reporte);Check(formato.Campos.All(c=>System.Net.WebUtility.HtmlDecode(print).Contains(c.Nombre)),"Vista institucional de impresión renderizada");
  await File.WriteAllTextAsync(Path.Combine(output,"vacaciones.html"),print);
  http.Request.QueryString=new QueryString("?pdf=1&descargar=1");
  var dataPdf=new ViewDataDictionary(new EmptyModelMetadataProvider(),new ModelStateDictionary()){Model=reporte};
  var resultado=new ViewResult{ViewName="~/Areas/TalentoHumano/Views/Formatos/Imprimir.cshtml",ViewData=dataPdf};var contextPdf=new ResultExecutingContext(action,[],resultado,controller);
  await sp.GetRequiredService<PdfInstitucionalFilter>().OnResultExecutionAsync(contextPdf,()=>Task.FromResult(new ResultExecutedContext(action,[],contextPdf.Result,controller)));
  if(contextPdf.Result is not FileContentResult pdf)throw new Exception("Error PDF: "+(contextPdf.Result as ContentResult)?.Content);
  Check(pdf.FileContents.AsSpan().StartsWith("%PDF-"u8),"PDF institucional generado para el formato");await File.WriteAllBytesAsync(Path.Combine(output,"vacaciones.pdf"),pdf.FileContents);
 }
}
