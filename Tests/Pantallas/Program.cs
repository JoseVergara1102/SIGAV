// Abre SIGAV local y recorre con cuentas temporales las pantallas que ve cada rol; falla si alguna responde con error.
// Uso: dotnet run --project Tests/Pantallas -- <raíz del proyecto> <SigavCCV.dll compilado> [rol]
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Sigav.Data;
using Sigav.Models;

var root=Path.GetFullPath(args[0]);var compilada=Path.GetFullPath(args[1]);var soloRol=args.ElementAtOrDefault(2);const string url="http://127.0.0.1:5241";
var builder=WebApplication.CreateBuilder(new WebApplicationOptions{ContentRootPath=root,EnvironmentName="Development"});builder.Logging.ClearProviders();builder.Services.AddSeguridadSigav(builder.Configuration);
await using var app=builder.Build();await using var scope=app.Services.CreateAsyncScope();var db=scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>();
var destino=new SqlConnectionStringBuilder(db.Database.GetConnectionString());
if(destino.InitialCatalog!="SigavSeguridad"||!destino.DataSource.EndsWith("DESKTOP-1PSCFFQ",StringComparison.OrdinalIgnoreCase))throw new Exception("Las pruebas requieren la seguridad local del proyecto.");
var tag=Guid.NewGuid().ToString("N")[..9];var clave="Publica_"+Guid.NewGuid().ToString("N");var cuentas=new List<(Usuario Cuenta,string Rol)>();var fallos=new ConcurrentBag<string>();var registro=new ConcurrentQueue<string>();var visitadas=0;
var inicio=new ProcessStartInfo("dotnet",$"\"{compilada}\""){WorkingDirectory=root,RedirectStandardOutput=true,RedirectStandardError=true,UseShellExecute=false};
inicio.Environment["ASPNETCORE_ENVIRONMENT"]="Production";inicio.Environment["DOTNET_ENVIRONMENT"]="Production";inicio.Environment["ASPNETCORE_URLS"]=url;
using var proceso=new Process{StartInfo=inicio};proceso.OutputDataReceived+=(_,e)=>{if(e.Data!=null)registro.Enqueue(e.Data);};proceso.ErrorDataReceived+=(_,e)=>{if(e.Data!=null)registro.Enqueue(e.Data);};
static HttpClient Cliente()=>new(new HttpClientHandler{AllowAutoRedirect=true,CookieContainer=new CookieContainer()}){BaseAddress=new Uri(url),Timeout=TimeSpan.FromSeconds(60)};
static string Token(string html)=>WebUtility.HtmlDecode(Regex.Match(html,"name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value);
try
{
 proceso.Start();proceso.BeginOutputReadLine();proceso.BeginErrorReadLine();
 using(var c=Cliente()){var limite=DateTime.UtcNow.AddSeconds(40);while(true){try{if((await c.GetAsync("/Cuenta/Login")).IsSuccessStatusCode)break;}catch(HttpRequestException){}if(proceso.HasExited||DateTime.UtcNow>limite)throw new Exception("SIGAV no arrancó.");await Task.Delay(400);}}
 Console.WriteLine("OK: SIGAV arranca y muestra el login");
 var tipo=await db.TiposIdentificacion.Select(t=>t.idTipoIdentificacion).FirstAsync();var hash=BCrypt.Net.BCrypt.HashPassword(clave);
 foreach(var rol in await db.Roles.Where(r=>r.estado&&(soloRol==null||r.nombre==soloRol)).ToListAsync()){var u=new Usuario{usuario="pub_"+rol.idRol+"_"+tag,nombre="Prueba de pantallas",numeroIdentificacion="PB"+rol.idRol+tag,idTipoIdentificacion=tipo,idRol=rol.idRol,estado=true,fechaRegistro=DateTimeOffset.UtcNow,pass=hash};db.Usuarios.Add(u);cuentas.Add((u,rol.nombre));}
 await db.SaveChangesAsync();
 await Parallel.ForEachAsync(cuentas,new ParallelOptions{MaxDegreeOfParallelism=4},async(x,_)=>
 {
  using var c=Cliente();var login=await c.GetStringAsync("/Cuenta/Login");
  await c.PostAsync("/Cuenta/Login",new FormUrlEncodedContent(new Dictionary<string,string>{["usuario"]=x.Cuenta.usuario,["pass"]=clave,["ReturnUrl"]="",["Modulo"]="",["__RequestVerificationToken"]=Token(login)}));
  var cola=new Queue<string>(["/Home/Panel","/Home/Dashboard","/Cuenta/SeleccionarModulo","/Home/Error"]);var vistas=new HashSet<string>(StringComparer.OrdinalIgnoreCase);var total=0;
  while(cola.Count>0&&total<(soloRol==null?160:900))
  {
   // Una sola visita por pantalla: los números y filtros no la hacen distinta.
   var ruta=cola.Dequeue();if(!vistas.Add(Regex.Replace(ruta.Split('#')[0],@"\d+|=[^&]*","")))continue;total++;Interlocked.Increment(ref visitadas);
   try
   {
    using var r=await c.GetAsync(ruta);var tipoContenido=r.Content.Headers.ContentType?.MediaType;var html=tipoContenido=="text/html"?await r.Content.ReadAsStringAsync():"";
    if((int)r.StatusCode>=500||(int)r.StatusCode==404)fallos.Add($"{(int)r.StatusCode} {x.Rol}: {ruta}");
    else if(r.RequestMessage!.RequestUri!.AbsolutePath=="/Cuenta/Login")fallos.Add($"SESIÓN {x.Rol}: {ruta}");
    foreach(Match m in Regex.Matches(html,"<a[^>]+href=\"(/[^\"]*)\"")){var h=WebUtility.HtmlDecode(m.Groups[1].Value);if(!Regex.IsMatch(h,"Salir|CerrarSesion|Logout|Pdf|Excel|Descarg|Export|Imprim|Eliminar|^//",RegexOptions.IgnoreCase))cola.Enqueue(h);}
   }
   catch(Exception ex){fallos.Add($"EXC {x.Rol}: {ruta} {ex.Message}");}
  }
  Console.WriteLine($"{x.Rol}: {total} pantallas");
 });
}
finally
{
 if(!proceso.HasExited){proceso.Kill(true);await proceso.WaitForExitAsync();}
 var ids=cuentas.Select(x=>x.Cuenta.idCliente).Where(i=>i>0).ToArray();
 if(ids.Length>0){await db.Database.ExecuteSqlRawAsync($"DELETE dbo.NavNotificacionesLeidas WHERE UsuarioId IN({string.Join(",",ids)})");await db.Favoritos.Where(f=>ids.Contains(f.UsuarioId)).ExecuteDeleteAsync();await db.Usuarios.Where(u=>ids.Contains(u.idCliente)).ExecuteDeleteAsync();Console.WriteLine("Cuentas temporales eliminadas.");}
}
foreach(var f in fallos.Distinct().Order())Console.WriteLine("FALLA: "+f);
var errores=registro.ToArray();await File.WriteAllLinesAsync(Path.Combine(Path.GetTempPath(),"sigav-pantallas.log"),errores);
Console.WriteLine($"RESULTADO: {visitadas} visitas, {fallos.Count} fallas, {errores.Count(l=>l.StartsWith("fail:"))} errores en el registro.");
Environment.ExitCode=fallos.IsEmpty?0:1;
