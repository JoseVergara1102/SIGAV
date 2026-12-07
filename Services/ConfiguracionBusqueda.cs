using Microsoft.EntityFrameworkCore;
using Sigav.Data;
namespace Sigav.Services;
public record OpcionesBusqueda(int Resultados=15,int Umbral=10);
public class ConfiguracionBusqueda(SigavSeguridadContext db,ILogger<ConfiguracionBusqueda> logger)
{
 private Task<OpcionesBusqueda>? consulta;
 public Task<OpcionesBusqueda> Obtener()=>consulta??=Cargar();
 private async Task<OpcionesBusqueda> Cargar(){try{return await db.ParametrosSistema.AsNoTracking().Select(p=>new OpcionesBusqueda(15,p.UmbralSelectorBusqueda)).SingleAsync();}catch(Exception ex)when(ErroresDatos.EsError(ex)){logger.LogWarning(ex,"Se utilizan los valores predeterminados de los buscadores.");return new();}}
}
