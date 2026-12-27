using Microsoft.EntityFrameworkCore;
namespace Sigav.Data;
public static class InicializadorTickets
{
    public static async Task ActualizarAsync(SigavSeguridadContext db,string root)
    {
        await using var tx=db.Database.CurrentTransaction==null?await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable):null;
        await db.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(Path.Combine(root,"Database","ActualizarTickets.sql")));
        await db.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(Path.Combine(root,"Database","ActualizarTicketsRoles.sql")));
        await db.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(Path.Combine(root,"Database","ActualizarCuentasBuscadores.sql")));
        await db.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(Path.Combine(root,"Database","TrasladarOrganizacionConfiguracion.sql")));
        if(await db.Database.SqlQueryRaw<int>("SELECT CASE WHEN OBJECT_ID(N'dbo.ThSolicitudDocumento',N'U') IS NULL THEN 0 ELSE 1 END AS [Value]").SingleAsync()==1)
            await db.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(Path.Combine(root,"Database","IntegrarTicketsTalentoSistemas.sql")));
        await InicializadorMesaServicios.Preparar(db,root);
        if(await db.Database.SqlQueryRaw<int>("SELECT CASE WHEN OBJECT_ID(N'dbo.CalVinculos',N'U') IS NULL THEN 0 ELSE 1 END AS [Value]").SingleAsync()==1)
            await InicializadorIntegracionMesa.Preparar(db,root);
        if(tx!=null)await tx.CommitAsync();
    }
}
