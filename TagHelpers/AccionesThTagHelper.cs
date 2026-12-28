using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Sigav.Services;
using Sigav.Services.TalentoHumano;
namespace Sigav.TagHelpers;
[HtmlTargetElement("acciones-th",Attributes="tipo,id")]
public class AccionesThTagHelper(IUrlHelperFactory factory,NavegacionService nav):TagHelper
{
 public string Tipo{get;set;}="";public object Id{get;set;}="";
 /// <summary>Regresa a esta misma página después de eliminar. En listados se aplica siempre; en una ficha, solo a sus registros internos.</summary>
 public bool Regresar{get;set;}
 [ViewContext,HtmlAttributeNotBound]public ViewContext ViewContext{get;set;}=null!;
 public override async Task ProcessAsync(TagHelperContext context,TagHelperOutput output)
 {
  output.TagName=null;if(!ViewContext.HttpContext.User.IsInRole("Administrador")||!await nav.PuedeAsync("th.administracion")||!AdministracionThService.Eliminables.Any(t=>t.Clave==Tipo)){output.SuppressOutput();return;}
  var url=factory.GetUrlHelper(ViewContext);var peticion=ViewContext.HttpContext.Request;
  var volver=Regresar||ViewContext.RouteData.Values["id"]==null&&!peticion.Query.ContainsKey("id")?(peticion.PathBase+peticion.Path+peticion.QueryString).ToString():null;
  var acciones=new List<(string,string,string)>();if(AdministracionThService.Tipos.Any(t=>t.Clave==Tipo))acciones.Add(("Editar","Editar","primary"));if(await nav.PuedeAsync("th.administracion",Sigav.Models.Navegacion.AccionPermiso.Eliminar))acciones.Add(("Eliminar","Eliminar","danger"));
  foreach(var accion in acciones){var a=new TagBuilder("a");a.Attributes["href"]=url.Action(accion.Item1,"Administracion",new{area="TalentoHumano",tipo=Tipo,id=Id,volver=accion.Item1=="Eliminar"?volver:null});a.AddCssClass("btn btn-sm btn-outline-"+accion.Item3+" m-1");a.InnerHtml.Append(accion.Item2);output.Content.AppendHtml(a);}
 }
}
