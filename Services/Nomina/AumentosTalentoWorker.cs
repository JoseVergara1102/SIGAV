using Microsoft.EntityFrameworkCore;
using Sigav.Data;

namespace Sigav.Services.Nomina;

/// <summary>Lleva a Talento Humano los aumentos registrados con anticipación cuando llega su fecha.</summary>
public class AumentosTalentoWorker(IServiceScopeFactory scopes,ILogger<AumentosTalentoWorker> logger):BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(TimeSpan.FromMinutes(1),stoppingToken);
            using var timer=new PeriodicTimer(TimeSpan.FromHours(1));
            do
            {
                try
                {
                    using var scope=scopes.CreateScope();var db=scope.ServiceProvider.GetRequiredService<SigavNominaContext>();
                    // Permite publicar el código antes de instalar el procedimiento.
                    if(await db.Database.SqlQueryRaw<int>("SELECT CASE WHEN OBJECT_ID(N'dbo.usp_Nm_ActualizarSalarioTalento',N'P') IS NULL THEN 0 ELSE 1 END AS [Value]").SingleAsync(stoppingToken)==1)
                        await scope.ServiceProvider.GetRequiredService<NominaSp>().Ejecutar("usp_Nm_ActualizarSalarioTalento");
                }
                catch(Exception ex)when(!stoppingToken.IsCancellationRequested){logger.LogError(ex,"No se pudieron llevar los aumentos de salario a Talento Humano.");}
            }while(await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch(OperationCanceledException)when(stoppingToken.IsCancellationRequested){}
    }
}
