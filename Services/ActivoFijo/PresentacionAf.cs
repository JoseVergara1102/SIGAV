using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Routing;
namespace Sigav.Services.ActivoFijo;
public class VistasEspecialidadAf:IViewLocationExpander
{
 public void PopulateValues(ViewLocationExpanderContext context){}
 public IEnumerable<string> ExpandViewLocations(ViewLocationExpanderContext context,IEnumerable<string> locations)
 {
  var original=ContextoAf.ControladorBase(context.ControllerName??"");
  return original==null?locations:locations.Concat(locations.Select(l=>l.Replace("{1}",original)));
 }
}
public class UrlEspecialidadAfFactory:IUrlHelperFactory
{
 private readonly UrlHelperFactory normal=new();
 public IUrlHelper GetUrlHelper(ActionContext context)=>new UrlEspecialidadAf(normal.GetUrlHelper(context));
 private class UrlEspecialidadAf(IUrlHelper inner):IUrlHelper
 {
  public ActionContext ActionContext=>inner.ActionContext;
  public string? Action(UrlActionContext context)
  {
   var ambito=ContextoAf.Resolver(ActionContext.HttpContext);
   var valores=new RouteValueDictionary(context.Values);
   var area=valores.TryGetValue("area",out var a)?a?.ToString():ActionContext.RouteData.Values["area"]?.ToString();
   if(area=="ActivoFijo"&&ambito is Sigav.Areas.ActivoFijo.Models.EspecialidadAf.Mantenimiento or Sigav.Areas.ActivoFijo.Models.EspecialidadAf.Biomedica&&context.Controller!=null&&ContextoAf.Compartidos.Contains(context.Controller))
    context=new(){Action=context.Action,Controller=context.Controller+ambito.ToString(),Values=context.Values,Protocol=context.Protocol,Host=context.Host,Fragment=context.Fragment};
   return inner.Action(context);
  }
  public string? Content(string? contentPath)=>inner.Content(contentPath);
  public bool IsLocalUrl(string? url)=>inner.IsLocalUrl(url);
  public string? Link(string? routeName,object? values)=>inner.Link(routeName,values);
  public string? RouteUrl(UrlRouteContext routeContext)=>inner.RouteUrl(routeContext);
 }
}
