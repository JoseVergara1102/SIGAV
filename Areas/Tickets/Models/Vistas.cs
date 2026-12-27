using System.ComponentModel.DataAnnotations;
using Sigav.Models;
using Sigav.Models.Navegacion;
namespace Sigav.Areas.Tickets.Models;
public class TicketEntrada
{
    public int? TipoSolicitudId {get;set;}
    [Range(1,3)] public int Impacto {get;set;}=2;
    [Range(1,3)] public int Urgencia {get;set;}=2;
    [Range(1,3)] public int? SituacionServicio {get;set;}
    public bool AlternativaDisponible {get;set;}
    public bool RiesgoAsistencial {get;set;}
    [Required,StringLength(180)] public string Titulo {get;set;}="";
    [Required,StringLength(8000)] public string Descripcion {get;set;}="";
    [Range(1,int.MaxValue)] public int AreaId {get;set;}
    [Range(1,int.MaxValue)] public int CategoriaId {get;set;}
    [Range(0,int.MaxValue)] public int PrioridadId {get;set;}
    public int? SedeId {get;set;}
    public int? DependenciaId {get;set;}
    [StringLength(80)] public string? ReferenciaActivo {get;set;}
    [StringLength(150)] public string? LugarNovedad {get;set;}
    public List<IFormFile> Archivos {get;set;}=[];
    [StringLength(30)] public string? PeriodoSolicitado {get;set;}
    public DateOnly? FechaDesde {get;set;}
    public DateOnly? FechaHasta {get;set;}
    [StringLength(150)] public string? DirigidoA {get;set;}
}
public class ActivoTicketEntrada
{
    [Required,StringLength(150)] public string Nombre {get;set;}="";
    [Range(1,int.MaxValue)] public int CategoriaId {get;set;}
    [Range(1,int.MaxValue)] public int UbicacionId {get;set;}
    [StringLength(80)] public string? Marca {get;set;}
    [StringLength(100)] public string? Modelo {get;set;}
    [StringLength(100)] public string? Serie {get;set;}
}
public record TicketOpciones(List<TkArea> Areas,List<TkCategoria> Categorias,List<TkPrioridad> Prioridades,List<Sede> Sedes,List<Dependencia> Dependencias,SistemaParametros Parametros)
{ public List<TkTipoSolicitud> Tipos {get;init;}=[]; }
public record TicketFormulario(TicketEntrada Entrada,TicketOpciones Opciones);
public record TicketsLista(List<TkTicket> Tickets,int Total,int Pagina,bool Bandeja,string? Buscar,string? Estado,int? AreaId,int? PrioridadId,bool Vencidos,List<TkArea> Areas,List<TkPrioridad> Prioridades)
{ public bool Mios {get;init;} }
public record TicketDetalle(TkTicket Ticket,List<TkMensaje> Mensajes,List<TkEvento> Eventos,List<TkAdjunto> Adjuntos,bool Gestiona,bool Asigna,bool Responde,bool EsSolicitante,TicketOpciones Opciones,List<AgenteTicketOpcion> Agentes,bool VerInternos,bool PuedeCancelar);
public record TicketPanel(int Total,int Abiertos,int Vencidos,int Espera,List<TkTicket> Recientes,SistemaParametros Parametros)
{
 public bool EsAtencion{get;init;}public string Alcance{get;init;}="Tus solicitudes";
 public int SinAsignar{get;init;}public int SinRespuesta{get;init;}public int RespuestaVencida{get;init;}public int PorVencer{get;init;}public int RadicadosMes{get;init;}public int ResueltosMes{get;init;}public List<TkTicket> Prioritarios{get;init;}=[];
}
public record IndicadorArea(int AreaId,string Area,int Total,int Abiertos,int Resueltos,int Cancelados,int Vencidos,int RespuestaCumplida,int Respondidos,int ResolucionCumplida,double? MinutosRespuesta,double? MinutosResolucion,double? Satisfaccion,int Valorados);
