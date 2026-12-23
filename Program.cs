using Sigav.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Logging.EventLog;
var builder = WebApplication.CreateBuilder(args);
if (builder.Environment.IsDevelopment())
{
    // Aislar las claves locales de las de otras aplicaciones y perfiles de Windows.
    builder.Services.AddDataProtection()
        .SetApplicationName("SigavCCV")
        .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(builder.Environment.ContentRootPath, "App_Data", "DataProtection")));
    if (OperatingSystem.IsWindows())
        builder.Logging.AddFilter<EventLogLoggerProvider>((_, _) => false);
}
builder.Services.AddSeguridadSigav(builder.Configuration);
var app = builder.Build();
if(args.Contains("--generar-integracion-tickets"))
{
    using var scope=app.Services.CreateScope();
    await File.WriteAllTextAsync(Path.Combine(app.Environment.ContentRootPath,"Database","IntegrarTicketsTalentoSistemas.sql"),InicializadorIntegracionTickets.Generar(scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>()));
    Console.WriteLine("SQL de integración de tickets generado.");return;
}
if(args.Contains("--integrar-tickets-th-sistemas"))
{
    using var scope=app.Services.CreateScope();
    await InicializadorIntegracionTickets.Actualizar(scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>(),app.Environment.ContentRootPath);
    Console.WriteLine("Tickets integrados con Talento Humano y Sistemas.");return;
}
if(args.Contains("--aplicar-accesos-usuario"))
{
    using var scope=app.Services.CreateScope();
    var resultado=await scope.ServiceProvider.GetRequiredService<Sigav.Services.AccesosUsuarioService>().Aplicar();
    Console.WriteLine($"Accesos de Usuario agregados a {resultado.Roles} roles. Permisos nuevos: {resultado.PermisosAgregados}; ampliados: {resultado.PermisosAmpliados}. Áreas de tickets nuevas: {resultado.AreasAgregadas}; ampliadas: {resultado.AreasAmpliadas}.");
    return;
}
if(args.Contains("--generar-comunicaciones-th"))
{
    using var scope=app.Services.CreateScope();
    await File.WriteAllTextAsync(Path.Combine(app.Environment.ContentRootPath,"Database","ActualizarComunicacionesTalento.sql"),InicializadorComunicacionesTalento.Generar(scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>()));
    Console.WriteLine("SQL de comunicaciones de Talento Humano generado.");return;
}
if(args.Contains("--actualizar-comunicaciones-th"))
{
    using var scope=app.Services.CreateScope();
    await InicializadorComunicacionesTalento.Actualizar(scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>(),app.Environment.ContentRootPath);
    Console.WriteLine("Comunicaciones de Talento Humano habilitadas.");return;
}
if(args.Contains("--generar-correo-th"))
{
    using var scope=app.Services.CreateScope();
    await File.WriteAllTextAsync(Path.Combine(app.Environment.ContentRootPath,"Database","ActualizarCorreoTalento.sql"),InicializadorCorreoTalento.Generar(scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>()));
    Console.WriteLine("SQL de correo de Talento Humano generado.");return;
}
if(args.Contains("--actualizar-correo-th"))
{
    using var scope=app.Services.CreateScope();
    await InicializadorCorreoTalento.Actualizar(scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>(),app.Environment.ContentRootPath);
    Console.WriteLine("Correo de Talento Humano: esquema y configuración habilitados.");return;
}
if(args.Contains("--actualizar-documentacion-th"))
{
    using var scope=app.Services.CreateScope();var contexto=scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>();
    await using var tx=await contexto.Database.BeginTransactionAsync();
    await contexto.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(Path.Combine(app.Environment.ContentRootPath,"Database","AgregarDocumentacionTH.sql")));
    await tx.CommitAsync();Console.WriteLine("Documentación de Talento Humano habilitada sin modificar expedientes ni permisos existentes.");return;
}
if(args.Contains("--generar-th-integral"))
{
    using var scope=app.Services.CreateScope();
    var contexto=scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>();
    await File.WriteAllTextAsync(Path.Combine(app.Environment.ContentRootPath,"Database","ActualizarTalentoIntegral.sql"),InicializadorTalentoIntegral.Generar(contexto));
    Console.WriteLine("SQL aditivo de Talento Humano generado sin conectar a SQL Server.");return;
}
if(args.Contains("--actualizar-th-integral"))
{
    using var scope=app.Services.CreateScope();
    await InicializadorTalentoIntegral.Actualizar(scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>(),app.Environment.ContentRootPath);
    Console.WriteLine("Talento Humano integral actualizado de forma aditiva.");return;
}
if(args.Contains("--actualizar-control-sistemas")||args.Contains("--actualizar-plan-coordinador"))
{
    using var scope=app.Services.CreateScope();
    await InicializadorControlSistemas.Actualizar(scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>(),app.Environment.ContentRootPath);
    Console.WriteLine("Control de Sistemas actualizado: revisión, evidencias, cierres, entregas, tickets, renovación y software.");return;
}
if(args.Contains("--generar-sp-sistema"))
{
    using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>();
    await File.WriteAllTextAsync(Path.Combine(app.Environment.ContentRootPath,"Database","ProcedimientosSistema.sql"),ProcedimientosSistema.Generar(db.Model));
    Console.WriteLine("Contratos SP de todos los módulos generados sin conectar a SQL Server.");return;
}
if(args.Contains("--actualizar-sp-sistema"))
{
    using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>();
    await using var tx=await db.Database.BeginTransactionAsync();
    foreach(var archivo in new[]{"ActualizarSistemasProcesos.sql","ActualizarControlDiarioBackups.sql","ActualizarPerifericosEquipos.sql","ActualizarAntivirusEquipos.sql","ActualizarMonitorEquipos.sql","ActualizarLicenciaWindows.sql","ActualizarMantenimientoAsignado.sql","ActualizarNotificacionesLectura.sql","AgregarDocumentacionSistemas.sql","ProcedimientosActivoFijo.sql","ProcedimientosSistema.sql","ConsultasSistema.sql"})
        await Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions.ExecuteSqlRawAsync(db.Database,await File.ReadAllTextAsync(Path.Combine(app.Environment.ContentRootPath,"Database",archivo)));
    await tx.CommitAsync();Console.WriteLine("SP globales de SIGAV actualizados.");return;
}
if(args.Contains("--generar-sp-activo-fijo"))
{
    using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>();
    await File.WriteAllTextAsync(Path.Combine(app.Environment.ContentRootPath,"Database","ProcedimientosActivoFijo.sql"),ProcedimientosActivoFijo.Generar(db.Model));
    Console.WriteLine("Contratos SP de Activo Fijo generados sin conectar a la base de datos.");return;
}
if(args.Contains("--actualizar-sp-activo-fijo"))
{
    using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>();
    await using var tx=await db.Database.BeginTransactionAsync();
    foreach(var archivo in new[]{"ActualizarSistemasProcesos.sql","ActualizarControlDiarioBackups.sql","ActualizarPerifericosEquipos.sql","ActualizarAntivirusEquipos.sql","ActualizarMonitorEquipos.sql","ActualizarLicenciaWindows.sql","ActualizarMantenimientoAsignado.sql","ActualizarNotificacionesLectura.sql","AgregarDocumentacionSistemas.sql","ProcedimientosActivoFijo.sql"})
        await Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions.ExecuteSqlRawAsync(db.Database,await File.ReadAllTextAsync(Path.Combine(app.Environment.ContentRootPath,"Database",archivo)));
    await tx.CommitAsync();Console.WriteLine("Activo Fijo: SP, mantenimiento y copias NAS actualizados.");return;
}
if(args.Contains("--actualizar-cuentas-buscadores"))
{
    using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>();
    await using var tx=await db.Database.BeginTransactionAsync();
    await Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions.ExecuteSqlRawAsync(db.Database,await File.ReadAllTextAsync(Path.Combine(app.Environment.ContentRootPath,"Database","ActualizarCuentasBuscadores.sql")));
    await tx.CommitAsync();Console.WriteLine("Cuentas y buscadores: esquema actualizado.");return;
}
if(args.Contains("--actualizar-gestion-informacion"))
{
    using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>();
    await using var tx=await db.Database.BeginTransactionAsync();
    await Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions.ExecuteSqlRawAsync(db.Database,await File.ReadAllTextAsync(Path.Combine(app.Environment.ContentRootPath,"Database","ActualizarGestionInformacion.sql")));
    await tx.CommitAsync();Console.WriteLine("Gestión de la Información: esquema, menú y permisos actualizados.");return;
}
if(args.Contains("--actualizar-tickets"))
{
    using var scope=app.Services.CreateScope();await InicializadorTickets.ActualizarAsync(scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>(),app.Environment.ContentRootPath);
    Console.WriteLine("Tickets y configuración institucional actualizados.");return;
}
if(args.Contains("--organizar-navegacion"))
{
    using var scope=app.Services.CreateScope();
    await InicializadorNavegacion.OrganizarAsync(scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>(),app.Environment.ContentRootPath);
    Console.WriteLine("Navegación doble organizada sin modificar rutas ni permisos.");return;
}
if(args.Contains("--actualizar-calidad"))
{
    using var scope=app.Services.CreateScope();
    await InicializadorCalidad.ActualizarAsync(scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>(),app.Environment.ContentRootPath);
    Console.WriteLine("Calidad: esquema, navegación y permisos actualizados."); return;
}
if(args.Contains("--generar-activo-fijo")||args.Contains("--actualizar-activo-fijo"))
{
    using var scope=app.Services.CreateScope();var contexto=scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>();
    if(args.Contains("--generar-activo-fijo"))await InicializadorActivoFijo.GenerarEsquemaAsync(contexto,app.Environment.ContentRootPath);
    if(args.Contains("--actualizar-activo-fijo"))await InicializadorActivoFijo.ActualizarAsync(contexto,app.Environment.ContentRootPath);
    Console.WriteLine("Activo Fijo: operación completada.");return;
}
if(args.Contains("--actualizar-talento-humano"))
{
    using var scope=app.Services.CreateScope();
    await InicializadorTalentoHumano.ActualizarAsync(scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>(),app.Environment.ContentRootPath);
    Console.WriteLine("Talento Humano e información institucional actualizados.");
    return;
}
if (args.Contains("--actualizar-navegacion"))
{
    using var scope = app.Services.CreateScope();
    await InicializadorNavegacion.ActualizarAsync(scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>(), app.Environment.ContentRootPath);
    Console.WriteLine("Navegación y permisos inicializados sin modificar usuarios existentes.");
    return;
}
if (args.Contains("--inicializar-db"))
{
    using var scope = app.Services.CreateScope();
    await InicializadorSeguridad.InicializarAsync(scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>(), app.Environment.ContentRootPath);
    Console.WriteLine("Base de seguridad inicializada. Cuenta admin disponible.");
    return;
}
if(args.Contains("--subdividir-roles-sistemas"))
{
    using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>();
    await db.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(Path.Combine(app.Environment.ContentRootPath,"Database","SubdividirRolesSistemas.sql")));
    Console.WriteLine("Perfiles Coordinador y Auxiliar de Sistemas preparados. Asigna cada cuenta desde Configuración / Usuarios.");return;
}
if (!app.Environment.IsDevelopment()) { app.UseExceptionHandler("/Home/Error"); app.UseHsts(); }
if (!app.Environment.IsDevelopment() ||
    (builder.Configuration["urls"] ?? "").Split(';').Any(url => url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)))
    app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapStaticAssets().AllowAnonymous();
app.MapRutasSigav();
app.Run();

