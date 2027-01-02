using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Areas.Tickets.Models;
using Sigav.Models.Navegacion;
namespace Sigav.Services.Tickets;
/// <summary>Documento que quien atiende deja al solicitante. Tipo: certificado, documento, vacaciones o archivo.</summary>
public record DocumentoEntregado(string Tipo,int Id,string Nombre,string Detalle,DateTimeOffset Fecha);
public partial class TicketsService
{
    private IQueryable<ThCertificado> CertificadosTicket(int ticketId)=>db.ThCertificados.AsNoTracking().Where(c=>!c.Anulado&&db.ThSolicitudes.Any(s=>s.Id==c.SolicitudId&&s.TicketId==ticketId));
    private IQueryable<ThDocumento> DocumentosTicket(int ticketId)=>db.ThDocumentos.AsNoTracking().Where(d=>d.Estado==EstadoDocumento.Aprobado&&db.ThSolicitudes.Any(s=>s.DocumentoId==d.Id&&s.TicketId==ticketId));
    // Son documentos personales: los abre quien los pidió o quien tiene permiso sobre ellos en Talento Humano.
    private async Task<bool> AbreCertificado(TkTicket t)=>t.SolicitanteId==UsuarioId||await nav.PuedeAsync("th.certificados",AccionPermiso.Imprimir);
    private async Task<bool> AbreDocumento(TkTicket t)=>t.SolicitanteId==UsuarioId||await nav.PuedeAsync("th.documentos");
    /// <summary>Todo lo que se entregó en el caso. <paramref name="visibles"/> son los adjuntos que la sesión ya puede ver.</summary>
    public async Task<List<DocumentoEntregado>> Entregados(TkTicket t,IEnumerable<TkAdjunto> visibles)
    {
        var lista=visibles.Where(a=>EsEntrega(t,a)).Select(a=>new DocumentoEntregado("archivo",a.Id,a.Nombre,(a.Bytes/1024d).ToString("N1")+" KB",a.Fecha)).ToList();
        if(await AbreCertificado(t))lista.AddRange((await CertificadosTicket(t.Id).Select(c=>new{c.Id,c.Titulo,c.Numero,c.Fecha}).ToListAsync()).Select(c=>new DocumentoEntregado("certificado",c.Id,c.Titulo,c.Numero,c.Fecha)));
        if(await AbreDocumento(t))lista.AddRange((await DocumentosTicket(t.Id).Select(d=>new{d.Id,d.Titulo,d.NombreOriginal,d.Fecha}).ToListAsync()).Select(d=>new DocumentoEntregado("documento",d.Id,d.Titulo,d.NombreOriginal,d.Fecha)));
        if(t.SolicitanteId==UsuarioId&&await nav.PuedeAsync("th.portal",AccionPermiso.Imprimir))
            lista.AddRange((await db.ThVacaciones.AsNoTracking().Where(v=>v.Estado==EstadoNovedad.Aprobada&&v.Empleado.UsuarioId==UsuarioId&&db.Set<TkGestionLaboral>().Any(g=>g.TicketId==t.Id&&g.VacacionId==v.Id)).Select(v=>new{v.Id,v.Inicio,v.Fin,v.Fecha}).ToListAsync()).Select(v=>new DocumentoEntregado("vacaciones",v.Id,"Comunicación de vacaciones",$"{v.Inicio:dd/MM/yyyy} al {v.Fin:dd/MM/yyyy}",v.Fecha)));
        return lista.OrderByDescending(d=>d.Fecha).ToList();
    }
    /// <summary>Lo que adjunta quien atiende, salvo lo interno, es una entrega; lo del solicitante es evidencia.</summary>
    public static bool EsEntrega(TkTicket t,TkAdjunto a)=>!a.Interno&&a.AutorId!=t.SolicitanteId;
    public async Task<ThCertificado> CertificadoEntregado(int id,int certificadoId)
    {
        var t=await Obtener(id);
        return await AbreCertificado(t)?await CertificadosTicket(id).SingleOrDefaultAsync(c=>c.Id==certificadoId)??throw new TicketException(404,"Documento no encontrado."):throw new TicketException(404,"Documento no encontrado.");
    }
    public async Task<ThDocumento> DocumentoEntregado(int id,int documentoId)
    {
        var t=await Obtener(id);
        return await AbreDocumento(t)?await DocumentosTicket(id).SingleOrDefaultAsync(d=>d.Id==documentoId)??throw new TicketException(404,"Documento no encontrado."):throw new TicketException(404,"Documento no encontrado.");
    }
    /// <summary>Quien atiende puede entregar documentos mientras el caso no esté cerrado ni cancelado, aunque ya lo haya resuelto.</summary>
    public static bool AdmiteEntrega(TkTicket t,bool gestiona)=>!EstadosTicket.Final(t.Estado)||gestiona&&t.Estado==EstadosTicket.Resuelto;
}
