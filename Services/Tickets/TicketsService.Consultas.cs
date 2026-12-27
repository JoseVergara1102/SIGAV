using Microsoft.EntityFrameworkCore;
using Sigav.Areas.Tickets.Models;
namespace Sigav.Services.Tickets;
public partial class TicketsService
{
    public async Task<List<TkArea>> AreasIndicadores(bool exportar=false)
    {
        var visibles=await ConsultaIndicadores(exportar);var global=await Global();var permitidas=await AreasIndicadoresPermitidas(exportar);
        return await db.TkAreas.AsNoTracking().Where(a=>(global||permitidas.Contains(a.Id))&&(a.Activa||visibles.Any(t=>t.AreaId==a.Id))).OrderBy(a=>a.Nombre).ToListAsync();
    }
    private static IQueryable<TkTicket> Ficha(IQueryable<TkTicket> q)=>q.Include(t=>t.Area).Include(t=>t.Categoria).Include(t=>t.Prioridad).Include(t=>t.Solicitante).Include(t=>t.Asignado).Include(t=>t.Sede).Include(t=>t.Dependencia).Include(t=>t.TipoSolicitud);
    public async Task<TicketsLista> Listar(bool bandeja,string? buscar,string? estado,int? areaId,int? prioridadId,bool vencidos,int pagina,bool mios=false)
    {
        var q=await Consulta(propios:!bandeja,bandeja:bandeja);
        if(bandeja&&mios)q=q.Where(t=>t.AsignadoId==UsuarioId);
        if(!string.IsNullOrWhiteSpace(buscar)){buscar=buscar.Trim();var numero=buscar.StartsWith("TK-")?buscar.Split('-').Last():buscar;int.TryParse(numero,out var id);q=q.Where(t=>t.Titulo.Contains(buscar)||t.Id==id);}
        if(EstadosTicket.Todos.Contains(estado))q=q.Where(t=>t.Estado==estado);
        if(areaId!=null)q=q.Where(t=>t.AreaId==areaId);if(prioridadId!=null)q=q.Where(t=>t.PrioridadId==prioridadId);
        if(vencidos){var ahora=DateTimeOffset.UtcNow;q=q.Where(t=>t.Estado!=EstadosTicket.Resuelto&&t.Estado!=EstadosTicket.Cerrado&&t.Estado!=EstadosTicket.Cancelado&&t.VenceResolucion<ahora);}
        var total=await q.CountAsync();pagina=Math.Clamp(pagina,1,Math.Max(1,(total+14)/15));
        var accesibles=await (await Consulta(propios:!bandeja,bandeja:bandeja)).Select(t=>t.AreaId).Distinct().ToListAsync();
        var areas=bandeja&&!await Global()?await AreasConsulta():null;
        return new(await Ficha(q).OrderBy(t=>t.Estado==EstadosTicket.Cerrado||t.Estado==EstadosTicket.Cancelado||t.Estado==EstadosTicket.Resuelto).ThenByDescending(t=>t.Prioridad.Nivel).ThenBy(t=>t.VenceResolucion).ThenBy(t=>t.Id).Skip((pagina-1)*15).Take(15).ToListAsync(),total,pagina,bandeja,buscar,estado,areaId,prioridadId,vencidos,await db.TkAreas.AsNoTracking().Where(a=>(areas==null||areas.Contains(a.Id))&&(a.Activa||accesibles.Contains(a.Id))).OrderBy(a=>a.Nombre).ToListAsync(),await db.TkPrioridades.AsNoTracking().OrderBy(p=>p.Nivel).ToListAsync());
    }
    public async Task<TicketDetalle> Detalle(int id)
    {
        var t=await Ficha(await Consulta()).SingleOrDefaultAsync(x=>x.Id==id)??throw new TicketException(404,"No se encontró el ticket.");
        var interno=await VerInternos(t);var asigna=await Coordina(t);
        var permitidas=new List<int>{t.AreaId};
        if(asigna&&await Transfiere(t.AreaId))foreach(var a in await db.TkAreas.Where(a=>a.Activa).Select(a=>a.Id).ToListAsync())if(await Transfiere(a))permitidas.Add(a);
        var agentes=asigna?await AgentesAsignables(permitidas):[];
        var opciones=await Opciones(permitidas.Distinct().ToArray());
        if(!opciones.Areas.Any(x=>x.Id==t.AreaId))opciones.Areas.Add(t.Area);
        if(!opciones.Categorias.Any(x=>x.Id==t.CategoriaId))opciones.Categorias.Add(t.Categoria);
        if(!opciones.Prioridades.Any(x=>x.Id==t.PrioridadId))opciones.Prioridades.Add(t.Prioridad);
        return new(t,await db.TkMensajes.AsNoTracking().Include(x=>x.Autor).Where(x=>x.TicketId==id&&(!x.Interno||interno)).OrderBy(x=>x.Fecha).ThenBy(x=>x.Id).ToListAsync(),await db.TkEventos.AsNoTracking().Include(x=>x.Autor).Where(x=>x.TicketId==id).OrderByDescending(x=>x.Fecha).ThenByDescending(x=>x.Id).ToListAsync(),await db.TkAdjuntos.AsNoTracking().Where(x=>x.TicketId==id&&(!x.Interno||interno)).OrderBy(x=>x.Fecha).ToListAsync(),await Gestiona(t),asigna,await Responde(t),t.SolicitanteId==UsuarioId,opciones,agentes,interno,await Cancela(t));
    }
    public async Task<TicketPanel> Panel()
    {
        var atencion=await nav.PuedeAsync("tk.bandeja");
        // El panel operativo usa las mismas áreas que la bandeja, sin sumar solicitudes personales a otras áreas.
        var q=await Consulta(propios:!atencion,bandeja:atencion);
        var alcance="Tus solicitudes";
        if(atencion)
        {
            if(await Global())alcance="Todas las áreas · Administración global";
            else
            {
                var areas=await AreasConsulta();
                var nombres=await db.TkAreas.AsNoTracking().Where(a=>areas.Contains(a.Id)).OrderBy(a=>a.Nombre).Select(a=>a.Nombre).ToListAsync();
                alcance=nombres.Count>0?string.Join(" · ",nombres):"Sin áreas de atención autorizadas";
            }
        }
        var ahora=DateTimeOffset.UtcNow;var abiertos=q.Where(t=>t.Estado!=EstadosTicket.Resuelto&&t.Estado!=EstadosTicket.Cerrado&&t.Estado!=EstadosTicket.Cancelado);
        var fechaLocal=ahora.ToOffset(TimeSpan.FromHours(-5));var mes=new DateTimeOffset(fechaLocal.Year,fechaLocal.Month,1,0,0,0,TimeSpan.FromHours(-5));var limite=ahora.AddHours(24);
        return new(await q.CountAsync(),await abiertos.CountAsync(),await abiertos.CountAsync(t=>t.VenceResolucion<ahora),await q.CountAsync(t=>t.Estado==EstadosTicket.Espera),await Ficha(q).OrderByDescending(t=>t.Actualizado).Take(8).ToListAsync(),await db.ParametrosSistema.AsNoTracking().SingleAsync()){
         EsAtencion=atencion,Alcance=alcance,
         SinAsignar=await abiertos.CountAsync(t=>t.AsignadoId==null),SinRespuesta=await abiertos.CountAsync(t=>t.PrimeraRespuesta==null),RespuestaVencida=await abiertos.CountAsync(t=>t.PrimeraRespuesta==null&&t.VenceRespuesta<ahora),PorVencer=await abiertos.CountAsync(t=>t.VenceResolucion>=ahora&&t.VenceResolucion<=limite),RadicadosMes=await q.CountAsync(t=>t.Creado>=mes&&t.Creado<=ahora),ResueltosMes=await q.CountAsync(t=>(t.Estado==EstadosTicket.Resuelto||t.Estado==EstadosTicket.Cerrado)&&t.Resuelto>=mes&&t.Resuelto<=ahora),Prioritarios=await Ficha(abiertos).OrderBy(t=>t.VenceResolucion).ThenByDescending(t=>t.Prioridad.Nivel).ThenBy(t=>t.Creado).Take(6).ToListAsync()
        };
    }
    public async Task<List<IndicadorArea>> Indicadores(DateTime? desde,DateTime? hasta,int? areaId,bool exportar=false)
    {
        var m=await Auditoria(desde,hasta,areaId,exportar);
        return m.Areas.Select(x=>new IndicadorArea(x.AreaId,x.Area,x.Total,x.Abiertos,x.Resueltos,x.Cancelados,x.Vencidos,x.RespuestaCumplida,x.Respondidos,x.ResolucionCumplida,x.MinutosRespuesta,x.MinutosResolucion,x.Satisfaccion,x.Valorados)).ToList();
    }
}
