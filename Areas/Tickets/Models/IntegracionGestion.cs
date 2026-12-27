namespace Sigav.Areas.Tickets.Models;
public record ReferenciaGestionTicket(string Nombre,string Estado,string Area,string Controlador,string Accion,int Id)
{
 // Nombre del parámetro de ruta que recibe el identificador; los listados laborales filtran por colaborador.
 public string Parametro{get;init;}="id";
}
public record PasoRecorrido(string Nombre,string Detalle,string Estado);
public record AreaSeguimiento(int AreaId,string Codigo,string Area,int PorRecibir,int EnGestion,int EnEspera,int PorConfirmar,int Vencidos);
public record CasoSeguimiento(TkTicket Ticket,string Proceso,string Siguiente);
public record SeguimientoTickets(List<AreaSeguimiento> Areas,List<CasoSeguimiento> Casos,int Total,int Pagina,int? AreaId,string? Etapa);
public class GestionIntegradaTicket
{
 public int TicketId{get;set;}public string Version{get;set;}="";public string? Prefijo{get;set;}public int? EquipoId{get;set;}public bool VincularEquipo{get;set;}public bool CrearOrden{get;set;}public bool RetirarEquipo{get;set;}public bool CrearCalidad{get;set;}
 public List<ReferenciaGestionTicket> Referencias{get;set;}=[];public List<AgenteTicketOpcion> Tecnicos{get;set;}=[];public List<(string Codigo,string Nombre)> TiposCalidad{get;set;}=[];
 // Hay una orden, un expediente o una decisión laboral en curso que debe completarse antes de resolver.
 public bool ProcesoPendiente{get;set;}
 public string? Referencia{get;set;}
 // Atención de Mantenimiento y Biomédica: alta del activo desde el caso, tipo de orden sugerido y registros técnicos.
 public bool RegistrarActivo{get;set;}public string SufijoActivo{get;set;}="";public bool Biomedica{get;set;}public bool OrdenPreventiva{get;set;}public bool RegistrarControl{get;set;}public bool RegistrarEvento{get;set;}
 public List<(int Id,string Nombre)> CategoriasActivo{get;set;}=[];public List<(int Id,string Nombre)> UbicacionesActivo{get;set;}=[];
 public bool RegistrarNovedad{get;set;}public bool RegistrarVacaciones{get;set;}public int? EmpleadoId{get;set;}public DateOnly? Desde{get;set;}public DateOnly? Hasta{get;set;}public string? ServicioCodigo{get;set;}
 public List<Sigav.Areas.TalentoHumano.Models.ThMotivoAusencia> Motivos{get;set;}=[];
 public List<TkCategoria> Derivables{get;set;}=[];
}
