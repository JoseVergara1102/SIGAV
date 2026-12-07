using System.ComponentModel.DataAnnotations;
namespace Sigav.Areas.ActivoFijo.Models;

public class AfRevisionOrden:IRegistroAf
{
 public int Id{get;set;}public int OrdenId{get;set;}public AfMantenimiento Orden{get;set;}=null!;
 public DateTimeOffset Entregada{get;set;}public int EntregadoPorId{get;set;}
 [StringLength(20)]public string Estado{get;set;}="Pendiente";
 public DateTimeOffset? Revisada{get;set;}public int? RevisadoPorId{get;set;}
 [StringLength(2000)]public string Observacion{get;set;}="";
 public string InformeJson{get;set;}="{}";
 [Timestamp]public byte[] Version{get;set;}=[];
 string IRegistroAf.ReferenciaAuditoria=>$"revision:{Id}:orden:{OrdenId}";
}
public class AfEvidenciaOrden:IRegistroAf
{
 public int Id{get;set;}public int OrdenId{get;set;}public AfMantenimiento Orden{get;set;}=null!;
 public int AdjuntoId{get;set;}public AfAdjunto Adjunto{get;set;}=null!;
 [StringLength(20)]public string Fase{get;set;}="Informe";
 string IRegistroAf.ReferenciaAuditoria=>$"evidencia:orden:{OrdenId}:adjunto:{AdjuntoId}";
}
public class AfCierreAnual:IRegistroAf
{
 public int Id{get;set;}public int EquipoId{get;set;}public AfEquipo Equipo{get;set;}=null!;public int Anio{get;set;}
 public DateTimeOffset Fecha{get;set;}public int UsuarioId{get;set;}
 [StringLength(2000)]public string Observacion{get;set;}="";
 public string Html{get;set;}="";[StringLength(64)]public string Sha256{get;set;}="";
 string IRegistroAf.ReferenciaAuditoria=>$"cierre:{EquipoId}:{Anio}";
}
public class AfAceptacionMovimiento:IRegistroAf
{
 public int Id{get;set;}public int MovimientoId{get;set;}public AfMovimiento Movimiento{get;set;}=null!;
 public int UsuarioDestinatarioId{get;set;}public int? RespondidoPorId{get;set;}
 public DateTimeOffset Creada{get;set;}public DateTimeOffset? Respondida{get;set;}
 [StringLength(20)]public string Estado{get;set;}="Pendiente";
 public string DetalleJson{get;set;}="{}";[StringLength(2000)]public string Observacion{get;set;}="";
 [Timestamp]public byte[] Version{get;set;}=[];
 string IRegistroAf.ReferenciaAuditoria=>$"aceptacion:{Id}:movimiento:{MovimientoId}";
}
public class AfVinculoTicket:IRegistroAf
{
 public int Id{get;set;}public int TicketId{get;set;}public Sigav.Areas.Tickets.Models.TkTicket Ticket{get;set;}=null!;
 public int EquipoId{get;set;}public AfEquipo Equipo{get;set;}=null!;
 public int? OrdenId{get;set;}public AfMantenimiento? Orden{get;set;}
 public int UsuarioId{get;set;}public DateTimeOffset Fecha{get;set;}
 [Timestamp]public byte[] Version{get;set;}=[];
 string IRegistroAf.ReferenciaAuditoria=>$"ticket:{TicketId}:equipo:{EquipoId}:orden:{OrdenId}";
}
public class AfPropuestaRenovacion:IRegistroAf
{
 public int Id{get;set;}public int EquipoId{get;set;}public AfEquipo Equipo{get;set;}=null!;
 public int Anio{get;set;}[StringLength(200)]public string Reemplazo{get;set;}="";
 [StringLength(2000)]public string Justificacion{get;set;}="";
 [StringLength(20)]public string Prioridad{get;set;}="Media";public decimal Presupuesto{get;set;}
 public DateTimeOffset Fecha{get;set;}public int SolicitanteId{get;set;}
 [StringLength(20)]public string Estado{get;set;}="Pendiente";public int? AprobadorId{get;set;}
 public DateTimeOffset? Decision{get;set;}[StringLength(2000)]public string Observacion{get;set;}="";
 [Timestamp]public byte[] Version{get;set;}=[];
 string IRegistroAf.ReferenciaAuditoria=>$"renovacion:{Id}:equipo:{EquipoId}";
}
public class AfVerificacionSoftware:IRegistroAf
{
 public int Id{get;set;}public int EquipoId{get;set;}public AfEquipo Equipo{get;set;}=null!;
 public DateTimeOffset Fecha{get;set;}public int UsuarioId{get;set;}
 [StringLength(200)]public string VersionSistema{get;set;}="";
 [StringLength(200)]public string Antivirus{get;set;}="";
 public DateOnly FechaFirmas{get;set;}public bool AntivirusActualizado{get;set;}public bool ParchesPendientes{get;set;}
 [StringLength(2000)]public string Aplicaciones{get;set;}="";
 [StringLength(2000)]public string Observacion{get;set;}="";
 string IRegistroAf.ReferenciaAuditoria=>$"software:{Id}:equipo:{EquipoId}";
}
public class ControlSistemasVista
{
 public bool Supervisa{get;set;}
 public List<AfRevisionOrden> Revisiones{get;set;}=[];
 public List<AfPropuestaRenovacion> Renovaciones{get;set;}=[];
 public List<AfVerificacionSoftware> Software{get;set;}=[];
 public List<AfCierreAnual> Cierres{get;set;}=[];
 public int Entregadas{get;set;}public int Aprobadas{get;set;}public int Devueltas{get;set;}
 public int Finalizadas{get;set;}public int Puntuales{get;set;}public int ConFechaCierre{get;set;}
 public decimal? HorasRecepcionPromedio{get;set;}public int MuestrasRecepcion{get;set;}
 public decimal? HorasEjecucionPromedio{get;set;}public int MuestrasEjecucion{get;set;}
 public List<AfVinculoTicket> Tickets{get;set;}=[];
}
public class ControlOrdenVista
{
 public AfMantenimiento Orden{get;set;}=null!;
 public List<AfRevisionOrden> Revisiones{get;set;}=[];
 public List<AfEvidenciaOrden> Evidencias{get;set;}=[];
 public bool Supervisa{get;set;}
}
public class ControlEquipoVista
{
 public AfEquipo Equipo{get;set;}=null!;
 public List<AfCierreAnual> Cierres{get;set;}=[];
 public List<AfAceptacionMovimiento> Aceptaciones{get;set;}=[];
 public List<AfVerificacionSoftware> Software{get;set;}=[];
 public List<AfVinculoTicket> Tickets{get;set;}=[];
}
