using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;
namespace Sigav.Data;
public static class InicializadorMesaServicios
{
    public static async Task Preparar(SigavSeguridadContext db,string root)
    {
        var c=new SqlConnectionStringBuilder(db.Database.GetConnectionString());
        if(!new[]{"DESKTOP-1PSCFFQ","lpc:DESKTOP-1PSCFFQ"}.Contains(c.DataSource,StringComparer.OrdinalIgnoreCase)||!c.InitialCatalog.Equals("SigavSeguridad",StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("La actualización requiere la conexión local SigavSeguridad del proyecto.");
        await using var tx=db.Database.CurrentTransaction==null?await db.Database.BeginTransactionAsync():null;
        foreach(var lote in Regex.Split(await File.ReadAllTextAsync(Path.Combine(root,"Database","MesaServiciosIntegral.sql")),@"^\s*GO\s*$",RegexOptions.Multiline|RegexOptions.IgnoreCase))
            if(!string.IsNullOrWhiteSpace(lote))await db.Database.ExecuteSqlRawAsync(lote);
        // Mantener la persistencia por procedimientos y los contratos EF del proyecto.
        await db.Database.ExecuteSqlRawAsync(ProcedimientosSistema.Generar(db.Model,new[]{
            typeof(Sigav.Areas.Tickets.Models.TkTicket),typeof(Sigav.Areas.Tickets.Models.TkEvento),
            typeof(Sigav.Areas.Tickets.Models.TkTipoSolicitud),typeof(Sigav.Areas.Tickets.Models.TkReglaServicio),
            typeof(Sigav.Areas.Tickets.Models.TkMatrizPrioridad),typeof(Sigav.Areas.Tickets.Models.TkRelacionTicket),typeof(Sigav.Areas.Tickets.Models.TkConocimiento)}));
        if(tx!=null)await tx.CommitAsync();
    }
}
