using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

namespace Sigav.Data;

public static class InicializadorMaestrosCompartidos
{
    public static async Task Preparar(SigavSeguridadContext seguridad,string root)
    {
        var configurada=new SqlConnectionStringBuilder(seguridad.Database.GetConnectionString());
        if(!configurada.InitialCatalog.Equals("SigavSeguridad",StringComparison.OrdinalIgnoreCase)||configurada.DataSource.Contains("26.1.90.101",StringComparison.OrdinalIgnoreCase)||configurada.DataSource.Contains("SRVCCVC",StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("La unificación solo se ejecuta en la base de trabajo configurada en el proyecto.");
        await using var conexion=new SqlConnection(configurada.ConnectionString);await conexion.OpenAsync();
        await using(var verificar=conexion.CreateCommand())
        {
            verificar.CommandText="SELECT CONVERT(nvarchar(128),SERVERPROPERTY('ServerName'));";
            if(Convert.ToString(await verificar.ExecuteScalarAsync())!.Contains("SRVCCVC",StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("La instancia externa es únicamente de lectura.");
        }
        await using var tx=(SqlTransaction)await conexion.BeginTransactionAsync();
        await using(var persistencia=new SqlCommand(ProcedimientosSistema.Generar(seguridad.Model),conexion,tx){CommandTimeout=180})await persistencia.ExecuteNonQueryAsync();
        await using(var activos=new SqlCommand(ProcedimientosActivoFijo.Generar(seguridad.Model,[typeof(Sigav.Areas.ActivoFijo.Models.AfEquipo)]),conexion,tx){CommandTimeout=180})await activos.ExecuteNonQueryAsync();
        foreach(var archivo in new[]{"MaestrosPersonal-Unificar.sql","MaestrosPersonal-Persistencia.sql","MaestrosPersonal-Integridad.sql","NominaTalento.sql"})
        {
            if(archivo=="MaestrosPersonal-Integridad.sql")
            {
                await using var cambiar=conexion.CreateCommand();cambiar.Transaction=tx;cambiar.CommandText="USE sigavnomina;";await cambiar.ExecuteNonQueryAsync();
            }
            foreach(var lote in Regex.Split(await File.ReadAllTextAsync(Path.Combine(root,"Database",archivo)),@"^\s*GO\s*$",RegexOptions.Multiline|RegexOptions.IgnoreCase).Where(l=>!string.IsNullOrWhiteSpace(l)))
            {
                await using var comando=new SqlCommand(lote,conexion,tx){CommandTimeout=180};await comando.ExecuteNonQueryAsync();
            }
        }
        await tx.CommitAsync();
    }
}
