using System.ComponentModel.DataAnnotations;
namespace Sigav.Areas.TalentoHumano.Models;

public class ThSalario:IRegistroTh
{
 public int Id{get;set;} public int EmpleadoId{get;set;} public ThEmpleado Empleado{get;set;}=null!;
 public decimal? SalarioBase{get;set;} public DateOnly? VigenteDesde{get;set;}
 [StringLength(30)]public string Origen{get;set;}="Pendiente"; public int? ContratoNominaId{get;set;}
 public int ActualizadoPorId{get;set;} public DateTimeOffset Actualizado{get;set;}
 [Timestamp]public byte[] Version{get;set;}=[];
 string IRegistroTh.ReferenciaAuditoria=>$"salario-colaborador:{EmpleadoId}";
}
public class ThCambioSalario:IRegistroTh
{
 public int Id{get;set;} public int EmpleadoId{get;set;} public ThEmpleado Empleado{get;set;}=null!;
 public decimal? Anterior{get;set;} public decimal? Nuevo{get;set;} public DateOnly? VigenteDesde{get;set;}
 [StringLength(30)]public string Origen{get;set;}="Manual";
 [StringLength(500)]public string Motivo{get;set;}="";
 public int UsuarioId{get;set;} public DateTimeOffset Fecha{get;set;}
 string IRegistroTh.ReferenciaAuditoria=>$"cambio-salario:{EmpleadoId}";
}
public class SalarioEntrada
{
 [Range(1,int.MaxValue)]public int EmpleadoId{get;set;}
 [Required,Range(typeof(decimal),"0","9999999999999999.99",ParseLimitsInInvariantCulture=true)]public decimal? SalarioBase{get;set;}
 [DataType(DataType.Date),Required]public DateOnly? VigenteDesde{get;set;}
 [Required,StringLength(500)]public string Motivo{get;set;}="";
 public string? Version{get;set;}
}
public class SalarioDetalle
{
 public ThEmpleado Empleado{get;set;}=null!;public ThSalario? Salario{get;set;}
 public List<ThCambioSalario> Historial{get;set;}=[];
}
public class SalariosLista
{
 public string? Q{get;set;} public int Pagina{get;set;}=1;public int Total{get;set;}
 public int Paginas=>Math.Max(1,(Total+14)/15);public List<SalarioDetalle> Filas{get;set;}=[];
}
public record SalarioNomina(string TipoIdentificacion,string NumeroIdentificacion,decimal? SalarioBase,DateOnly? VigenteDesde,int? ContratoId);
public record ResultadoSalarios(int Colaboradores,int ConSalario,int Actualizados,int SinCoincidencia,int ConservadosManuales,int DatosPorRevisar);
