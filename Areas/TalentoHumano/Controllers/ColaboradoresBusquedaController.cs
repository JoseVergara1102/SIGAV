using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Security;
using Sigav.Services.TalentoHumano;
namespace Sigav.Areas.TalentoHumano.Controllers;
[Area("TalentoHumano"),AccesoSesion,ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public class ColaboradoresBusquedaController(BusquedaColaboradoresService buscador):Controller
{
 [HttpGet]public async Task<IActionResult> Buscar(string modulo,string? q,int pagina=1,bool soloActivos=true,bool conCuenta=false,bool valorUsuario=false)
 {
  if(!await buscador.Autorizado(modulo??""))return Forbid();
  q=q?.Trim()??"";
  if(q.Length>80||pagina<1||pagina>10000)return BadRequest();
  var consulta=buscador.Consulta(soloActivos,conCuenta||valorUsuario);
  foreach(var parte in q.Split(' ',StringSplitOptions.RemoveEmptyEntries).Take(6))consulta=consulta.Where(e=>(e.Nombres+" "+e.Apellidos).Contains(parte)||e.NumeroIdentificacion.Contains(parte));
  var total=await consulta.CountAsync();
  var tamano=(await HttpContext.RequestServices.GetRequiredService<Sigav.Services.ConfiguracionBusqueda>().Obtener()).Resultados;
  var items=await BusquedaColaboradoresService.Opciones(consulta.OrderBy(e=>e.Nombres).ThenBy(e=>e.Apellidos).ThenBy(e=>e.Id).Skip((pagina-1)*tamano).Take(tamano),valorUsuario).ToListAsync();
  return Json(new{items,pagina,total,tamano,hayMas=pagina*tamano<total});
 }
}
