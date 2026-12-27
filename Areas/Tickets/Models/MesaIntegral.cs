using System.ComponentModel.DataAnnotations;
namespace Sigav.Areas.Tickets.Models;
public class TkTipoSolicitud:IRegistroTicket
{
    public int Id {get;set;}
    [Required,StringLength(40)] public string Codigo {get;set;}="";
    [Required,StringLength(100)] public string Nombre {get;set;}="";
    public bool Activo {get;set;}=true;
    [Timestamp] public byte[] Version {get;set;}=[];
}
public class TkReglaServicio:IRegistroTicket
{
    public int Id {get;set;}
    public int AreaId {get;set;}
    public TkArea Area {get;set;}=null!;
    public int? CategoriaId {get;set;}
    public TkCategoria? Categoria {get;set;}
    public int PrioridadId {get;set;}
    public TkPrioridad Prioridad {get;set;}=null!;
    [Range(1,129600)] public int RespuestaMinutos {get;set;}
    [Range(1,129600)] public int ResolucionMinutos {get;set;}
    public bool Activa {get;set;}=true;
    [Timestamp] public byte[] Version {get;set;}=[];
}
public class TkMatrizPrioridad:IRegistroTicket
{
    public int Id {get;set;}
    public int AreaId {get;set;}
    public TkArea Area {get;set;}=null!;
    [Range(1,3)] public int Impacto {get;set;}
    [Range(1,3)] public int Urgencia {get;set;}
    public int PrioridadId {get;set;}
    public TkPrioridad Prioridad {get;set;}=null!;
    public bool Activa {get;set;}=true;
    [Timestamp] public byte[] Version {get;set;}=[];
}
public class TkRelacionTicket:IRegistroTicket
{
    public int Id {get;set;}
    public int PrincipalId {get;set;}
    public TkTicket Principal {get;set;}=null!;
    public int RelacionadoId {get;set;}
    public TkTicket Relacionado {get;set;}=null!;
    public bool Obligatoria {get;set;}
    public bool Activa {get;set;}=true;
    [StringLength(500)] public string Motivo {get;set;}="";
    public int AutorId {get;set;}
    public DateTimeOffset Fecha {get;set;}=DateTimeOffset.UtcNow;
    public DateTimeOffset? Retirada {get;set;}
    public int? RetiradaPorId {get;set;}
    [StringLength(500)] public string? MotivoRetiro {get;set;}
    [Timestamp] public byte[] Version {get;set;}=[];
}
public class TkConocimiento:IRegistroTicket
{
    public int Id {get;set;}
    public int AreaId {get;set;}
    public TkArea Area {get;set;}=null!;
    public int? CategoriaId {get;set;}
    public TkCategoria? Categoria {get;set;}
    [Required,StringLength(180)] public string Titulo {get;set;}="";
    [Required,StringLength(16000)] public string Contenido {get;set;}="";
    [StringLength(20)] public string Estado {get;set;}="Borrador";
    public int AutorId {get;set;}
    public int EditorId {get;set;}
    public DateTimeOffset Creado {get;set;}=DateTimeOffset.UtcNow;
    public DateTimeOffset Actualizado {get;set;}=DateTimeOffset.UtcNow;
    [Timestamp] public byte[] Version {get;set;}=[];
}
// Vínculo operativo entre un ticket de Talento Humano y el registro laboral que lo atiende.
public class TkGestionLaboral:IRegistroTicket
{
    public int Id {get;set;}
    public int TicketId {get;set;}
    public TkTicket Ticket {get;set;}=null!;
    public int? AusenciaId {get;set;}
    public Sigav.Areas.TalentoHumano.Models.ThAusencia? Ausencia {get;set;}
    public int? VacacionId {get;set;}
    public Sigav.Areas.TalentoHumano.Models.ThVacacion? Vacacion {get;set;}
    public int UsuarioId {get;set;}
    public DateTimeOffset Fecha {get;set;}=DateTimeOffset.UtcNow;
    [Timestamp] public byte[] Version {get;set;}=[];
}
public record PrioridadServicio(int PrioridadId,string Prioridad,int RespuestaMinutos,int ResolucionMinutos,bool Calculada,bool RiesgoAsistencial)
{
    public int Impacto{get;init;}public int Urgencia{get;init;}
    public bool Automatica{get;init;}public string Motivo{get;init;}="";
    public DateTimeOffset RespuestaEstimada{get;init;}public DateTimeOffset ResolucionEstimada{get;init;}
}
public record TicketVinculado(int RelacionId,int Id,string Codigo,string Titulo,string Estado,bool Obligatoria,bool EsPrincipal,bool PuedeRetirar);
public record KanbanColumna(string Estado,int Total,List<TkTicket> Tickets);
public record TicketKanban(List<KanbanColumna> Columnas,List<TkArea> Areas,string? Buscar,int? AreaId,bool Mios);
public record ConocimientoLista(List<TkConocimiento> Articulos,List<TkArea> Areas,string? Buscar,int? AreaId,bool Editables,int Total,int Pagina);
public record MesaIntegralConfiguracion(List<TkArea> Areas,List<TkCategoria> Categorias,List<TkPrioridad> Prioridades,List<TkTipoSolicitud> Tipos,List<TkReglaServicio> Reglas,List<TkMatrizPrioridad> Matriz,bool Crear,bool Editar);
