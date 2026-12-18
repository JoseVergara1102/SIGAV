using Microsoft.EntityFrameworkCore;
namespace Sigav.Data;
public static class InicializadorTickets
{
    public static async Task ActualizarAsync(SigavSeguridadContext db,string root)
    {
        await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        await db.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(Path.Combine(root,"Database","ActualizarTickets.sql")));
        await db.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(Path.Combine(root,"Database","ActualizarTicketsRoles.sql")));
        await db.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(Path.Combine(root,"Database","ActualizarCuentasBuscadores.sql")));
        await db.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(Path.Combine(root,"Database","TrasladarOrganizacionConfiguracion.sql")));
        await tx.CommitAsync();
    }
}
