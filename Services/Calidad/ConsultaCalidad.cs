using Microsoft.EntityFrameworkCore;
using Sigav.Areas.Calidad.Models;
using Sigav.Data;
namespace Sigav.Services.Calidad;
public class ConsultaCalidad(SigavSeguridadContext db,NavegacionService nav)
{
    public async Task<IQueryable<CalRegistro>> Autorizados()
    {
        var tipos=new List<string>();
        foreach(var tipo in CatalogoCalidad.Modulos.Keys)if(await nav.PuedeAsync("cal."+tipo))tipos.Add(tipo);
        return db.CalRegistros.AsNoTracking().Where(x=>tipos.Contains(x.Tipo));
    }
    public static string CeldaCsv(string? valor)
    {
        valor??="";
        if(valor.TrimStart().StartsWith('=')||valor.TrimStart().StartsWith('+')||valor.TrimStart().StartsWith('-')||valor.TrimStart().StartsWith('@')||valor.StartsWith('\t')||valor.StartsWith('\r'))valor="'"+valor;
        return "\""+valor.Replace("\"","\"\"")+"\"";
    }
}
