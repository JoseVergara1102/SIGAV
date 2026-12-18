using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services;
using Sigav.Services.TalentoHumano;
namespace Sigav.ViewComponents;
public class ColaboradorBuscadorViewComponent(BusquedaColaboradoresService buscador,NavegacionService nav):ViewComponent
{
 public async Task<IViewComponentResult> InvokeAsync(string campo="EmpleadoId",int? valor=null,bool multiple=false,bool soloActivos=true,bool conCuenta=false,bool valorUsuario=false,bool obligatorio=true,string textoVacio="Ningún colaborador elegido",string? modulo=null)
 {
  modulo??=HttpContext.GetEndpoint()?.Metadata.GetOrderedMetadata<ModuloAttribute>().LastOrDefault()?.Codigo
   ??await nav.ResolverCodigo(ViewContext.RouteData.Values["area"]?.ToString(),ViewContext.RouteData.Values["controller"]?.ToString()??"",ViewContext.RouteData.Values["action"]?.ToString()??"")??"";
  if(!await buscador.Autorizado(modulo))return Content("");
  var valores=Array.Empty<string>();
  if(ViewContext.ViewData.ModelState.TryGetValue(campo,out var estado))valores=estado.RawValue is string[] lista?lista:(estado.AttemptedValue??"").Split(',');
  else if(valor.HasValue)valores=[valor.Value.ToString()];
  var ids=valores.Select(v=>int.TryParse(v,out var id)?id:0).Where(id=>id>0).Distinct().Take(multiple?200:1).ToList();
  var consulta=buscador.Consulta(false,valorUsuario).Where(e=>valorUsuario?ids.Contains(e.UsuarioId!.Value):ids.Contains(e.Id));
  var elegidos=ids.Count==0?[]:await BusquedaColaboradoresService.Opciones(consulta,valorUsuario).ToListAsync();
  foreach(var id in ids.Where(id=>!elegidos.Any(e=>e.Id==id)))elegidos.Add(new(id,"Colaborador no disponible","","",null,false));
  return View(new BuscadorColaboradorVista{Campo=campo,Modulo=modulo,Identificador="colaborador-"+Guid.NewGuid().ToString("N"),Multiple=multiple,SoloActivos=soloActivos,ConCuenta=conCuenta,ValorUsuario=valorUsuario,Obligatorio=obligatorio,TextoVacio=textoVacio,Elegidos=elegidos});
 }
}
