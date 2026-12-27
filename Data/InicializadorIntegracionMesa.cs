using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;
namespace Sigav.Data;
public static class InicializadorIntegracionMesa
{
 public static async Task Preparar(SigavSeguridadContext db,string root)
 {
  var c=new SqlConnectionStringBuilder(db.Database.GetConnectionString());
  if(c.InitialCatalog!="SigavSeguridad"||!new[]{"DESKTOP-1PSCFFQ","lpc:DESKTOP-1PSCFFQ"}.Contains(c.DataSource,StringComparer.OrdinalIgnoreCase))throw new InvalidOperationException("La integración requiere la base local de seguridad.");
  await using var tx=db.Database.CurrentTransaction==null?await db.Database.BeginTransactionAsync():null;
  foreach(var lote in Regex.Split(await File.ReadAllTextAsync(Path.Combine(root,"Database","MesaServiciosTransversal.sql")),@"^\s*GO\s*$",RegexOptions.Multiline|RegexOptions.IgnoreCase).Where(x=>!string.IsNullOrWhiteSpace(x)))await db.Database.ExecuteSqlRawAsync(lote);
  await db.Database.ExecuteSqlRawAsync(ProcedimientosSistema.Generar(db.Model,[typeof(Sigav.Areas.Calidad.Models.CalVinculo),typeof(Sigav.Areas.Tickets.Models.TkGestionLaboral)]));
  if(tx!=null)await tx.CommitAsync();
 }
}
