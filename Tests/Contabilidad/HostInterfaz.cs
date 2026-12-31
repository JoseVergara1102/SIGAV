using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Hosting;
using Sigav.Data;

// Sitio temporal para la prueba de navegador. Solo se crean borradores marcados con «PRUEBA-UI», que se borran al terminar.
static class HostInterfaz
{
 public static readonly string Marca="PRUEBA-UI-"+Guid.NewGuid().ToString("N")[..10];
 public static async Task Ejecutar(string root)
 {
  var builder=WebApplication.CreateBuilder(new WebApplicationOptions{ContentRootPath=root,EnvironmentName="Development",ApplicationName=typeof(Sigav.Controllers.CuentaController).Assembly.GetName().Name});builder.WebHost.UseUrls("http://127.0.0.1:5220");// Con --copia trabaja sobre una copia en LocalDB, nunca sobre las bases del equipo.
  var copia=Environment.GetCommandLineArgs().Contains("--copia");if(copia)foreach(var b in new[]{"Seguridad","Inventario","Contabilidad"})builder.Configuration[$"ConnectionStrings:Sigav{b}Context"]=$"Server=(localdb)\\SigavEnsayo;Database=Sigav{b};Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True";
  builder.Logging.ClearProviders();builder.Logging.AddConsole().SetMinimumLevel(LogLevel.Error);builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();builder.Services.AddSeguridadSigav(builder.Configuration);foreach(var worker in builder.Services.Where(x=>x.ServiceType==typeof(IHostedService)&&x.ImplementationType==typeof(Sigav.Services.TalentoHumano.ComunicacionesTalentoWorker)).ToArray())builder.Services.Remove(worker);// Buzón simulado para el recorrido de RADIAN.
  using var imap=copia&&Environment.GetCommandLineArgs().Contains("--con-buzon")?new ImapFalso():null;if(imap!=null){builder.Services.AddScoped<Sigav.Services.Contabilidad.IBuzonRadian>(_=>new ImapSinTls());var x=XmlRadian.Factura(300,"800215019","FV-300");imap.Mensajes.Add(new(1,"Factura FV-300","fv300.zip",XmlRadian.Zip(("a.xml",XmlRadian.B(XmlRadian.Contenedor(x,XmlRadian.Respuesta(300)))),("FV300.pdf",XmlRadian.Pdf("300")))));imap.Mensajes.Add(new(2,"Danado","mal.zip",XmlRadian.Zip(("a.xml",XmlRadian.B(x)))[..90]));}
  await using var app=builder.Build();app.UseDeveloperExceptionPage();app.UseStaticFiles();app.UseRouting();app.UseAuthentication();app.UseAuthorization();app.MapRutasSigav();
  await using var scope=app.Services.CreateAsyncScope();var cs=scope.ServiceProvider.GetRequiredService<SigavContabilidadContext>().Database.GetConnectionString()!;var target=new SqlConnectionStringBuilder(cs);if(target.InitialCatalog!="SigavContabilidad"||!target.DataSource.EndsWith(copia?"SigavEnsayo":"DESKTOP-1PSCFFQ"))throw new Exception("Las pruebas requieren SigavContabilidad local.");
  var admin=await scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>().Usuarios.AsNoTracking().Include(u=>u.Rol).SingleAsync(u=>u.usuario=="admin");
  var actor=new ClaimsPrincipal(new ClaimsIdentity(new[]{new Claim(ClaimTypes.NameIdentifier,admin.idCliente.ToString()),new Claim(ClaimTypes.Name,admin.usuario),new Claim(ClaimTypes.Role,admin.Rol.nombre),new Claim("credencial",Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(admin.pass))))},CookieAuthenticationDefaults.AuthenticationScheme));
  var options=app.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(CookieAuthenticationDefaults.AuthenticationScheme);var folder=Path.Combine(root,"artifacts","contabilidad-interfaz");Directory.CreateDirectory(folder);var file=Path.Combine(folder,"sesion.json");var stop=Path.Combine(folder,"detener");if(File.Exists(stop))File.Delete(stop);
  try
  {
   await app.StartAsync();await File.WriteAllTextAsync(file,JsonSerializer.Serialize(new{Imap=imap?.Puerto,Cookie=options.Cookie.Name+"="+options.TicketDataFormat.Protect(new AuthenticationTicket(actor,new AuthenticationProperties{ExpiresUtc=DateTimeOffset.UtcNow.AddMinutes(30)},CookieAuthenticationDefaults.AuthenticationScheme)),Marca}));Console.WriteLine("Host de pruebas de Contabilidad: puerto 5220.");
   var deadline=DateTime.UtcNow.AddMinutes(20);while(!File.Exists(stop)&&!app.Lifetime.ApplicationStopping.IsCancellationRequested&&DateTime.UtcNow<deadline)await Task.Delay(200);
  }
  finally
  {
   await app.StopAsync();if(File.Exists(file))File.Delete(file);await using var cn=new SqlConnection(cs);await cn.OpenAsync();await using var cmd=cn.CreateCommand();
   cmd.CommandText="SET XACT_ABORT ON;BEGIN TRAN;DECLARE @D TABLE(Id int);INSERT @D SELECT Id FROM dbo.CnDocumento WHERE Detalle LIKE @marca+N'%' AND Estado IN(N'Borrador',N'Descartado') AND Numero IS NULL;DELETE dbo.CnAuditoria WHERE Entidad=N'Documento' AND RegistroId IN(SELECT Id FROM @D);DELETE dbo.CnLinea WHERE DocumentoId IN(SELECT Id FROM @D);DELETE dbo.CnDocumento WHERE Id IN(SELECT Id FROM @D);COMMIT;SELECT COUNT(*) FROM @D;";
   cmd.Parameters.AddWithValue("@marca",Marca);Console.WriteLine("Borradores de prueba retirados: "+await cmd.ExecuteScalarAsync());
  }
 }
}
