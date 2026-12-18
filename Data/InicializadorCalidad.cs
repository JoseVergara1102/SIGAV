using Microsoft.EntityFrameworkCore;
namespace Sigav.Data;
public static class InicializadorCalidad
{
    public static async Task ActualizarAsync(SigavSeguridadContext db,string root)
    {
        await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        await db.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(Path.Combine(root,"Database","ActualizarCalidad.sql")));
        await db.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(Path.Combine(root,"Database","ActualizarCalidadIntegral.sql")));
        await db.Database.ExecuteSqlRawAsync(ProcedimientosSistema.Generar(db.Model,[typeof(Sigav.Areas.Calidad.Models.CalVinculo)]));
        await tx.CommitAsync();
    }
}
