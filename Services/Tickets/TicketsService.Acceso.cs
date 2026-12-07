using Microsoft.EntityFrameworkCore;
using Sigav.Areas.Tickets.Models;
using Sigav.Models.Navegacion;
namespace Sigav.Services.Tickets;
public partial class TicketsService
{
    private Task<List<TkRolArea>>? accesosRol;
    private Task<bool>? globalRol;
    private Task<List<TkRolArea>> Accesos()=>accesosRol??=CargarAccesos();
    private async Task<List<TkRolArea>> CargarAccesos()
    {
        var rol=await nav.RolActualAsync();
        return rol==null?[]:await db.TkRolesAreas.AsNoTracking().Include(x=>x.Area).Where(x=>x.RolId==rol).ToListAsync();
    }
    private Task<bool> Global()=>globalRol??=CargarGlobal();
    private async Task<bool> CargarGlobal()
    {
        var rol=await nav.RolActualAsync();
        return rol!=null&&await nav.PuedeAsync("tk.global")&&await nav.PuedeAsync("tk.bandeja")&&await db.TkPoliticasRol.AnyAsync(x=>x.RolId==rol&&x.AdministradorGlobal);
    }
    public async Task<bool> PuedeCrearEn(int areaId)=>await nav.PuedeAsync("tk.mis",AccionPermiso.Crear)&&(await Global()||(await Accesos()).Any(x=>x.AreaId==areaId&&x.Perfil!=PerfilesTicket.Ninguno&&x.PuedeCrear));
    public async Task<bool> Atiende(TkTicket t)=>await nav.PuedeAsync("tk.bandeja",AccionPermiso.Editar)&&(await Global()||(await Accesos()).Any(x=>x.AreaId==t.AreaId&&PerfilesTicket.Atiende(x.Perfil)));
    public async Task<bool> Administra(TkTicket t)=>await nav.PuedeAsync("tk.bandeja",AccionPermiso.Editar)&&(await Global()||(await Accesos()).Any(x=>x.AreaId==t.AreaId&&x.Perfil==PerfilesTicket.Administrador));
    public async Task<bool> Coordina(TkTicket t)=>await nav.PuedeAsync("tk.bandeja",AccionPermiso.Editar)&&(await Global()||(await Accesos()).Any(x=>x.AreaId==t.AreaId&&x.Perfil==PerfilesTicket.Administrador&&x.PuedeAsignar));
    public async Task<bool> VerInternos(TkTicket t)=>await nav.PuedeAsync("tk.bandeja")&&(await Global()||(await Accesos()).Any(x=>x.AreaId==t.AreaId&&PerfilesTicket.Atiende(x.Perfil)&&x.VerInternos));
    private async Task<bool> PropietarioConEdicion(TkTicket t)=>t.SolicitanteId==UsuarioId&&await nav.PuedeAsync("tk.mis",AccionPermiso.Editar)&&(await Global()||(await Accesos()).Any(x=>x.AreaId==t.AreaId&&x.Perfil!=PerfilesTicket.Ninguno));
    public async Task<bool> Gestiona(TkTicket t)=>await Atiende(t)&&(await Administra(t)||t.AsignadoId==UsuarioId||t.AsignadoId==null&&await Disponible(UsuarioId,t.AreaId));
    public async Task<bool> Responde(TkTicket t)=>await Gestiona(t)||await PropietarioConEdicion(t);
    public async Task<bool> Cancela(TkTicket t)=>await PropietarioConEdicion(t)&&await nav.PuedeAsync("tk.mis",AccionPermiso.Anular)||await Gestiona(t)&&await nav.PuedeAsync("tk.bandeja",AccionPermiso.Anular)&&(await Global()||(await Accesos()).Any(x=>x.AreaId==t.AreaId&&PerfilesTicket.Atiende(x.Perfil)&&x.Cancelar));
    private async Task<bool> Transfiere(int areaId)=>await Global()||(await Accesos()).Any(x=>x.AreaId==areaId&&x.Perfil==PerfilesTicket.Administrador&&x.PuedeAsignar&&x.PuedeTransferir);
    private async Task<int[]> AreasConsulta()=> (await Accesos()).Where(x=>PerfilesTicket.ConsultaArea(x.Perfil)).Select(x=>x.AreaId).ToArray();
    private async Task<int[]> AreasIndicadoresPermitidas(bool exportar=false)=> (await Accesos()).Where(x=>PerfilesTicket.ConsultaArea(x.Perfil)&&x.VerIndicadores&&(!exportar||x.Exportar)).Select(x=>x.AreaId).ToArray();
    private async Task<IQueryable<TkTicket>> ConsultaIndicadores(bool exportar=false)
    {
        if(!await nav.PuedeAsync("tk.indicadores",exportar?AccionPermiso.Exportar:AccionPermiso.Consultar))throw new TicketException(403,"No tienes permiso para consultar o exportar indicadores.");
        var global=await Global();var areas=await AreasIndicadoresPermitidas(exportar);
        return (await Consulta()).Where(t=>global||areas.Contains(t.AreaId));
    }
    private async Task<bool> ModuloGlobalActivo()
    {
        var todos=await nav.CatalogoAsync();var actual=todos.FirstOrDefault(x=>x.Codigo=="tk.global");var visitados=new HashSet<int>();
        while(actual!=null&&visitados.Add(actual.Id)){if(!actual.Activo||!actual.Implementado)return false;if(actual.PadreId==null)return true;actual=todos.FirstOrDefault(x=>x.Id==actual.PadreId);}return false;
    }
    public async Task<List<AgenteTicketOpcion>> AgentesAsignables(IEnumerable<int> areasSolicitadas)
    {
        var areas=areasSolicitadas.Distinct().ToArray();var globalActivo=await ModuloGlobalActivo();
        var usuarios=await db.Usuarios.AsNoTracking().Where(u=>u.estado&&u.Rol.estado&&db.Permisos.Any(p=>p.RolId==u.idRol&&p.Modulo.Codigo=="tk.bandeja"&&p.Consultar&&p.Editar)&&(db.TkRolesAreas.Any(a=>a.RolId==u.idRol&&areas.Contains(a.AreaId)&&(a.Perfil==PerfilesTicket.Agente||a.Perfil==PerfilesTicket.Administrador))||globalActivo&&db.TkPoliticasRol.Any(p=>p.RolId==u.idRol&&p.AdministradorGlobal)&&db.Permisos.Any(p=>p.RolId==u.idRol&&p.Modulo.Codigo=="tk.global"&&p.Consultar))).Select(u=>new{u.idCliente,u.nombre,u.usuario,u.idRol}).ToListAsync();
        var roles=await db.TkRolesAreas.AsNoTracking().Where(a=>areas.Contains(a.AreaId)&&(a.Perfil==PerfilesTicket.Agente||a.Perfil==PerfilesTicket.Administrador)).Select(a=>new{a.RolId,a.AreaId}).ToListAsync();
        var globales=globalActivo?await db.TkPoliticasRol.Where(p=>p.AdministradorGlobal&&db.Permisos.Any(n=>n.RolId==p.RolId&&n.Modulo.Codigo=="tk.global"&&n.Consultar)).Select(p=>p.RolId).ToListAsync():[];
        var pausados=await db.TkAgentes.AsNoTracking().Where(a=>areas.Contains(a.AreaId)&&!a.Activo).Select(a=>new{a.UsuarioId,a.AreaId}).ToListAsync();
        var ids=usuarios.Select(u=>u.idCliente).ToArray();
        var cargas=await db.TkTickets.Where(t=>t.AsignadoId!=null&&ids.Contains(t.AsignadoId.Value)&&areas.Contains(t.AreaId)&&t.Estado!=EstadosTicket.Resuelto&&t.Estado!=EstadosTicket.Cerrado&&t.Estado!=EstadosTicket.Cancelado).GroupBy(t=>new{t.AreaId,t.AsignadoId}).Select(g=>new{g.Key.AreaId,g.Key.AsignadoId,Total=g.Count()}).ToListAsync();
        return areas.SelectMany(area=>usuarios.Where(u=>(globales.Contains(u.idRol)||roles.Any(r=>r.RolId==u.idRol&&r.AreaId==area))&&!pausados.Any(p=>p.UsuarioId==u.idCliente&&p.AreaId==area)).Select(u=>new AgenteTicketOpcion(u.idCliente,u.nombre??u.usuario,area,cargas.FirstOrDefault(c=>c.AsignadoId==u.idCliente&&c.AreaId==area)?.Total??0))).OrderBy(x=>x.Abiertos).ThenBy(x=>x.Nombre).ToList();
    }
    private async Task<bool> Disponible(int usuarioId,int areaId)=>!await db.TkAgentes.AnyAsync(x=>x.UsuarioId==usuarioId&&x.AreaId==areaId&&!x.Activo);
    private async Task AutoAsignar(TkTicket t){if(t.AsignadoId==null&&await Disponible(UsuarioId,t.AreaId))t.AsignadoId=UsuarioId;}
}
