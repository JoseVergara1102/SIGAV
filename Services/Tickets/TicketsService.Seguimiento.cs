using Microsoft.EntityFrameworkCore;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Areas.Tickets.Models;
namespace Sigav.Services.Tickets;
public partial class TicketsService
{
    /// <summary>Vista única de los casos vigentes de las áreas autorizadas, con su proceso y siguiente paso.</summary>
    public async Task<SeguimientoTickets> Seguimiento(int? areaId,string? etapa,int pagina=1)
    {
        var ahora=DateTimeOffset.UtcNow;
        var vigentes=(await Consulta(bandeja:true)).Where(t=>t.Estado!=EstadosTicket.Cerrado&&t.Estado!=EstadosTicket.Cancelado);
        var filas=await vigentes.GroupBy(t=>new{t.AreaId,t.Area.Codigo,t.Area.Nombre}).Select(g=>new AreaSeguimiento(g.Key.AreaId,g.Key.Codigo,g.Key.Nombre,
            g.Count(t=>(t.Estado==EstadosTicket.Nuevo||t.Estado==EstadosTicket.Asignado)&&t.Recibido==null),
            g.Count(t=>t.Estado==EstadosTicket.Atencion||(t.Estado==EstadosTicket.Nuevo||t.Estado==EstadosTicket.Asignado)&&t.Recibido!=null),
            g.Count(t=>t.Estado==EstadosTicket.Espera),
            g.Count(t=>t.Estado==EstadosTicket.Resuelto),
            g.Count(t=>t.Estado!=EstadosTicket.Resuelto&&t.VenceResolucion<ahora))).ToListAsync();
        // Las áreas autorizadas sin casos vigentes también se muestran, en cero.
        var global=await Global();var permitidas=await AreasConsulta();
        var areas=(await db.TkAreas.AsNoTracking().Where(a=>a.Activa&&(global||permitidas.Contains(a.Id))).ToListAsync())
            .Where(a=>!filas.Any(f=>f.AreaId==a.Id)).Select(a=>new AreaSeguimiento(a.Id,a.Codigo,a.Nombre,0,0,0,0,0)).Concat(filas).OrderBy(a=>a.Area).ToList();
        var q=vigentes;if(areaId!=null)q=q.Where(t=>t.AreaId==areaId);
        var filtro=RecorridoTicket.Filtro(etapa);if(filtro!=null)q=q.Where(filtro);else etapa=null;
        var total=await q.CountAsync();pagina=Math.Clamp(pagina,1,Math.Max(1,(total+14)/15));
        var tickets=await Ficha(q).OrderBy(t=>t.Estado==EstadosTicket.Resuelto).ThenByDescending(t=>t.RiesgoAsistencial).ThenBy(t=>t.VenceResolucion).ThenBy(t=>t.Id).Skip((pagina-1)*15).Take(15).ToListAsync();
        var procesos=await Procesos(tickets);var ids=tickets.Select(t=>t.Id).ToArray();
        var apoyos=await db.TkRelacionesTicket.Where(r=>r.Activa&&r.Obligatoria&&ids.Contains(r.PrincipalId)&&r.Relacionado.Estado!=EstadosTicket.Resuelto&&r.Relacionado.Estado!=EstadosTicket.Cerrado).GroupBy(r=>r.PrincipalId).Select(g=>new{g.Key,Total=g.Count()}).ToDictionaryAsync(g=>g.Key,g=>g.Total);
        return new(areas,tickets.Select(t=>
        {
            var proceso=procesos.GetValueOrDefault(t.Id);
            return new CasoSeguimiento(t,proceso.Texto??"Sin proceso vinculado",RecorridoTicket.Siguiente(t,apoyos.GetValueOrDefault(t.Id),proceso.Pendiente));
        }).ToList(),total,pagina,areaId,etapa);
    }
    /// <summary>Apoyos obligatorios sin resolver. Solo la cantidad: el caso de la otra área puede no ser visible.</summary>
    public Task<int> ApoyosPendientes(int id)=>db.TkRelacionesTicket.CountAsync(r=>r.Activa&&r.Obligatoria&&r.PrincipalId==id&&r.Relacionado.Estado!=EstadosTicket.Resuelto&&r.Relacionado.Estado!=EstadosTicket.Cerrado);
    // El detalle del proceso exige el permiso de su módulo; sin él no se informa nada de su contenido.
    private async Task<Dictionary<int,(string? Texto,bool Pendiente)>> Procesos(List<TkTicket> tickets)
    {
        var resultado=new Dictionary<int,(string?,bool)>();var ids=tickets.Select(t=>t.Id).ToArray();if(ids.Length==0)return resultado;
        var codigos=tickets.ToDictionary(t=>t.Id,t=>t.Area.Codigo);
        foreach(var v in await db.Set<AfVinculoTicket>().AsNoTracking().Include(v=>v.Equipo).Include(v=>v.Orden).Where(v=>ids.Contains(v.TicketId)).ToListAsync())
        {
            var prefijo=SincronizacionGestion.Prefijo(codigos[v.TicketId]);
            if(prefijo==null||SincronizacionGestion.Especialidad(codigos[v.TicketId])!=v.Equipo.Especialidad)continue;
            if(v.Orden!=null&&await nav.PuedeAsync(prefijo+".mantenimientos"))resultado[v.TicketId]=($"Orden MT-{v.Orden.Id:D6} · {v.Orden.Estado}",v.Orden.Estado is EstadoMantenimientoAf.Programado or EstadoMantenimientoAf.EnCurso);
            else if(await nav.PuedeAsync(prefijo+".inventario"))resultado[v.TicketId]=("Activo "+v.Equipo.Codigo,false);
        }
        foreach(var v in await db.CalVinculos.AsNoTracking().Include(v=>v.Registro).Where(v=>v.Fuente=="ticket"&&v.Sincronizar&&!v.Retirado&&ids.Contains(v.OrigenId)).ToListAsync())
            if(await nav.PuedeAsync("cal."+v.Registro.Tipo))resultado[v.OrigenId]=("Calidad "+v.Registro.Codigo+" · "+v.Registro.Estado,v.Registro.Estado is not "Cerrado" and not "Anulado");
        foreach(var g in await db.TkGestionesLaborales.AsNoTracking().Include(g=>g.Ausencia).Include(g=>g.Vacacion).Where(g=>ids.Contains(g.TicketId)).OrderBy(g=>g.Id).ToListAsync())
        {
            var estado=g.Ausencia?.Estado??g.Vacacion!.Estado;
            if(await nav.PuedeAsync(g.AusenciaId!=null?"th.novedades":"th.vacaciones"))resultado[g.TicketId]=((g.AusenciaId!=null?"Novedad laboral":"Vacaciones")+" · "+estado,estado==EstadoNovedad.Pendiente);
        }
        return resultado;
    }
}
