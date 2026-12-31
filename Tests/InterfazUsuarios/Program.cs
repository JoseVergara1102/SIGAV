using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Sigav.Controllers;
using Sigav.Areas.Configuracion.Controllers;
using Sigav.Data;
var root = Path.GetFullPath(args.Length > 0 ? args[0] : ".");
var config = new ConfigurationBuilder().SetBasePath(root).AddJsonFile("appsettings.json").AddJsonFile("appsettings.Development.json", true).AddEnvironmentVariables().Build();
var connection = config.GetConnectionString("SigavSeguridadContext")!;
var tag = Guid.NewGuid().ToString("N")[..8];
var login = "ui_" + tag;
var inactive = "off_" + tag;
var roleName = "Prueba_" + tag;
var typeCode = "T" + tag;
void Check(bool ok, string message) { if (!ok) throw new Exception(message); Console.WriteLine("OK: " + message); }
async Task<WebApplication> Host(string conn, int port, bool failSave = false)
{
    var builder = WebApplication.CreateBuilder(new WebApplicationOptions { ContentRootPath = root, ApplicationName = typeof(UsuariosController).Assembly.GetName().Name, EnvironmentName = "Development" });
    builder.Logging.ClearProviders(); builder.WebHost.UseUrls("http://127.0.0.1:" + port);
    // Claves efimeras solo en este host de pruebas; evita depender de DPAPI del usuario de Windows.
    builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
    builder.Configuration["ConnectionStrings:SigavSeguridadContext"] = conn;
    builder.Services.AddSeguridadSigav(builder.Configuration);
    if (failSave) builder.Services.AddDbContext<SigavSeguridadContext>(o => o.AddInterceptors(new FalloGuardado()));
    var app = builder.Build(); app.UseRouting(); app.UseAuthentication(); app.UseAuthorization();
    app.MapRutasSigav();
    await app.StartAsync(); return app;
}
HttpClient Client(int port) => new(new HttpClientHandler { AllowAutoRedirect = false, CookieContainer = new CookieContainer() }) { BaseAddress = new Uri("http://127.0.0.1:" + port) };
async Task<HttpResponseMessage> Submit(HttpClient client, string path, Dictionary<string,string> fields)
{
    var page = await client.GetAsync(path);
    Check(page.StatusCode == HttpStatusCode.OK, "Formulario accesible: " + path);
    var html = await page.Content.ReadAsStringAsync();
    var csrf = WebUtility.HtmlDecode(Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value);
    Check(csrf.Length > 0, "Token antifalsificacion presente");
    fields["__RequestVerificationToken"] = csrf;
    return await client.PostAsync(path, new FormUrlEncodedContent(fields));
}
Task<HttpResponseMessage> Login(HttpClient client, string user, string password, string returnUrl = "") => Submit(client, "/Cuenta/Login", new() { ["usuario"] = user, ["pass"] = password, ["ReturnUrl"] = returnUrl });
async Task<string> Text(HttpResponseMessage response) => WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
await using var db = new SigavSeguridadContext(new DbContextOptionsBuilder<SigavSeguridadContext>().UseSqlServer(connection).Options);
try
{
    await using (var app = await Host(connection, 5190))
    {
        using var admin = Client(5190);
        foreach (var path in new[] { "/", "/Usuarios", "/Usuarios/Registrar", "/Roles", "/Roles/Registrar", "/TiposIdentificacion", "/TiposIdentificacion/Registrar" })
        {
            var r = await admin.GetAsync(path);
            Check(r.StatusCode == HttpStatusCode.Redirect && r.Headers.Location!.ToString().Contains("/Cuenta/Login"), "Acceso anonimo bloqueado: " + path);
        }
        var response = await Login(admin, "admin", "incorrecta");
        Check(response.StatusCode == HttpStatusCode.OK && (await Text(response)).Contains("incorrectos"), "Login incorrecto muestra error");
        response = await Login(admin, "admin", "123", "https://example.com");
        Check(response.StatusCode == HttpStatusCode.Redirect && response.Headers.Location!.ToString() == "/Cuenta/SeleccionarModulo", "Login admin correcto y retorno externo bloqueado");
        Check((await admin.GetStringAsync("/Home/Panel")).Contains("data-code=\"cfg.usuarios\""), "Administrador ve menu de administracion");
        var rol = await db.Roles.AsNoTracking().SingleAsync(r => r.nombre == "Usuario");
        var tipo = await db.TiposIdentificacion.AsNoTracking().SingleAsync(t => t.codigo == "CC");
        Dictionary<string,string> UserFields(string username, string doc, bool active) => new() {
            ["usuario"] = username, ["nombre"] = "Prueba interfaz", ["numeroIdentificacion"] = doc,
            ["idRol"] = rol.idRol.ToString(), ["idTipoIdentificacion"] = tipo.idTipoIdentificacion.ToString(),
            ["pass"] = "Prueba123!", ["estado"] = active.ToString(), ["idCliente"] = "999999", ["fechaRegistro"] = "2000-01-01" };
        response = await Submit(admin, "/Roles/Registrar", new() { ["nombre"] = roleName, ["estado"] = "true" });
        Check(response.StatusCode == HttpStatusCode.Redirect && (WebUtility.HtmlDecode(await admin.GetStringAsync(response.Headers.Location))).Contains("Rol registrado con los accesos básicos"), "Registro de rol y mensaje de exito");
        response = await Submit(admin, "/Roles/Registrar", new() { ["nombre"] = roleName, ["estado"] = "true" });
        Check((await Text(response)).Contains("Ya existe un rol"), "Rol duplicado rechazado");
        response = await Submit(admin, "/TiposIdentificacion/Registrar", new() { ["codigo"] = typeCode.ToLowerInvariant(), ["nombre"] = "Tipo prueba " + tag, ["estado"] = "true" });
        Check(response.StatusCode == HttpStatusCode.Redirect && (WebUtility.HtmlDecode(await admin.GetStringAsync(response.Headers.Location))).Contains("alert-success"), "Registro de tipo y mensaje de exito");
        Check(await db.TiposIdentificacion.AnyAsync(t => t.codigo == typeCode.ToUpperInvariant()), "Codigo del tipo normalizado a mayusculas");
        response = await Submit(admin, "/TiposIdentificacion/Registrar", new() { ["codigo"] = typeCode, ["nombre"] = "Tipo prueba " + tag, ["estado"] = "true" });
        Check((await Text(response)).Contains("Ya existe un tipo"), "Tipo duplicado rechazado");
        response = await Submit(admin, "/Usuarios/Registrar", UserFields(login, "UI" + tag, true));
        Check(response.StatusCode == HttpStatusCode.Redirect && (WebUtility.HtmlDecode(await admin.GetStringAsync(response.Headers.Location))).Contains("Usuario registrado correctamente"), "Usuario registrado desde formulario y mensaje de exito");
        var saved = await db.Usuarios.AsNoTracking().SingleAsync(u => u.usuario == login);
        Check(saved.estado && saved.idCliente != 999999 && saved.fechaRegistro.Year == DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(-5)).Year && BCrypt.Net.BCrypt.Verify("Prueba123!", saved.pass), "Persistencia, BCrypt y asignacion de ID y fecha en servidor");
        response = await Submit(admin, "/Usuarios/Registrar", UserFields(login, "UI" + tag, true));
        var html = await Text(response);
        Check(html.Contains("alert-danger") && html.Contains("Ya existe un usuario con ese nombre") && html.Contains("Ya existe un usuario con esa identificación"), "Usuario y documento duplicados muestran errores");
        var invalid = UserFields("bad_" + tag, "BAD" + tag, true); invalid["idRol"] = "2147483647";
        response = await Submit(admin, "/Usuarios/Registrar", invalid);
        Check((await Text(response)).Contains("Selecciona un rol activo y válido"), "Rol manipulado rechazado");
        invalid = UserFields("bad_" + tag, "BAD" + tag, true); invalid["idTipoIdentificacion"] = "2147483647";
        response = await Submit(admin, "/Usuarios/Registrar", invalid);
        Check((await Text(response)).Contains("Selecciona un tipo de identificación activo y válido"), "Tipo manipulado rechazado");
        invalid = UserFields("", "", true); invalid["pass"] = "";
        response = await Submit(admin, "/Usuarios/Registrar", invalid);
        Check((await Text(response)).Contains("validation-summary-errors"), "Campos obligatorios validados en servidor");
        response = await Submit(admin, "/Usuarios/Registrar", UserFields(inactive, "OFF" + tag, false));
        Check(response.StatusCode == HttpStatusCode.Redirect && !await db.Usuarios.Where(u => u.usuario == inactive).Select(u => u.estado).SingleAsync(), "Usuario inactivo se guarda como inactivo");
        using var normal = Client(5190);
        response = await Login(normal, inactive, "Prueba123!");
        Check(response.StatusCode == HttpStatusCode.OK && (await Text(response)).Contains("cuenta inactiva"), "Cuenta inactiva no puede ingresar");
        response = await Login(normal, login, "Prueba123!");
        Check(response.StatusCode == HttpStatusCode.Redirect, "Rol Usuario puede iniciar sesion");
        Check(!(await normal.GetStringAsync("/Home/Panel")).Contains("data-code=\"cfg.usuarios\""), "Usuario no ve opciones administrativas");
        foreach (var path in new[] { "/Usuarios", "/Usuarios/Registrar", "/Roles", "/Roles/Registrar", "/TiposIdentificacion", "/TiposIdentificacion/Registrar" })
        {
            response = await normal.GetAsync(path);
            Check(response.StatusCode == HttpStatusCode.Redirect && response.Headers.Location!.ToString().Contains("AccesoDenegado"), "Rol Usuario sin permiso: " + path);
        }
        response = await admin.PostAsync("/Usuarios/Registrar", new FormUrlEncodedContent(UserFields(login, "UI" + tag, true)));
        Check(response.StatusCode == HttpStatusCode.BadRequest, "Registro sin token rechazado");
        var home = await admin.GetStringAsync("/Home/Panel");
        var csrf = WebUtility.HtmlDecode(Regex.Match(home, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value);
        response = await admin.PostAsync("/Cuenta/Salir", new FormUrlEncodedContent(new Dictionary<string,string> { ["__RequestVerificationToken"] = csrf }));
        Check(response.StatusCode == HttpStatusCode.Redirect && (await admin.GetAsync("/Usuarios")).Headers.Location!.ToString().Contains("/Cuenta/Login"), "Cerrar sesion bloquea acceso posterior");
        await db.Usuarios.Where(u => u.usuario == login).ExecuteUpdateAsync(s => s.SetProperty(u => u.estado, false));
        response = await normal.GetAsync("/Home/Panel");
        Check(response.StatusCode == HttpStatusCode.Redirect && response.Headers.Location!.ToString().Contains("/Cuenta/Login"), "Desactivar cuenta invalida sesion existente");
        await app.StopAsync();
    }
    await using (var app = await Host(connection, 5191, true))
    {
        using var admin = Client(5191); await Login(admin, "admin", "123");
        var response = await Submit(admin, "/Roles/Registrar", new() { ["nombre"] = "Fallo_" + tag, ["estado"] = "true" });
        var html = await Text(response);
        Check(response.StatusCode == HttpStatusCode.OK && html.Contains("alert-danger") && !html.Contains("DbUpdateException"), "Error de guardado controlado sin revelar detalles tecnicos");
        await app.StopAsync();
    }
    var broken = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(connection) { InitialCatalog = "SigavInexistente_" + tag, ConnectTimeout = 3 }.ConnectionString;
    await using (var app = await Host(broken, 5192))
    {
        using var client = Client(5192); var response = await Login(client, "admin", "123");
        Check(response.StatusCode == HttpStatusCode.OK && (await Text(response)).Contains("No fue posible iniciar sesión"), "Fallo de conexion muestra error en login");
        await app.StopAsync();
    }
}
catch (Exception ex) { Console.WriteLine("FALLA: " + ex.Message + " " + ex.StackTrace?.Split('\n').LastOrDefault()); throw; }
finally
{
    await db.Usuarios.Where(u => u.usuario == login || u.usuario == inactive || u.usuario == "bad_" + tag).ExecuteDeleteAsync();
    await db.Database.ExecuteSqlAsync($"DELETE dbo.TkPoliticaRol WHERE RolId IN(SELECT idRol FROM dbo.Roles WHERE nombre={roleName});DELETE dbo.TkRolArea WHERE RolId IN(SELECT idRol FROM dbo.Roles WHERE nombre={roleName});DELETE dbo.NavPermisos WHERE RolId IN(SELECT idRol FROM dbo.Roles WHERE nombre={roleName});");
    await db.Roles.Where(r => r.nombre == roleName || r.nombre == "Fallo_" + tag).ExecuteDeleteAsync();
    await db.TiposIdentificacion.Where(t => t.codigo == typeCode).ExecuteDeleteAsync();
    Check(!await db.Usuarios.AnyAsync(u => u.usuario == login || u.usuario == inactive), "Datos temporales eliminados");
}
Console.WriteLine("RESULTADO: pruebas HTTP de seguridad y registros aprobadas.");
class FalloGuardado : SaveChangesInterceptor
{
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        => throw new DbUpdateException("Fallo simulado exclusivamente en pruebas.");
}

