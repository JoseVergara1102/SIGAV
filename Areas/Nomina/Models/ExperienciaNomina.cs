using System.ComponentModel.DataAnnotations;
using System.Data;

namespace Sigav.Areas.Nomina.Models;

public record ColaboradorNominaFila(NmEmpleado Empleado,NmContrato? Contrato);
public class ColaboradoresNominaVista
{
    public List<ColaboradorNominaFila> Filas {get;set;}=[];
    public List<NmCatalogo> Cargos {get;set;}=[];
    public int Total {get;set;}
    public int Activos {get;set;}
    public int ConContrato {get;set;}
    public int SinContrato {get;set;}
    public int Pagina {get;set;}
    public string? Q {get;set;}
    public string? Estado {get;set;}
    public int? CargoId {get;set;}
}
public class MesNominaVista
{
    public int Anio {get;set;}
    public int Mes {get;set;}
    public int EmpresaId {get;set;}
    public DataSet Datos {get;set;}=new();
    public DataTable Tabla(int indice)=>Datos.Tables[indice];
    public string NombreMes=>new DateTime(Anio,Mes,1).ToString("MMMM yyyy",System.Globalization.CultureInfo.GetCultureInfo("es-CO"));
}
public class PreparacionPeriodoVista
{
    public DataSet Datos {get;set;}=new();
    public DataRow Periodo=>Datos.Tables[0].Rows[0];
    public DataTable Colaboradores=>Datos.Tables[1];
}
public class BasesLoteEntrada
{
    [Range(1,int.MaxValue)]public int PeriodoId {get;set;}
    [Required]public byte[] Version {get;set;}=[];
    [Required,StringLength(1000)]public string Fuente {get;set;}="";
    [MinLength(1),MaxLength(2000)]public List<BasePeriodoFila> Filas {get;set;}=[];
}
public class BasePeriodoFila
{
    public int Id {get;set;}
    [Range(1,int.MaxValue)]public int ContratoId {get;set;}
    [Required,RegularExpression("^0x[0-9A-Fa-f]{16}$")]public string ContratoVersion {get;set;}="";
    [RegularExpression("^0x[0-9A-Fa-f]{16}$")]public string? BaseVersion {get;set;}
    [Range(typeof(decimal),"0","31")]public decimal DiasSalario {get;set;}
    [Range(typeof(decimal),"0","99999999999999")]public decimal IBC {get;set;}
    [Range(typeof(decimal),"0","99999999999999")]public decimal BasePrestaciones {get;set;}
}
