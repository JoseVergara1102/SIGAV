using System.ComponentModel.DataAnnotations;
namespace Sigav.Areas.ActivoFijo.Models;
public enum EstadoSalidaAf { Fuera,Recibido }
public class AfSalidaEquipo:IRegistroAf
{
 public int Id{get;set;}[Required,StringLength(30)]public string Codigo{get;set;}="";
 public int EquipoId{get;set;}public AfEquipo Equipo{get;set;}=null!;public int ProveedorId{get;set;}public AfProveedor Proveedor{get;set;}=null!;
 public int? OrdenId{get;set;}public AfMantenimiento? Orden{get;set;}public EstadoSalidaAf Estado{get;set;}public EstadoEquipo EstadoPrevio{get;set;}
 public DateOnly FechaSalida{get;set;}public DateOnly RetornoPrevisto{get;set;}public DateOnly? FechaRetorno{get;set;}
 [Required,StringLength(150)]public string EntregadoPor{get;set;}="";[Required,StringLength(150)]public string RecibidoPorProveedor{get;set;}="";
 [Required,StringLength(300)]public string Destino{get;set;}="";[Required,StringLength(2000)]public string Motivo{get;set;}="";
 [Required,StringLength(2000)]public string CondicionesSalida{get;set;}="";[StringLength(1000)]public string? Accesorios{get;set;}
 [StringLength(150)]public string? RecibidoPorClinica{get;set;}[StringLength(3000)]public string? CondicionesRetorno{get;set;}
 public int UsuarioId{get;set;}public Sigav.Models.Usuario Usuario{get;set;}=null!;public int? UsuarioRetornoId{get;set;}public Sigav.Models.Usuario? UsuarioRetorno{get;set;}
 [Timestamp]public byte[] Version{get;set;}=[];string IRegistroAf.ReferenciaAuditoria=>Codigo;
}
public class SalidaEntradaAf
{
 [Range(1,int.MaxValue)]public int EquipoId{get;set;}[Range(1,int.MaxValue)]public int ProveedorId{get;set;}public int? OrdenId{get;set;}
 [Required]public string VersionEquipo{get;set;}="";public DateOnly FechaSalida{get;set;}public DateOnly RetornoPrevisto{get;set;}
 [Required,StringLength(150)]public string EntregadoPor{get;set;}="";[Required,StringLength(150)]public string RecibidoPorProveedor{get;set;}="";
 [Required,StringLength(300)]public string Destino{get;set;}="";[Required,StringLength(2000)]public string Motivo{get;set;}="";
 [Required,StringLength(2000)]public string CondicionesSalida{get;set;}="";[StringLength(1000)]public string? Accesorios{get;set;}
}
