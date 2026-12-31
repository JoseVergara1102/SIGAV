namespace Sigav.Areas.Nomina.Models;

public record CampoGestionVista(string Nombre,string Etiqueta,string Tipo="text",string? Valor=null,List<OpcionNm>? Opciones=null,bool Obligatorio=true,string? Paso=null);

public class ObligacionEntrada
{
    public int ContratoId{get;set;} public int ConceptoId{get;set;}
    public string Tipo{get;set;}="";public string Tercero{get;set;}="";public string Referencia{get;set;}="";
    public decimal Capital{get;set;} public decimal Cuota{get;set;}public string Frecuencia{get;set;}="CadaNomina";
    public DateOnly Desde{get;set;} public DateOnly? Hasta{get;set;}
    public string Soporte{get;set;}="";
}
public class MovimientoSaldoEntrada
{
    public int ContratoId{get;set;}public string Tipo{get;set;}="";public DateOnly Fecha{get;set;}
    public decimal Valor{get;set;}public string Referencia{get;set;}="";public string Soporte{get;set;}="";
    public Guid Solicitud{get;set;}
}
public class VacacionEntrada
{
    public int ContratoId{get;set;}public DateOnly Inicio{get;set;}public DateOnly Fin{get;set;}
    public decimal Dias{get;set;}public string Soporte{get;set;}="";public Guid Solicitud{get;set;}
}
public class MapaContableEntrada
{
    public int Id{get;set;}public byte[]? Version{get;set;}public int EmpresaId{get;set;}public int? ConceptoId{get;set;}
    public string? CuentaDebito{get;set;}public string? CuentaCredito{get;set;}public string TerceroCredito{get;set;}="Empleado";public string? TerceroFijo{get;set;}public string Soporte{get;set;}="";
}
