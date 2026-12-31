namespace Sigav.Models;

/// <summary>Resumen de solo lectura que se abre en la ventana flotante de los listados.</summary>
public record FichaRapida(string Titulo,string Subtitulo,string Estado,bool Vigente,List<GrupoFicha> Grupos,List<AccionFicha> Acciones,string? Foto=null)
{
    public static string Cop(decimal valor)=>"$ "+valor.ToString("N0",System.Globalization.CultureInfo.GetCultureInfo("es-CO"));
    public static string? Dia(DateOnly? fecha)=>fecha?.ToString("dd/MM/yyyy");
    /// <summary>Solo deja ver los últimos cuatro dígitos de la cuenta.</summary>
    public static string? Cuenta(string? numero)=>string.IsNullOrWhiteSpace(numero)?null:numero.Trim().Length<=4?"••••":"•••• "+numero.Trim()[^4..];
}
public record GrupoFicha(string Titulo,params (string Nombre,string? Valor)[] Datos);
public record AccionFicha(string Texto,string Url,bool Principal=false,bool Ventana=false);
