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
 [ViewContext,HtmlAttributeNotBound]public ViewContext ViewContext{get;set;}=null!;
 public override async Task ProcessAsync(TagHelperContext context,TagHelperOutput output)
 {
  output.TagName=null;if(!ViewContext.HttpContext.User.IsInRole("Administrador")||!await nav.PuedeAsync("th.administracion")||!AdministracionThService.Tipos.Any(t=>t.Clave==Tipo)){output.SuppressOutput();return;}
  var url=factory.GetUrlHelper(ViewContext);foreach(var accion in new[]{("Editar","Editar","primary"),("Eliminar","Eliminar","danger")}){var a=new TagBuilder("a");a.Attributes["href"]=url.Action(accion.Item1,"Administracion",new{area="TalentoHumano",tipo=Tipo,id=Id});a.AddCssClass("btn btn-sm btn-outline-"+accion.Item3+" m-1");a.InnerHtml.Append(accion.Item2);output.Content.AppendHtml(a);}
 }
}
