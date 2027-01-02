using System.Data;
using System.Globalization;
using System.Text.RegularExpressions;
using Sigav.Models;

namespace Sigav.Areas.Nomina.Models;

/// <summary>Datos de la empresa que encabezan un documento impreso de Nómina.</summary>
public record EmpresaDocumento(string Nombre,string Nit,string? Logo,string Color,string Contacto)
{
    public static EmpresaDocumento Leer(DataRow r)
    {
        string? T(string c)=>r[c] is string s&&!string.IsNullOrWhiteSpace(s)?s.Trim():null;
        var color=T("ColorPrimario");
        return new(T("Empresa")??"",T("Nit")??"",T("Logo"),color!=null&&Regex.IsMatch(color,"^#[0-9a-fA-F]{6}$")?color:"#176b87",string.Join(" · ",new[]{T("Direccion"),T("Telefono") is {} t?"Tel. "+t:null,T("Correo")}.Where(x=>x!=null)));
    }
}
public record LineaComprobante(string Codigo,string Nombre,string Cantidad,string Detalle,decimal Valor);
/// <summary>Hoja que recibe el colaborador: lo pagado, lo descontado y el neto. No incluye los costos de la empresa.</summary>
public record ComprobantePago(int Id,string Titulo,string Numero,string Estado,string Periodo,string Nombre,string Identificacion,List<(string Nombre,string Valor)> Datos,List<LineaComprobante> Devengos,List<LineaComprobante> Deducciones,decimal TotalDevengos,decimal TotalDeducciones,decimal Neto,string EtiquetaNeto,string Pago,EmpresaDocumento Empresa)
{
    /// <summary>Aviso que cruza la hoja cuando el resultado no está vigente o falta aprobarlo.</summary>
    public string? Marca=>Estado is "Aprobada" or "Cerrada"?null:Estado is "Calculada" or "Revisada"?"SIN APROBAR":"ANULADO";

    public static string Dinero(object valor)=>"$ "+Convert.ToDecimal(valor).ToString("N0",Es);
    public static string Dia(DateTime f)=>f.ToString("dd/MM/yyyy");
    public static string Rango(DateTime a,DateTime b)=>a.Year==b.Year&&a.Month==b.Month?$"{a.Day} al {b.Day} de {b.ToString("MMMM 'de' yyyy",Es)}":$"{Dia(a)} al {Dia(b)}";
    private static readonly CultureInfo Es=CultureInfo.GetCultureInfo("es-CO");
    /// <summary>Conceptos cuya cantidad son días de ausencia o descanso.</summary>
    private static readonly HashSet<string> EnDias=["DV20","DV21","DV25","DV50","DV51","DV52","DV53","DV54","DV55","DV59","DV71","DV72"];

    /// <summary>Una hoja por resultado; del mes, una hoja por contrato con sus quincenas sumadas.</summary>
    public static List<ComprobantePago> Nomina(DataSet d,bool delMes=false)
    {
        var cabeceras=d.Tables[0].Rows.Cast<DataRow>().ToDictionary(r=>(int)r["Id"]);var lineas=d.Tables[2].Rows.Cast<DataRow>().ToLookup(l=>(int)l["LiquidacionEmpleadoId"]);var datos=d.Tables[3].Rows.Cast<DataRow>().ToDictionary(r=>(int)r["Id"]);
        var prestaciones=(d.Tables.Count>4?d.Tables[4].Rows.Cast<DataRow>():[]).ToLookup(r=>(int)r["ContratoId"]);
        DataRow Cabecera(DataRow e)=>cabeceras[(int)datos[(int)e["Id"]]["LiquidacionId"]];
        return d.Tables[1].Rows.Cast<DataRow>().GroupBy(e=>delMes?(int)datos[(int)e["Id"]]["ContratoId"]:(int)e["Id"]).Select(g=>
        {
            var partes=g.OrderBy(e=>(DateTime)Cabecera(e)["Desde"]).ToList();var e=partes[^1];var id=(int)e["Id"];var x=datos[id];var c=Cabecera(e);var inicio=(DateTime)Cabecera(partes[0])["Desde"];
            // Prestaciones aprobadas en el mes: el comprobante final reúne todo lo que recibe el colaborador.
            var extras=delMes?prestaciones[g.Key].ToList():[];decimal Extra(string n)=>extras.Where(l=>(string)l["Naturaleza"]==n).Sum(l=>(decimal)l["Valor"]);var netoExtra=Extra("Devengo")-Extra("Deduccion");
            decimal S(string campo)=>partes.Sum(p=>(decimal)p[campo]);
            var suyas=partes.SelectMany(p=>lineas[(int)p["Id"]]).ToList();var cotizado=Cotizado(suyas);
            List<LineaComprobante> De(string n)=>suyas.Where(l=>(string)l["Naturaleza"]==n).GroupBy(l=>((string)l["Codigo"],(string)l["Nombre"])).Where(k=>k.Sum(l=>(decimal)l["Valor"])!=0).OrderBy(k=>k.Key.Item1).Select(k=>{var (cantidad,detalle)=Medida(k.ToList(),cotizado);return new LineaComprobante(k.Key.Item1,k.Key.Item2,cantidad,detalle,k.Sum(l=>(decimal)l["Valor"]));}).Concat(extras.Where(l=>(string)l["Naturaleza"]==n).Select(l=>new LineaComprobante("",(string)l["Concepto"],(decimal)l["Dias"]>0?Dias((decimal)l["Dias"]):"",(decimal)l["Dias"]>0?"Base "+Dinero(l["Base"]):"",(decimal)l["Valor"]))).ToList();
            var estado=partes.Select(p=>(string)Cabecera(p)["Estado"]).FirstOrDefault(s=>s is not("Aprobada" or "Cerrada"))??(string)c["Estado"];var pagado=partes.All(p=>Pagado(datos[(int)p["Id"]]))&&extras.All(l=>(bool)l["Pagada"]);
            var pago=partes.Count==1?EstadoPago(x,(DateTime)c["Pago"]):string.Join(" · ",partes.Select(p=>{var y=datos[(int)p["Id"]];return $"{Dinero(p["Neto"])} {(Pagado(y)?"pagados el "+Dia((DateTime)y["PagoFecha"]):"con pago el "+Dia((DateTime)Cabecera(p)["Pago"]))}";}));
            if(netoExtra!=0)pago+=$" · {Dinero(netoExtra)} de prestaciones";
            return new ComprobantePago(id,delMes?"Comprobante de pago del mes":"Comprobante de pago de nómina",delMes?$"{c["Hasta"]:yyyyMM}-{id}":$"{c["Periodo"]}-{id}",estado,Rango(inicio,(DateTime)c["Hasta"]),(string)e["Nombre"],Documento(x,e),
                Reunir(("Cargo",x["Cargo"]),("Centro de costo",x["CentroCosto"]),("Contrato",e["Contrato"]),("Salario mensual",Dinero(e["Salario"])),("Días pagados",Cifra(S("DiasSalario"))),("Base de cotización",Dinero(partes.Sum(p=>(decimal)datos[(int)p["Id"]]["IBC"]))),("EPS",x["Eps"]),("Pensión",x["Pension"]),("Consignación",Cuenta(x))),
                De("Devengo"),De("Deduccion"),S("Devengos")+Extra("Devengo"),S("Deducciones")+Extra("Deduccion"),S("Neto")+netoExtra,pagado?"Neto pagado":"Neto a pagar",pago,EmpresaDocumento.Leer(c));
        }).OrderBy(h=>h.Nombre,StringComparer.Create(Es,true)).ToList();
    }
    public static List<ComprobantePago> Prestacion(DataSet d)
    {
        var c=d.Tables[0].Rows[0];var id=(int)c["Id"];var tipo=(string)c["Tipo"];var corte=(DateTime)c["Hasta"];var empresa=EmpresaDocumento.Leer(c);var lineas=d.Tables[2].Rows.Cast<DataRow>().ToLookup(l=>(int)l["PrestacionEmpleadoId"]);
        var titulo=tipo switch{"Prima"=>"Comprobante de prima de servicios","Intereses"=>"Comprobante de intereses sobre cesantías","Cesantias"=>"Comprobante de consignación de cesantías",_=>"Liquidación definitiva del contrato"};
        return d.Tables[1].Rows.Cast<DataRow>().Select(e=>
        {
            var suyas=lineas[(int)e["Id"]].Where(l=>(decimal)l["Valor"]!=0).ToList();
            List<LineaComprobante> De(bool descuento)=>suyas.Where(l=>(string)l["Naturaleza"]=="Deduccion"==descuento).Select(l=>new LineaComprobante("",(string)l["Concepto"],descuento?"":(decimal)l["Dias"]>0?Dias((decimal)l["Dias"]):(int)l["Orden"]==0?(string)l["Formula"]:"",descuento||(decimal)l["Base"]==0?"":"Base "+Dinero(l["Base"]),(decimal)l["Valor"])).ToList();
            var causa=CatalogoNomina.CausasRetiro.FirstOrDefault(k=>k.Valor==c["Causa"] as string)?.Texto;
            return new ComprobantePago((int)e["Id"],titulo,$"PR{id}-{e["Id"]}",(string)c["Estado"],tipo=="Retiro"?"Retiro el "+Dia(corte):e["Desde"] is DateTime desde?Rango(desde,corte):"Corte "+Dia(corte),(string)e["Nombre"],Documento(e,e),
                Reunir(("Cargo",e["Cargo"]),("Contrato",e["Contrato"]),("Ingreso",Dia((DateTime)e["Ingreso"])),("Fecha de retiro",tipo=="Retiro"?Dia(corte):null),("Causa",tipo=="Retiro"?causa:null),("Salario mensual",Dinero(e["Salario"])),("Promedio variable",(decimal)e["Variable"]!=0?Dinero(e["Variable"]):null),("Auxilio de transporte",(decimal)e["Transporte"]!=0?Dinero(e["Transporte"]):null),tipo=="Cesantias"?("Fondo de cesantías",e["Fondo"]):("Consignación",Cuenta(e))),
                De(false),De(true),(decimal)e["Devengos"],(decimal)e["Deducciones"],(decimal)e["Neto"],tipo=="Cesantias"?(Pagado(e)?"Valor consignado al fondo":"Valor por consignar al fondo"):Pagado(e)?"Neto pagado":"Neto a pagar",EstadoPago(e,null),empresa);
        }).ToList();
    }
    private static List<(string,string)> Reunir(params (string Nombre,object? Valor)[] datos)=>datos.Select(x=>(x.Nombre,(x.Valor as string)?.Trim()??"")).Where(x=>x.Item2!="").ToList();
    private static string Cifra(object v)=>Convert.ToDecimal(v).ToString("0.##",Es);
    private static string Documento(DataRow tipo,DataRow e)=>$"{(tipo["TipoIdentificacion"] is string t&&t!=""?t:"CC")} {e["Identificacion"]}";
    private static string? Cuenta(DataRow r)=>r["Banco"] is string b&&FichaRapida.Cuenta(r["Cuenta"] as string) is {} n?$"{b} · {r["TipoCuenta"]} {n}":null;
    private static bool Pagado(DataRow r)=>r["PagoEstado"] as string=="Pagado";
    private static string EstadoPago(DataRow r,DateTime? previsto)=>Pagado(r)?$"Pagado el {Dia((DateTime)r["PagoFecha"])}{(r["PagoReferencia"] is string f&&f!=""?" · referencia "+f:"")}":previsto is {} p?"Fecha de pago prevista: "+Dia(p):"Pago por confirmar";
    private static string Dias(decimal n)=>Cifra(n)+(n==1?" día":" días");
    /// <summary>Base de cotización de estas líneas: la usa la solidaridad, que se guarda sin base propia.</summary>
    public static decimal Cotizado(IEnumerable<DataRow> lineas)=>lineas.Where(l=>(string)l["Codigo"] is "DX02" or "DX03").GroupBy(l=>(string)l["Codigo"]).Select(g=>g.Sum(l=>(decimal)l["Base"])).DefaultIfEmpty(0).Max();
    /// <summary>Cantidad (días, horas, porcentaje o unidades) y base de un concepto, sumando las líneas que lo forman.</summary>
    public static (string Cantidad,string Detalle) Medida(IReadOnlyList<DataRow> lineas,decimal cotizado)
    {
        var l=lineas[0];var codigo=(string)l["Codigo"];var metodo=(string)l["Metodo"];var cantidad=lineas.Where(r=>(decimal)r["Valor"]!=0||(decimal)r["Diferido"]!=0).Sum(r=>r["Cantidad"] is decimal c?c:0);
        if(metodo=="Horas")return (Cifra(cantidad)+(cantidad==1?" hora":" horas"),"");
        if(metodo=="Salario"||metodo.StartsWith("AuxilioTransporte")||EnDias.Contains(codigo))return (Dias(cantidad),"");
        if(metodo is "Novedad" or "Fijo"&&codigo!="DX05")return (codigo=="DX01"||cantidad<=0?"":Cifra(cantidad),"");
        var suma=codigo=="DX05"?cotizado:lineas.Sum(r=>(decimal)r["Base"]);
        return suma>0?(Math.Round(lineas.Sum(r=>(decimal)r["Valor"])*100/suma,2).ToString("0.##",Es)+" %","Sobre "+Dinero(suma)):("","");
    }

    /// <summary>Valor en palabras, como se escribe en un comprobante colombiano.</summary>
    public static string EnLetras(decimal valor)
    {
        var redondo=Math.Round(Math.Abs(valor),2,MidpointRounding.AwayFromZero);var entero=(long)redondo;var centavos=(int)((redondo-entero)*100);
        var texto=entero==0?"cero":Letras(entero);
        texto=(valor<0?"menos ":"")+texto+(entero>=1_000_000&&entero%1_000_000==0?" de pesos":entero==1?" peso":" pesos")+(centavos>0?$" con {centavos:00}/100":"")+" M/CTE";
        return char.ToUpper(texto[0],Es)+texto[1..];
    }
    private static readonly string[] Unidades=["","un","dos","tres","cuatro","cinco","seis","siete","ocho","nueve","diez","once","doce","trece","catorce","quince","dieciséis","diecisiete","dieciocho","diecinueve","veinte","veintiún","veintidós","veintitrés","veinticuatro","veinticinco","veintiséis","veintisiete","veintiocho","veintinueve"];
    private static readonly string[] Decenas=["","","","treinta","cuarenta","cincuenta","sesenta","setenta","ochenta","noventa"];
    private static readonly string[] Centenas=["","ciento","doscientos","trescientos","cuatrocientos","quinientos","seiscientos","setecientos","ochocientos","novecientos"];
    private static string Letras(long n)
    {
        static string Une(string a,string b)=>b==""?a:a==""?b:a+" "+b;
        if(n>=1_000_000)return Une(n/1_000_000==1?"un millón":Letras(n/1_000_000)+" millones",Letras(n%1_000_000));
        if(n>=1000)return Une(n/1000==1?"mil":Letras(n/1000)+" mil",Letras(n%1000));
        if(n==100)return "cien";
        if(n>100)return Une(Centenas[n/100],Letras(n%100));
        return n<30?Unidades[n]:Decenas[n/10]+(n%10==0?"":" y "+Unidades[n%10]);
    }
}
/// <summary>Visor de una o varias hojas listas para imprimir o guardar en PDF.</summary>
public record VisorComprobantes(string Titulo,string Subtitulo,List<ComprobantePago> Hojas,string Volver,string? Exportar,string? Mes=null);
public record ConfiguracionComprobantes(int EmpresaId,byte[] Version,string Prefijo,int Siguiente,string Ambiente,int MunicipioId,string ExigeAprobada,string MetodoPago,string Asunto,string Mensaje);
public record FirmaComprobantes(int EmpresaId,string SoftwareId,string? Pin,IFormFile? Archivo,string? Clave);
