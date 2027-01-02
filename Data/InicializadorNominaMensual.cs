using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

namespace Sigav.Data;

public static class InicializadorNominaMensual
{
    public static async Task Preparar(SigavNominaContext db,SigavSeguridadContext seguridad,string root)
    {
        var configurada=new SqlConnectionStringBuilder(db.Database.GetConnectionString());
        var seguridadConfig=new SqlConnectionStringBuilder(seguridad.Database.GetConnectionString());
        if(!configurada.InitialCatalog.Equals("SigavSeguridad",StringComparison.OrdinalIgnoreCase)||configurada.DataSource.Contains("26.1.90.101",StringComparison.OrdinalIgnoreCase)||configurada.DataSource.Contains("SRVCCVC",StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("La liquidación se instala únicamente en la base de trabajo del proyecto.");
        if(!seguridadConfig.DataSource.Equals(configurada.DataSource,StringComparison.OrdinalIgnoreCase)||!seguridadConfig.InitialCatalog.Equals("SigavSeguridad",StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("La navegación debe pertenecer a la instancia de trabajo configurada.");
        await using var cn=new SqlConnection(configurada.ConnectionString);await cn.OpenAsync();
        await using(var verificar=cn.CreateCommand()){verificar.CommandText="SELECT CONVERT(nvarchar(128),SERVERPROPERTY('ServerName'));";if(Convert.ToString(await verificar.ExecuteScalarAsync())!.Contains("SRVCCVC",StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("El origen externo permanece exclusivamente de lectura.");}
        await using var tx=(SqlTransaction)await cn.BeginTransactionAsync();
        foreach(var archivo in new[]{"NominaPrivada2027.sql","NominaSalarioMinimo.sql","NominaProcesos.sql","NominaLiquidacion.sql","NominaMensual.sql","NominaGestion.sql","NominaAutomatizacion.sql","NominaValidacion.sql","NominaContratoFechas.sql","NominaOperacion.sql","NominaElectronica.sql","NominaCaptura.sql","NominaEliminacion.sql"})
        foreach(var lote in Regex.Split(await File.ReadAllTextAsync(Path.Combine(root,"Database",archivo)),@"^\s*GO\s*$",RegexOptions.Multiline|RegexOptions.IgnoreCase).Where(l=>!string.IsNullOrWhiteSpace(l)))
        {await using var cmd=new SqlCommand(lote,cn,tx){CommandTimeout=120};await cmd.ExecuteNonQueryAsync();}
        await tx.CommitAsync();
        await seguridad.Database.ExecuteSqlRawAsync("UPDATE dbo.NavModulos SET Nombre=N'Colaboradores',Descripcion=N'Personas, contratos y contacto del maestro compartido.' WHERE Codigo=N'nom.empleados'; UPDATE dbo.NavModulos SET Nombre=N'Liquidación de nómina',Descripcion=N'Resumen mensual, preparación por periodo y neto por colaborador.' WHERE Codigo=N'nom.liquidaciones';");
    }
}
