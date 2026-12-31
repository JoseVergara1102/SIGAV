using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Sigav.Data;
using Sigav.Models.Navegacion;
namespace Sigav.Services;
public class NavegacionService(SigavSeguridadContext db, IHttpContextAccessor http)
{
    private Task<List<Modulo>>? catalogo;
    private Task<Dictionary<int, PermisoRol>>? permisos;
    private Task<EntornoVista>? entorno;
    private Task<int?>? rolActual;
    private Task<string?>? nombreActual;
    private Task<bool>? administradorElimina;
    private Task<Sigav.Areas.Tickets.Models.SistemaParametros>? parametros;
    /// <summary>Parámetros generales, leídos una sola vez por solicitud.</summary>
    public Task<Sigav.Areas.Tickets.Models.SistemaParametros> ParametrosAsync()=>parametros??=db.ParametrosSistema.AsNoTracking().SingleAsync();
    /// <summary>Talento Humano › Contratos muestra la gestión de Nómina: exige el parámetro en S y acceso propio a los contratos de Nómina.</summary>
    public async Task<bool> NominaEnContratosAsync()=>(await ParametrosAsync()).ManejaNominaContratos=="S"&&await PuedeAsync("nom.contratos");
    /// <summary>Rol Administrador con el parámetro general «Puede eliminar el rol Administrador» en S.</summary>
    public Task<bool> AdministradorEliminaAsync()=>administradorElimina??=CargarAdministradorElimina();
    /// <summary>Rol Administrador con el parámetro en N. Los demás roles conservan sus propios permisos.</summary>
    public async Task<bool> EliminacionBloqueadaAsync()=>http.HttpContext?.User.IsInRole("Administrador")==true&&!await AdministradorEliminaAsync();
    private async Task<bool> CargarAdministradorElimina()=>http.HttpContext?.User.IsInRole("Administrador")==true&&await db.ParametrosSistema.AsNoTracking().AnyAsync(p=>p.AdministradorElimina=="S");
    private Task<string?> NombreUsuarioAsync()=>nombreActual??=CargarNombreUsuario();
    private async Task<string?> CargarNombreUsuario()
    {
        var nombre=await db.Usuarios.AsNoTracking().Where(u=>u.idCliente==UsuarioId).Select(u=>u.nombre).SingleOrDefaultAsync();
        return string.IsNullOrWhiteSpace(nombre)?http.HttpContext?.User.Identity?.Name:nombre.Trim();
    }
    public Task<int?> RolActualAsync()=>rolActual??=CargarRol();
    public async Task<bool> EsAuxiliarSistemasAsync()
    {
        var rol=await RolActualAsync();
        return rol.HasValue&&await db.Roles.AsNoTracking().AnyAsync(r=>r.idRol==rol.Value&&r.nombre=="Auxiliar de Sistemas");
    }
    private async Task<int?> CargarRol()=>http.HttpContext?.Items["Sigav.RolId"] is int validado?validado:await db.Usuarios.AsNoTracking().Where(u=>u.idCliente==UsuarioId&&u.estado&&u.Rol.estado).Select(u=>(int?)u.idRol).SingleOrDefaultAsync();
    public int UsuarioId => int.TryParse(http.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
    public void Invalidar() { catalogo=null; permisos=null; entorno=null; rolActual=null; nombreActual=null; administradorElimina=null; }
    public Task<List<Modulo>> CatalogoAsync() => catalogo ??= CargarCatalogo();
    private async Task<List<Modulo>> CargarCatalogo()
    {
        var modulos=await db.Modulos.AsNoTracking().OrderBy(m => m.Orden).ThenBy(m => m.Nombre).ToListAsync();
        // Compatibilidad con el enlace anterior del panel: la raíz ahora abre el inicio de sesión.
        foreach(var m in modulos.Where(m=>m.Codigo=="inicio.panel"&&m.Controlador=="Home"&&m.Accion=="Index"))m.Accion="Panel";
        // Activo fijo abre directamente el panel de Sistemas, Mantenimiento o Biomédica según los permisos del rol.
        foreach(var m in modulos.Where(m=>m.Codigo=="af.dashboard"))m.Visible=false;
        return modulos;
    }
    private Task<Dictionary<int, PermisoRol>> PermisosAsync() => permisos ??= CargarPermisos();
    private async Task<Dictionary<int, PermisoRol>> CargarPermisos()
    {
        var rol = await RolActualAsync();
        return rol == null ? [] : await db.Permisos.AsNoTracking().Where(p => p.RolId == rol).ToDictionaryAsync(p => p.ModuloId);
    }
    public async Task<bool> PuedeAsync(string codigo, AccionPermiso accion = AccionPermiso.Consultar)
    {
        if (accion == AccionPermiso.Eliminar && await EliminacionBloqueadaAsync()) return false;
        codigo=Sigav.Services.ActivoFijo.ContextoAf.Permiso(codigo,http.HttpContext);
        var all = await CatalogoAsync();
        var m = all.FirstOrDefault(x => x.Codigo == codigo);
        if (m == null || !Habilitado(m, all) || !m.Implementado) return false;
        if (Sigav.Security.AccesoModulosReservados.Reservado(m, all) && !Sigav.Security.AccesoModulosReservados.EsAdminInicial(http.HttpContext?.User)) return false;
        var grants = await PermisosAsync();
        return grants.TryGetValue(m.Id, out var p) && p.Consultar && p.Permite(accion);
    }
    private static bool Habilitado(Modulo m, List<Modulo> all)
    {
        var visitados = new HashSet<int>();
        var primero = true;
        while (true)
        {
            if (!m.Activo || (!primero && !m.Implementado) || !visitados.Add(m.Id)) return false;
            primero = false;
            if (m.PadreId == null) return true;
            var padre = all.FirstOrDefault(x => x.Id == m.PadreId);
            if (padre == null) return false;
            m = padre;
        }
    }
    public async Task<string?> ResolverCodigo(string? area, string controlador, string accion)
    {
        var all = await CatalogoAsync();
        return all.FirstOrDefault(m => string.Equals(m.Area ?? "", area ?? "", StringComparison.OrdinalIgnoreCase)
            && string.Equals(m.Controlador, controlador, StringComparison.OrdinalIgnoreCase)
            && string.Equals(m.Accion, accion, StringComparison.OrdinalIgnoreCase))?.Codigo;
    }
    public Task<EntornoVista> EntornoAsync() => entorno ??= CrearEntorno();
    public async Task<IReadOnlyList<Sigav.Models.ModuloIngreso>> ModulosIngresoAsync()
    {
        var vista=await EntornoAsync();
        return vista.Menu.Where(n=>n.Destino!=null&&Sigav.Models.ModulosSigav.Buscar(n.Modulo.Codigo)?.Disponible!=false)
            .Select(n=>Sigav.Models.ModulosSigav.Buscar(n.Modulo.Codigo)??new Sigav.Models.ModuloIngreso(n.Modulo.Codigo,n.Modulo.Nombre,n.Modulo.Icono,n.Modulo.Descripcion??"Accede a tus funciones autorizadas."))
            .ToList();
    }
    private string CookieModulo => "Sigav.Modulo."+UsuarioId;
    /// <summary>Último módulo abierto en este navegador; solo sirve para señalarlo, nunca concede acceso.</summary>
    public string? UltimoModulo => http.HttpContext?.Request.Cookies[CookieModulo];
    public void GuardarModuloSeleccionado(string? codigo)
    {
        var contexto=http.HttpContext;if(contexto==null||contexto.Response.HasStarted||UsuarioId<=0)return;
        var opciones=new CookieOptions{HttpOnly=true,Secure=contexto.Request.IsHttps,SameSite=SameSiteMode.Lax,IsEssential=true,Path=contexto.Request.PathBase.HasValue?contexto.Request.PathBase.Value!:"/"};
        if(string.IsNullOrEmpty(codigo)||codigo=="inicio")contexto.Response.Cookies.Delete(CookieModulo,opciones);
        else{opciones.Expires=DateTimeOffset.UtcNow.AddYears(1);contexto.Response.Cookies.Append(CookieModulo,codigo,opciones);}
    }
    private async Task<EntornoVista> CrearEntorno()
    {
        var all = await CatalogoAsync(); var grants = await PermisosAsync();
        var ruta = http.HttpContext?.GetRouteData().Values;
        var area = ruta?["area"]?.ToString() ?? ""; var ctrl = ruta?["controller"]?.ToString(); var action = ruta?["action"]?.ToString();
        var declarado=http.HttpContext?.Items["Sigav.ModuloActual"] as string ?? http.HttpContext?.GetEndpoint()?.Metadata.GetOrderedMetadata<Sigav.Security.ModuloAttribute>().LastOrDefault()?.Codigo;
        if(declarado!=null)declarado=Sigav.Services.ActivoFijo.ContextoAf.Permiso(declarado,http.HttpContext);
        var current = all.FirstOrDefault(m=>m.Codigo==declarado)
            ?? all.FirstOrDefault(m => (m.Area ?? "").Equals(area, StringComparison.OrdinalIgnoreCase) && string.Equals(m.Controlador,ctrl,StringComparison.OrdinalIgnoreCase) && string.Equals(m.Accion,action,StringComparison.OrdinalIgnoreCase))
            ?? all.FirstOrDefault(m => (m.Area ?? "").Equals(area, StringComparison.OrdinalIgnoreCase) && m.Controlador == ctrl);
        if(current==null&&area=="ActivoFijo")current=all.FirstOrDefault(m=>m.Codigo==http.HttpContext?.GetEndpoint()?.Metadata.GetOrderedMetadata<Sigav.Security.ModuloAttribute>().LastOrDefault()?.Codigo);
        bool Visible(Modulo m)
        {
            if (Sigav.Security.AccesoModulosReservados.Reservado(m, all) && !Sigav.Security.AccesoModulosReservados.EsAdminInicial(http.HttpContext?.User)) return false;
            if (!Habilitado(m,all)) return false;
            while (true) { if (!m.Visible) return false; if (m.PadreId == null) return true; m=all.First(p=>p.Id==m.PadreId); }
        }
        bool Autorizado(Modulo m) => grants.TryGetValue(m.Id, out var p) && p.Consultar;
        List<NodoMenu> Arbol(int? padre, HashSet<int> visitados)
        {
            var list = new List<NodoMenu>();
            foreach (var m in all.Where(m => m.PadreId == padre && Visible(m)))
            {
                if (!visitados.Add(m.Id)) continue;
                var children = Arbol(m.Id, visitados);
                if (Autorizado(m) || children.Count > 0)
                    list.Add(new NodoMenu { Modulo = m, Hijos = children, Seleccionado = current?.Id == m.Id, PuedeAbrir = Autorizado(m) && m.Implementado && !string.IsNullOrEmpty(m.Controlador) });
            }
            return list;
        }
        var crumbs = new List<Modulo>(); var seen = new HashSet<int>(); var cursor = current;
        while (cursor != null && seen.Add(cursor.Id)) { crumbs.Insert(0,cursor); cursor = all.FirstOrDefault(m => m.Id == cursor.PadreId); }
        var disponible = all.Where(m => Visible(m) && Autorizado(m) && m.Implementado && !string.IsNullOrEmpty(m.Controlador)).ToList();
        var favoritos = await db.Favoritos.AsNoTracking().Where(f => f.UsuarioId == UsuarioId).Select(f => f.ModuloId).ToListAsync();
        var menu=Arbol(null, []);
        var elegido=crumbs.FirstOrDefault()?.Codigo ?? http.HttpContext?.Request.Cookies[CookieModulo] ?? "inicio";
        if(!menu.Any(n=>n.Modulo.Codigo==elegido))elegido=menu.FirstOrDefault(n=>n.Modulo.Codigo=="inicio")?.Modulo.Codigo??menu.FirstOrDefault()?.Modulo.Codigo;
        if(crumbs.FirstOrDefault() is {} raiz&&raiz.Codigo==elegido&&http.HttpContext?.Request.Cookies[CookieModulo]!=elegido)GuardarModuloSeleccionado(elegido);
        return new EntornoVista {
            NombreUsuario = await NombreUsuarioAsync(),
            Institucion = await db.Instituciones.AsNoTracking().OrderBy(i => i.Id).FirstOrDefaultAsync() ?? new(),
            Menu = menu, CodigoModuloSeleccionado=elegido, Disponibles = disponible, Breadcrumbs = crumbs,
            Etiquetas = all.ToDictionary(m=>m.Id,m=>all.Count(x=>x.Nombre==m.Nombre)>1 && m.PadreId!=null ? m.Nombre+" · "+all.FirstOrDefault(p=>p.Id==m.PadreId)?.Nombre : m.Nombre),
            Favoritos = disponible.Where(m => favoritos.Contains(m.Id)).ToList(),
            Avisos = await db.Avisos.AsNoTracking().Where(a => a.Activo).OrderByDescending(a => a.Fecha).Take(5).ToListAsync()
        };
    }
    public async Task<DashboardModelo> PanelAsync()
    {
        var usuario=http.HttpContext?.User.Identity?.Name;
        return new DashboardModelo{NombreUsuario=await NombreUsuarioAsync(),Entorno=await EntornoAsync(),Actividad=await db.Auditoria.AsNoTracking().Where(a=>a.Usuario==usuario).OrderByDescending(a=>a.Fecha).Take(4).ToListAsync()};
    }
    public async Task<DashboardModelo> DashboardAsync()
    {
        var hoy=Sigav.Services.TalentoHumano.RelojTh.Hoy;
        var limite=hoy.AddDays((await ParametrosAsync()).DiasContratosInicio);
        var vista = await EntornoAsync(); var all = await CatalogoAsync(); var grants = await PermisosAsync();
        var activity = db.Auditoria.AsNoTracking().AsQueryable();
        var auditoria=await PuedeAsync("cfg.auditoria");
        var contratos=await PuedeAsync("th.contratos");var documentos=await PuedeAsync("th.documentos");
        if (!auditoria) activity = activity.Where(a => a.Usuario == http.HttpContext!.User.Identity!.Name);
        return new DashboardModelo {
            Entorno = vista, ModulosOperativos = vista.Disponibles.Count,
            Pendientes = all.Count(m => Habilitado(m,all) && !m.Implementado && grants.TryGetValue(m.Id,out var p) && p.Consultar),
            UsuariosActivos = await PuedeAsync("cfg.usuarios") ? await db.Usuarios.CountAsync(u => u.estado) : null,
            Sedes = await db.Sedes.CountAsync(s => s.Activa),
            ColaboradoresActivos = await PuedeAsync("th.empleados") ? await db.ThEmpleados.CountAsync(e=>e.Activo) : null,
            DiasContratos = (await ParametrosAsync()).DiasContratosInicio,
            ContratosPorVencer = await PuedeAsync("th.contratos") ? await db.ThContratos.CountAsync(c=>c.Estado==Sigav.Areas.TalentoHumano.Models.EstadoContrato.Activo&&c.Fin!=null&&c.Fin>=hoy&&c.Fin<=limite) : null,
            DocumentosPorRevisar = await PuedeAsync("th.documentos") ? await db.ThDocumentos.CountAsync(d=>d.Estado==Sigav.Areas.TalentoHumano.Models.EstadoDocumento.Pendiente) : null,
            ContratosActivos=contratos?await db.ThContratos.CountAsync(c=>c.Estado==Sigav.Areas.TalentoHumano.Models.EstadoContrato.Activo):null,
            ContratosFinalizados=contratos?await db.ThContratos.CountAsync(c=>c.Estado==Sigav.Areas.TalentoHumano.Models.EstadoContrato.Finalizado):null,
            ContratosAnulados=contratos?await db.ThContratos.CountAsync(c=>c.Estado==Sigav.Areas.TalentoHumano.Models.EstadoContrato.Anulado):null,
            DocumentosAprobados=documentos?await db.ThDocumentos.CountAsync(d=>d.Estado==Sigav.Areas.TalentoHumano.Models.EstadoDocumento.Aprobado):null,
            DocumentosRechazados=documentos?await db.ThDocumentos.CountAsync(d=>d.Estado==Sigav.Areas.TalentoHumano.Models.EstadoDocumento.Rechazado):null,
            DocumentosAnulados=documentos?await db.ThDocumentos.CountAsync(d=>d.Estado==Sigav.Areas.TalentoHumano.Models.EstadoDocumento.Anulado):null,
            ActividadInstitucional=auditoria,
            Actividad = await activity.OrderByDescending(a => a.Fecha).Take(4).ToListAsync()
        };
    }
}
