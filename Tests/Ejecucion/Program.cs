using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Sigav.Data;
using Sigav.Services.TalentoHumano;

var root=Path.GetFullPath(args.FirstOrDefault()??".");
var builder=WebApplication.CreateBuilder(new WebApplicationOptions{ContentRootPath=root,ApplicationName=typeof(Sigav.Controllers.CuentaController).Assembly.GetName().Name,EnvironmentName="Development"});
builder.WebHost.UseUrls("http://127.0.0.1:0");
builder.Logging.ClearProviders();
builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
builder.Services.AddSeguridadSigav(builder.Configuration);
// El host de pruebas solo ejecuta solicitudes GET; no inicia la cola de envío de correos.
foreach(var servicio in builder.Services.Where(s=>s.ServiceType==typeof(IHostedService)&&s.ImplementationType==typeof(ComunicacionesTalentoWorker)).ToList())builder.Services.Remove(servicio);
await using var app=builder.Build();
using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>();
var admin=await db.Usuarios.AsNoTracking().Where(u=>u.estado&&u.Rol.estado&&u.Rol.nombre=="Administrador").Select(u=>new{u.idCliente,u.idRol,u.usuario}).FirstAsync();
app.UseDeveloperExceptionPage();app.UseRouting();app.UseAuthentication();
// Identidad solo para este host de verificación, excluido de la aplicación publicada.
app.Use(async(context,next)=>{context.User=new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier,admin.idCliente.ToString()),new Claim(ClaimTypes.Name,admin.usuario),new Claim(ClaimTypes.Role,"Administrador")],"PruebaEjecucion"));context.Items["Sigav.RolId"]=admin.idRol;await next();});
app.UseAuthorization();app.MapRutasSigav();
await app.StartAsync();
var salida=Path.Combine(root,"artifacts","validacion-ejecucion");Directory.CreateDirectory(salida);
try{
 using var client=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false}){BaseAddress=new Uri(app.Urls.Single()),Timeout=TimeSpan.FromSeconds(45)};
 var rutas=new List<string>{"/Home/Index","/Configuracion/Panel","/Configuracion/Roles","/Configuracion/Permisos","/Configuracion/MesaServicio","/Configuracion/MesaServicio/Dependencias","/Configuracion/CorreoTalento","/Tickets/Panel","/Tickets/Casos","/Tickets/Casos/Registrar","/Tickets/Bandeja","/Tickets/Indicadores","/TalentoHumano/Panel","/TalentoHumano/Documentos","/TalentoHumano/Certificados","/TalentoHumano/Comunicaciones","/TalentoHumano/Comunicaciones/Crear","/TalentoHumano/Portal","/TalentoHumano/Elecciones/Portal","/ActivoFijo/Sistemas","/ActivoFijo/ControlSistemas"};
 var ticketId=await db.TkTickets.OrderByDescending(t=>t.Id).Select(t=>(int?)t.Id).FirstOrDefaultAsync();if(ticketId.HasValue)rutas.Add("/Tickets/Casos/Detalle/"+ticketId);
 var fallos=new List<string>();
 foreach(var ruta in rutas){using var response=await client.GetAsync(ruta);var html=await response.Content.ReadAsStringAsync();Console.WriteLine($"{(int)response.StatusCode} {ruta}");if(response.StatusCode!=HttpStatusCode.OK){var nombre=string.Join("-",ruta.Split('/',StringSplitOptions.RemoveEmptyEntries));await File.WriteAllTextAsync(Path.Combine(salida,nombre+".html"),html);fallos.Add(ruta+" · "+(int)response.StatusCode);}}
 if(fallos.Count>0){Console.Error.WriteLine("Pantallas con errores: "+string.Join(", ",fallos));Environment.ExitCode=1;}else Console.WriteLine($"Ejecución correcta: {rutas.Count} pantallas verificadas. El host temporal se detiene al terminar.");
}finally{await app.StopAsync();}
