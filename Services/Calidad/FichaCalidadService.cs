using System.Globalization;
using System.Text.Json;
using Sigav.Areas.Calidad.Models;
namespace Sigav.Services.Calidad;

public static class RelojCalidad
{
    public static DateTime Hoy => DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(-5)).Date;
}
public static class FichaCalidadService
{
    public static Dictionary<string,string> Validar(CalRegistro registro)
    {
        var errores=new Dictionary<string,string>();
        var normalizados=new Dictionary<string,string>();
        foreach(var campo in FichasCalidad.Campos[registro.Tipo])
        {
            var valor=registro.Campos.GetValueOrDefault(campo.Clave)?.Trim()??"";
            var key="Campos["+campo.Clave+"]";
            if(campo.Obligatorio&&valor.Length==0) errores[key]="Completa "+campo.Nombre+".";
            if(valor.Length>campo.Maximo) errores[key]="El campo supera la longitud permitida.";
            if(valor.Length>0)
            {
                if(campo.Opciones!=null&&!campo.Opciones.Contains(valor))errores[key]="Selecciona una opción válida.";
                if(campo.Tipo=="date"&&!DateTime.TryParseExact(valor,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out _))errores[key]="Indica una fecha válida.";
                if(campo.Tipo is "integer" or "score"&&(!int.TryParse(valor,out var numero)||numero<0||numero>(campo.Tipo=="score"?5:1000000)))errores[key]="Indica un número dentro del rango permitido.";
            }
            normalizados[campo.Clave]=valor;
        }
        if(registro.Tipo=="capacitaciones"&&int.TryParse(normalizados.GetValueOrDefault("convocados"),out var convocados)&&int.TryParse(normalizados.GetValueOrDefault("asistentes"),out var asistentes)&&asistentes>convocados)errores["Campos[asistentes]"]="Los asistentes no pueden superar los convocados.";
        if(registro.Tipo=="pqrsf"&&DateTime.TryParseExact(normalizados.GetValueOrDefault("fechaRespuesta"),"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var respuesta)&&respuesta.Date<registro.Fecha.Date)errores["Campos[fechaRespuesta]"]="La respuesta no puede ser anterior a la radicación.";
        if(registro.Tipo=="pqrsf"&&registro.Fecha.Date>RelojCalidad.Hoy)errores["Fecha"]="La radicación no puede tener una fecha futura.";
        registro.Campos=normalizados;registro.DatosJson=JsonSerializer.Serialize(normalizados);
        return errores;
    }
    public static string? ImpedimentoCierre(CalRegistro registro)
    {
        registro.CargarCampos();
        if(registro.Tipo=="pqrsf"&&(string.IsNullOrWhiteSpace(registro.Campos.GetValueOrDefault("respuesta"))||string.IsNullOrWhiteSpace(registro.Campos.GetValueOrDefault("fechaRespuesta"))))return "Registra la respuesta y su fecha antes de cerrar la solicitud.";
        if(registro.Tipo=="comites"&&registro.Campos.GetValueOrDefault("quorum")!="Con quórum")return "Verifica el quórum antes de cerrar el acta.";
        var requeridos=registro.Tipo switch{
            "hallazgos"=>new[]{"causa","eficacia"},"cambios"=>["autorizacion","resultado"],
            "continuidad"=>["fechaPrueba","resultado"],"direccion"=>["evaluacion"],_=>[]};
        foreach(var clave in requeridos)if(string.IsNullOrWhiteSpace(registro.Campos.GetValueOrDefault(clave)))
            return "Antes de cerrar, completa: "+FichasCalidad.Campos[registro.Tipo].Single(c=>c.Clave==clave).Nombre+".";
        if(registro.Tipo=="continuidad"&&DateTime.TryParseExact(registro.Campos.GetValueOrDefault("fechaPrueba"),"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var prueba)&&prueba.Date>RelojCalidad.Hoy)return "La prueba de continuidad debe haberse realizado antes del cierre.";
        return null;
    }
}
