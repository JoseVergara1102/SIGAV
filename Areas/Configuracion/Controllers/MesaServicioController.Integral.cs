using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.Tickets.Models;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services.Tickets;
namespace Sigav.Areas.Configuracion.Controllers;
public partial class MesaServicioController
{
    [HttpGet] public async Task<IActionResult> Integral()=>View(new MesaIntegralConfiguracion(
        await db.TkAreas.AsNoTracking().OrderBy(a=>a.Nombre).ToListAsync(),
        await db.TkCategorias.AsNoTracking().OrderBy(c=>c.Nombre).ToListAsync(),
        await db.TkPrioridades.AsNoTracking().OrderBy(p=>p.Nivel).ToListAsync(),
        await db.TkTiposSolicitud.AsNoTracking().OrderBy(t=>t.Nombre).ToListAsync(),
        await db.TkReglasServicio.AsNoTracking().Include(r=>r.Area).Include(r=>r.Categoria).Include(r=>r.Prioridad).OrderBy(r=>r.Area.Nombre).ThenBy(r=>r.Prioridad.Nivel).ToListAsync(),
        await db.TkMatrizPrioridades.AsNoTracking().Include(r=>r.Area).Include(r=>r.Prioridad).OrderBy(r=>r.Area.Nombre).ThenBy(r=>r.Impacto).ThenBy(r=>r.Urgencia).ToListAsync(),
        await nav.PuedeAsync("cfg.tickets",AccionPermiso.Crear)&&await nav.PuedeAsync("cfg.tickets",AccionPermiso.Editar),await nav.PuedeAsync("cfg.tickets",AccionPermiso.Editar)));
    private async Task<IActionResult> GuardarIntegral(Func<Task> operacion)
    {
        var resultado=await Guardar(operacion);
        return resultado is RedirectToActionResult?RedirectToAction(nameof(Integral)):resultado;
    }
    [HttpPost,Permiso(AccionPermiso.Editar)] public Task<IActionResult> Tipo(TkTipoSolicitud entrada)=>GuardarIntegral(async()=>{
        await Nuevo(entrada.Id);
        if(string.IsNullOrWhiteSpace(entrada.Codigo)||string.IsNullOrWhiteSpace(entrada.Nombre))throw new TicketException(400,"Completa el código y nombre del tipo.");
        var x=entrada.Id==0?new TkTipoSolicitud():await db.TkTiposSolicitud.SingleOrDefaultAsync(t=>t.Id==entrada.Id)??throw new TicketException(404,"Tipo no encontrado.");
        if(x.Id>0){Version(x,entrada.Version);if(x.Codigo!=entrada.Codigo.Trim())throw new TicketException(400,"El código del tipo es estable.");}else db.TkTiposSolicitud.Add(x);
        x.Codigo=entrada.Codigo.Trim();x.Nombre=entrada.Nombre.Trim();x.Activo=entrada.Activo;
    });
    [HttpPost,Permiso(AccionPermiso.Editar)] public Task<IActionResult> Regla(TkReglaServicio entrada)=>GuardarIntegral(async()=>{
        await Nuevo(entrada.Id);
        if(entrada.ResolucionMinutos<entrada.RespuestaMinutos)throw new TicketException(400,"La solución debe tener un plazo igual o mayor al de primera respuesta.");
        if(!await db.TkAreas.AnyAsync(a=>a.Id==entrada.AreaId)||!await db.TkPrioridades.AnyAsync(p=>p.Id==entrada.PrioridadId&&(!entrada.Activa||p.Activa)))throw new TicketException(400,"Selecciona un área y prioridad válidas.");
        if(entrada.CategoriaId!=null&&!await db.TkCategorias.AnyAsync(c=>c.Id==entrada.CategoriaId&&c.AreaId==entrada.AreaId))throw new TicketException(400,"La categoría debe pertenecer al área.");
        var x=entrada.Id==0?new TkReglaServicio{AreaId=entrada.AreaId,CategoriaId=entrada.CategoriaId,PrioridadId=entrada.PrioridadId}:await db.TkReglasServicio.SingleOrDefaultAsync(r=>r.Id==entrada.Id)??throw new TicketException(404,"Acuerdo no encontrado.");
        if(x.Id>0){Version(x,entrada.Version);if(x.AreaId!=entrada.AreaId||x.CategoriaId!=entrada.CategoriaId||x.PrioridadId!=entrada.PrioridadId)throw new TicketException(400,"El acuerdo conserva su ámbito. Crea otro para una combinación diferente.");}else db.TkReglasServicio.Add(x);
        x.RespuestaMinutos=entrada.RespuestaMinutos;x.ResolucionMinutos=entrada.ResolucionMinutos;x.Activa=entrada.Activa;
    });
    [HttpPost,Permiso(AccionPermiso.Editar)] public Task<IActionResult> Matriz(TkMatrizPrioridad entrada)=>GuardarIntegral(async()=>{
        await Nuevo(entrada.Id);
        if(!await db.TkAreas.AnyAsync(a=>a.Id==entrada.AreaId)||!await db.TkPrioridades.AnyAsync(p=>p.Id==entrada.PrioridadId&&(!entrada.Activa||p.Activa)))throw new TicketException(400,"Selecciona un área y prioridad válidas.");
        if(entrada.Activa&&!await db.TkSlas.AnyAsync(s=>s.AreaId==entrada.AreaId&&s.PrioridadId==entrada.PrioridadId)&&!await db.TkReglasServicio.AnyAsync(s=>s.AreaId==entrada.AreaId&&s.PrioridadId==entrada.PrioridadId&&s.Activa&&s.CategoriaId==null))throw new TicketException(400,"Configura primero un SLA general del área para esta prioridad.");
        var x=entrada.Id==0?new TkMatrizPrioridad{AreaId=entrada.AreaId,Impacto=entrada.Impacto,Urgencia=entrada.Urgencia}:await db.TkMatrizPrioridades.SingleOrDefaultAsync(r=>r.Id==entrada.Id)??throw new TicketException(404,"Regla no encontrada.");
        if(x.Id>0){Version(x,entrada.Version);if(x.AreaId!=entrada.AreaId||x.Impacto!=entrada.Impacto||x.Urgencia!=entrada.Urgencia)throw new TicketException(400,"La regla conserva su combinación de impacto y urgencia.");}else db.TkMatrizPrioridades.Add(x);
        x.PrioridadId=entrada.PrioridadId;x.Activa=entrada.Activa;
    });
}
