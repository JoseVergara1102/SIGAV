using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Areas.Tickets.Models;
using Sigav.Models.Navegacion;
using Sigav.Services.TalentoHumano;
namespace Sigav.Services.Tickets;
public partial class TicketsService
{
    private Task<bool> LaboralPendiente(int ticketId)=>SincronizacionGestion.LaboralPendiente(db,ticketId);
    private async Task CompletarGestionLaboral(GestionIntegradaTicket m,TkTicket t,bool abierto,bool gestiona)
    {
        var novedades=await nav.PuedeAsync("th.novedades");var vacaciones=await nav.PuedeAsync("th.vacaciones");
        foreach(var g in await db.TkGestionesLaborales.AsNoTracking().Include(g=>g.Ausencia).Include(g=>g.Vacacion).Where(g=>g.TicketId==t.Id).OrderBy(g=>g.Id).ToListAsync())
        {
            if(g.Ausencia is{} a&&novedades)m.Referencias.Add(new($"Novedad laboral · {RelojTh.Fecha(a.Inicio)} a {RelojTh.Fecha(a.Fin)}",a.Estado.ToString(),"TalentoHumano","Novedades","Index",a.EmpleadoId){Parametro="empleadoId"});
            if(g.Vacacion is{} v&&vacaciones)m.Referencias.Add(new($"Vacaciones · {v.Inicio:dd/MM/yyyy} a {v.Fin:dd/MM/yyyy}",v.Estado.ToString(),"TalentoHumano","Vacaciones","Index",v.EmpleadoId){Parametro="empleadoId"});
        }
        m.ProcesoPendiente=await LaboralPendiente(t.Id);
        if(!abierto||!gestiona||m.ProcesoPendiente)return;
        m.RegistrarNovedad=novedades&&await nav.PuedeAsync("th.novedades",AccionPermiso.Crear);
        m.RegistrarVacaciones=vacaciones&&await nav.PuedeAsync("th.vacaciones",AccionPermiso.Crear);
        if(!m.RegistrarNovedad&&!m.RegistrarVacaciones)return;
        m.EmpleadoId=await db.ThEmpleados.Where(e=>e.UsuarioId==t.SolicitanteId&&e.Activo).Select(e=>(int?)e.Id).SingleOrDefaultAsync();
        if(m.RegistrarNovedad)m.Motivos=await db.ThMotivos.AsNoTracking().Where(x=>x.Activo).OrderBy(x=>x.Nombre).ToListAsync();
        // Las fechas pedidas al radicar quedan en la descripción; se proponen para no digitarlas de nuevo.
        var fechas=Regex.Match(t.Descripcion,@"Fechas solicitadas: (\d{2}/\d{2}/\d{4}) a (\d{2}/\d{2}/\d{4})",RegexOptions.RightToLeft);
        if(fechas.Success&&DateOnly.TryParseExact(fechas.Groups[1].Value,"dd/MM/yyyy",CultureInfo.InvariantCulture,DateTimeStyles.None,out var desde)&&DateOnly.TryParseExact(fechas.Groups[2].Value,"dd/MM/yyyy",CultureInfo.InvariantCulture,DateTimeStyles.None,out var hasta)){m.Desde=desde;m.Hasta=hasta;}
        m.ServicioCodigo=await db.TkCategorias.Where(c=>c.Id==t.CategoriaId).Select(c=>c.ServicioCodigo).SingleAsync();
    }
    private async Task<TkTicket> ExigirLaboral(int id,string modulo,byte[] version)
    {
        var t=await Obtener(id,true);Abierto(t);
        if(await AreaCodigo(t)!="TH"||!await Gestiona(t)||!await nav.PuedeAsync(modulo,AccionPermiso.Crear))throw new TicketException(403,"El registro requiere atender el ticket de Talento Humano y permiso para crear en el proceso laboral.");
        if(await LaboralPendiente(id))throw new TicketException(400,"El ticket ya tiene un registro laboral pendiente de decisión.");
        Version(t,version);return t;
    }
    private void Vincular(TkTicket t,TkGestionLaboral gestion,string evento)
    {
        gestion.Ticket=t;gestion.UsuarioId=UsuarioId;db.TkGestionesLaborales.Add(gestion);
        if(t.Estado is EstadosTicket.Nuevo or EstadosTicket.Asignado)t.Estado=EstadosTicket.Atencion;
        Evento(t,evento);
    }
    public async Task RegistrarNovedadLaboral(int id,AusenciaEntrada x,byte[] version)
    {
        await using var tx=db.Database.CurrentTransaction==null?await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable):null;await BloquearRelaciones();
        var t=await ExigirLaboral(id,"th.novedades",version);await AutoAsignar(t);
        try{Vincular(t,new(){Ausencia=await new TalentoHumanoService(db,nav).PrepararAusencia(x)},"Novedad laboral registrada; pendiente de aprobación en Talento Humano.");}
        catch(ReglaThException e){throw new TicketException(400,e.Message);}
        await Guardar();if(tx!=null)await tx.CommitAsync();
    }
    public async Task RegistrarVacacionesLaboral(int id,ThVacacion x,byte[] version)
    {
        await using var tx=db.Database.CurrentTransaction==null?await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable):null;await BloquearRelaciones();
        var t=await ExigirLaboral(id,"th.vacaciones",version);await AutoAsignar(t);
        try{Vincular(t,new(){Vacacion=await new GestionLaboralService(db,new TalentoHumanoService(db,nav),nav).PrepararVacacion(x)},"Período de vacaciones registrado; pendiente de aprobación en Talento Humano.");}
        catch(ReglaThException e){throw new TicketException(400,e.Message);}
        await Guardar();if(tx!=null)await tx.CommitAsync();
    }
    public async Task<bool> RecibeNovedades()
    {
        var area=await db.TkAreas.Where(a=>a.Codigo=="TH"&&a.Activa).Select(a=>(int?)a.Id).SingleOrDefaultAsync();
        return area!=null&&await PuedeCrearEn(area.Value)&&await db.ParametrosSistema.AnyAsync(p=>p.RecibirTickets);
    }
    /// <summary>Novedad reportada por el colaborador: un ticket de Talento Humano con su registro pendiente ya vinculado.</summary>
    public async Task<int> ReportarNovedadPortal(AusenciaEntrada x,int empleadoId)
    {
        await using var tx=db.Database.CurrentTransaction==null?await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable):null;await BloquearRelaciones();
        x.EmpleadoId=empleadoId;var ausencia=await new TalentoHumanoService(db,nav).PrepararAusencia(x);
        var motivo=await db.ThMotivos.Where(m=>m.Id==x.MotivoId).Select(m=>m.Codigo).SingleAsync();
        var servicio=motivo switch{"INCAPACIDAD" or "ENFERMEDAD"=>"th.incapacidades","VACACIONES"=>"th.vacaciones",_=>"th.permisos"};
        var categoria=await db.TkCategorias.AsNoTracking().SingleOrDefaultAsync(c=>c.ServicioCodigo==servicio&&c.Activa&&c.Area.Activa)??throw new TicketException(400,"El servicio laboral no está configurado en la mesa de servicio.");
        var prioridad=await db.TkPrioridades.Where(p=>p.Activa).OrderBy(p=>p.Nombre=="Normal"?0:1).ThenBy(p=>p.Nivel).Select(p=>p.Id).FirstOrDefaultAsync();
        // La observación personal queda en el registro laboral; no se copia al ticket.
        var id=await Crear(new TicketEntrada{AreaId=categoria.AreaId,CategoriaId=categoria.Id,PrioridadId=prioridad,Titulo="Novedad laboral reportada desde el portal",Descripcion="El colaborador reportó una novedad desde su portal. Consulta y decide el registro laboral vinculado.",FechaDesde=DateOnly.FromDateTime(x.Inicio),FechaHasta=DateOnly.FromDateTime(x.Fin)});
        db.TkGestionesLaborales.Add(new(){TicketId=id,Ausencia=ausencia,UsuarioId=UsuarioId});
        await db.SaveChangesAsync();if(tx!=null)await tx.CommitAsync();return id;
    }
}
