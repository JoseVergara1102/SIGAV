using Microsoft.AspNetCore.Mvc;
using Sigav.Areas.Tickets.Models;
using Sigav.Services.Tickets;
using Sigav.Security;
using Sigav.Models.Navegacion;
namespace Sigav.Areas.Tickets.Controllers;
[Area("Tickets"),Modulo("tk.mis")]
public class CasosController(TicketsService tickets):Controller
{
    [HttpGet] public async Task<IActionResult> Index(string? buscar,string? estado,int? areaId,int? prioridadId,bool vencidos=false,int pagina=1)=>View(await tickets.Listar(false,buscar,estado,areaId,prioridadId,vencidos,pagina));
    [HttpGet,Permiso(AccionPermiso.Crear)] public async Task<IActionResult> Registrar()=>View(new TicketFormulario(new(),await tickets.Opciones()));
    [HttpPost,Permiso(AccionPermiso.Crear),RequestSizeLimit(55*1024*1024),RequestFormLimits(MultipartBodyLengthLimit=55*1024*1024)]
    public async Task<IActionResult> Registrar(TicketEntrada entrada)
    {
        if(ModelState.IsValid)try{return RedirectToAction(nameof(Detalle),new{id=await tickets.Crear(entrada)});}catch(TicketException e)when(e.Status==400){ModelState.AddModelError("",e.Message);}
        return View(new TicketFormulario(entrada,await tickets.Opciones()));
    }
    [HttpGet,AccesoSesion] public async Task<IActionResult> Detalle(int id){var model=await tickets.Detalle(id);HttpContext.Items["Sigav.ModuloActual"]=model.EsSolicitante?"tk.mis":"tk.bandeja";return View(model);}
    private async Task<IActionResult> Ejecutar(int id,Func<Task> operacion){if(!ModelState.IsValid)return BadRequest(new ValidationProblemDetails(ModelState));await operacion();return RedirectToAction(nameof(Detalle),new{id});}
    [HttpPost,AccesoSesion] public Task<IActionResult> Responder(int id,string cuerpo,bool interno,byte[] version)=>Ejecutar(id,()=>tickets.Responder(id,cuerpo,interno,version));
    [HttpPost,AccesoSesion] public Task<IActionResult> Asignar(int id,int areaId,int categoriaId,int prioridadId,int? asignadoId,byte[] version)=>Ejecutar(id,()=>tickets.Asignar(id,areaId,categoriaId,prioridadId,asignadoId,version));
    [HttpPost,AccesoSesion] public Task<IActionResult> Estado(int id,string accion,string nota,byte[] version)=>Ejecutar(id,()=>tickets.Estado(id,accion,nota,version));
    [HttpPost,AccesoSesion] public Task<IActionResult> Calificar(int id,int valor,string? comentario,byte[] version)=>Ejecutar(id,()=>tickets.Calificar(id,valor,comentario,version));
    [HttpPost,AccesoSesion,RequestSizeLimit(55*1024*1024),RequestFormLimits(MultipartBodyLengthLimit=55*1024*1024)] public Task<IActionResult> Adjuntar(int id,List<IFormFile> archivos,bool interno,byte[] version)=>Ejecutar(id,()=>tickets.Adjuntar(id,archivos,interno,version));
    [HttpGet,AccesoSesion] public async Task<IActionResult> Archivo(int id,int adjuntoId,bool imagen=false)
    {
        var(a,ruta)=await tickets.Archivo(id,adjuntoId);Response.Headers.CacheControl="no-store";Response.Headers["X-Content-Type-Options"]="nosniff";
        if(imagen&&a.Tipo is "image/png" or "image/jpeg")return PhysicalFile(ruta,a.Tipo);
        return PhysicalFile(ruta,"application/octet-stream",a.Nombre);
    }
}
[Area("Tickets"),Modulo("tk.bandeja")]
public class BandejaController(TicketsService tickets):Controller
{
    [HttpGet] public async Task<IActionResult> Index(string? buscar,string? estado,int? areaId,int? prioridadId,bool vencidos=false,int pagina=1)=>View("~/Areas/Tickets/Views/Casos/Index.cshtml",await tickets.Listar(true,buscar,estado,areaId,prioridadId,vencidos,pagina));
}
[Area("Tickets"),Modulo("tk.dashboard")]
public class PanelController(TicketsService tickets):Controller
{
    [HttpGet] public async Task<IActionResult> Index()=>View(await tickets.Panel());
}
