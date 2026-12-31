using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.Configuracion.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services.TalentoHumano;
namespace Sigav.Areas.Configuracion.Controllers;
[Area("Configuracion"), Modulo("cfg.institucion")]
public class InstitucionController(SigavSeguridadContext db, ILogger<InstitucionController> logger, ArchivoThService archivos) : Controller
{
    [HttpGet, Permiso(AccionPermiso.Consultar)]
    public async Task<IActionResult> Index()
    {
        var i=await db.Instituciones.AsNoTracking().OrderBy(i=>i.Id).FirstAsync();
        return View(new InstitucionEdicion { Nombre=i.Nombre,Sigla=i.Sigla,Lema=i.Lema,Logo=i.Logo,
            CodigoPrestador=i.CodigoPrestador,Nit=i.Nit,Direccion=i.Direccion,Telefono=i.Telefono,Web=i.Web,Email=i.Email,
            ColorPrimario=i.ColorPrimario,ColorSidebar=i.ColorSidebar,Version=Convert.ToBase64String(i.Version) });
    }
    [HttpPost, Permiso(AccionPermiso.Editar),RequestSizeLimit(3*1024*1024)]
    public async Task<IActionResult> Index(InstitucionEdicion x)
    {
        if(!string.IsNullOrEmpty(x.Web)&&(!Uri.TryCreate(x.Web,UriKind.Absolute,out var web)||web.Scheme is not "http" and not "https"))ModelState.AddModelError(nameof(x.Web),"Ingresa una dirección web HTTP o HTTPS.");
        if(!string.IsNullOrEmpty(x.Logo) && (!System.Text.RegularExpressions.Regex.IsMatch(x.Logo,@"^/images/[A-Za-z0-9/_.-]+\.(svg|png|jpg|jpeg)$",System.Text.RegularExpressions.RegexOptions.IgnoreCase) || x.Logo.Contains("..")))
            ModelState.AddModelError(nameof(x.Logo),"Usa una imagen local en /images/, sin rutas externas ni segmentos '..'.");
        try
        {
            var actual=await db.Instituciones.OrderBy(i=>i.Id).FirstAsync();
            if(!CatalogoModulosController.TryVersion(x.Version,out var version)) ModelState.AddModelError("","Recarga el formulario antes de guardar.");
            if(ModelState.IsValid)
            {
                db.Entry(actual).Property(i=>i.Version).OriginalValue=version;
                actual.Nombre=x.Nombre.Trim();actual.Sigla=x.Sigla.Trim();actual.Lema=string.IsNullOrWhiteSpace(x.Lema)?null:x.Lema.Trim();actual.Logo=x.Logo;
                if(x.ArchivoLogo!=null)actual.Logo=await archivos.GuardarLogo(x.ArchivoLogo);
                if(!string.IsNullOrEmpty(actual.Logo))await archivos.Logo(actual.Logo);
                actual.CodigoPrestador=x.CodigoPrestador;actual.Nit=x.Nit;actual.Direccion=x.Direccion;actual.Telefono=x.Telefono;actual.Web=x.Web;actual.Email=x.Email;
                actual.ColorPrimario=x.ColorPrimario;actual.ColorSidebar=x.ColorSidebar;
                await db.SaveChangesAsync();TempData["Mensaje"]="Información institucional actualizada.";return RedirectToAction(nameof(Index));
            }
        }
        catch(DbUpdateConcurrencyException) { ViewData["Error"]="Otro usuario cambió la configuración. Recarga la página."; }
        catch(ReglaThException ex) { ModelState.AddModelError("",ex.Message);ViewData["Error"]=ex.Message; }
        catch(Exception ex) when(ErroresDatos.EsError(ex)) { logger.LogError(ex,"Error guardando institución.");ViewData["Error"]="No se pudo guardar la configuración institucional."; }
        return View(x);
    }
}

