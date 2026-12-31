using Sigav.Models.Navegacion;
namespace Sigav.Models.Navegacion;
public class NodoMenu
{
    public Modulo Modulo { get; set; } = null!;
    public string? NombrePresentacion { get; set; }
    public string Nombre => NombrePresentacion ?? Modulo.Nombre;
    public bool EsSeccion { get; set; }
    public List<NodoMenu> Hijos { get; set; } = [];
    public bool Seleccionado { get; set; }
    public bool PuedeAbrir { get; set; }
    public bool Expandido => Seleccionado || Hijos.Any(h => h.Expandido);
    public Modulo? Destino => PuedeAbrir ? Modulo : Hijos.Select(n=>n.Destino).FirstOrDefault(m=>m!=null);
    public IEnumerable<NodoMenu> Descendientes => new[]{this}.Concat(Hijos.SelectMany(n=>n.Descendientes));
}
public class EntornoVista
{
    public string? NombreUsuario { get; set; }
    public string? CodigoModuloSeleccionado { get; set; }
    public Modulo? ModuloSeleccionado => Menu.FirstOrDefault(n=>n.Modulo.Codigo==CodigoModuloSeleccionado)?.Modulo;
    public NodoMenu? RaizSeleccionada => Menu.FirstOrDefault(n=>n.Modulo.Codigo==CodigoModuloSeleccionado);
    public List<NodoMenu> MenuLateral => RaizSeleccionada is { Hijos.Count:0, PuedeAbrir:true } raiz ? [raiz] : MenuModulos.Organizar(RaizSeleccionada?.Hijos ?? [],RaizSeleccionada?.Modulo.Codigo);
    public List<Modulo> FavoritosDelModulo => Favoritos.Where(m=>RaizSeleccionada?.Descendientes.Any(n=>n.Modulo.Id==m.Id)==true).ToList();
    public Dictionary<string,int> Contadores { get; set; }=[];
    public bool ContadoresDisponibles { get; set; }=true;
    public int Pendientes(NodoMenu nodo)=>Contadores.TryGetValue(nodo.Modulo.Codigo+".total",out var total)?total:nodo.Descendientes.Sum(n=>Contadores.GetValueOrDefault(n.Modulo.Codigo));
    public Institucion Institucion { get; set; } = new();
    public List<NodoMenu> Menu { get; set; } = [];
    public List<Modulo> Disponibles { get; set; } = [];
    public List<Modulo> Breadcrumbs { get; set; } = [];
    public List<Modulo> Favoritos { get; set; } = [];
    public List<NotificacionPendienteVista> NotificacionesPendientes{get;set;}=[];
    public int TotalNotificacionesPendientes{get;set;}
    public int OrdenesMantenimientoPendientes{get;set;}
    public List<AvisoOrdenMantenimiento> OrdenesMantenimiento{get;set;}=[];
    public List<AvisoInstitucional> Avisos { get; set; } = [];
    public List<Sigav.Areas.TalentoHumano.Models.AlertaTh> AlertasTh { get; set; } = [];
    public Dictionary<int,string> Etiquetas { get; set; } = [];
    public string Etiqueta(Modulo modulo) => Etiquetas.GetValueOrDefault(modulo.Id,modulo.Nombre);
    public string? Error { get; set; }
}
public class DashboardModelo
{
    public string? NombreUsuario { get; set; }
    public EntornoVista Entorno { get; set; } = new();
    public int? UsuariosActivos { get; set; }
    public int ModulosOperativos { get; set; }
    public int Pendientes { get; set; }
    public int Sedes { get; set; }
    public int? ColaboradoresActivos { get; set; }
    public int? ContratosPorVencer { get; set; }
    public int DiasContratos { get; set; }
    public int? DocumentosPorRevisar { get; set; }
    public int? ContratosActivos { get; set; }
    public int? ContratosFinalizados { get; set; }
    public int? ContratosAnulados { get; set; }
    public int? DocumentosAprobados { get; set; }
    public int? DocumentosRechazados { get; set; }
    public int? DocumentosAnulados { get; set; }
    public bool ActividadInstitucional { get; set; }
    public List<RegistroAuditoria> Actividad { get; set; } = [];
}

public record AvisoOrdenMantenimiento(int Id,string Equipo,DateOnly Programada,bool Recibida,string Estado);
public record NotificacionPendienteVista(string Clave,string Titulo,string Detalle,string Destino,string Tipo,DateTimeOffset? Desde=null)
{
    // Una notificación se recuerda en pantalla cuando supera estos días sin leerse.
    public const int DiasRecordatorio=3;
    public bool Atrasada(DateTimeOffset ahora)=>Desde.HasValue&&Desde.Value<ahora.AddDays(-DiasRecordatorio);
    public int DiasSinLeer(DateTimeOffset ahora)=>Desde.HasValue?Math.Max(0,(int)(ahora-Desde.Value).TotalDays):0;
}
