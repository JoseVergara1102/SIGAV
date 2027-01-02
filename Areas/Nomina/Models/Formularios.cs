using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace Sigav.Areas.Nomina.Models;

public record OpcionNm(string Valor,string Texto);
public record CampoNm(string Nombre,string Etiqueta,string Tipo="text",List<OpcionNm>? Opciones=null,string? Grupo=null,string? Aviso=null);
public record FilaNm(int Id,string[] Valores,byte[] Version,string? Estado=null);
/// <summary>Datos del botón de eliminación definitiva, visible solo para el rol Administrador.</summary>
public record EliminarNm(string Entidad,int Id,object? Version,string Nombre,string? Volver=null,string? Detalle=null,bool Icono=false);
public class ListaNominaVista
{
    public string Titulo {get;set;}="";
    public string Descripcion {get;set;}="";
    public string[] Columnas {get;set;}=[];
    public List<FilaNm> Filas {get;set;}=[];
    public int Total {get;set;}
    public int Pagina {get;set;}
    public string? Q {get;set;}
    public string? Tipo {get;set;}
    public string? Estado {get;set;}
    public bool FiltrarEstado {get;set;}
}
public class FormularioNominaVista
{
    public string Titulo {get;set;}="";
    public string? Tipo {get;set;}
    public IRegistroNm Registro {get;set;}=null!;
    public bool Editar {get;set;}
    public List<CampoNm> Campos {get;set;}=[];
    public object? Valor(string nombre)=>Registro.GetType().GetProperty(nombre)?.GetValue(Registro);
    public string Texto(string nombre)=>Valor(nombre) switch {DateOnly d=>d.ToString("yyyy-MM-dd"),decimal d=>d.ToString(CultureInfo.InvariantCulture),null=>"",var v=>v.ToString()??""};
    public bool Obligatorio(string nombre)=>Registro.GetType().GetProperty(nombre)?.GetCustomAttributes(typeof(RequiredAttribute),true).Length>0;
}
