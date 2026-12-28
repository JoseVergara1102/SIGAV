using Microsoft.EntityFrameworkCore;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Areas.Tickets.Models;
namespace Sigav.Services.Tickets;
public partial class TicketsService
{
    /// <summary>Elimina definitivamente un caso. El controlador limita la acción al rol Administrador.
    /// Los registros de otros módulos (órdenes, novedades, certificados, Calidad) se conservan sin el vínculo.</summary>
    public async Task<string> Eliminar(int id,byte[] version)
    {
        List<TkAdjunto> adjuntos;string codigo;
        await using(var tx=await db.Database.BeginTransactionAsync())
        {
            await BloquearRelaciones();
            var t=await Obtener(id,true);Version(t,version);codigo=t.Codigo;
            // Mismas condiciones que la cancelación: no dejar órdenes, novedades o gestiones de Calidad abiertas sin su caso.
            await SincronizacionGestion.ComprobarProcesos(db,t,"cancelar");

            foreach(var r in await db.TkRelacionesTicket.Where(r=>r.PrincipalId==id||r.RelacionadoId==id).ToListAsync())
            {
                if(r.Activa)db.TkEventos.Add(new(){TicketId=r.PrincipalId==id?r.RelacionadoId:r.PrincipalId,AutorId=UsuarioId,Detalle="Un caso vinculado fue eliminado por administración; se retiró la relación."});
                db.TkRelacionesTicket.Remove(r);
            }
            db.Set<AfVinculoTicket>().RemoveRange(await db.Set<AfVinculoTicket>().IgnoreQueryFilters().Where(v=>v.TicketId==id).ToListAsync());
            db.TkGestionesLaborales.RemoveRange(await db.TkGestionesLaborales.Where(g=>g.TicketId==id).ToListAsync());
            foreach(var v in await db.CalVinculos.Where(v=>v.Fuente=="ticket"&&v.OrigenId==id&&!v.Retirado).ToListAsync())
            {v.Retirado=true;v.MotivoRetiro="El ticket de origen fue eliminado por administración.";v.RetiradoPor=UsuarioId.ToString();v.RetiradoEn=DateTimeOffset.UtcNow;}
            var solicitud=await db.ThSolicitudes.SingleOrDefaultAsync(s=>s.TicketId==id);
            if(solicitud!=null)
            {
                // Una solicitud con documento emitido es soporte laboral: solo se desvincula.
                if(solicitud.DocumentoId!=null||await db.ThCertificados.AnyAsync(c=>c.SolicitudId==solicitud.Id))
                {solicitud.TicketId=null;if(solicitud.Estado=="Pendiente")solicitud.Estado="Anulada";}
                else db.ThSolicitudes.Remove(solicitud);
            }
            adjuntos=await db.TkAdjuntos.Where(a=>a.TicketId==id).ToListAsync();db.TkAdjuntos.RemoveRange(adjuntos);
            db.TkMensajes.RemoveRange(await db.TkMensajes.Where(m=>m.TicketId==id).ToListAsync());
            db.TkEventos.RemoveRange(await db.TkEventos.Where(e=>e.TicketId==id).ToListAsync());
            db.TkTickets.Remove(t);
            await Guardar();await tx.CommitAsync();
        }
        // Los archivos se borran después de confirmar; uno bloqueado no debe presentar como fallida la eliminación.
        foreach(var a in adjuntos)try{BorrarPreparados([a]);}catch(Exception e)when(e is IOException or UnauthorizedAccessException){}
        return codigo;
    }
}
