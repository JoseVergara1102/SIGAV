using System.ComponentModel.DataAnnotations;
namespace Sigav.Areas.ActivoFijo.Models;
public enum EspecialidadAf { Sistemas,Mantenimiento,Biomedica }
public enum RiesgoDispositivoAf { SinClasificar,I,IIa,IIb,III,NoAplica }
public partial class AfEquipo
{
 public EspecialidadAf Especialidad{get;set;}
 [StringLength(200)]public string? UsoPrevisto{get;set;}
 [StringLength(100)]public string? RegistroSanitario{get;set;}
 public RiesgoDispositivoAf RiesgoDispositivo{get;set;}
 public bool SoporteVital{get;set;}public bool RequiereCalibracion{get;set;}
 [StringLength(100)]public string? FuenteEnergia{get;set;}
 [StringLength(80)]public string? Potencia{get;set;}
 [StringLength(100)]public string? Capacidad{get;set;}
 [StringLength(100)]public string? RangoMedicion{get;set;}
 [StringLength(200)]public string? LocalizacionTecnica{get;set;}
 [StringLength(500)]public string? RequisitosInstalacion{get;set;}
 [StringLength(200)]public string? ManualReferencia{get;set;}
 public DateOnly? FechaFabricacion{get;set;}
}
public partial class EquipoEntrada
{
 [StringLength(200)]public string? UsoPrevisto{get;set;}
 [StringLength(100)]public string? RegistroSanitario{get;set;}
 [EnumDataType(typeof(RiesgoDispositivoAf))]public RiesgoDispositivoAf RiesgoDispositivo{get;set;}
 public bool SoporteVital{get;set;}public bool RequiereCalibracion{get;set;}
 [StringLength(100)]public string? FuenteEnergia{get;set;}
 [StringLength(80)]public string? Potencia{get;set;}
 [StringLength(100)]public string? Capacidad{get;set;}
 [StringLength(100)]public string? RangoMedicion{get;set;}
 [StringLength(200)]public string? LocalizacionTecnica{get;set;}
 [StringLength(500)]public string? RequisitosInstalacion{get;set;}
 [StringLength(200)]public string? ManualReferencia{get;set;}
 public DateOnly? FechaFabricacion{get;set;}
}
