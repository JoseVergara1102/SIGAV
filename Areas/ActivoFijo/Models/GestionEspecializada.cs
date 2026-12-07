using System.ComponentModel.DataAnnotations;
namespace Sigav.Areas.ActivoFijo.Models;
public enum TipoControlAf { Calibracion,Verificacion,Calificacion,SeguridadElectrica,Inspeccion,Ronda }
public enum ResultadoControlAf { Conforme,NoConforme,Condicionado }
public enum TipoEventoAf { EventoAdverso,Incidente,Alerta,RetiroSeguridad }
public enum EstadoEventoAf { Registrado,EnInvestigacion,Cerrado }
public enum TipoMovimientoRepuestoAf { Entrada,Salida }
public class AfControlTecnico:IRegistroAf
{
 public int Id{get;set;}public int EquipoId{get;set;}public AfEquipo Equipo{get;set;}=null!;
 public TipoControlAf Tipo{get;set;}public ResultadoControlAf Resultado{get;set;}public DateOnly Fecha{get;set;}public DateOnly? ProximaFecha{get;set;}
 [Required,StringLength(150)]public string Responsable{get;set;}="";[StringLength(150)]public string? Laboratorio{get;set;}
 [StringLength(100)]public string? Certificado{get;set;}[Required,StringLength(2000)]public string Hallazgos{get;set;}="";
 [StringLength(1000)]public string? Medicion{get;set;}public bool Anulado{get;set;}[StringLength(1000)]public string? MotivoAnulacion{get;set;}
 public int UsuarioId{get;set;}public Sigav.Models.Usuario Usuario{get;set;}=null!;public DateTimeOffset Registrado{get;set;}
 [Timestamp]public byte[] Version{get;set;}=[];string IRegistroAf.ReferenciaAuditoria=>$"control:{Id}:equipo:{EquipoId}";
}
public class AfEventoSeguridad:IRegistroAf
{
 public int Id{get;set;}[Required,StringLength(30)]public string Codigo{get;set;}="";public int EquipoId{get;set;}public AfEquipo Equipo{get;set;}=null!;
 public TipoEventoAf Tipo{get;set;}public EstadoEventoAf Estado{get;set;}public DateOnly Fecha{get;set;}public DateOnly? FechaLimite{get;set;}
 [Required,StringLength(2000)]public string Descripcion{get;set;}="";[Required,StringLength(2000)]public string MedidasInmediatas{get;set;}="";
 [Required,StringLength(150)]public string Responsable{get;set;}="";public bool Inmoviliza{get;set;}
 [StringLength(3000)]public string? Analisis{get;set;}[StringLength(3000)]public string? AccionCorrectiva{get;set;}
 [StringLength(100)]public string? ReferenciaExterna{get;set;}public DateOnly? FechaReporte{get;set;}public DateTimeOffset? Cierre{get;set;}
 public int UsuarioId{get;set;}public Sigav.Models.Usuario Usuario{get;set;}=null!;[Timestamp]public byte[] Version{get;set;}=[];
 string IRegistroAf.ReferenciaAuditoria=>Codigo;
}
public class AfRepuesto:IRegistroAf
{
 public int Id{get;set;}public EspecialidadAf Especialidad{get;set;}[Required,StringLength(30)]public string Codigo{get;set;}="";
 [Required,StringLength(150)]public string Nombre{get;set;}="";[Required,StringLength(40)]public string Unidad{get;set;}="unidad";
 public decimal Existencia{get;set;}public decimal Minimo{get;set;}public decimal CostoPromedio{get;set;}public bool Activo{get;set;}=true;
 [Timestamp]public byte[] Version{get;set;}=[];string IRegistroAf.ReferenciaAuditoria=>Codigo;
}
public class AfMovimientoRepuesto:IRegistroAf
{
 public int Id{get;set;}public int RepuestoId{get;set;}public AfRepuesto Repuesto{get;set;}=null!;public int? OrdenId{get;set;}public AfMantenimiento? Orden{get;set;}
 public TipoMovimientoRepuestoAf Tipo{get;set;}public decimal Cantidad{get;set;}public decimal CostoUnitario{get;set;}
 [Required,StringLength(1000)]public string Motivo{get;set;}="";public DateTimeOffset Fecha{get;set;}public int UsuarioId{get;set;}public Sigav.Models.Usuario Usuario{get;set;}=null!;
 string IRegistroAf.ReferenciaAuditoria=>$"repuesto:{RepuestoId}:movimiento:{Id}";
}
public class AfContratoServicio:IRegistroAf
{
 public int Id{get;set;}public EspecialidadAf Especialidad{get;set;}[Required,StringLength(30)]public string Codigo{get;set;}="";
 [Required,StringLength(150)]public string Nombre{get;set;}="";public int ProveedorId{get;set;}public AfProveedor Proveedor{get;set;}=null!;
 public DateOnly Inicio{get;set;}public DateOnly Fin{get;set;}public decimal Valor{get;set;}public bool Activo{get;set;}=true;
 [Required,StringLength(2000)]public string Cobertura{get;set;}="";[StringLength(150)]public string? Contacto{get;set;}
 [StringLength(80)]public string? ClaveArchivo{get;set;}[StringLength(180)]public string? NombreArchivo{get;set;}[StringLength(100)]public string? TipoArchivo{get;set;}[StringLength(64)]public string? Sha256{get;set;}
 [Timestamp]public byte[] Version{get;set;}=[];string IRegistroAf.ReferenciaAuditoria=>Codigo;
}
public class AfCoberturaContrato:IRegistroAf
{
 public int Id{get;set;}public int ContratoId{get;set;}public AfContratoServicio Contrato{get;set;}=null!;public int EquipoId{get;set;}public AfEquipo Equipo{get;set;}=null!;
 public DateOnly Fecha{get;set;}public bool Activa{get;set;}=true;[Timestamp]public byte[] Version{get;set;}=[];
 string IRegistroAf.ReferenciaAuditoria=>$"contrato:{ContratoId}:equipo:{EquipoId}";
}
public class AfCapacitacionTecnica:IRegistroAf
{
 public int Id{get;set;}public int EquipoId{get;set;}public AfEquipo Equipo{get;set;}=null!;
 [Required,StringLength(200)]public string Titulo{get;set;}="";public DateOnly Fecha{get;set;}
 [Required,StringLength(150)]public string Instructor{get;set;}="";[Required,StringLength(2000)]public string Participantes{get;set;}="";
 [Required,StringLength(2000)]public string Contenido{get;set;}="";[StringLength(500)]public string? Evidencia{get;set;}
 public int UsuarioId{get;set;}public Sigav.Models.Usuario Usuario{get;set;}=null!;[Timestamp]public byte[] Version{get;set;}=[];
 string IRegistroAf.ReferenciaAuditoria=>$"capacitacion:{Id}:equipo:{EquipoId}";
}
