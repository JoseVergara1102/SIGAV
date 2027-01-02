using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Areas.Tickets.Models;
using Sigav.Data;
namespace Sigav.Services.Tickets;

public static class SincronizacionSolicitudTh
{
 public static async Task Responder(SigavSeguridadContext db, ThSolicitudDocumento solicitud, int usuarioId)
 {
  if (solicitud.TicketId == null) return;
  await ControlDependenciasTicket.Bloquear(db);
  if(await ControlDependenciasTicket.Incompletas(db,solicitud.TicketId.Value))throw new TalentoHumano.ReglaThException("Completa las dependencias obligatorias del ticket antes de finalizar la solicitud.");
  if(await SincronizacionGestion.LaboralPendiente(db,solicitud.TicketId.Value))throw new TalentoHumano.ReglaThException("El ticket tiene un registro laboral pendiente. Apruébalo o anúlalo antes de responder la solicitud.");
  var t = await db.TkTickets.SingleAsync(t => t.Id == solicitud.TicketId);
  if (!await db.TkAreas.AnyAsync(a => a.Id == t.AreaId && a.Codigo == "TH")) throw new TalentoHumano.ReglaThException("La solicitud fue trasladada a otra área. Revisa el ticket antes de responder.");
  if (t.Estado == EstadosTicket.Cancelado) throw new TalentoHumano.ReglaThException("El ticket fue cancelado y no admite una respuesta documental.");
  var texto = solicitud.Respuesta ?? "Solicitud atendida por Talento Humano.";
  if (solicitud.DocumentoId != null) texto += " Descárgalo en este ticket, en «Documentos entregados», o en tu portal del colaborador.";
  db.TkMensajes.Add(new() { TicketId = t.Id, AutorId = usuarioId, Cuerpo = texto });
  db.TkEventos.Add(new() { TicketId = t.Id, AutorId = usuarioId, Detalle = "Solicitud atendida desde Talento Humano." });
  t.Estado = EstadosTicket.Resuelto; t.Resuelto = DateTimeOffset.UtcNow; t.PrimeraRespuesta ??= t.Resuelto; t.Actualizado = DateTimeOffset.UtcNow;
 }
}
