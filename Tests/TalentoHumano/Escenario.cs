using System.IO.Compression;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Services.TalentoHumano;
public partial class EscenarioTh:IAsyncDisposable
{
 public WebApplication App=null!;private SigavSeguridadContext Db=null!;
 private string Root="",Tag=Guid.NewGuid().ToString("N")[..8],PrivateRoot="";
 public string Conexion=>App.Services.GetRequiredService<IConfiguration>().GetConnectionString("SigavSeguridadContext")!;public ParametroEliminacion Permiso=null!;
 private HttpClient Admin=Cliente(),A=Cliente(),B=Cliente();private Institucion Original=null!;
 private string Prefix=>"TH_"+Tag;private string UserA=>"thA_"+Tag;private string UserB=>"thB_"+Tag;private string DocA=>"T"+Tag+"A";private string DocB=>"T"+Tag+"B";
 private DateOnly Hoy=RelojTh.Hoy;private string? TestLogo;private byte[]? VersionInstitucion;
 private int CargoId,SedeId,DependenciaId,EmpA,EmpB,UsrA,UsrB,EvaluacionId,DesempenoId,RutaId,EleccionId,VacanteId,CandidatoId;
 private static readonly byte[] Pdf=Encoding.ASCII.GetBytes("%PDF-1.4\n1 0 obj<< /Type /Catalog >>endobj\ntrailer<< /Root 1 0 R >>\n%%EOF");
 private static readonly byte[] Png=Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+jqQAAAABJRU5ErkJggg==");
 private Dictionary<string,string> Identity=new();private readonly List<Guid> Importaciones=[];
 private static HttpClient Cliente()=>new(new HttpClientHandler{AllowAutoRedirect=false,CookieContainer=new CookieContainer()}){BaseAddress=new Uri("http://127.0.0.1:5196")};
 public static async Task<EscenarioTh> Crear(string[] args)
 {
  var p=new EscenarioTh{Root=Path.GetFullPath(args.FirstOrDefault(a=>!a.StartsWith("--"))??".")};p.PrivateRoot=Path.GetFullPath(Path.Combine(Path.GetTempPath(),"SigavThTests-"+p.Tag));
  var cfg=new ConfigurationBuilder().SetBasePath(p.Root).AddJsonFile("appsettings.json").AddJsonFile("appsettings.Development.json",true).AddEnvironmentVariables().Build();
  p.Db=new SigavSeguridadContext(new DbContextOptionsBuilder<SigavSeguridadContext>().UseSqlServer(cfg.GetConnectionString("SigavSeguridadContext")).Options);p.Original=await p.Db.Instituciones.AsNoTracking().OrderBy(i=>i.Id).FirstAsync();
  var builder=WebApplication.CreateBuilder(new WebApplicationOptions{ContentRootPath=p.Root,ApplicationName=typeof(Sigav.Controllers.CuentaController).Assembly.GetName().Name,EnvironmentName="Development"});builder.Logging.ClearProviders();builder.WebHost.UseUrls("http://127.0.0.1:5196");builder.Configuration["ConnectionStrings:SigavSeguridadContext"]=cfg.GetConnectionString("SigavSeguridadContext");builder.Configuration["TalentoHumano:RutaDocumentos"]=p.PrivateRoot;
  builder.Configuration["Impresion:DesactivarSandbox"]="true";builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();builder.Services.AddSeguridadSigav(builder.Configuration);p.App=builder.Build();if(args.Contains("--servir")){p.App.MapPost("/__pruebas/fin/"+p.Tag,()=>{p.App.Lifetime.StopApplication();return Microsoft.AspNetCore.Http.Results.Ok();});Console.WriteLine("Cierre del host TH: /__pruebas/fin/"+p.Tag);}p.App.UseDeveloperExceptionPage();p.App.UseStaticFiles();p.App.UseRouting();p.App.UseAuthentication();p.App.UseAuthorization();p.App.MapRutasSigav();await p.App.StartAsync();return p;
 }
 private static void Check(bool ok,string msg){if(!ok)throw new Exception(msg);Console.WriteLine("OK: "+msg);}
 private static string Input(string html,string name)=>WebUtility.HtmlDecode(Regex.Match(html,"name=\""+name+"\"[^>]*value=\"([^\"]*)\"").Groups[1].Value);
 private static async Task<string> Html(HttpResponseMessage r)=>WebUtility.HtmlDecode(await r.Content.ReadAsStringAsync());
 private static async Task<HttpResponseMessage> Post(HttpClient client,string path,Dictionary<string,string> fields,string source="/")
 {
  var page=await PaginaToken(client,source);fields["__RequestVerificationToken"]=Input(await page.Content.ReadAsStringAsync(),"__RequestVerificationToken");return await client.PostAsync(path,new FormUrlEncodedContent(fields));
 }
 private static async Task<HttpResponseMessage> Upload(HttpClient client,string path,Dictionary<string,string> fields,byte[] bytes,string filename,string field="Archivo")
 {
  using var form=new MultipartFormDataContent();var html=await (await PaginaToken(client,"/")).Content.ReadAsStringAsync();form.Add(new StringContent(Input(html,"__RequestVerificationToken")),"__RequestVerificationToken");foreach(var x in fields)form.Add(new StringContent(x.Value),x.Key);form.Add(new ByteArrayContent(bytes),field,filename);return await client.PostAsync(path,form);
 }
 private static async Task<HttpResponseMessage> PaginaToken(HttpClient client,string source){var page=await client.GetAsync(source);for(var n=0;n<5&&page.StatusCode==HttpStatusCode.Redirect&&page.Headers.Location?.ToString() is{ } destino&&destino.StartsWith("/");n++)page=await client.GetAsync(page.Headers.Location);if(page.StatusCode!=HttpStatusCode.OK)throw new Exception("No se puede obtener token: "+source+" "+page.StatusCode);return page;}
 private static async Task Redirigir(HttpResponseMessage r,string msg)
 {
  if(r.StatusCode!=HttpStatusCode.Redirect){var html=await Html(r);var summary=Regex.Match(html,@"<(?:div|ul)[^>]*(?:validation-summary-errors|alert-danger)[^>]*>([\s\S]*?)</(?:div|ul)>").Value;Console.WriteLine("ERROR HTTP "+(int)r.StatusCode+": "+Regex.Replace(summary,"<[^>]+>"," "));if(r.StatusCode==HttpStatusCode.InternalServerError)Console.WriteLine(html[..Math.Min(1500,html.Length)]);}
  Check(r.StatusCode==HttpStatusCode.Redirect,msg);
 }
 private static Task<HttpResponseMessage> Login(HttpClient c,string user)=>Post(c,"/Cuenta/Login",new(){["usuario"]=user,["pass"]=user=="admin"?Environment.GetEnvironmentVariable("SIGAV_CLAVE_ADMIN")??"123":"123"},"/Cuenta/Login");
 private static bool Denied(HttpResponseMessage r)=>r.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.NotFound||r.StatusCode==HttpStatusCode.Redirect&&r.Headers.Location!.ToString().Contains("AccesoDenegado");
 private static string Date(DateOnly date)=>date.ToString("yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture);
 private static string Moment(DateTime date)=>date.ToString("yyyy-MM-ddTHH:mm",System.Globalization.CultureInfo.InvariantCulture);
}
