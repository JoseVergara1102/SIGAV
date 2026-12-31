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
using Sigav.Data;

static class HostInterfaz
{
 public static async Task Ejecutar(string root)
 {
  var builder=WebApplication.CreateBuilder(new WebApplicationOptions{ContentRootPath=root,EnvironmentName="Development",ApplicationName=typeof(Sigav.Controllers.CuentaController).Assembly.GetName().Name});builder.WebHost.UseUrls("http://127.0.0.1:5218");builder.Logging.ClearProviders();foreach(var b in new[]{"Seguridad","Inventario","Contabilidad"})builder.Configuration[$"ConnectionStrings:Sigav{b}Context"]=$"Server=(localdb)\\SigavEnsayo;Database=Sigav{b};Trusted_Connection=True;TrustServerCertificate=True";builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();builder.Services.AddSeguridadSigav(builder.Configuration);await using var app=builder.Build();app.UseDeveloperExceptionPage();app.UseStaticFiles();app.UseRouting();app.UseAuthentication();app.UseAuthorization();app.MapRutasSigav();
  await using var scope=app.Services.CreateAsyncScope();var th=scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>();var db=scope.ServiceProvider.GetRequiredService<SigavInventarioContext>();var cs=db.Database.GetConnectionString()!;var target=new SqlConnectionStringBuilder(cs);if(target.InitialCatalog!="SigavInventario"||!target.DataSource.EndsWith("SigavEnsayo"))throw new Exception("Las pruebas requieren la copia aislada SigavEnsayo.");var admin=await th.Usuarios.AsNoTracking().Include(u=>u.Rol).SingleAsync(u=>u.usuario=="admin");
  var actor=new ClaimsPrincipal(new ClaimsIdentity(new[]{new Claim(ClaimTypes.NameIdentifier,admin.idCliente.ToString()),new Claim(ClaimTypes.Name,admin.usuario),new Claim(ClaimTypes.Role,admin.Rol.nombre),new Claim("credencial",Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(admin.pass))))},CookieAuthenticationDefaults.AuthenticationScheme));
  var options=app.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(CookieAuthenticationDefaults.AuthenticationScheme);var folder=Path.Combine(root,"artifacts","inventario-interfaz");Directory.CreateDirectory(folder);var file=Path.Combine(folder,"sesion.json");var stop=Path.Combine(folder,"detener");if(File.Exists(stop))File.Delete(stop);
  await using var seed=await Escenario.Crear(cs);var entrada=await seed.Entrada(10,100);var compra=await seed.Orden(5,100);await seed.AprobarOrden(compra);await seed.Tx.CommitAsync();
  try
  {
   await File.WriteAllTextAsync(file,JsonSerializer.Serialize(new{Cookie=options.Cookie.Name+"="+options.TicketDataFormat.Protect(new AuthenticationTicket(actor,new AuthenticationProperties{ExpiresUtc=DateTimeOffset.UtcNow.AddMinutes(30)},CookieAuthenticationDefaults.AuthenticationScheme)),seed.Bodega,seed.Destino,seed.Proveedor,seed.Articulo,seed.ArticuloLote,seed.Dependencia,Entrada=entrada,Compra=compra}));await app.StartAsync();Console.WriteLine("Host de pruebas de Inventario: puerto 5218. Datos sintéticos identificados para limpieza al terminar.");
   var deadline=DateTime.UtcNow.AddMinutes(25);while(!File.Exists(stop)&&!app.Lifetime.ApplicationStopping.IsCancellationRequested&&DateTime.UtcNow<deadline)await Task.Delay(200);
  }
  finally
  {
   await app.StopAsync();await using var cn=new SqlConnection(cs);await cn.OpenAsync();await using var cmd=cn.CreateCommand();cmd.CommandTimeout=120;cmd.Parameters.AddWithValue("@A",seed.Bodega);cmd.Parameters.AddWithValue("@B",seed.Destino);cmd.Parameters.AddWithValue("@X",seed.Articulo);cmd.Parameters.AddWithValue("@Y",seed.ArticuloLote);cmd.Parameters.AddWithValue("@P",seed.Proveedor);
   cmd.CommandText="""
SET XACT_ABORT ON;BEGIN TRAN;
DECLARE @Docs TABLE(Id int);INSERT @Docs SELECT Id FROM dbo.IvDocumento WHERE BodegaId IN(@A,@B);
DECLARE @Orders TABLE(Id int);INSERT @Orders SELECT Id FROM dbo.IvOrden WHERE BodegaId IN(@A,@B);
DECLARE @Consign TABLE(Id int);INSERT @Consign SELECT Id FROM dbo.IvConsignacion WHERE BodegaId IN(@A,@B);
DECLARE @Notas TABLE(Id int);INSERT @Notas SELECT Id FROM dbo.IvNotaProveedor WHERE ProveedorId=@P;
DELETE dbo.IvAuditoria WHERE Entidad=N'NotaProveedor' AND RegistroId IN(SELECT Id FROM @Notas);DELETE dbo.IvNotaAplicacion WHERE NotaId IN(SELECT Id FROM @Notas);DELETE dbo.IvNotaProveedorDetalle WHERE NotaId IN(SELECT Id FROM @Notas);DELETE dbo.IvNotaProveedor WHERE Id IN(SELECT Id FROM @Notas);
DELETE dbo.IvAuditoria WHERE Entidad=N'EvaluacionProveedor' AND RegistroId IN(SELECT Id FROM dbo.IvEvaluacionProveedor WHERE ProveedorId=@P);
DELETE dbo.IvEvaluacionProveedor WHERE ProveedorId=@P;
DELETE dbo.IvAuditoria WHERE Entidad=N'Presupuesto' AND RegistroId IN(SELECT Id FROM dbo.IvPresupuesto WHERE BodegaId IN(@A,@B));
DELETE dbo.IvPresupuesto WHERE BodegaId IN(@A,@B);
DELETE dbo.IvAuditoria WHERE Entidad=N'Consignacion' AND RegistroId IN(SELECT Id FROM @Consign);
UPDATE dbo.IvConsignacionDetalle SET ReferenciaDetalleId=NULL WHERE DocumentoId IN(SELECT Id FROM @Consign);
DELETE dbo.IvConsignacionDetalle WHERE DocumentoId IN(SELECT Id FROM @Consign);
DELETE dbo.IvConsignacion WHERE Id IN(SELECT Id FROM @Consign) AND Tipo=N'Devolucion';
DELETE dbo.IvConsignacion WHERE Id IN(SELECT Id FROM @Consign);
UPDATE dbo.IvOrden SET OrdenOrigenId=NULL,OrdenOrigenVersion=NULL WHERE Id IN(SELECT Id FROM @Orders);
DECLARE @Counts TABLE(Id int);INSERT @Counts SELECT Id FROM dbo.IvConteo WHERE BodegaId IN(@A,@B);
DECLARE @Levels TABLE(Id int);INSERT @Levels SELECT Id FROM dbo.IvNivelBodega WHERE BodegaId IN(@A,@B);
DECLARE @Ranges TABLE(Id int);INSERT @Ranges SELECT Id FROM dbo.IvRangoAmbiental WHERE BodegaId IN(@A,@B);
DELETE dbo.IvAuditoria WHERE Entidad=N'LecturaAmbiental' AND RegistroId IN(SELECT Id FROM dbo.IvLecturaAmbiental WHERE RangoId IN(SELECT Id FROM @Ranges));
DELETE dbo.IvLecturaAmbiental WHERE RangoId IN(SELECT Id FROM @Ranges);
DELETE dbo.IvAuditoria WHERE Entidad=N'RangoAmbiental' AND RegistroId IN(SELECT Id FROM @Ranges);
DELETE dbo.IvRangoAmbiental WHERE Id IN(SELECT Id FROM @Ranges);
DELETE dbo.IvAuditoria WHERE Entidad=N'NivelBodega' AND RegistroId IN(SELECT Id FROM @Levels);
DELETE dbo.IvNivelBodega WHERE Id IN(SELECT Id FROM @Levels);
DELETE dbo.IvAuditoria WHERE (Entidad=N'Documento' AND RegistroId IN(SELECT Id FROM @Docs)) OR (Entidad IN(N'Compra',N'Solicitud') AND RegistroId IN(SELECT Id FROM @Orders)) OR (Entidad=N'Conteo' AND RegistroId IN(SELECT Id FROM @Counts)) OR (Entidad=N'Articulo' AND RegistroId IN(@X,@Y)) OR (Entidad=N'Bodega' AND RegistroId IN(@A,@B)) OR (Entidad=N'Proveedor' AND RegistroId=@P);
UPDATE dbo.IvMovimiento SET OriginalId=NULL WHERE DocumentoId IN(SELECT Id FROM @Docs);
DELETE dbo.IvMovimiento WHERE DocumentoId IN(SELECT Id FROM @Docs);
DELETE dbo.IvConteoDetalle WHERE ConteoId IN(SELECT Id FROM @Counts);DELETE dbo.IvConteo WHERE Id IN(SELECT Id FROM @Counts);
UPDATE dbo.IvDocumentoDetalle SET ReferenciaDetalleId=NULL WHERE DocumentoId IN(SELECT Id FROM @Docs);
DELETE dbo.IvDocumentoDetalle WHERE DocumentoId IN(SELECT Id FROM @Docs);
UPDATE dbo.IvDocumento SET ReferenciaId=NULL WHERE Id IN(SELECT Id FROM @Docs);DELETE dbo.IvDocumento WHERE Id IN(SELECT Id FROM @Docs);
DELETE dbo.IvOrdenDetalle WHERE OrdenId IN(SELECT Id FROM @Orders);DELETE dbo.IvOrden WHERE Id IN(SELECT Id FROM @Orders);
DELETE dbo.IvSaldo WHERE BodegaId IN(@A,@B);DELETE dbo.IvArticulo WHERE Id IN(@X,@Y);DELETE dbo.IvProveedor WHERE Id=@P;DELETE dbo.IvBodega WHERE Id IN(@A,@B);
COMMIT;
""";await cmd.ExecuteNonQueryAsync();if(File.Exists(file))File.Delete(file);if(File.Exists(stop))File.Delete(stop);Console.WriteLine("Host cerrado. Fixtures y sesión de pruebas eliminados.");
  }
 }
}
