using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Sigav.Services.TalentoHumano;

// Verifica el cierre durante la espera inicial sin consultar bases ni procesar envíos.
using var services = new ServiceCollection().BuildServiceProvider();
using var worker = new WorkerDePrueba(services.GetRequiredService<IServiceScopeFactory>());
await worker.StartAsync(CancellationToken.None);
await worker.Iniciado.Task.WaitAsync(TimeSpan.FromSeconds(5));
await worker.StopAsync(CancellationToken.None);
await worker.ExecuteTask!.WaitAsync(TimeSpan.FromSeconds(5));
if (!worker.ExecuteTask.IsCompletedSuccessfully)
    throw new Exception("El cierre normal dejó una excepción en el servicio.");
Console.WriteLine("OK: cierre del servicio durante la espera sin excepciones ni acceso a datos.");

sealed class WorkerDePrueba(IServiceScopeFactory scopes)
    : ComunicacionesTalentoWorker(scopes, NullLogger<ComunicacionesTalentoWorker>.Instance)
{
    public TaskCompletionSource Iniciado { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var tarea = base.ExecuteAsync(stoppingToken);
        Iniciado.SetResult();
        return tarea;
    }
}
