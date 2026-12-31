using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.Tickets.Models;
using Sigav.Data;
using Sigav.Security;
using Sigav.Models.Navegacion;
namespace Sigav.Areas.Configuracion.Controllers;
[Area("Configuracion"),Modulo("cfg.parametros")]
public class ParametrosController(SigavSeguridadContext db):Controller
{
    [HttpGet] public async Task<IActionResult> Index()=>View(await db.ParametrosSistema.AsNoTracking().SingleAsync());
    [HttpPost,Permiso(AccionPermiso.Editar)] public async Task<IActionResult> Index(SistemaParametros entrada)
    {
        if(entrada.Version is not{Length:8})ModelState.AddModelError("","Recarga la página antes de guardar.");if(!ModelState.IsValid)return View(entrada);
        var x=await db.ParametrosSistema.SingleAsync();if(!x.Version.SequenceEqual(entrada.Version))return Conflict("Los parámetros cambiaron. Recarga la página.");db.Entry(x).Property(p=>p.Version).OriginalValue=entrada.Version;
        x.SesionMinutos=entrada.SesionMinutos;x.MaxArchivoMb=entrada.MaxArchivoMb;x.MaxAdjuntosTicket=entrada.MaxAdjuntosTicket;x.ReaperturaDias=entrada.ReaperturaDias;x.RecibirTickets=entrada.RecibirTickets;x.NombreMesa=entrada.NombreMesa.Trim();x.CorreoSoporte=entrada.CorreoSoporte?.Trim();x.MensajePortal=entrada.MensajePortal.Trim();
        x.ResultadosBusqueda=entrada.ResultadosBusqueda;x.UmbralSelectorBusqueda=entrada.UmbralSelectorBusqueda;x.LongitudMinimaClave=entrada.LongitudMinimaClave;x.HorizontePreventivosDias=entrada.HorizontePreventivosDias;x.GenerarUsuariosColaboradores=entrada.GenerarUsuariosColaboradores;x.GenerarUsuariosMasivo=entrada.GenerarUsuariosMasivo;x.AdministradorElimina=entrada.AdministradorElimina;
        x.ManejaNominaContratos=entrada.ManejaNominaContratos;x.DiasContratosPorVencer=entrada.DiasContratosPorVencer;x.DiasContratosInicio=entrada.DiasContratosInicio;x.DiasAvisoLicencias=entrada.DiasAvisoLicencias;x.DiasVencimientosActivos=entrada.DiasVencimientosActivos;x.SemanasCicloTurnos=entrada.SemanasCicloTurnos;x.AusenciasBajanMeta=entrada.AusenciasBajanMeta;x.SabadoHabilVacaciones=entrada.SabadoHabilVacaciones;
        try{await db.SaveChangesAsync();}catch(DbUpdateConcurrencyException){return Conflict("La configuración cambió. Recarga la página.");}
        TempData["Mensaje"]="Parámetros generales actualizados.";return RedirectToAction(nameof(Index));
    }
}
