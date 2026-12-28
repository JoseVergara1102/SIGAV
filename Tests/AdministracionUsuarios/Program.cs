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
async Task<HttpResponseMessage> SubmitFirma(HttpClient client,string path,Dictionary<string,string> fields,byte[] image)
{
    var html=await client.GetStringAsync(path);
    fields["__RequestVerificationToken"]=WebUtility.HtmlDecode(Regex.Match(html,"name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value);
    using var body=new MultipartFormDataContent();foreach(var field in fields)body.Add(new StringContent(field.Value),field.Key);
    var file=new ByteArrayContent(image);file.Headers.ContentType=new System.Net.Http.Headers.MediaTypeHeaderValue("image/png");body.Add(file,"Firma","firma.png");
    return await client.PostAsync(path,body);
}
var prefix="gestion_"+tag;
int roleId=0;
try
{
    await using var app=await Host(connection,5197);
    using var admin=Client(5197);
    await Login(admin,"admin","123");
    var adminRole=await db.Roles.Where(r=>r.nombre=="Administrador").Select(r=>r.idRol).SingleAsync();
    var tipo=await db.TiposIdentificacion.Where(t=>t.codigo=="CC").Select(t=>t.idTipoIdentificacion).SingleAsync();
    var inicial=await db.Usuarios.CountAsync(u=>u.estado&&u.Rol.nombre=="Administrador");
    Check(inicial<=5,"Situación inicial dentro del límite de administradores");
    Dictionary<string,string> Alta(string user,int rol,bool activo)=>new(){["usuario"]=user,["nombre"]="Prueba "+tag,["idTipoIdentificacion"]=tipo.ToString(),["numeroIdentificacion"]=user.Replace("_",""),["idRol"]=rol.ToString(),["estado"]=activo.ToString(),["pass"]="123"};
    async Task<Dictionary<string,string>> Edicion(int id,bool? activo=null,int? rol=null,string? nombre=null)
    {
        var u=await db.Usuarios.AsNoTracking().SingleAsync(u=>u.idCliente==id);
        var html=await admin.GetStringAsync("/Usuarios/Editar/"+id);
        return new(){["idCliente"]=id.ToString(),["usuario"]=u.usuario,["nombre"]=nombre??u.nombre??"",["idTipoIdentificacion"]=u.idTipoIdentificacion.ToString(),["numeroIdentificacion"]=u.numeroIdentificacion,["idRol"]=(rol??u.idRol).ToString(),["estado"]=(activo??u.estado).ToString(),["Version"]=WebUtility.HtmlDecode(Regex.Match(html,"name=\"Version\"[^>]*value=\"([^\"]*)\"").Groups[1].Value)};
    }
    var rol=new Sigav.Models.Rol{nombre=roleName,estado=true};db.Roles.Add(rol);await db.SaveChangesAsync();roleId=rol.idRol;
    var modulo=await db.Modulos.Where(m=>m.Codigo=="cfg.usuarios").Select(m=>m.Id).SingleAsync();
    db.Permisos.Add(new Sigav.Models.Navegacion.PermisoRol{RolId=roleId,ModuloId=modulo,Consultar=true,Crear=true,Editar=true,Eliminar=true});await db.SaveChangesAsync();
    var pngFirma=Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+jqQAAAABJRU5ErkJggg==");
    await SubmitFirma(admin,"/Usuarios/Registrar",Alta(prefix+"normal",roleId,true),pngFirma);
    var normalId=await db.Usuarios.Where(u=>u.usuario==prefix+"normal").Select(u=>u.idCliente).SingleAsync();
    var registrado=await db.Usuarios.AsNoTracking().SingleAsync(u=>u.idCliente==normalId);
    Check(registrado.FirmaImagen!.SequenceEqual(pngFirma)&&registrado.FirmaTipo=="image/png","Firma cargada al registrar usuario y almacenada de forma privada");
    var invalida=await Text(await SubmitFirma(admin,"/Usuarios/Registrar",Alta(prefix+"invalida",roleId,true),System.Text.Encoding.UTF8.GetBytes("imagen falsa")));
    Check(!await db.Usuarios.AnyAsync(u=>u.usuario==prefix+"invalida")&&invalida.Contains("imagen PNG o JPG"),"Firma con contenido inválido rechazada sin crear usuario");
    using var normal=Client(5197);await Login(normal,prefix+"normal","123");
    bool Denied(HttpResponseMessage r)=>r.StatusCode==HttpStatusCode.Forbidden||(r.StatusCode==HttpStatusCode.Redirect&&r.Headers.Location!.ToString().Contains("AccesoDenegado"));
    Check(Denied(await normal.GetAsync("/Usuarios/Editar/"+normalId))&&Denied(await normal.GetAsync("/Usuarios/Eliminar/"+normalId)),"Otro rol no accede a editar ni eliminar aunque tenga permisos de módulo");
    var tokenPage=await normal.GetStringAsync("/Usuarios");
    var token=WebUtility.HtmlDecode(Regex.Match(tokenPage,"name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]*)\"").Groups[1].Value);
    var intento=await Edicion(normalId,nombre:"Manipulado");intento["__RequestVerificationToken"]=token;
    Check(Denied(await normal.PostAsync("/Usuarios/Editar",new FormUrlEncodedContent(intento)))&&Denied(await normal.PostAsync("/Usuarios/Eliminar",new FormUrlEncodedContent(new Dictionary<string,string>{{"id",normalId.ToString()},{"__RequestVerificationToken",token}}))),"Servidor bloquea POST de edición y eliminación para otros roles");
    var escalada=await Text(await Submit(normal,"/Usuarios/Registrar",Alta(prefix+"escalada",adminRole,true)));
    Check(escalada.Contains("Solo un administrador puede asignar")&&!await db.Usuarios.AnyAsync(u=>u.usuario==prefix+"escalada"),"Otro rol no puede crear administradores manipulando el formulario");
    var hash=(await db.Usuarios.AsNoTracking().SingleAsync(u=>u.idCliente==normalId)).pass;
    Check((await Submit(admin,"/Usuarios/Editar/"+normalId,await Edicion(normalId,nombre:"Nombre editado"))).StatusCode==HttpStatusCode.Redirect,"Administrador edita usuarios");
    Check(await db.Usuarios.AnyAsync(u=>u.idCliente==normalId&&u.nombre=="Nombre editado"&&u.pass==hash),"Edición conserva contraseña");
    for(var n=inicial;n<5;n++)await Submit(admin,"/Usuarios/Registrar",Alta(prefix+"admin"+n,adminRole,true));
    Check(await db.Usuarios.CountAsync(u=>u.estado&&u.Rol.nombre=="Administrador")==5,"Se permiten exactamente cinco administradores activos");
    var sexto=await Text(await Submit(admin,"/Usuarios/Registrar",Alta(prefix+"sexto",adminRole,true)));
    Check(sexto.Contains("Solo se permiten 5")&&!await db.Usuarios.AnyAsync(u=>u.usuario==prefix+"sexto"),"Sexto administrador activo rechazado");
    await Submit(admin,"/Usuarios/Registrar",Alta(prefix+"inactivo",adminRole,false));
    var inactivoId=await db.Usuarios.Where(u=>u.usuario==prefix+"inactivo"&&!u.estado).Select(u=>u.idCliente).SingleAsync();
    Check(await db.Usuarios.CountAsync(u=>u.estado&&u.Rol.nombre=="Administrador")==5,"Administrador desactivado no ocupa cupo");
    var activar=await Text(await Submit(admin,"/Usuarios/Editar/"+inactivoId,await Edicion(inactivoId,activo:true)));
    Check(activar.Contains("Solo se permiten 5")&&await db.Usuarios.AnyAsync(u=>u.idCliente==inactivoId&&!u.estado),"Activar sexto administrador también se rechaza");
    var promover=await Text(await Submit(admin,"/Usuarios/Editar/"+normalId,await Edicion(normalId,rol:adminRole)));
    Check(promover.Contains("Solo se permiten 5")&&await db.Usuarios.AnyAsync(u=>u.idCliente==normalId&&u.idRol==roleId),"Cambio de rol no permite superar cinco administradores activos");
    if(inicial<5)
    {
        var adminTemporal=await db.Usuarios.Where(u=>u.usuario.StartsWith(prefix+"admin")).Select(u=>u.idCliente).FirstAsync();
        await Submit(admin,"/Usuarios/Editar/"+adminTemporal,await Edicion(adminTemporal,activo:false));
        await Submit(admin,"/Usuarios/Editar/"+inactivoId,await Edicion(inactivoId,activo:true));
        Check(await db.Usuarios.AnyAsync(u=>u.idCliente==inactivoId&&u.estado)&&await db.Usuarios.CountAsync(u=>u.estado&&u.Rol.nombre=="Administrador")==5,"Desactivar un administrador libera cupo para activar otro");
    }
    Check(await db.Usuarios.Where(u=>u.idCliente==normalId).Select(u=>u.FirmaTipo).SingleAsync()=="image/png","Editar sin cargar archivo conserva la firma existente");
    await using var permiso=await ParametroEliminacion.Permitir(connection);await permiso.Cambiar("N");
    Check(Denied(await admin.GetAsync("/Usuarios/Eliminar/"+normalId))&&!(await admin.GetStringAsync("/Usuarios")).Contains("/Eliminar/")&&!(await admin.GetStringAsync("/Configuracion/Roles")).Contains("/Eliminar/"),"Con el parámetro en N usuarios y roles no ofrecen eliminar");await permiso.Cambiar("S");
    Check((await admin.GetStringAsync("/Usuarios")).Contains("/Eliminar/")&&(await admin.GetStringAsync("/Configuracion/Roles")).Contains("/Eliminar/"),"Con el parámetro en S vuelven los botones");
    var borrar=await admin.GetStringAsync("/Usuarios/Eliminar/"+normalId);
    var version=WebUtility.HtmlDecode(Regex.Match(borrar,"name=\"version\"[^>]*value=\"([^\"]*)\"").Groups[1].Value);
    Check((await Submit(admin,"/Usuarios/Eliminar/"+normalId,new(){["id"]=normalId.ToString(),["version"]=version})).StatusCode==HttpStatusCode.Redirect&&!await db.Usuarios.AnyAsync(u=>u.idCliente==normalId),"Administrador elimina una cuenta sin registros vinculados");
    Check(await db.Auditoria.AnyAsync(a=>a.Entidad=="Usuario"&&a.Operacion=="Deleted"&&a.Registro==prefix+"normal"),"Eliminación conserva auditoría");
    await app.StopAsync();
    Console.WriteLine("RESULTADO: edición, eliminación, exclusividad del administrador y límite de cinco aprobados.");
}
finally
{
    db.ChangeTracker.Clear();
    await db.Usuarios.Where(u=>u.usuario.StartsWith(prefix)).ExecuteDeleteAsync();
    await db.Permisos.Where(p=>p.RolId==roleId).ExecuteDeleteAsync();
    await db.Roles.Where(r=>r.nombre==roleName).ExecuteDeleteAsync();
    Console.WriteLine("Datos temporales eliminados. Auditoría conservada.");
}
class FalloGuardado : SaveChangesInterceptor
{
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        => throw new DbUpdateException("Fallo simulado exclusivamente en pruebas.");
}

