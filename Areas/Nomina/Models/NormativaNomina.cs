using System.ComponentModel.DataAnnotations;
using System.Data;
namespace Sigav.Areas.Nomina.Models;
public class NormativaNominaVista
{
    public int EmpresaId {get;set;}
    public DataSet Datos {get;set;}=new();
    public DataTable Tabla(int i)=>Datos.Tables[i];
}
public class DatoLegalNominaEntrada
{
    [Range(1,int.MaxValue)]public int PeriodoId {get;set;}
    [Range(1,int.MaxValue)]public int ContratoId {get;set;}
    public byte[]? Version {get;set;}
    [Required,MinLength(8),MaxLength(8)]public byte[] BaseVersion {get;set;}=[];
    [Required,Range(typeof(decimal),"0","30")]public decimal? DiasTransporte {get;set;}
    [Required,Range(typeof(decimal),"0","99999999999999")]public decimal? DevengoMensual {get;set;}
    [Required,Range(typeof(decimal),"0","99999999999999")]public decimal? IbcMensual {get;set;}
    [Required,Range(typeof(decimal),"0","99999999999999")]public decimal? BaseParafiscal {get;set;}
    [Required,Range(typeof(decimal),"0","99999999999999")]public decimal? BaseParafiscalMensual {get;set;}
    [Required,StringLength(1000)]public string Fuente {get;set;}="";
    [Microsoft.AspNetCore.Mvc.ModelBinding.Validation.ValidateNever]public string Colaborador {get;set;}="";
    [Microsoft.AspNetCore.Mvc.ModelBinding.Validation.ValidateNever]public string Contrato {get;set;}="";
    [Microsoft.AspNetCore.Mvc.ModelBinding.Validation.ValidateNever]public string Periodo {get;set;}="";
    [Microsoft.AspNetCore.Mvc.ModelBinding.Validation.ValidateNever]public string Estado {get;set;}="";
    public decimal DiasSalario {get;set;}
    public decimal IbcPeriodo {get;set;}
    public decimal Salario {get;set;}
}
