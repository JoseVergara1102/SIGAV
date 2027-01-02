// Comprueba los resúmenes flotantes de contratos, colaboradores y equipos con cuentas temporales. Solo lee los datos de la empresa.
// Uso: dotnet run --project Tests/FichaRapida -- <raíz del proyecto> [puerto de depuración de Chrome]
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Security.Claims;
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

var root=Path.GetFullPath(args.FirstOrDefault()??".");var chrome=args.ElementAtOrDefault(1);const string url="http://127.0.0.1:5243";
var builder=WebApplication.CreateBuilder(new WebApplicationOptions{ContentRootPath=root,EnvironmentName="Development",ApplicationName=typeof(Sigav.Controllers.CuentaController).Assembly.GetName().Name});builder.Logging.ClearProviders();builder.WebHost.UseUrls(url);builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();builder.Services.AddSeguridadSigav(builder.Configuration);
await using var app=builder.Build();app.UseDeveloperExceptionPage();app.UseStaticFiles();app.UseRouting();app.UseAuthentication();app.UseAuthorization();app.MapRutasSigav();
await using var scope=app.Services.CreateAsyncScope();var db=scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>();
var destino=new SqlConnectionStringBuilder(db.Database.GetConnectionString());
if(destino.InitialCatalog!="SigavSeguridad"||!destino.DataSource.EndsWith("DESKTOP-1PSCFFQ",StringComparison.OrdinalIgnoreCase))throw new Exception("Las pruebas requieren la seguridad local del proyecto.");
var tag=Guid.NewGuid().ToString("N")[..9];int temporal=0;var correctas=0;var fallas=0;
void Check(bool ok,string texto){if(ok)correctas++;else fallas++;Console.WriteLine((ok?"OK: ":"FALLA: ")+texto);}
var opciones=app.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(CookieAuthenticationDefaults.AuthenticationScheme);
// Sesión válida solo en este servidor de prueba: sus claves son efímeras.
string Sesion(Usuario u,string rol)=>opciones.Cookie.Name+"="+opciones.TicketDataFormat.Protect(new AuthenticationTicket(new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier,u.idCliente.ToString()),new Claim(ClaimTypes.Name,u.usuario),new Claim(ClaimTypes.Role,rol),new Claim("credencial",Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(u.pass))))],CookieAuthenticationDefaults.AuthenticationScheme)),new AuthenticationProperties{ExpiresUtc=DateTimeOffset.UtcNow.AddMinutes(10)},CookieAuthenticationDefaults.AuthenticationScheme));
HttpClient Cliente(string? sesion=null){var h=new HttpClient(new HttpClientHandler{UseCookies=false,AllowAutoRedirect=false}){BaseAddress=new Uri(url),Timeout=TimeSpan.FromSeconds(60)};h.DefaultRequestHeaders.Add("X-Requested-With","XMLHttpRequest");if(sesion!=null)h.DefaultRequestHeaders.Add("Cookie",sesion);return h;}
try
{
 await app.StartAsync();
 var tipo=await db.TiposIdentificacion.Select(t=>t.idTipoIdentificacion).FirstAsync();var cuenta=await db.Usuarios.AsNoTracking().Include(u=>u.Rol).SingleAsync(u=>u.usuario=="admin");var rolBasico=await db.Roles.SingleAsync(r=>r.nombre=="Usuario");
 var u=new Usuario{usuario="fic_"+tag,nombre="Prueba de ficha",numeroIdentificacion="FI"+tag,idTipoIdentificacion=tipo,idRol=rolBasico.idRol,estado=true,fechaRegistro=DateTimeOffset.UtcNow,pass=BCrypt.Net.BCrypt.HashPassword(Guid.NewGuid().ToString())};db.Usuarios.Add(u);await db.SaveChangesAsync();temporal=u.idCliente;
 var sesion=Sesion(cuenta,cuenta.Rol.nombre);using var admin=Cliente(sesion);using var basico=Cliente(Sesion(u,rolBasico.nombre));
 // La actividad se muestra con palabras de quien usa el sistema: todo lo que se audita necesita nombre y ninguno es el de la tabla.
 bool Auditado(Type x)=>!x.IsAbstract&&(x.GetInterfaces().Any(i=>i.Name is "IRegistroTh" or "IRegistroAf" or "IRegistroTicket")||x.Name is "CalRegistro" or "CalSeguimiento" or "CalCompromiso" or "CalEvidencia" or "CalConfiguracion" or "CalVinculo");
 var historial=await db.Auditoria.AsNoTracking().Select(x=>new Sigav.Models.Navegacion.RegistroAuditoria{Id=x.Id,Usuario=x.Usuario,Entidad=x.Entidad,Operacion=x.Operacion,Registro=x.Registro}).ToListAsync();
 var sinNombre=db.Model.GetEntityTypes().Select(x=>x.ClrType).Where(Auditado).Select(x=>x.Name).Concat(historial.Select(x=>x.Entidad)).Distinct().Where(x=>!Sigav.Models.Navegacion.DescripcionActividad.Conoce(x)).ToList();
 Check(sinNombre.Count==0,"Todo lo que se audita tiene un nombre comprensible"+(sinNombre.Count>0?": falta "+string.Join(", ",sinNombre):""));
 var tecnico=new System.Text.RegularExpressions.Regex(@"\b(Th|Af|Tk|Cal|Nm)[A-Z][a-z]|Added|Modified|Deleted");
 Check(historial.Count>0&&historial.All(x=>!tecnico.IsMatch(x.Frase)&&!tecnico.IsMatch(x.Titulo+x.Evento)),"Ninguna actividad registrada muestra nombres de tablas");
 Check(new Sigav.Models.Navegacion.RegistroAuditoria{Entidad="ThFormatoInstitucional",Operacion="Impresion",Registro="acta-usuario/registro:1044"}.Frase=="Imprimiste «Acta de entrega de usuario» n.º 1044","La actividad dice qué formato se usó");
 foreach(var pagina in new[]{"/Cuenta/Perfil","/Home/Dashboard"}){var html=WebUtility.HtmlDecode(await admin.GetStringAsync(pagina));var i=Math.Max(html.IndexOf("ctividad reciente"),html.IndexOf("ltimos movimientos"));Check(i>0&&!tecnico.IsMatch(System.Text.RegularExpressions.Regex.Replace(html[i..],"<[^>]+>"," ")),"La actividad reciente se entiende en "+pagina);}
 if(args.Contains("--actividad")){foreach(var x in historial.Where(x=>x.Usuario.Equals("jvergara",StringComparison.OrdinalIgnoreCase)).OrderByDescending(x=>x.Id).Take(8))Console.WriteLine("  "+x.Frase);}
 var contratos=await db.Database.SqlQueryRaw<int>("SELECT Id Value FROM dbo.NmContrato").ToListAsync();var personas=await db.Database.SqlQueryRaw<int>("SELECT Id Value FROM dbo.NmEmpleado").ToListAsync();var equipos=await db.Database.SqlQueryRaw<int>("SELECT Id Value FROM dbo.AfEquipo WHERE Especialidad='Sistemas'").ToListAsync();
 var resultados=await db.Database.SqlQueryRaw<int>("SELECT Id Value FROM dbo.NmLiquidacionEmpleado").ToListAsync();
 foreach(var (nombre,ruta,ids) in new[]{("resultados de nómina","/Nomina/Liquidaciones/Empleado/",resultados),("contratos","/Nomina/Contratos/Resumen/",contratos),("colaboradores","/Nomina/Empleados/Resumen/",personas),("equipos","/ActivoFijo/Equipos/Resumen/",equipos)})
 {
  if(ids==resultados&&ids.Count==0)continue; // Sin nóminas calculadas no hay nada que abrir.
  var malos=new ConcurrentBag<string>();
  await Parallel.ForEachAsync(ids,new ParallelOptions{MaxDegreeOfParallelism=4},async(id,_)=>{using var r=await admin.GetAsync(ruta+id);var t=await r.Content.ReadAsStringAsync();if(!r.IsSuccessStatusCode||!t.Contains("id=\"fichaRapidaTitulo\"")||t.Contains("<html"))malos.Add(id+":"+(int)r.StatusCode);});
  Check(ids.Count>0&&malos.IsEmpty,$"El resumen abre para los {ids.Count} {nombre}"+(malos.IsEmpty?"":" · fallan "+string.Join(", ",malos.Take(5))));
  Check((await admin.GetAsync(ruta+int.MaxValue)).StatusCode==HttpStatusCode.NotFound,$"Un registro inexistente de {nombre} responde 404");
  Check((await basico.GetAsync(ruta+ids[0])).StatusCode==HttpStatusCode.Forbidden,$"Sin permiso no se consulta el resumen de {nombre}");
  using var anonimo=Cliente();Check((await anonimo.GetAsync(ruta+ids[0])).StatusCode==HttpStatusCode.Unauthorized,$"Sin sesión no se consulta el resumen de {nombre}");
 }
 var cuentaLarga=(await db.Database.SqlQueryRaw<string>("SELECT TOP(1) CONCAT(Id,'|',LTRIM(RTRIM(Cuenta))) Value FROM dbo.NmContrato WHERE LEN(LTRIM(RTRIM(Cuenta)))>6").ToListAsync()).FirstOrDefault()?.Split('|');
 if(cuentaLarga!=null){var t=await admin.GetStringAsync("/Nomina/Contratos/Resumen/"+cuentaLarga[0]);Check(!t.Contains(cuentaLarga[1])&&WebUtility.HtmlDecode(t).Contains("•••• "+cuentaLarga[1][^4..]),"La cuenta bancaria solo muestra sus últimos cuatro dígitos");}
 // Salario vigente: la lista, el formulario y el reporte deben mostrar el fechado, no solo el original del contrato.
 string Cifras(string t)=>System.Text.RegularExpressions.Regex.Replace(WebUtility.HtmlDecode(t),@"(?<=\d)[.,\s\u00a0](?=\d{3})","");
 var fechados=await db.Database.SqlQueryRaw<string>("SELECT CONCAT(c.Id,'|',c.Numero,'|',CONVERT(bigint,s.Salario),'|',CONVERT(bigint,c.Salario),'|',CONVERT(char(10),s.Desde,23)) Value FROM dbo.NmContrato c CROSS APPLY(SELECT TOP(1) * FROM dbo.NmSalarioVigencia v WHERE v.ContratoId=c.Id AND v.Desde<=CONVERT(date,GETDATE()) ORDER BY v.Desde DESC)s WHERE c.Activo=1 AND s.Salario<>c.Salario AND (SELECT COUNT(*) FROM dbo.NmSalarioVigencia n WHERE n.ContratoId=c.Id)=1").ToListAsync();
 if(fechados.Count>0)
 {
  var errados=new ConcurrentBag<string>();var csv=(await admin.GetStringAsync("/Nomina/Reportes/Exportar?conjunto=contratos")).Split("\r\n");
  await Parallel.ForEachAsync(fechados,new ParallelOptions{MaxDegreeOfParallelism=4},async(d,_)=>{var p=d.Split('|');
   var lista=Cifras(await admin.GetStringAsync("/Nomina/Contratos?q="+Uri.EscapeDataString(p[1])));if(!lista.Contains($"$ {p[2]}</strong>")||!lista.Contains("Antes $ "+p[3]))errados.Add("lista "+p[1]);
   if(!Cifras(await admin.GetStringAsync("/Nomina/Contratos/Editar/"+p[0])).Contains("El salario vigente es $ "+p[2]))errados.Add("formulario "+p[1]);
   if(!csv.Any(l=>l.Contains($"\"{p[1]}\"")&&l.Contains($"\"{p[2]}.")&&l.EndsWith($"\"{p[4]}\";\"{p[3]}.0000\"")))errados.Add("reporte "+p[1]);});
  Check(errados.IsEmpty,$"Lista, formulario y reporte muestran el salario vigente de {fechados.Count} contratos"+(errados.IsEmpty?"":" · fallan "+string.Join(", ",errados.Take(6))));
  var sinFecha=await db.Database.SqlQueryRaw<int>("SELECT TOP(1) Id Value FROM dbo.NmContrato c WHERE NOT EXISTS(SELECT 1 FROM dbo.NmSalarioVigencia s WHERE s.ContratoId=c.Id)").ToListAsync();
  if(sinFecha.Count>0)Check(!(await admin.GetStringAsync("/Nomina/Contratos/Editar/"+sinFecha[0])).Contains("aviso-Salario"),"Sin salario fechado no aparece el aviso");
  Check(!(await admin.GetStringAsync("/Nomina/Contratos/Registrar")).Contains("aviso-Salario"),"Un contrato nuevo no muestra el aviso");
 }
 if(chrome!=null)
 {
  async Task<int> Navegador(string guion){var node=new ProcessStartInfo("node",$"{guion} {chrome} {url}"){WorkingDirectory=root,UseShellExecute=false};node.Environment["SIGAV_COOKIES"]=sesion;using var p=Process.Start(node)!;await p.WaitForExitAsync();return p.ExitCode;}
  var codigos=await Task.WhenAll(Navegador("Tests/FichaRapida/Interfaz.cjs"),Navegador("Tests/Navegacion/MenuBrowser.cjs"));Check(codigos[0]==0,"Los resúmenes flotantes funcionan en el navegador");Check(codigos[1]==0,"El menú y la barra superior funcionan en el navegador");
 }
}
finally
{
 if(temporal>0){await db.Database.ExecuteSqlAsync($"DELETE dbo.NavNotificacionesLeidas WHERE UsuarioId={temporal}");await db.Usuarios.Where(x=>x.idCliente==temporal).ExecuteDeleteAsync();Console.WriteLine("Cuenta temporal eliminada.");}
 await app.StopAsync();
}
Console.WriteLine($"RESULTADO: {correctas} correctas, {fallas} fallas.");Environment.ExitCode=fallas==0?0:1;
