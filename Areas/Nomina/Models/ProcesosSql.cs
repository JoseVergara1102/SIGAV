using System.Data;
namespace Sigav.Areas.Nomina.Models;

public class ProcesoSqlVista
{
    public string Tipo {get;set;}="";
    public DataSet Datos {get;set;}=new();
    public int? Seleccionado {get;set;}
    public DataTable Tabla(int indice)=>Datos.Tables.Count>indice?Datos.Tables[indice]:new DataTable();
}
public class ReglaCalculoEntrada
{
    public int EmpresaId {get;set;}
    public int ConceptoId {get;set;}
    public DateOnly Desde {get;set;}
    public DateOnly? Hasta {get;set;}
    public string Metodo {get;set;}="";
    public decimal Factor {get;set;}
    public decimal Divisor {get;set;}
    public string Fuente {get;set;}="";
}
public class BaseCalculoEntrada
{
    public int Id {get;set;}
    public byte[]? Version {get;set;}
    public int PeriodoId {get;set;}
    public int ContratoId {get;set;}
    public decimal DiasSalario {get;set;}
    public decimal IBC {get;set;}
    public decimal BasePrestaciones {get;set;}
    public string Fuente {get;set;}="";
}
