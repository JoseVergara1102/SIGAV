using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.Options;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Sigav.Data;
using Sigav.Models;
using Sigav.Models.Navegacion;

var root = Path.GetFullPath(args.FirstOrDefault() ?? ".");
var builder = WebApplication.CreateBuilder(new WebApplicationOptions {
    ContentRootPath = root, EnvironmentName = "Development",
    ApplicationName = typeof(Sigav.Controllers.CuentaController).Assembly.GetName().Name
});
builder.Logging.ClearProviders();
builder.WebHost.UseUrls("http://127.0.0.1:5198");
builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
builder.Services.AddSeguridadSigav(builder.Configuration);
await using var app = builder.Build();
app.UseDeveloperExceptionPage(); app.UseStaticFiles(); app.UseRouting(); app.UseAuthentication(); app.UseAuthorization(); app.MapRutasSigav();
await app.StartAsync();
await using var scope = app.Services.CreateAsyncScope();
var db = scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>();
Check(new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(db.Database.GetConnectionString()).InitialCatalog.Equals("SigavSeguridad", StringComparison.OrdinalIgnoreCase), "Usuarios y permisos conectados a SigavSeguridad");
var nomina = scope.ServiceProvider.GetRequiredService<SigavNominaContext>();
Check(new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(nomina.Database.GetConnectionString()).InitialCatalog.Equals("sigavnomina", StringComparison.OrdinalIgnoreCase), "Nómina tiene un contexto independiente conectado a sigavnomina");
Check((await nomina.Database.SqlQueryRaw<string>("SELECT DB_NAME() AS [Value]").SingleAsync()).Equals("sigavnomina", StringComparison.OrdinalIgnoreCase), "Conexión independiente de Nómina verificada");
var tag = Guid.NewGuid().ToString("N")[..10];
var role = new Rol { nombre = "PruebaNom_" + tag, estado = true };
var users = new List<Usuario>();
var password = "Nomina_" + Guid.NewGuid().ToString("N");
try
{
    db.Roles.Add(role); await db.SaveChangesAsync();
    var adminRole = await db.Roles.SingleAsync(r => r.nombre == "Administrador");
    var tipo = await db.TiposIdentificacion.FirstAsync();
    foreach (var r in new[] { adminRole, role })
    {
        var u = new Usuario { usuario = "nom_" + r.idRol + "_" + tag, nombre = "Prueba de inicio", numeroIdentificacion = r.idRol + tag,
            idRol = r.idRol, idTipoIdentificacion = tipo.idTipoIdentificacion, estado = true, fechaRegistro = DateTimeOffset.UtcNow, pass = BCrypt.Net.BCrypt.HashPassword(password) };
        users.Add(u); db.Usuarios.Add(u);
    }
    await db.SaveChangesAsync();
    var home = await db.Modulos.SingleAsync(m => m.Codigo == "inicio.panel");
    db.Permisos.Add(new PermisoRol { RolId = role.idRol, ModuloId = home.Id, Consultar = true });
    await db.SaveChangesAsync();
    using var admin = Client(); using var limited = Client(); using var anonymous = Client(); using var otroAdmin=Client();
    var cuentaAdmin=await db.Usuarios.AsNoTracking().Include(u=>u.Rol).SingleAsync(u=>u.usuario=="admin");
    Check(cuentaAdmin.estado&&cuentaAdmin.Rol is {nombre:"Administrador",estado:true},"Cuenta admin activa con rol Administrador");
    var opciones=app.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(CookieAuthenticationDefaults.AuthenticationScheme);
    var identidad=new ClaimsIdentity(new[]{new Claim(ClaimTypes.NameIdentifier,cuentaAdmin.idCliente.ToString()),new Claim(ClaimTypes.Name,cuentaAdmin.usuario),new Claim(ClaimTypes.Role,cuentaAdmin.Rol.nombre),new Claim("credencial",Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(cuentaAdmin.pass))))},CookieAuthenticationDefaults.AuthenticationScheme);
    // Sesión de prueba firmada por el host efímero; no cambia credenciales de la cuenta real.
    var sesion=opciones.TicketDataFormat.Protect(new AuthenticationTicket(new ClaimsPrincipal(identidad),new AuthenticationProperties{ExpiresUtc=DateTimeOffset.UtcNow.AddMinutes(10)},CookieAuthenticationDefaults.AuthenticationScheme));
    admin.DefaultRequestHeaders.Add("Cookie",opciones.Cookie.Name+"="+sesion);
    // El inicio público es el login; los módulos se eligen después de autenticarse.
    Check(Redirige(await anonymous.GetAsync("/"), "/Cuenta/Login"), "La raíz pública dirige al login");
    foreach (var codigo in new[] { "", "nom", "con", "inv", "af", "th", "cal", "tk" })
    {
        var login = WebUtility.HtmlDecode(await anonymous.GetStringAsync("/Cuenta/Login?modulo=" + codigo));
        Check(login.Contains("current-password") && Tarjetas(login).Length == 0 && !login.Contains("id=\"sidebar\""), "Login no revela módulos ni menú privado: " + (codigo == "" ? "directo" : codigo));
    }
    Check((await anonymous.GetAsync("/Nomina/Panel")).StatusCode == HttpStatusCode.Redirect, "Nómina exige autenticación");
    var invalid = await Login(anonymous, users[0].usuario, "incorrecta", "nom");
    Check(invalid.StatusCode == HttpStatusCode.OK && WebUtility.HtmlDecode(await invalid.Content.ReadAsStringAsync()).Contains("Usuario o contraseña incorrectos"), "Credenciales incorrectas conservan el login");
    Check(Redirige(await Login(otroAdmin,users[0].usuario,password,"nom"),"SeleccionarModulo"),"Otra cuenta Administrador ingresa y elige entre sus módulos");
    Check(Denied(await otroAdmin.GetAsync("/Nomina/Panel"))&&Denied(await otroAdmin.GetAsync("/Home/Abrir?modulo=nom")),"Otra cuenta Administrador queda bloqueada por URL y selector");
    var menuOtro=await otroAdmin.GetStringAsync("/Home/Panel");
    Check(!menuOtro.Contains("data-module=\"nom\"")&&!menuOtro.Contains("data-module=\"con\"")&&!menuOtro.Contains("data-module=\"inv\""),"Menú excluye los módulos reservados para otros administradores");
    var tarjetasOtro=Tarjetas(await otroAdmin.GetStringAsync("/Cuenta/SeleccionarModulo"));
    Check(new[]{"af","th","cal","tk"}.All(tarjetasOtro.Contains)&&!new[]{"nom","con","inv"}.Any(tarjetasOtro.Contains),"Otros administradores no ven las tarjetas de los módulos reservados");
    var response = await admin.GetAsync("/Cuenta/Login?modulo=nom");
    Check(Redirige(response, "SeleccionarModulo"), "La cuenta admin con sesión abierta vuelve al selector");
    response = await admin.GetAsync("/Home/Abrir?modulo=nom");
    Check(response.StatusCode == HttpStatusCode.Redirect && response.Headers.Location!.ToString().StartsWith("/Nomina", StringComparison.Ordinal), "Selector resuelve el inicio propio de Nómina: " + response.StatusCode + " " + response.Headers.Location);
    Check((await admin.GetAsync("/Nomina/Panel")).StatusCode == HttpStatusCode.OK, "Inicio de Nómina disponible con permiso");
    var inicio = WebUtility.HtmlDecode(await admin.GetStringAsync("/Home/Panel"));
    Check(Regex.IsMatch(inicio, "data-process-module"), "Panel principal presenta los módulos de la cuenta");
    Check(!inicio.Contains("data-module=\"cfg\""), "Configuración deja de ser un módulo principal");
    var tarjetasAdmin = Tarjetas(await admin.GetStringAsync("/Cuenta/SeleccionarModulo"));
    Check(new[] { "nom", "con", "inv", "af", "th", "cal", "tk" }.All(tarjetasAdmin.Contains), "Selector de admin muestra los siete módulos");
    foreach (var codigo in new[] { "nom", "con", "inv", "af", "th", "cal", "tk" })
    {
        response = await admin.GetAsync("/Home/Abrir?modulo=" + codigo);
        Check(response.StatusCode == HttpStatusCode.Redirect && (await admin.GetAsync(response.Headers.Location)).StatusCode == HttpStatusCode.OK, "Acceso al módulo existente: " + codigo);
    }
    var cfg = await db.Modulos.SingleAsync(m => m.Codigo == "cfg");
    var sistemas = await db.Modulos.SingleAsync(m => m.Codigo == "af.sistemas");
    Check(cfg.PadreId == sistemas.Id, "Configuraciones pertenece a Activo Fijo / Sistemas");
    var respuestaConfiguracion = await admin.GetAsync("/Configuracion/Usuarios");
    var configuracion = await respuestaConfiguracion.Content.ReadAsStringAsync();
    Check(respuestaConfiguracion.StatusCode == HttpStatusCode.OK, "Configuraciones responde correctamente: " + (respuestaConfiguracion.StatusCode == HttpStatusCode.OK ? "OK" : configuracion[..Math.Min(2500, configuracion.Length)]));
    Check(configuracion.Contains("data-code=\"cfg.usuarios\"") && configuracion.Contains("data-module=\"af\""), "Configuraciones conserva rutas y menú dentro de Activo Fijo");
    var nomPanel=await db.Modulos.SingleAsync(m=>m.Codigo=="nom.panel");
    db.Permisos.Add(new PermisoRol{RolId=role.idRol,ModuloId=nomPanel.Id,Consultar=true});await db.SaveChangesAsync();
    await Login(limited, users[1].usuario, password, "");
    Check(Denied(await limited.GetAsync("/Home/Abrir?modulo=nom")) && Denied(await limited.GetAsync("/Nomina/Panel")), "Un permiso heredado o asignado a otro rol no habilita Nómina");
    Check(Denied(await limited.GetAsync("/Home/Abrir?modulo=tk")),"Tarjeta de Tickets no concede acceso sin permisos");
    var misTickets=await db.Modulos.SingleAsync(m=>m.Codigo=="tk.mis");
    db.Permisos.Add(new PermisoRol{RolId=role.idRol,ModuloId=misTickets.Id,Consultar=true});await db.SaveChangesAsync();
    var entrarTickets=await limited.GetAsync("/Home/Abrir?modulo=tk");
    Check(entrarTickets.StatusCode==HttpStatusCode.Redirect&&entrarTickets.Headers.Location!.ToString().Contains("/Tickets/Casos")&&(await limited.GetAsync(entrarTickets.Headers.Location)).StatusCode==HttpStatusCode.OK,"Usuario autorizado entra a sus Tickets sin recibir permisos administrativos");
    var rutaPermiso=$"/Configuracion/Permisos/Editar?rolId={role.idRol}&moduloId={nomPanel.Id}";
    var formulario=await admin.GetStringAsync(rutaPermiso);
    string Campo(string nombre)=>WebUtility.HtmlDecode(Regex.Match(formulario,"name=\""+nombre+"\"[^>]*value=\"([^\"]*)\"").Groups[1].Value);
    var asignacion=await admin.PostAsync("/Configuracion/Permisos/Editar",new FormUrlEncodedContent(new Dictionary<string,string>{["RolId"]=role.idRol.ToString(),["ModuloId"]=nomPanel.Id.ToString(),["Version"]=Campo("Version"),["Consultar"]="true",["__RequestVerificationToken"]=Campo("__RequestVerificationToken")}));
    Check(asignacion.StatusCode==HttpStatusCode.OK&&WebUtility.HtmlDecode(await asignacion.Content.ReadAsStringAsync()).Contains(Sigav.Security.AccesoModulosReservados.Mensaje),"Editor de permisos rechaza habilitar Nómina a otro rol");
    Check(Denied(await limited.GetAsync("/Home/Abrir?modulo=con")) && Denied(await limited.GetAsync("/Home/Abrir?modulo=inv")) && Denied(await otroAdmin.GetAsync("/Home/Abrir?modulo=con")) && Denied(await otroAdmin.GetAsync("/Home/Abrir?modulo=inv")), "Contabilidad e Inventario siguen reservados a la cuenta admin");
    users[1].DebeCambiarClave = true; await db.SaveChangesAsync();
    using var forced = Client();
    response = await Login(forced, users[1].usuario, password, "");
    Check(response.Headers.Location!.ToString().Contains("CambiarClave"), "Cambio de clave obligatorio tiene prioridad sobre el selector");
    var rutas = await db.Modulos.OrderBy(m => m.Id).Select(m => new { m.Id, m.Area, m.Controlador, m.Accion }).ToListAsync();
    var permisos = await db.Permisos.CountAsync();
    var sql = await File.ReadAllTextAsync(Path.Combine(root, "Database", "SigavNomina-Navegacion.sql"));
    await using (var tx = await db.Database.BeginTransactionAsync())
    {
        await db.Database.ExecuteSqlRawAsync(sql); await db.Database.ExecuteSqlRawAsync(sql);
        Check(!await db.Permisos.AnyAsync(p=>p.RolId==role.idRol&&p.ModuloId==nomPanel.Id&&p.Consultar),"Actualización retira permisos previos de Nómina a otros roles");
        Check(rutas.SequenceEqual(await db.Modulos.OrderBy(m => m.Id).Select(m => new { m.Id, m.Area, m.Controlador, m.Accion }).ToListAsync()), "Reorganización repetible conserva las rutas");
        await tx.RollbackAsync();
    }
    Check(await db.Permisos.CountAsync() == permisos, "Validación de reorganización conserva permisos existentes");
    response = await admin.PostAsync("/Cuenta/Salir", new FormUrlEncodedContent(new Dictionary<string,string>{
        ["__RequestVerificationToken"] = WebUtility.HtmlDecode(Regex.Match(await admin.GetStringAsync("/Cuenta/Perfil"), "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]*)\"").Groups[1].Value)
    }));
    Check(Redirige(response, "/Cuenta/Login"), "Cerrar sesión vuelve al login");
}
finally
{
    var ids = users.Select(u => u.idCliente).ToArray();
    await db.Favoritos.Where(f => ids.Contains(f.UsuarioId)).ExecuteDeleteAsync();
    await db.Usuarios.Where(u => ids.Contains(u.idCliente)).ExecuteDeleteAsync();
    await db.Permisos.Where(p => p.RolId == role.idRol).ExecuteDeleteAsync();
    await db.Roles.Where(r => r.idRol == role.idRol).ExecuteDeleteAsync();
    await app.StopAsync();
}
Console.WriteLine("RESULTADO: login, módulos, permisos y navegación de Sigav Nómina aprobados.");

static HttpClient Client() => new(new HttpClientHandler { AllowAutoRedirect = false, CookieContainer = new CookieContainer() }) { BaseAddress = new Uri("http://127.0.0.1:5198") };
static void Check(bool condition, string message) { if (!condition) throw new Exception(message); Console.WriteLine("OK: " + message); }
static bool Redirige(HttpResponseMessage r, string destino) => r.StatusCode == HttpStatusCode.Redirect && r.Headers.Location!.ToString().Contains(destino);
static string[] Tarjetas(string html) => Regex.Matches(html, "data-module-card=\"([^\"]+)\"").Select(m => m.Groups[1].Value).ToArray();
static bool Denied(HttpResponseMessage r) => r.StatusCode == HttpStatusCode.Forbidden || r.StatusCode == HttpStatusCode.Redirect && r.Headers.Location!.ToString().Contains("AccesoDenegado");
static async Task<HttpResponseMessage> Login(HttpClient client, string user, string password, string modulo)
{
    var html = await client.GetStringAsync("/Cuenta/Login?modulo=" + modulo);
    var token = WebUtility.HtmlDecode(Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]*)\"").Groups[1].Value);
    return await client.PostAsync("/Cuenta/Login", new FormUrlEncodedContent(new Dictionary<string, string> {
        ["usuario"] = user, ["pass"] = password, ["Modulo"] = modulo, ["__RequestVerificationToken"] = token
    }));
}
