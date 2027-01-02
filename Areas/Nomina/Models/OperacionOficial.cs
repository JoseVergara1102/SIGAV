using System.Data;
namespace Sigav.Areas.Nomina.Models;

public record ConsultaMesVista(int EmpresaId,DateOnly Mes,DataSet Datos);
public class PrestacionEntrada
{
    public int EmpresaId{get;set;}public string Tipo{get;set;}="";public DateOnly Hasta{get;set;}public DateOnly? Desde{get;set;}
    public int? ContratoId{get;set;}public string? Causa{get;set;}public decimal? Variable{get;set;}public decimal? DiasVacaciones{get;set;}
    public DateOnly? DesdePrima{get;set;}public DateOnly? DesdeCesantias{get;set;}
    public string Soporte{get;set;}="";public Guid Solicitud{get;set;}
    /// <summary>En un retiro es obligatorio responder si la liquidación paga también los días laborados.</summary>
    public bool? IncluyeDias{get;set;}
}

/// <summary>Datos de la liquidación rápida; lo que llega vacío usa la propuesta calculada.</summary>
public class RetiroRapidoEntrada
{
    public DateOnly? Fecha{get;set;}public string? Causa{get;set;}public decimal? Variable{get;set;}public decimal? DiasVacaciones{get;set;}
    public DateOnly? DesdePrima{get;set;}public DateOnly? DesdeCesantias{get;set;}
    /// <summary>«sin» calcula con promedio variable en cero; cualquier otro valor usa el promedio.</summary>
    public string? Extras{get;set;}public bool SinExtras=>Extras=="sin";
    /// <summary>«si» paga también los días laborados; «no» los deja para la nómina. Vacío: todavía no se ha respondido.</summary>
    public string? Dias{get;set;}public bool? IncluyeDias=>Dias switch{"si"=>true,"no"=>false,_=>null};
}
/// <summary>Ventanas flotantes del contrato: fechas, periodos de vacaciones y liquidación.</summary>
public record ContratoFechasVista(System.Data.DataSet Datos,string? Mensaje=null,string? Error=null,int? Editar=null,RetiroRapidoEntrada? Retiro=null,System.Data.DataSet? Calculo=null);

/// <summary>Recargos y horas extra del cuadro de turnos que la nómina de un periodo todavía no tiene.</summary>
public record HorasPendientes(string Huella,int Personas,decimal Horas,List<HoraPendiente> Filas,int SinDecidir=0);
public record HoraPendiente(string Inicio,int EmpleadoId,string Codigo,decimal Cantidad);
public record RecalculoVista(System.Data.DataSet Datos,HorasPendientes? Turnos)
{
    public int Diferencias=>Datos.Tables[1].Rows.Cast<System.Data.DataRow>().Count(r=>(bool)r["Diferente"]);
}
public record SimulacionPagoVista(System.Data.DataSet Datos,string Mes,System.Data.DataSet? Pago=null,string? Error=null,bool SinExtras=false,bool SinCuadro=false);
public static class FichaRapidaNomina
{
    public static readonly (string Valor,string Texto)[] Tipos=[("IncapacidadGeneral","Incapacidad de origen general"),("AccidenteTrabajo","Accidente de trabajo"),("EnfermedadLaboral","Enfermedad laboral"),("MaternidadPaternidad","Licencia de maternidad o paternidad"),("Luto","Licencia por luto"),("LicenciaRemunerada","Licencia remunerada"),("LicenciaNoRemunerada","Licencia no remunerada"),("Suspension","Suspensión del contrato"),("Vacaciones","Vacaciones"),("NoAfecta","No cambia el pago")];
    /// <summary>Nombre legible de un tipo de Nómina; los motivos de Talento Humano ya lo son.</summary>
    public static string Ausencia(object motivo)=>Tipos.FirstOrDefault(t=>t.Valor==motivo.ToString()).Texto??motivo.ToString()!;
    public static string Tramo(DateTime inicio,DateTime fin)=>$"{inicio.Day} al {fin.Day}";
}

/// <summary>Provisiones o aportes de una liquidación, con una columna por concepto. Las filas traen Empleado, Contrato, Codigo, Nombre, Naturaleza y Valor.</summary>
public record CostosNominaVista(System.Data.DataTable Lineas,string Naturaleza,string Id)
{
    private static readonly (string Codigo,string Nombre,bool Parafiscal)[] Orden=[("PR-PRIMA","Prima de servicios",false),("PR-CESANTIAS","Cesantías",false),("PR-INTCES","Intereses de cesantías",false),("PR-VACACIONES","Vacaciones",false),("AP-SALUD","Salud",false),("AP-PENSION","Pensión",false),("AP-ARL","Riesgos laborales",false),("AP-CAJA","Caja de compensación",true),("AP-SENA","SENA",true),("AP-ICBF","ICBF",true)];
    public List<System.Data.DataRow> Filas{get;}=Lineas.Rows.Cast<System.Data.DataRow>().Where(r=>(string)r["Naturaleza"]==Naturaleza).ToList();
    public List<(string Codigo,string Nombre,bool Parafiscal,decimal Total)> Columnas()=>Filas.GroupBy(r=>(string)r["Codigo"]).Select(g=>{var i=Array.FindIndex(Orden,o=>o.Codigo==g.Key);return (i<0?99:i,Columna:(g.Key,i<0?(string)g.First()["Nombre"]:Orden[i].Nombre,i>=0&&Orden[i].Parafiscal,g.Sum(r=>(decimal)r["Valor"])));}).OrderBy(x=>x.Item1).Select(x=>x.Columna).ToList();
    public decimal Total=>Filas.Sum(r=>(decimal)r["Valor"]);
}

/// <summary>Horas extras de un periodo. Horas llega nulo si las fechas no son una quincena ni un mes completo.</summary>
public record HorasExtrasVista(List<NmPeriodo> Periodos,NmPeriodo? Periodo,Sigav.Areas.TalentoHumano.Models.HorasVista? Horas,string? Aviso=null);

/// <summary>Estado en Contabilidad de las tres partes de la nómina, de un mes o de una sola liquidación.</summary>
public record EstadoContableVista(System.Data.DataSet Datos)
{
    /// <summary>Parte de la nómina, título y pestaña de la liquidación donde se contabiliza.</summary>
    public static readonly (string Hecho,string Titulo,string Pestana)[] Partes=[("Liquidacion","Nómina","nomina"),("Provision","Provisiones","provisiones"),("Aportes","Parafiscales","parafiscales")];
    public System.Data.DataRow Cabecera=>Datos.Tables[0].Rows[0];
    public int? LiquidacionId=>Cabecera["LiquidacionId"] as int?;
    public bool Conectada=>(bool)Cabecera["ConContabilidad"]&&(bool)Cabecera["EmpresaCoincide"];
    /// <summary>Todos los periodos consultados tienen su resultado aprobado.</summary>
    public bool Aprobado=>(int)Cabecera["Periodos"]>0&&(int)Cabecera["SinAprobar"]==0;
    public List<System.Data.DataRow> De(string hecho)=>Datos.Tables[1].Rows.Cast<System.Data.DataRow>().Where(r=>(string)r["Hecho"]==hecho).ToList();
    public List<System.Data.DataRow> PorContabilizar(string hecho)=>De(hecho).Where(r=>(string)r["Estado"] is "Listo" or "Error").ToList();
    /// <summary>Partes con comprobante en Contabilidad, incluso si allá ya se reversó.</summary>
    public List<System.Data.DataRow> PorRevertir(string hecho)=>De(hecho).Where(r=>(string)r["Estado"] is "Contabilizado" or "Reversado").ToList();
    public List<System.Data.DataRow> Cuentas(string hecho)=>Datos.Tables[2].Rows.Cast<System.Data.DataRow>().Where(r=>(string)r["Hecho"]==hecho).ToList();
}
public record ContabilizarParteVista(EstadoContableVista Estado,string Hecho,bool Puede,int PeriodosSinCrear=0);
