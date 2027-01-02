using Microsoft.AspNetCore.Authorization;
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
    [HttpGet,Permiso(AccionPermiso.Crear)] public async Task<IActionResult> Registrar(string? codigoArea=null,string? referencia=null)
    {
        // Los módulos abren la radicación con su área y el activo ya indicados; el usuario puede cambiarlos.
        var opciones=await tickets.Opciones();
        return View(new TicketFormulario(new(){AreaId=opciones.Areas.FirstOrDefault(a=>a.Codigo==codigoArea)?.Id??0,ReferenciaActivo=referencia?.Trim() is {Length:>0 and <=80} r?r:null},opciones));
    }
    [HttpPost,Permiso(AccionPermiso.Crear),RequestSizeLimit(55*1024*1024),RequestFormLimits(MultipartBodyLengthLimit=55*1024*1024)]
    public async Task<IActionResult> Registrar(TicketEntrada entrada)
    {
        if(ModelState.IsValid)try{return RedirectToAction(nameof(Detalle),new{id=await tickets.Crear(entrada)});}catch(TicketException e)when(e.Status==400){ModelState.AddModelError("",e.Message);}
        return View(new TicketFormulario(entrada,await tickets.Opciones()));
    }
    [HttpGet,AccesoSesion] public async Task<IActionResult> Detalle(int id){var model=await tickets.Detalle(id);HttpContext.Items["Sigav.ModuloActual"]=model.EsSolicitante?"tk.mis":"tk.bandeja";return View(model);}
    private async Task<IActionResult> Ejecutar(int id,Func<Task> operacion){if(!ModelState.IsValid)return BadRequest(new ValidationProblemDetails(ModelState));await operacion();return RedirectToAction(nameof(Detalle),new{id});}
    [HttpGet,AccesoSesion,ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)] public async Task<IActionResult> BuscarEquipos(int id,string? buscar)=>Json(await tickets.BuscarEquiposGestion(id,buscar));
    [HttpGet,AccesoSesion,ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)] public async Task<IActionResult> OrdenesEquipo(int id,int equipoId)=>Json(await tickets.OrdenesEquipoGestion(id,equipoId));
    [HttpPost,AccesoSesion] public Task<IActionResult> VincularEquipo(int id,int equipoId,int? ordenId,byte[] version)=>Ejecutar(id,()=>tickets.VincularEquipoGestion(id,equipoId,ordenId,version));
    [HttpPost,AccesoSesion] public Task<IActionResult> CrearOrden(int id,int tecnicoId,DateOnly fecha,string descripcion,byte[] version,Sigav.Areas.ActivoFijo.Models.TipoMantenimientoAf tipo=Sigav.Areas.ActivoFijo.Models.TipoMantenimientoAf.Correctivo)=>Ejecutar(id,()=>tickets.CrearOrdenGestion(id,tecnicoId,fecha,descripcion,version,tipo));
    [HttpPost,AccesoSesion] public Task<IActionResult> RegistrarActivo(int id,ActivoTicketEntrada x,byte[] version)=>Ejecutar(id,()=>tickets.RegistrarActivoGestion(id,x,version));
    [HttpPost,AccesoSesion] public Task<IActionResult> RetirarEquipo(int id,string motivo,byte[] version)=>Ejecutar(id,()=>tickets.RetirarEquipoGestion(id,motivo,version));
    [HttpPost,AccesoSesion] public Task<IActionResult> CrearGestionCalidad(int id,string tipo,byte[] version)=>Ejecutar(id,()=>tickets.CrearGestionCalidad(id,tipo,version));
    [HttpPost,AccesoSesion] public Task<IActionResult> RegistrarNovedad(int id,Sigav.Areas.TalentoHumano.Models.AusenciaEntrada novedad,byte[] version)=>Ejecutar(id,()=>tickets.RegistrarNovedadLaboral(id,novedad,version));
    [HttpPost,AccesoSesion] public Task<IActionResult> RegistrarVacaciones(int id,[Bind("EmpleadoId,CausacionInicio,CausacionFin,Inicio,Fin,Reintegro,SabadoLaboral,Observaciones",Prefix="vacaciones")]Sigav.Areas.TalentoHumano.Models.ThVacacion vacaciones,byte[] version)
    {
        // Las navegaciones no se envían; solo se validan los datos del formulario.
        foreach(var clave in new[]{"vacaciones.Empleado","vacaciones.RegistradoPor","vacaciones.DiasHabiles"})ModelState.Remove(clave);
        return Ejecutar(id,()=>tickets.RegistrarVacacionesLaboral(id,vacaciones,version));
    }
    [HttpPost,AccesoSesion] public Task<IActionResult> Derivar(int id,int categoriaId,string titulo,string descripcion,bool obligatoria,byte[] version)=>Ejecutar(id,()=>tickets.Derivar(id,categoriaId,titulo,descripcion,obligatoria,version));
    [HttpPost,AccesoSesion] public Task<IActionResult> Responder(int id,string cuerpo,bool interno,byte[] version)=>Ejecutar(id,()=>tickets.Responder(id,cuerpo,interno,version));
    [HttpPost,AccesoSesion] public Task<IActionResult> Asignar(int id,int areaId,int categoriaId,int prioridadId,int? asignadoId,byte[] version)=>Ejecutar(id,()=>tickets.Asignar(id,areaId,categoriaId,prioridadId,asignadoId,version));
    [HttpPost,AccesoSesion] public Task<IActionResult> Estado(int id,string accion,string nota,byte[] version)=>Ejecutar(id,()=>tickets.Estado(id,accion,nota,version));
    [HttpPost,Elimina,AccesoSesion,Authorize(Roles="Administrador")] public async Task<IActionResult> Eliminar(int id,byte[] version)
    {
        if(!ModelState.IsValid)return BadRequest(new ValidationProblemDetails(ModelState));
        TempData["Mensaje"]="Ticket "+await tickets.Eliminar(id,version)+" eliminado.";
        return RedirectToAction("Index","Bandeja");
    }
    [HttpPost,AccesoSesion] public Task<IActionResult> Calificar(int id,int valor,string? comentario,byte[] version)=>Ejecutar(id,()=>tickets.Calificar(id,valor,comentario,version));
    [HttpPost,AccesoSesion] public Task<IActionResult> Recibir(int id,byte[] version)=>Ejecutar(id,()=>tickets.Recibir(id,version));
    [HttpPost,AccesoSesion] public Task<IActionResult> Reevaluar(int id,int? tipoSolicitudId,int impacto,int urgencia,bool riesgo,int prioridadId,string motivo,byte[] version)=>Ejecutar(id,()=>tickets.Reevaluar(id,tipoSolicitudId,impacto,urgencia,riesgo,prioridadId,motivo,version));
    [HttpGet,AccesoSesion,ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)] public async Task<IActionResult> BuscarRelacion(int id,string? buscar)=>Json(await tickets.BuscarRelacion(id,buscar));
    [HttpPost,AccesoSesion] public Task<IActionResult> Relacionar(int id,int relacionadoId,bool obligatoria,string motivo,byte[] version)=>Ejecutar(id,()=>tickets.Relacionar(id,relacionadoId,obligatoria,motivo,version));
    [HttpPost,AccesoSesion] public Task<IActionResult> RetirarRelacion(int id,int relacionId,string motivo,byte[] version)=>Ejecutar(id,()=>tickets.RetirarRelacion(id,relacionId,motivo,version));
    [HttpGet,Permiso(AccionPermiso.Crear),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)] public async Task<IActionResult> Evaluar(int areaId,int categoriaId,int prioridadId=0,int impacto=2,int urgencia=2,bool riesgo=false,int? situacionServicio=null,bool alternativaDisponible=false,int? tipoSolicitudId=null)
    {
        if(!ModelState.IsValid)return BadRequest(new ValidationProblemDetails(ModelState));
        return Json(await tickets.Previsualizar(areaId,categoriaId,prioridadId,impacto,urgencia,riesgo,situacionServicio,alternativaDisponible,tipoSolicitudId));
    }
    [HttpPost,AccesoSesion,RequestSizeLimit(55*1024*1024),RequestFormLimits(MultipartBodyLengthLimit=55*1024*1024)] public Task<IActionResult> Adjuntar(int id,List<IFormFile> archivos,bool interno,byte[] version)=>Ejecutar(id,()=>tickets.Adjuntar(id,archivos,interno,version));
    [HttpGet,AccesoSesion] public async Task<IActionResult> Archivo(int id,int adjuntoId,bool imagen=false)
    {
        var(a,ruta)=await tickets.Archivo(id,adjuntoId);Response.Headers.CacheControl="no-store";Response.Headers["X-Content-Type-Options"]="nosniff";
        if(imagen&&a.Tipo is "image/png" or "image/jpeg")return PhysicalFile(ruta,a.Tipo);
        return PhysicalFile(ruta,"application/octet-stream",a.Nombre);
    }
    /// <summary>Certificado o carta que Talento Humano emitió para este caso: PDF para guardar o vista para imprimir.</summary>
    [HttpGet,AccesoSesion] public async Task<IActionResult> Certificado(int id,int certificadoId,[FromServices]Sigav.Services.TalentoHumano.IPdfCertificado pdf,bool ver=false)
    {
        var c=await tickets.CertificadoEntregado(id,certificadoId);Response.Headers.CacheControl="private, no-store";
        if(!ver)try{return File(await pdf.Generar(ControllerContext,c,HttpContext.RequestAborted),"application/pdf",c.Numero+".pdf");}
            // Sin generador de PDF en el servidor, la vista permite guardarlo desde el navegador.
            catch(Sigav.Services.TalentoHumano.ReglaThException){}
        return View("~/Areas/TalentoHumano/Views/Certificados/Imprimir.cshtml",Sigav.Services.TalentoHumano.GestionLaboralService.Impresion(c));
    }
    [HttpGet,AccesoSesion] public async Task<IActionResult> Documento(int id,int documentoId,[FromServices]Sigav.Services.TalentoHumano.ArchivoThService archivos)
    {
        var d=await tickets.DocumentoEntregado(id,documentoId);var ruta=archivos.Ruta(d);if(!System.IO.File.Exists(ruta))throw new TicketException(404,"El archivo no está disponible.");
        Response.Headers.CacheControl="private, no-store";Response.Headers["X-Content-Type-Options"]="nosniff";return PhysicalFile(ruta,d.TipoContenido,d.NombreOriginal);
    }
}
[Area("Tickets"),Modulo("tk.bandeja")]
public class BandejaController(TicketsService tickets):Controller
{
    [HttpGet,ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)] public async Task<IActionResult> Seguimiento(int? areaId,string? etapa,int pagina=1)=>View(await tickets.Seguimiento(areaId,etapa,pagina));
    [HttpGet,ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)] public async Task<IActionResult> Kanban(string? buscar,int? areaId,bool mios=false)=>View(await tickets.Kanban(buscar,areaId,mios));
    [HttpGet] public async Task<IActionResult> Index(string? buscar,string? estado,int? areaId,int? prioridadId,bool vencidos=false,int pagina=1,bool mios=false)=>View("~/Areas/Tickets/Views/Casos/Index.cshtml",(await tickets.Listar(true,buscar,estado,areaId,prioridadId,vencidos,pagina,mios)) with{Mios=mios});
}
[Area("Tickets"),Modulo("tk.dashboard")]
public class PanelController(TicketsService tickets):Controller
{
    [HttpGet] public async Task<IActionResult> Index()=>View(await tickets.Panel());
}
