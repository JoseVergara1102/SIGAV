using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

namespace Sigav.Data;

/// <summary>Reúne Nómina y Talento Humano en SigavSeguridad. Inventario y Contabilidad conservan sus bases.</summary>
public static class InicializadorTrasladoNomina
{
    // Primero las vistas y la persistencia de Talento Humano; los procesos de Nómina las consultan.
    private static readonly string[] Archivos=["TrasladarNominaSeguridad.sql","MaestrosPersonal-Unificar.sql","MaestrosPersonal-Persistencia.sql","MaestrosPersonal-Integridad.sql","NominaMunicipios.sql",
        "NominaOrganizacion.sql","NominaProcesos.sql","NominaPrivada2027.sql","NominaSalarioMinimo.sql","NominaLiquidacion.sql","NominaMensual.sql","NominaGestion.sql","NominaTalento.sql","NominaConceptosOrigen.sql","NominaOrigenRemoto.sql","NominaAutomatizacion.sql","NominaValidacion.sql","NominaContratoFechas.sql","NominaAfiliacionesOrigen.sql","NominaDatosPersonales.sql","NominaOperacion.sql","NominaElectronica.sql","NominaCaptura.sql","NominaEliminacion.sql","NominaTurnos.sql"];
    private static readonly string[] ArchivosContabilidad=["ContabilidadCentros.sql","ContabilidadIntegracion.sql","ContabilidadValidacion.sql","ContabilidadNomina.sql"];

    public static async Task Ejecutar(SigavSeguridadContext seguridad,SigavContabilidadContext contabilidad,string root)
    {
        var destino=new SqlConnectionStringBuilder(seguridad.Database.GetConnectionString());var libro=new SqlConnectionStringBuilder(contabilidad.Database.GetConnectionString());
        if(!destino.InitialCatalog.Equals("SigavSeguridad",StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Nómina se traslada únicamente a SigavSeguridad.");
        if(!libro.InitialCatalog.Equals("SigavContabilidad",StringComparison.OrdinalIgnoreCase)||!libro.DataSource.Equals(destino.DataSource,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("SigavContabilidad debe estar en la misma instancia para actualizar su integración con Nómina.");
        await using var cn=new SqlConnection(destino.ConnectionString);await cn.OpenAsync();
        await using var tx=(SqlTransaction)await cn.BeginTransactionAsync();
        foreach(var archivo in Archivos)await EjecutarArchivo(cn,tx,root,archivo);
        await using(var existe=new SqlCommand("SELECT DB_ID(N'SigavContabilidad');",cn,tx))
            if(await existe.ExecuteScalarAsync() is not DBNull)
            {
                await using(var cambiar=new SqlCommand("USE SigavContabilidad;",cn,tx))await cambiar.ExecuteNonQueryAsync();
                foreach(var archivo in ArchivosContabilidad)await EjecutarArchivo(cn,tx,root,archivo);
            }
        await tx.CommitAsync();
    }
    private static async Task EjecutarArchivo(SqlConnection cn,SqlTransaction tx,string root,string archivo)
    {
        foreach(var lote in Regex.Split(await File.ReadAllTextAsync(Path.Combine(root,"Database",archivo)),@"^\s*GO\s*$",RegexOptions.Multiline|RegexOptions.IgnoreCase).Where(l=>!string.IsNullOrWhiteSpace(l)))
        {
            await using var comando=new SqlCommand(lote,cn,tx){CommandTimeout=300};
            try{await comando.ExecuteNonQueryAsync();}
            catch(SqlException ex){throw new InvalidOperationException($"{archivo}, línea {ex.LineNumber} del lote «{lote.Trim().Split('\n')[0].Trim()}»: {ex.Message}",ex);}
        }
    }
}
