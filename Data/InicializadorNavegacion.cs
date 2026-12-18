using Microsoft.EntityFrameworkCore;
namespace Sigav.Data;
public static class InicializadorNavegacion
{
    public static async Task OrganizarAsync(SigavSeguridadContext db,string root)
    {
        await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        await db.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(Path.Combine(root,"Database","OrganizarNavegacionDoble.sql")));
        await db.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(Path.Combine(root,"Database","ActualizarNotificacionesLectura.sql")));
        await db.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(Path.Combine(root,"Database","TrasladarOrganizacionConfiguracion.sql")));
        await tx.CommitAsync();
    }
    public static async Task ActualizarAsync(SigavSeguridadContext db, string root)
    {
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        foreach (var archivo in new[] { "ActualizarNavegacion.sql", "SemillaNavegacion.sql" })
            await db.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(Path.Combine(root,"Database",archivo)));
        await db.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(Path.Combine(root,"Database","ActualizarNotificacionesLectura.sql")));
        await db.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(Path.Combine(root,"Database","TrasladarOrganizacionConfiguracion.sql")));
        await tx.CommitAsync();
    }
}
