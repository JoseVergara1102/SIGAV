using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Data;
using Sigav.Security;
using Sigav.Services;
namespace Sigav.ViewComponents;
public record BuscadorEquipoVista(string Campo,string Modulo,string Id,int? Valor,string Texto,bool Obligatorio);
public class EquipoBuscadorViewComponent(SigavSeguridadContext db,NavegacionService nav):ViewComponent
{
 public async Task<IViewComponentResult> InvokeAsync(string campo="EquipoId",int? valor=null,bool obligatorio=true)
 {
  var modulo=HttpContext.GetEndpoint()?.Metadata.GetOrderedMetadata<ModuloAttribute>().LastOrDefault()?.Codigo??"";
  if(!new[]{"af.sistemas","af.mantenimiento","af.biomedica"}.Any(p=>modulo.StartsWith(p))||!await nav.PuedeAsync(modulo))return Content("");
  if(ViewContext.ViewData.ModelState.TryGetValue(campo,out var s)&&int.TryParse(s.AttemptedValue,out var id))valor=id;
  var texto=valor>0?await db.AfEquipos.Where(e=>e.Id==valor).Select(e=>e.Codigo+" · "+e.Nombre+" · "+(e.Serie??"Sin serie")).SingleOrDefaultAsync():null;
  return View(new BuscadorEquipoVista(campo,modulo,"af-equipo-"+Guid.NewGuid().ToString("N"),valor,texto??"Ningún equipo elegido",obligatorio));
 }
}
