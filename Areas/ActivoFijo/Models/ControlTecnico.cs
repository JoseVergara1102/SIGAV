using System.ComponentModel.DataAnnotations;
namespace Sigav.Areas.ActivoFijo.Models;
public enum ResultadoComprobacionAf { Pendiente, Cumple, NoCumple, NoAplica }
public class AfComprobacion:IRegistroAf
{
 public int Id{get;set;}public int OrdenId{get;set;}public AfMantenimiento Orden{get;set;}=null!;
 [Required,StringLength(300)]public string Actividad{get;set;}="";public ResultadoComprobacionAf Resultado{get;set;}
 [StringLength(1000)]public string? Observacion{get;set;}public int? UsuarioId{get;set;}public Sigav.Models.Usuario? Usuario{get;set;}
 public DateTimeOffset? Fecha{get;set;}[Timestamp]public byte[] Version{get;set;}=[];
 string IRegistroAf.ReferenciaAuditoria=>$"comprobacion:{Id}:orden:{OrdenId}";
}
public class AgendaSistemas
{
 public Dictionary<EstadoMantenimientoAf,int> EstadosMes{get;set;}=[]; public int TotalVencidas{get;set;} public List<AfMantenimiento> Vencidas{get;set;}=[]; public DateOnly Mes{get;set;}public DateOnly Inicio{get;set;}public DateOnly Fin{get;set;}
 public int? EquipoId{get;set;}public int? UbicacionId{get;set;}public int TotalOrdenes{get;set;}public int TotalPlanes{get;set;}
 public List<AfMantenimiento> Ordenes{get;set;}=[];public List<AfPlanMantenimiento> Planes{get;set;}=[];
 public List<AfControlTecnico> Controles{get;set;}=[];public int TotalControles{get;set;}
}
public class RevisionTecnologica
{
 public DateOnly Corte{get;set;}public int? UbicacionId{get;set;}public string? Q{get;set;}public int Pagina{get;set;}=1;
 public int Total{get;set;}public List<FilaRevisionTecnologica> Filas{get;set;}=[];
 public bool CostosVisibles{get;set;}public bool FallasVisibles{get;set;}
}
public class FilaRevisionTecnologica
{
 public AfEquipo Equipo{get;set;}=null!;public int? MesesServicio{get;set;}public bool VidaUtilCumplida{get;set;}
 public int Incidencias90Dias{get;set;}public decimal Costo90Dias{get;set;}public int Mantenimientos90Dias{get;set;}
 public List<string> Motivos{get;set;}=[];
}

