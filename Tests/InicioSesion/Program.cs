using System.Net;
using System.Security.Claims;
using System.Text.Json;
using System.Text.RegularExpressions;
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
using Sigav.Models;
using Sigav.Models.Navegacion;

var root=Path.GetFullPath(args.FirstOrDefault()??".");
var builder=WebApplication.CreateBuilder(new WebApplicationOptions{ContentRootPath=root,EnvironmentName="Development",ApplicationName=typeof(Sigav.Controllers.CuentaController).Assembly.GetName().Name});
builder.Logging.ClearProviders();builder.WebHost.UseUrls("http://127.0.0.1:5229");builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();builder.Services.AddSeguridadSigav(builder.Configuration);
await using var app=builder.Build();app.UseDeveloperExceptionPage();app.UseStaticFiles();app.UseRouting();app.UseAuthentication();app.UseAuthorization();app.MapRutasSigav();
await using var scope=app.Services.CreateAsyncScope();var db=scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>();var destino=new SqlConnectionStringBuilder(db.Database.GetConnectionString());
if(destino.InitialCatalog!="SigavSeguridad"||!new[]{"lpc:DESKTOP-1PSCFFQ","DESKTOP-1PSCFFQ"}.Contains(destino.DataSource))throw new Exception("Las pruebas requieren la seguridad local del proyecto.");
var tag=Guid.NewGuid().ToString("N")[..9];var password="Ingreso_"+Guid.NewGuid().ToString("N");var roles=new List<Rol>();var users=new List<Usuario>();var modulos=new List<Modulo>();int pruebas=0;
var folder=Path.Combine(root,"artifacts","inicio-sesion");Directory.CreateDirectory(folder);var archivo=Path.Combine(folder,"sesion.json");var stop=Path.Combine(folder,"detener");
void Check(bool ok,string texto){if(!ok)throw new Exception(texto);Console.WriteLine("OK: "+texto);pruebas++;}
async Task<Usuario> Cuenta(string sufijo,Rol rol,bool activa=true,bool cambiar=false){var u=new Usuario{usuario="ing_"+sufijo+"_"+tag,nombre="Prueba de ingreso "+sufijo,numeroIdentificacion="IG"+sufijo+tag,idTipoIdentificacion=await db.TiposIdentificacion.Select(t=>t.idTipoIdentificacion).FirstAsync(),idRol=rol.idRol,estado=activa,DebeCambiarClave=cambiar,fechaRegistro=DateTimeOffset.UtcNow,pass=BCrypt.Net.BCrypt.HashPassword(password)};users.Add(u);db.Usuarios.Add(u);await db.SaveChangesAsync();return u;}
HttpClient Client()=>new(new HttpClientHandler{AllowAutoRedirect=false,CookieContainer=new CookieContainer()}){BaseAddress=new Uri("http://127.0.0.1:5229")};
async Task<HttpResponseMessage> Login(HttpClient c,Usuario u,string? clave=null,string? retorno=null,string? modulo=null){var html=await c.GetStringAsync("/Cuenta/Login");return await c.PostAsync("/Cuenta/Login",new FormUrlEncodedContent(new Dictionary<string,string>{["usuario"]=u.usuario,["pass"]=clave??password,["ReturnUrl"]=retorno??"",["Modulo"]=modulo??"",["__RequestVerificationToken"]=Token(html)}));}
static string Token(string html)=>WebUtility.HtmlDecode(Regex.Match(html,"name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value);
static bool Redirige(HttpResponseMessage r,string ruta)=>r.StatusCode==HttpStatusCode.Redirect&&r.Headers.Location!.ToString().Contains(ruta,StringComparison.Ordinal);
static bool Denegado(HttpResponseMessage r)=>r.StatusCode==HttpStatusCode.Forbidden||Redirige(r,"AccesoDenegado");
static string[] Tarjetas(string html)=>Regex.Matches(html,"data-module-card=\"([^\"]+)\"").Select(m=>m.Groups[1].Value).ToArray();
static string[] Barra(string html)=>Regex.Matches(Regex.Match(html,@"<div class=""module-switch-list"">(.*?)</div>",RegexOptions.Singleline).Groups[1].Value,@"data-module=""([^""]+)""").Select(m=>m.Groups[1].Value).ToArray();
try
{
 var todos=await db.Modulos.AsNoTracking().ToListAsync();var cal=todos.First(m=>m.Area=="Calidad"&&m.Controlador=="Panel"&&m.Accion=="Index"&&m.Activo&&m.Implementado);var tk=todos.Single(m=>m.Codigo=="tk.mis");
 foreach(var nombre in new[]{"Unico","Varios","Vacio","Inactivo"}){var r=new Rol{nombre="Ingreso"+nombre+"_"+tag,estado=nombre!="Inactivo"};roles.Add(r);db.Roles.Add(r);}await db.SaveChangesAsync();
 var uno=await Cuenta("uno",roles[0]);var varios=await Cuenta("varios",roles[1]);var vacio=await Cuenta("vacio",roles[2]);var inactivo=await Cuenta("off",roles[0],false);var rolInactivo=await Cuenta("rolOff",roles[3]);var forzado=await Cuenta("clave",roles[0],cambiar:true);
 var rolUsuario=await db.Roles.SingleAsync(r=>r.nombre=="Usuario");var usuario=await Cuenta("usuario",rolUsuario);var usuarioForzado=await Cuenta("usrClave",rolUsuario,cambiar:true);var revocado=await Cuenta("revocado",roles[0]);
 db.Permisos.AddRange(new PermisoRol{RolId=roles[0].idRol,ModuloId=cal.Id,Consultar=true},new PermisoRol{RolId=roles[1].idRol,ModuloId=cal.Id,Consultar=true},new PermisoRol{RolId=roles[1].idRol,ModuloId=tk.Id,Consultar=true});
 foreach(var codigo in new[]{"nom.panel","inv.panel"})if(todos.FirstOrDefault(m=>m.Codigo==codigo) is {} reservado)db.Permisos.Add(new PermisoRol{RolId=roles[0].idRol,ModuloId=reservado.Id,Consultar=true});
 var oculto=new Modulo{Codigo="prueba_ing_"+tag,Nombre="Módulo inactivo de prueba",Activo=false,Visible=true,Implementado=true,Controlador="Home",Accion="Panel",Icono="folder"};modulos.Add(oculto);db.Modulos.Add(oculto);await db.SaveChangesAsync();db.Permisos.Add(new PermisoRol{RolId=roles[0].idRol,ModuloId=oculto.Id,Consultar=true});await db.SaveChangesAsync();
 await app.StartAsync();
 using var anonimo=Client();var r0=await anonimo.GetAsync("/");Check(Redirige(r0,"/Cuenta/Login"),"La raíz anónima dirige al login");
 var loginHtml=await anonimo.GetStringAsync("/Cuenta/Login");Check(loginHtml.Contains("autocomplete=\"username\"")&&!loginHtml.Contains("data-module-card=")&&!loginHtml.Contains("Cambiar módulo"),"Login inicial sin selector público de módulos");
 Check(Redirige(await anonimo.GetAsync("/Cuenta/SeleccionarModulo"),"/Cuenta/Login"),"El selector requiere autenticación");
 using(var mal=Client()){var r=await Login(mal,uno,"incorrecta");var h=await r.Content.ReadAsStringAsync();Check(r.StatusCode==HttpStatusCode.OK&&h.Contains("incorrectos")&&!h.Contains("data-module-card="),"Credenciales inválidas no revelan módulos");}
 using(var off=Client())Check((await Login(off,inactivo)).StatusCode==HttpStatusCode.OK,"Cuenta inactiva no inicia sesión");
 using(var off=Client())Check((await Login(off,rolInactivo)).StatusCode==HttpStatusCode.OK,"Rol inactivo no inicia sesión");
 using var limitado=Client();var acceso=await Login(limitado,uno,retorno:"/Inventario/Panel",modulo:"inv");Check(Redirige(acceso,"SeleccionarModulo"),"Login válido siempre pregunta el módulo, incluso con destino anterior");
 var pagina=await limitado.GetAsync("/Cuenta/SeleccionarModulo");var selector=await pagina.Content.ReadAsStringAsync();Check(pagina.StatusCode==HttpStatusCode.OK&&Tarjetas(selector).SequenceEqual(new[]{"cal"}),"Un solo acceso también muestra modal con su módulo autorizado");
 Check(selector.Contains("id=\"seleccionModuloModal\"")&&selector.Contains("data-bs-backdrop=\"static\""),"Selector se presenta como modal de elección");
 Check(pagina.Headers.CacheControl?.NoStore==true,"La selección de módulos no se almacena en caché");
 Check(!Tarjetas(selector).Contains("nom")&&!Tarjetas(selector).Contains("inv")&&!Tarjetas(selector).Contains(oculto.Codigo),"Se conservan restricciones de módulos reservados e inactivos");
 Check(Denegado(await limitado.GetAsync("/Home/Abrir?modulo=inv")),"Una URL manipulada no abre un módulo no autorizado");
 var abrir=await limitado.GetAsync("/Home/Abrir?modulo=cal");Check(Redirige(abrir,"/Calidad")&&(await limitado.GetAsync(abrir.Headers.Location)).StatusCode==HttpStatusCode.OK,"Elegir módulo conserva su ruta y permisos existentes");
 Check(Redirige(await limitado.GetAsync("/Cuenta/Login?returnUrl=/Calidad/Panel&modulo=cal"),"SeleccionarModulo"),"Un enlace antiguo no omite la elección de una sesión vigente");
 using(var multi=Client()){
  await Login(multi,varios,retorno:"https://example.com");var html=await multi.GetStringAsync("/Cuenta/SeleccionarModulo");if(Environment.GetEnvironmentVariable("SIGAV_UI_DIR") is {Length:>0} ui)await File.WriteAllTextAsync(Path.Combine(ui,"selector.html"),html);Check(html.Contains("class=\"seleccion-logo\""),"El selector muestra el logo institucional");Check(Tarjetas(html).Order().SequenceEqual(new[]{"cal","tk"}),"Se muestran todos y solo los módulos autorizados del rol");
  foreach(var codigo in new[]{"cal","tk"}){
   var destinoModulo=await multi.GetAsync("/Home/Abrir?modulo="+codigo);var pantalla=await multi.GetStringAsync(destinoModulo.Headers.Location);
   Check(Barra(pantalla).Order().SequenceEqual(new[]{"cal","tk"}),"Con dos módulos la barra muestra ambos desde "+codigo);
   Check(Regex.IsMatch(pantalla,@"class=""module-option is-selected""\s+data-module="""+codigo+@""""),"La barra resalta únicamente el módulo actual: "+codigo);
  }
 }
 using(var cero=Client()){await Login(cero,vacio);var html=await cero.GetStringAsync("/Cuenta/SeleccionarModulo");Check(Tarjetas(html).Length==0&&html.Contains("aún no tiene módulos"),"Una cuenta sin módulos no recibe accesos por defecto");}
 using(var externa=Client())Check(Redirige(await Login(externa,uno,retorno:"https://example.com"),"SeleccionarModulo"),"Un retorno externo no modifica el destino del login");
 using(var usr=Client())
 {
  var r=await Login(usr,usuario,retorno:"/Calidad/Panel",modulo:"cal");Check(Redirige(r,"/Home/Abrir?modulo=tk"),"Rol USUARIO va a Tickets sin preguntar el módulo");
  Check(Redirige(await usr.GetAsync("/Cuenta/SeleccionarModulo"),"/Home/Abrir?modulo=tk"),"Rol USUARIO no abre el modal por URL directa");
  var t=await usr.GetAsync("/Home/Abrir?modulo=cal");Check(t.StatusCode==HttpStatusCode.Redirect&&t.Headers.Location!.ToString().StartsWith("/Tickets"),"Rol USUARIO conserva Tickets aunque llegue desde otro módulo");
  Check((await usr.GetAsync(t.Headers.Location)).StatusCode==HttpStatusCode.OK,"La ticketera continúa disponible para el usuario");
 }
 Check(Sigav.Security.FlujoInicio.EsUsuario("Usuario")&&Sigav.Security.FlujoInicio.EsUsuario(" USUARIO ")&&!Sigav.Security.FlujoInicio.EsUsuario("Administrador"),"Excepción exclusiva de USUARIO sin depender de mayúsculas");
 foreach(var u in new[]{forzado,usuarioForzado})using(var f=Client()){Check(Redirige(await Login(f,u),"CambiarClave"),"Cambio obligatorio de clave tiene prioridad: "+(u==forzado?"otro rol":"USUARIO"));Check(Redirige(await f.GetAsync("/Cuenta/SeleccionarModulo"),"CambiarClave"),"La elección no omite el cambio obligatorio");}
 using(var rev=Client()){await Login(rev,revocado);revocado.estado=false;await db.SaveChangesAsync();Check(Redirige(await rev.GetAsync("/Cuenta/SeleccionarModulo"),"/Cuenta/Login"),"Una cuenta revocada pierde la sesión antes de ver módulos");}
 var cuentaAdmin=await db.Usuarios.AsNoTracking().Include(u=>u.Rol).SingleAsync(u=>u.usuario=="admin");using(var admin=Client())
 {
  var opciones=app.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(CookieAuthenticationDefaults.AuthenticationScheme);
  var principal=new ClaimsPrincipal(new ClaimsIdentity(new[]{new Claim(ClaimTypes.NameIdentifier,cuentaAdmin.idCliente.ToString()),new Claim(ClaimTypes.Name,cuentaAdmin.usuario),new Claim(ClaimTypes.Role,cuentaAdmin.Rol.nombre),new Claim("credencial",Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(cuentaAdmin.pass))))},CookieAuthenticationDefaults.AuthenticationScheme));
  var cookie=opciones.TicketDataFormat.Protect(new AuthenticationTicket(principal,new AuthenticationProperties{ExpiresUtc=DateTimeOffset.UtcNow.AddMinutes(5)},CookieAuthenticationDefaults.AuthenticationScheme));admin.DefaultRequestHeaders.Add("Cookie",opciones.Cookie.Name+"="+cookie);
  var html=await admin.GetStringAsync("/Cuenta/SeleccionarModulo");Check(new[]{"af","th","cal","tk","inv","nom","con"}.All(c=>Tarjetas(html).Contains(c)),"Administrador conserva todos los módulos operativos, incluida Contabilidad");
  var abrirInicio=await admin.GetAsync("/Home/Abrir?modulo=inicio");Check(abrirInicio.StatusCode==HttpStatusCode.Redirect&&abrirInicio.Headers.Location!.ToString()=="/Home/Panel","El panel principal no forma un bucle con el login");
  var abrirTickets=await admin.GetAsync("/Home/Abrir?modulo=tk");Check(Barra(await admin.GetStringAsync(abrirTickets.Headers.Location)).Order().SequenceEqual(new[]{"af","cal","cfg","con","inv","nom","th","tk"}.Intersect(Tarjetas(html).Append("tk")).Order()),"El selector ofrece los mismos módulos que el ingreso");
 }
 var salida=await limitado.PostAsync("/Cuenta/Salir",new FormUrlEncodedContent(new Dictionary<string,string>{["__RequestVerificationToken"]=Token(await limitado.GetStringAsync("/Cuenta/SeleccionarModulo"))}));Check(Redirige(salida,"/Cuenta/Login")&&Redirige(await limitado.GetAsync("/Cuenta/SeleccionarModulo"),"/Cuenta/Login"),"Cerrar sesión vuelve al login y protege el selector");
 if(args.Contains("--servidor"))
 {
  if(File.Exists(stop))File.Delete(stop);await File.WriteAllTextAsync(archivo,JsonSerializer.Serialize(new{Usuario=uno.usuario,UsuarioTickets=usuario.usuario,Password=password,Base="http://127.0.0.1:5229"}));Console.WriteLine("Host de pruebas de inicio: puerto 5229. Cuentas sintéticas preparadas para navegador.");var limite=DateTime.UtcNow.AddMinutes(15);while(!File.Exists(stop)&&DateTime.UtcNow<limite)await Task.Delay(200);
 }
 Console.WriteLine($"RESULTADO: {pruebas} comprobaciones de inicio, roles, selector y permisos aprobadas.");
}
finally
{
 await app.StopAsync();var ids=users.Select(u=>u.idCliente).Where(id=>id>0).ToArray();var rolesIds=roles.Select(r=>r.idRol).Where(id=>id>0).ToArray();var modulosIds=modulos.Select(m=>m.Id).Where(id=>id>0).ToArray();
 await db.Favoritos.Where(f=>ids.Contains(f.UsuarioId)).ExecuteDeleteAsync();await db.Usuarios.Where(u=>ids.Contains(u.idCliente)).ExecuteDeleteAsync();await db.Permisos.Where(p=>rolesIds.Contains(p.RolId)||modulosIds.Contains(p.ModuloId)).ExecuteDeleteAsync();await db.Modulos.Where(m=>modulosIds.Contains(m.Id)).ExecuteDeleteAsync();await db.Roles.Where(r=>rolesIds.Contains(r.idRol)).ExecuteDeleteAsync();
 if(File.Exists(archivo))File.Delete(archivo);if(File.Exists(stop))File.Delete(stop);Console.WriteLine("Cuentas, roles y permisos de prueba eliminados; configuración existente conservada.");
}
