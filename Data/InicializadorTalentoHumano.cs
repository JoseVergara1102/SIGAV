using Microsoft.EntityFrameworkCore;
namespace Sigav.Data;
public static class InicializadorTalentoHumano
{
 public static async Task ActualizarAsync(SigavSeguridadContext db,string root)
 {
  if(await db.Database.SqlQueryRaw<int>("SELECT CASE WHEN OBJECT_ID(N'dbo.ThEmpleado',N'V') IS NULL THEN 0 ELSE 1 END AS [Value]").SingleAsync()==1)
  {
   await InicializadorMaestrosCompartidos.Preparar(db,root);return;
  }
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
  foreach(var file in new[]{"ActualizarTalentoHumano.sql","SemillaTalentoHumano.sql","ActualizarGestionLaboral.sql","ActualizarFirmasUsuarios.sql","ActualizarImportacionColaboradores.sql","ActualizarAdministracionTalentoHumano.sql","PermitirCargoPendiente.sql","ActualizarFirmasColaborador.sql","ActualizarTalentoIntegral.sql","TalentoIntegral-Navegacion.sql","AgregarDocumentacionTH.sql"})await db.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(Path.Combine(root,"Database",file)));
  await db.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(Path.Combine(root,"Database","TrasladarOrganizacionConfiguracion.sql")));
        await tx.CommitAsync();
  await InicializadorSalariosTalento.Actualizar(db,root);
 }
}
