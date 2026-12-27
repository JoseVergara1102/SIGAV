using Microsoft.EntityFrameworkCore;

namespace Sigav.Data;

public static class InicializadorSigavNomina
{
    public static async Task Preparar(SigavSeguridadContext db, string root)
    {
        var conexion = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(db.Database.GetConnectionString());
        if (!string.Equals(conexion.InitialCatalog, "SigavSeguridad", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("La navegación y los permisos se administran en SigavSeguridad.");
        await using var tx = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(Path.Combine(root, "Database", "SigavNomina-Navegacion.sql")));
        await tx.CommitAsync();
    }
}
