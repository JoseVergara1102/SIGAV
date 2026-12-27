using Microsoft.AspNetCore.Mvc;
using Sigav.Areas.Tickets.Models;
using Sigav.Security;
using Sigav.Services.Tickets;
namespace Sigav.Areas.Tickets.Controllers;
[Area("Tickets"),AccesoSesion,ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public class ConocimientoController(TicketsService tickets):Controller
{
    [HttpGet] public async Task<IActionResult> Index(string? buscar,int? areaId,int pagina=1)=>View(await tickets.Conocimiento(buscar,areaId,pagina));
    [HttpGet] public async Task<IActionResult> Detalle(int id)=>View(await tickets.LeerConocimiento(id));
    [HttpGet] public async Task<IActionResult> Editar(int id=0)
    {
        var opciones=await tickets.OpcionesConocimiento();if(opciones.Areas.Count==0)return Forbid();
        var articulo=id==0?new TkConocimiento():await tickets.LeerConocimiento(id);
        if(id>0&&!opciones.Areas.Any(a=>a.Id==articulo.AreaId))return Forbid();
        ViewBag.Opciones=opciones;return View(articulo);
    }
    [HttpPost] public async Task<IActionResult> Editar(TkConocimiento entrada)
    {
        if(ModelState.IsValid)try{return RedirectToAction(nameof(Detalle),new{id=await tickets.GuardarConocimiento(entrada)});}catch(TicketException e)when(e.Status==400){ModelState.AddModelError("",e.Message);}
        ViewBag.Opciones=await tickets.OpcionesConocimiento();return View(entrada);
    }
}
