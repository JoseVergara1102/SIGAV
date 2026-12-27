using Microsoft.EntityFrameworkCore;
using Sigav.Data;
namespace Sigav.Services.TalentoHumano;

public class ComunicacionesTalentoWorker(IServiceScopeFactory scopes, ILogger<ComunicacionesTalentoWorker> logger) : BackgroundService
{
 protected override async Task ExecuteAsync(CancellationToken stoppingToken)
 {
  using var timer = new PeriodicTimer(TimeSpan.FromSeconds(30));
  try
  {
  while (await timer.WaitForNextTickAsync(stoppingToken))
  {
   try
   {
    using var scope = scopes.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>();
    // Permite publicar el código antes de instalar el esquema aditivo.
    var instalada = await db.Database.SqlQueryRaw<int>("SELECT CASE WHEN OBJECT_ID(N'dbo.ThComunicacion',N'U') IS NULL THEN 0 ELSE 1 END AS [Value]").SingleAsync(stoppingToken);
    if (instalada == 0) continue;
    var pendientes = await db.ThComunicaciones.AsNoTracking().Where(c => c.Estado == "Programada" && c.Programada <= DateTimeOffset.UtcNow).OrderBy(c => c.Programada).Select(c => c.Id).Take(10).ToListAsync(stoppingToken);
    foreach (var id in pendientes)
    {
     using var envio = scopes.CreateScope();
     await envio.ServiceProvider.GetRequiredService<ComunicacionesTalentoService>().Procesar(id, stoppingToken);
    }
   }
   catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }
   catch (Exception ex) { logger.LogError(ex, "No se pudo procesar la cola de comunicaciones de Talento Humano."); }
  }
  }
  catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
 }
}
