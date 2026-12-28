using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Text.Json;
using System.IO.Compression;
using System.Xml.Linq;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Sigav.Data;
using Sigav.Models;
using Sigav.Models.Navegacion;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Services.ActivoFijo;
public partial class EscenarioAf:IAsyncDisposable
{
 public string Conexion=>App.Services.GetRequiredService<IConfiguration>().GetConnectionString("SigavSeguridadContext")!;public WebApplication App=null!;private SigavSeguridadContext Db=null!;private string Root="",Tag=Guid.NewGuid().ToString("N")[..8];public string Usuario=>"afTest_"+Tag;
 private string Prefix=>"AFTEST_"+Tag;private string RutaPrivada="";private int Usr,UsrB,Categoria,U1,U2,E1,E2,Orden,Caso,Licencia,Inventario,Baja;
 private HttpClient A=Cliente(),B=Cliente();private static HttpClient Cliente()=>new(new HttpClientHandler{AllowAutoRedirect=false,CookieContainer=new CookieContainer()}){BaseAddress=new Uri("http://127.0.0.1:"+(Environment.GetEnvironmentVariable("AF_TEST_PORT")??"5198"))};
 public static async Task<EscenarioAf> Crear(string[] args)
 {
  var p=new EscenarioAf{Root=Path.GetFullPath(args.FirstOrDefault(a=>!a.StartsWith("--"))??".")};
  var limpieza=args.FirstOrDefault(a=>a.StartsWith("--limpiar="));if(limpieza!=null){var tag=limpieza[10..];if(!Regex.IsMatch(tag,"^[a-f0-9]{8}$"))throw new ArgumentException("Identificador de prueba inválido.");p.Tag=tag;}
  p.RutaPrivada=Path.Combine(p.Root,"artifacts","activo-fijo",p.Tag);
  var cfg=new ConfigurationBuilder().SetBasePath(p.Root).AddJsonFile("appsettings.json").AddJsonFile("appsettings.Development.json",true).AddEnvironmentVariables().Build();
  p.Db=new(new DbContextOptionsBuilder<SigavSeguridadContext>().UseSqlServer(cfg.GetConnectionString("SigavSeguridadContext")).Options);
  if(limpieza!=null){p.Usr=await p.Db.Usuarios.Where(u=>u.usuario==p.Usuario).Select(u=>u.idCliente).SingleOrDefaultAsync();p.UsrB=await p.Db.Usuarios.Where(u=>u.usuario==p.Usuario+"B").Select(u=>u.idCliente).SingleOrDefaultAsync();}
  var builder=WebApplication.CreateBuilder(new WebApplicationOptions{ContentRootPath=p.Root,ApplicationName=typeof(Sigav.Controllers.CuentaController).Assembly.GetName().Name,EnvironmentName="Development"});builder.Logging.ClearProviders();builder.WebHost.UseUrls("http://127.0.0.1:"+(Environment.GetEnvironmentVariable("AF_TEST_PORT")??"5198"));builder.Configuration["ConnectionStrings:SigavSeguridadContext"]=cfg.GetConnectionString("SigavSeguridadContext");builder.Configuration["ActivoFijo:RutaDocumentos"]=p.RutaPrivada;builder.Configuration["Impresion:DesactivarSandbox"]="true";
  builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();builder.Services.AddSeguridadSigav(builder.Configuration);p.App=builder.Build();if(args.Contains("--servir"))p.App.MapPost("/__pruebas/fin/"+p.Tag,()=>{p.App.Lifetime.StopApplication();return Microsoft.AspNetCore.Http.Results.Ok();});p.App.UseDeveloperExceptionPage();p.App.UseStaticFiles();p.App.UseRouting();p.App.UseAuthentication();p.App.UseAuthorization();p.App.MapRutasSigav();await p.App.StartAsync();return p;
 }
 private static void Check(bool ok,string msg){if(!ok)throw new Exception(msg);Console.WriteLine("OK: "+msg);}
 private static string Input(string html,string name)=>WebUtility.HtmlDecode(Regex.Match(html,"name=\""+name+"\"[^>]*value=\"([^\"]*)\"").Groups[1].Value);
 private async Task<HttpResponseMessage> Post(string path,Dictionary<string,string> datos,HttpClient? cliente=null,string origen="/ActivoFijo/Sistemas")
 {
  cliente??=A;var html=await cliente.GetStringAsync(origen);datos["__RequestVerificationToken"]=Input(html,"__RequestVerificationToken");return await cliente.PostAsync(path,new FormUrlEncodedContent(datos));
 }
 private async Task<string> Get(string path){var r=await A.GetAsync(path);var html=await r.Content.ReadAsStringAsync();if(!r.IsSuccessStatusCode)throw new Exception(path+": "+r.StatusCode+" "+html[..Math.Min(1800,html.Length)]);return WebUtility.HtmlDecode(html);}
 private static async Task Redirect(HttpResponseMessage r,string label){if(r.StatusCode!=HttpStatusCode.Redirect)throw new Exception(label+" HTTP "+r.StatusCode+" "+WebUtility.HtmlDecode(await r.Content.ReadAsStringAsync())[..Math.Min(1800,(await r.Content.ReadAsStringAsync()).Length)]);Check(true,label);}
 private async Task<AfEquipo> Eq(int id){Db.ChangeTracker.Clear();return await Db.AfEquipos.AsNoTracking().SingleAsync(e=>e.Id==id);}
 private static string V(byte[] x)=>Convert.ToBase64String(x);
 // Guarda la ficha completa tal como la envía el formulario, cambiando solo el responsable.
 private async Task<HttpResponseMessage> CambiarResponsable(int id,int? persona=null,string? grupo=null,HttpClient? cliente=null,string controlador="Equipos",string origen="/ActivoFijo/Sistemas")
 {
  var ficha=ActivoFijoService.Entrada(await Eq(id));ficha.ResponsableId=persona;ficha.ResponsableGenerico=grupo;ficha.CambiaResponsable=true;
  var datos=new Dictionary<string,string>();foreach(var p in typeof(EquipoEntrada).GetProperties()){var v=p.GetValue(ficha);if(v!=null)datos[p.Name]=v is DateOnly f?f.ToString("yyyy-MM-dd"):Convert.ToString(v,System.Globalization.CultureInfo.InvariantCulture)!;}
  return await Post($"/ActivoFijo/{controlador}/Editar/{id}",datos,cliente,origen);
 }
 private Dictionary<string,string> Equipo(string nombre,string serie)=>new(){["Nombre"]=nombre,["CategoriaId"]=Categoria.ToString(),["Marca"]="Marca prueba",["Modelo"]="Modelo prueba",["Serie"]=serie,["UbicacionId"]=U1.ToString(),["VidaUtilMeses"]="36",["Costo"]="1200000",["ValorResidual"]="120000",["Condicion"]="Bueno",["Criticidad"]="Alta",["Propiedad"]="Propio",["RamGb"]="16",["AlmacenamientoGb"]="512",["Ip"]="192.0.2.25",["Mac"]="AA:BB:CC:DD:EE:01",["PuestaServicio"]=ActivoFijoService.Hoy.AddMonths(-3).ToString("yyyy-MM-dd")};
 // En Sistemas la orden exige responsable interno o proveedor externo activo.
 private async Task<string> ProveedorPrueba(string nombre)
 {
  var completo=Prefix+" "+nombre;var id=await Db.AfProveedores.Where(p=>p.Nombre==completo).Select(p=>p.Id).SingleOrDefaultAsync();
  if(id==0){var p=new AfProveedor{Nombre=completo,Activo=true};Db.AfProveedores.Add(p);await Db.SaveChangesAsync();id=p.Id;}return id.ToString();
 }
 private async Task Preparar()
 {
  var tipo=await Db.TiposIdentificacion.FirstAsync(t=>t.estado);var rol=await Db.Roles.SingleAsync(r=>r.nombre=="Sistemas");var rolB=new Rol{nombre=Prefix,estado=true};Db.Roles.Add(rolB);await Db.SaveChangesAsync();
  var a=new Usuario{usuario=Usuario,nombre=Prefix,idRol=rol.idRol,idTipoIdentificacion=tipo.idTipoIdentificacion,numeroIdentificacion=Prefix+"A",pass=BCrypt.Net.BCrypt.HashPassword("123"),estado=true,fechaRegistro=DateTimeOffset.UtcNow};var b=new Usuario{usuario=Usuario+"B",nombre=Prefix+"B",idRol=rolB.idRol,idTipoIdentificacion=tipo.idTipoIdentificacion,numeroIdentificacion=Prefix+"B",pass=BCrypt.Net.BCrypt.HashPassword("123"),estado=true,fechaRegistro=DateTimeOffset.UtcNow};Db.AddRange(a,b);await Db.SaveChangesAsync();Usr=a.idCliente;UsrB=b.idCliente;
  var dependencia=await Db.Dependencias.FirstAsync(d=>d.Activa&&d.Sede.Activa);var c=new AfCategoria{Nombre=Prefix};var u1=new AfUbicacion{Nombre=Prefix+"U1",DependenciaId=dependencia.Id};var u2=new AfUbicacion{Nombre=Prefix+"U2",DependenciaId=dependencia.Id};Db.AddRange(c,u1,u2);await Db.SaveChangesAsync();Categoria=c.Id;U1=u1.Id;U2=u2.Id;
  await Redirect(await Post("/Cuenta/Login",new(){["usuario"]=Usuario,["pass"]="123"},A,"/Cuenta/Login"),"Inicio de sesión Sistemas");await Redirect(await Post("/Cuenta/Login",new(){["usuario"]=Usuario+"B",["pass"]="123"},B,"/Cuenta/Login"),"Inicio de sesión sin permisos AF");
 }
 public async Task Ejecutar()
 {
  await Preparar();await Pantallas();await Equipos();await Mantenimientos();await Incidencias();await Software();await Conteos();await Adjuntos();await Importaciones();await Retiro();await Reportes();
 }
 private async Task Pantallas()
 {
  foreach(var path in new[]{"Sistemas","Divisiones/Mantenimiento","Divisiones/Biomedica","Equipos","Equipos/Registrar","Movimientos","Mantenimientos","Mantenimientos/Registrar","Incidencias","Incidencias/Registrar","Licencias","Licencias/Registrar","Inventarios","Documentos","Bajas","Bajas/Registrar","Catalogos","Reportes","Etiquetas","Importaciones"})
  {
   if(path.StartsWith("Divisiones"))continue; // Sistemas no administra las otras dos áreas.
   var html=await Get("/ActivoFijo/"+path);Check(html.Contains("<h1>"),"Pantalla funcional: "+path);
  }
  foreach(var path in new[]{"/ActivoFijo/Equipos","/ActivoFijo/EquiposBusqueda/Buscar?modulo=af.sistemas.inventario&q=equipo","/ActivoFijo/EquiposBusqueda/Buscar?modulo=th.empleados&q=equipo"}){var r=await B.GetAsync(path);Check(r.StatusCode==HttpStatusCode.Forbidden||r.StatusCode==HttpStatusCode.Redirect&&r.Headers.Location!.ToString().Contains("AccesoDenegado"),"Acceso denegado sin permiso: "+path);}
  var antiforgery=await A.PostAsync("/ActivoFijo/Equipos/Registrar",new FormUrlEncodedContent(Equipo(Prefix,"S"+Tag)));Check(antiforgery.StatusCode==HttpStatusCode.BadRequest,"Protección antifalsificación en escrituras");
 }
 private async Task Equipos()
 {
  await Redirect(await Post("/ActivoFijo/Equipos/Registrar",Equipo(Prefix+"A","S"+Tag+"A")),"Alta de equipo A");E1=await Db.AfEquipos.Where(e=>e.Nombre==Prefix+"A").Select(e=>e.Id).SingleAsync();
  await Redirect(await Post("/ActivoFijo/Equipos/Registrar",Equipo(Prefix+"B","S"+Tag+"B")),"Alta de equipo B");E2=await Db.AfEquipos.Where(e=>e.Nombre==Prefix+"B").Select(e=>e.Id).SingleAsync();var e=await Eq(E1);Check(e.Codigo.StartsWith("SIS-")&&e.Codigo.Length==16,"Código de activo automático");Check(await Db.AfMovimientos.AnyAsync(m=>m.EquipoId==E1&&m.Tipo==TipoMovimientoAf.Alta&&m.UsuarioId==Usr),"Alta con actor e historial");
  var duplicado=await Post("/ActivoFijo/Equipos/Registrar",Equipo(Prefix+"duplicado","S"+Tag+"A"));Check(duplicado.StatusCode==HttpStatusCode.OK&&!await Db.AfEquipos.AnyAsync(e=>e.Nombre==Prefix+"duplicado"),"Serie duplicada rechazada");
  var invalido=Equipo(Prefix+"IP","S"+Tag+"IP");invalido["Ip"]="999.2.3.4";Check((await Post("/ActivoFijo/Equipos/Registrar",invalido)).StatusCode==HttpStatusCode.OK&&!await Db.AfEquipos.AnyAsync(e=>e.Nombre==Prefix+"IP"),"IP inválida rechazada");
  var form=Equipo(Prefix+"A editado",e.Serie!);form["Id"]=E1.ToString();form["Version"]=V(e.Version);form["UbicacionId"]=U2.ToString();await Redirect(await Post("/ActivoFijo/Equipos/Editar",form),"Actualización de ficha");Check((await Eq(E1)).UbicacionId==U1,"Editar ficha conserva custodia y ubicación");
  form["Nombre"]=Prefix+"VERSION_ERRONEA";Check((await Post("/ActivoFijo/Equipos/Editar",form)).StatusCode==HttpStatusCode.OK&&(await Eq(E1)).Nombre!=Prefix+"VERSION_ERRONEA","Concurrencia optimista impide sobrescrituras");
  e=await Eq(E1);await Redirect(await Post("/ActivoFijo/Movimientos/Registrar",new(){["EquipoId"]=E1.ToString(),["Version"]=V(e.Version),["Tipo"]="Traslado",["UbicacionId"]=U2.ToString(),["Motivo"]="Traslado de prueba"}),"Traslado autorizado");Check((await Eq(E1)).UbicacionId==U2,"Ubicación actualizada por movimiento");
  Check((await Get("/ActivoFijo/Equipos/Detalle/"+E1)).Contains("Ficha técnica"),"Hoja de vida consolidada");Check((await Get("/ActivoFijo/Equipos/Hoja/"+E1)).Contains("Traslado de prueba"),"Hoja impresa contiene historial");
  var empleado=await Db.ThEmpleados.AsNoTracking().Where(e=>e.Activo).Select(e=>(int?)e.Id).FirstOrDefaultAsync();
  if(empleado.HasValue){e=await Eq(E1);await CambiarResponsable(E1,empleado);e=await Eq(E1);Check(e.Estado==EstadoEquipo.Asignado&&e.ResponsableId==empleado,"Asignación a colaborador activo");await CambiarResponsable(E1);Check((await Eq(E1)).ResponsableId==null,"Devolución libera custodia");}
  Check((await Get("/ActivoFijo/Catalogos/Editar?tipo=Categoria&id="+Categoria)).Contains("Editar Categoria"),"Edición de catálogos disponible");var cat=await Db.AfCategorias.AsNoTracking().SingleAsync(c=>c.Id==Categoria);await Redirect(await Post("/ActivoFijo/Catalogos/Editar",new(){["Id"]=Categoria.ToString(),["Tipo"]="Categoria",["Version"]=V(cat.Version),["Nombre"]=Prefix+" corregida"}),"Corrección de categoría");
  var json=await Get("/ActivoFijo/EquiposBusqueda/Buscar?modulo=af.sistemas.inventario&q="+Tag);using var doc=JsonDocument.Parse(json);Check(doc.RootElement.GetProperty("total").GetInt32()==2&&doc.RootElement.GetProperty("filas").GetArrayLength()<=20,"Buscador modal filtrado y paginado");
 }
}
