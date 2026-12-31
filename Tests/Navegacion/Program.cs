using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Hosting;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services;
var root=Path.GetFullPath(args.Length>0?args[0]:".");
var config=new ConfigurationBuilder().SetBasePath(root).AddJsonFile("appsettings.json").AddJsonFile("appsettings.Development.json",true).AddEnvironmentVariables().Build();
var builder=WebApplication.CreateBuilder(new WebApplicationOptions{ContentRootPath=root,ApplicationName=typeof(Sigav.Controllers.CuentaController).Assembly.GetName().Name,EnvironmentName="Development"});
builder.Logging.ClearProviders();builder.WebHost.UseUrls("http://127.0.0.1:5195");
builder.Configuration["ConnectionStrings:SigavSeguridadContext"]=config.GetConnectionString("SigavSeguridadContext");
builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
builder.Services.AddSeguridadSigav(builder.Configuration);
builder.Services.AddControllersWithViews().AddApplicationPart(typeof(EndpointPruebaController).Assembly);
await using var app=builder.Build();app.UseDeveloperExceptionPage();app.UseStaticFiles();app.UseRouting();app.UseAuthentication();app.UseAuthorization();app.MapRutasSigav();
await app.StartAsync();
if(args.Contains("--servir")){Console.WriteLine("Host de pruebas visuales: http://127.0.0.1:5195");await app.WaitForShutdownAsync();return;}
HttpClient Client()=>new(new HttpClientHandler{AllowAutoRedirect=false,CookieContainer=new CookieContainer()}){BaseAddress=new Uri("http://127.0.0.1:5195")};
void Check(bool ok,string msg){if(!ok)throw new Exception(msg);Console.WriteLine("OK: "+msg);}
string Input(string html,string name)=>WebUtility.HtmlDecode(Regex.Match(html,"name=\""+name+"\"[^>]*value=\"([^\"]*)\"").Groups[1].Value);
async Task<string> Html(HttpResponseMessage r)=>WebUtility.HtmlDecode(await r.Content.ReadAsStringAsync());
async Task<HttpResponseMessage> Post(HttpClient client,string path,Dictionary<string,string> fields,string? source=null)
{
    var html=await client.GetStringAsync(source??path);
    fields["__RequestVerificationToken"]=Input(html,"__RequestVerificationToken");
    return await client.PostAsync(path,new FormUrlEncodedContent(fields));
}
Task<HttpResponseMessage> Login(HttpClient c,string u,string p)=>Post(c,"/Cuenta/Login",new(){["usuario"]=u,["pass"]=p});
await using var db=new SigavSeguridadContext(new DbContextOptionsBuilder<SigavSeguridadContext>().UseSqlServer(config.GetConnectionString("SigavSeguridadContext")).Options);
var tag=Guid.NewGuid().ToString("N")[..8];var roleName="Nav_"+tag;var userName="nav_"+tag;var groupCode="test.root."+tag;var name="Prueba "+tag;
int roleId=0,userId=0,groupId=0,fixtureId=0,grandchildId=0,calRegistroId=0;
var states=Enum.GetNames<AccionPermiso>();
using var admin=Client();using var normal=Client();
async Task<HttpResponseMessage> Grant(int rolId,int moduloId,params string[] allowed)
{
    var path=$"/Configuracion/Permisos/Editar?rolId={rolId}&moduloId={moduloId}";
    var html=await admin.GetStringAsync(path);
    var fields=new Dictionary<string,string>{["RolId"]=rolId.ToString(),["ModuloId"]=moduloId.ToString(),["Version"]=Input(html,"Version")};
    foreach(var s in states)fields[s]=allowed.Contains(s).ToString();
    return await Post(admin,path,fields);
}
async Task<HttpResponseMessage> ModuleEdit(int id,Action<Dictionary<string,string>> change,string? version=null)
{
    var m=await db.Modulos.AsNoTracking().SingleAsync(m=>m.Id==id);
    var f=new Dictionary<string,string>{["Id"]=id.ToString(),["Codigo"]=m.Codigo,["Nombre"]=m.Nombre,["Icono"]=m.Icono,
        ["PadreId"]=m.PadreId?.ToString()??"",["Orden"]=m.Orden.ToString(),["Activo"]=m.Activo.ToString(),["Visible"]=m.Visible.ToString(),["Implementado"]=m.Implementado.ToString(),
        ["Area"]=m.Area??"",["Controlador"]=m.Controlador??"",["Accion"]=m.Accion??"",["Version"]=version??Convert.ToBase64String(m.Version)};
    change(f);return await Post(admin,"/Configuracion/Modulos/Editar/"+id,f);
}
bool Denied(HttpResponseMessage r)=>r.StatusCode==HttpStatusCode.Forbidden||(r.StatusCode==HttpStatusCode.Redirect&&r.Headers.Location!.ToString().Contains("AccesoDenegado"));
async Task<Dictionary<string,string>> Accesos(int rolId,params int[] habilitados)
{
    var modulos=await db.Modulos.AsNoTracking().OrderBy(m=>m.Id).ToListAsync();
    var permisos=await db.Permisos.AsNoTracking().Where(p=>p.RolId==rolId).ToDictionaryAsync(p=>p.ModuloId);
    var fields=new Dictionary<string,string>{["RolId"]=rolId.ToString()};
    for(var i=0;i<modulos.Count;i++)
    {
        var m=modulos[i];permisos.TryGetValue(m.Id,out var p);
        fields[$"Modulos[{i}].ModuloId"]=m.Id.ToString();
        fields[$"Modulos[{i}].Version"]=p==null?"":Convert.ToBase64String(p.Version);
        fields[$"Modulos[{i}].Habilitado"]=habilitados.Contains(m.Id).ToString();
    }
    return fields;
}
try
{
    Check(!await db.Modulos.AnyAsync(m=>m.Codigo=="test.fixture"),"Sin residuos de una prueba anterior");
    Check((await Login(admin,"admin","123")).StatusCode==HttpStatusCode.Redirect,"Admin autenticado");
    foreach(var path in new[]{"/Home/Panel","/Configuracion/Usuarios","/Configuracion/Roles","/Configuracion/TiposIdentificacion","/Configuracion/Modulos","/Configuracion/Submodulos","/Configuracion/Permisos","/Configuracion/Institucion","/Configuracion/Auditoria","/TalentoHumano/Panel","/Calidad/Panel","/ActivoFijo/Sistemas","/Cuenta/Perfil","/Cuenta/CambiarClave"})
    {
        var r=await admin.GetAsync(path);Check(r.StatusCode==HttpStatusCode.OK,"Vista operativa: "+path);
    }
    foreach(var asset in new[]{"/css/site.css","/js/site.js","/icons/lucide.svg","/lib/bootstrap/dist/js/bootstrap.bundle.min.js"})Check((await admin.GetAsync(asset)).StatusCode==HttpStatusCode.OK,"Recurso local disponible: "+asset);
    var initial=await admin.GetStringAsync("/Home/Panel");Check(initial.Contains("sidebar")&&initial.Contains("moduleSearch")&&initial.Contains("module-switch")&&initial.Contains("sidebarPanel")&&initial.Contains("themeToggle"),"Menú institucional y selector de módulos renderizados");
    var r1=await Post(admin,"/Configuracion/Roles/Registrar",new(){["nombre"]=roleName,["estado"]="true"});Check(r1.StatusCode==HttpStatusCode.Redirect,"Rol temporal creado");
    roleId=await db.Roles.Where(r=>r.nombre==roleName).Select(r=>r.idRol).SingleAsync();
    var tipo=await db.TiposIdentificacion.Where(t=>t.codigo=="CC").Select(t=>t.idTipoIdentificacion).SingleAsync();
    r1=await Post(admin,"/Configuracion/Usuarios/Registrar",new(){["usuario"]=userName,["nombre"]="Prueba navegación",["numeroIdentificacion"]="NAV"+tag,["idTipoIdentificacion"]=tipo.ToString(),["idRol"]=roleId.ToString(),["pass"]="Prueba123!",["estado"]="true"});
    Check(r1.StatusCode==HttpStatusCode.Redirect,"Usuario temporal creado");userId=await db.Usuarios.Where(u=>u.usuario==userName).Select(u=>u.idCliente).SingleAsync();
    var homeId=await db.Modulos.Where(m=>m.Codigo=="inicio.panel").Select(m=>m.Id).SingleAsync();Check((await Grant(roleId,homeId,"Consultar")).StatusCode==HttpStatusCode.Redirect,"Permiso inicial asignado por interfaz");
    await Login(normal,userName,"Prueba123!");
    Check(!(await normal.GetStringAsync("/Home/Panel")).Contains("data-code=\"cfg.usuarios\""),"Menú excluye módulos no autorizados");
    r1=await Post(admin,"/Configuracion/Modulos/Registrar",new(){["Codigo"]=groupCode,["Nombre"]=name,["Icono"]="folder",["Orden"]="80",["Activo"]="true",["Visible"]="true",["Implementado"]="true"});
    Check(r1.StatusCode==HttpStatusCode.Redirect,"Módulo dinámico creado");groupId=await db.Modulos.Where(m=>m.Codigo==groupCode).Select(m=>m.Id).SingleAsync();
    r1=await Post(admin,"/Configuracion/Submodulos/Registrar",new(){["Codigo"]="test.fixture",["Nombre"]="Función dinámica "+tag,["Icono"]="folder",["PadreId"]=groupId.ToString(),["Orden"]="0",["Activo"]="true",["Visible"]="true",["Implementado"]="true",["Area"]="Pruebas",["Controlador"]="EndpointPrueba",["Accion"]="Index"});
    Check(r1.StatusCode==HttpStatusCode.Redirect,"Submódulo vinculado a ruta existente");fixtureId=await db.Modulos.Where(m=>m.Codigo=="test.fixture").Select(m=>m.Id).SingleAsync();
    Check(Denied(await normal.GetAsync("/Pruebas/EndpointPrueba")),"URL bloqueada sin permiso");
    Check((await Grant(roleId,fixtureId,"Consultar")).StatusCode==HttpStatusCode.Redirect,"Permiso Consultar asignado");
    Check((await normal.GetAsync("/Pruebas/EndpointPrueba")).StatusCode==HttpStatusCode.OK,"Consultar autoriza el endpoint");
    Check((await normal.GetStringAsync("/Home/Panel")).Contains("data-module=\""+groupCode+"\""),"Barra principal incorpora un módulo nuevo sin cambiar vistas");
    Check((await normal.GetStringAsync("/Home/Panel")).Contains("data-code=\"test.fixture\""),"Menú incorpora submódulo desde SQL sin cambiar HTML");
    r1=await Post(admin,"/Configuracion/Submodulos/Registrar",new(){["Codigo"]="test.nivel3."+tag,["Nombre"]="Tercer nivel",["Icono"]="folder",["PadreId"]=fixtureId.ToString(),["Orden"]="0",["Activo"]="true",["Visible"]="true",["Implementado"]="false"});
    Check(r1.StatusCode==HttpStatusCode.Redirect,"Submenú de tercer nivel creado");
    grandchildId=await db.Modulos.Where(m=>m.Codigo=="test.nivel3."+tag).Select(m=>m.Id).SingleAsync();
    await Grant(roleId,grandchildId,"Consultar");
    await Post(normal,"/Preferencias/Modulo",new(){["codigo"]=groupCode},"/Cuenta/Perfil");
    var nested=await normal.GetStringAsync("/Cuenta/Perfil");Check(nested.Contains("data-code=\"test.nivel3."+tag+"\"")&&nested.Contains("test.fixture.resumen"),"Jerarquía multinivel conserva enlace del módulo padre");
    foreach(var action in states.Where(s=>s!="Consultar"))
    {
        Check(Denied(await Post(normal,"/Pruebas/EndpointPrueba/"+action,new(),"/Cuenta/Perfil")),action+" bloqueado sin permiso específico");
        Check((await Grant(roleId,fixtureId,"Consultar",action)).StatusCode==HttpStatusCode.Redirect,"Asignación de "+action);
        Check((await Post(normal,"/Pruebas/EndpointPrueba/"+action,new(),"/Cuenta/Perfil")).StatusCode==HttpStatusCode.OK,action+" permitido por servidor");
        await Grant(roleId,fixtureId,"Consultar");
    }
    Check(Denied(await Post(normal,"/Pruebas/EndpointPrueba/SinDeclarar",new(),"/Cuenta/Perfil")),"Comando nuevo sin declaración de acción denegado");
    r1=await ModuleEdit(groupId,f=>f["PadreId"]=fixtureId.ToString());Check((await Html(r1)).Contains("jerarquía no puede contener ciclos"),"Ciclo jerárquico rechazado");
    var stale=Convert.ToBase64String((await db.Modulos.AsNoTracking().SingleAsync(m=>m.Id==groupId)).Version);
    Check((await ModuleEdit(groupId,f=>f["Nombre"]="Nombre actualizado "+tag)).StatusCode==HttpStatusCode.Redirect,"Edición de módulo con auditoría");
    r1=await ModuleEdit(groupId,f=>f["Nombre"]="Conflicto",stale);Check((await Html(r1)).Contains("Otro usuario modificó"),"Concurrencia impide sobrescribir edición reciente");
    Check((await ModuleEdit(groupId,f=>f["Activo"]="false")).StatusCode==HttpStatusCode.Redirect,"Desactivación de módulo padre");
    Check(Denied(await normal.GetAsync("/Pruebas/EndpointPrueba"))&&!(await normal.GetStringAsync("/Home/Panel")).Contains("data-code=\"test.fixture\""),"Padre inactivo bloquea URL y menú de descendientes");
    await ModuleEdit(groupId,f=>f["Activo"]="true");
    await ModuleEdit(fixtureId,f=>f["Implementado"]="false");
    Check(Denied(await normal.GetAsync("/Pruebas/EndpointPrueba")),"Pendiente no accesible por URL");await ModuleEdit(fixtureId,f=>f["Implementado"]="true");
    Check((await Post(normal,"/Preferencias/Favorito",new(){["moduloId"]=fixtureId.ToString()},"/Cuenta/Perfil")).StatusCode==HttpStatusCode.Redirect&&await db.Favoritos.AnyAsync(f=>f.UsuarioId==userId&&f.ModuloId==fixtureId),"Favorito persistido por usuario");
    await Grant(roleId,fixtureId);
    Check(Denied(await normal.GetAsync("/Pruebas/EndpointPrueba"))&&!(await normal.GetStringAsync("/Home/Panel")).Contains("data-code=\"test.fixture.resumen\""),"Revocar permiso aplica sin cerrar sesión y retira enlace de padre con hijos autorizados");
    var userModule=await db.Modulos.Where(m=>m.Codigo=="cfg.usuarios").Select(m=>m.Id).SingleAsync();await Grant(roleId,userModule,"Consultar");
    var usuarios=await normal.GetStringAsync("/Configuracion/Usuarios");Check(!usuarios.Contains("asp-action=\"Registrar\"")&&!usuarios.Contains(">Registrar usuario</a>"),"Consultar no presenta botón de creación");
    Check(Denied(await normal.GetAsync("/Configuracion/Usuarios/Registrar"))&&Denied(await Post(normal,"/Configuracion/Usuarios/Registrar",new(),"/Cuenta/Perfil")),"Crear protegido en GET y POST");
    using var second=Client();await Login(second,userName,"Prueba123!");
    r1=await Post(normal,"/Cuenta/CambiarClave",new(){["Actual"]="Prueba123!",["Nueva"]="NuevaPrueba123!",["Confirmacion"]="NuevaPrueba123!"});
    Check(r1.StatusCode==HttpStatusCode.Redirect,"Cambio de contraseña operativo");
    Check((await second.GetAsync("/")).Headers.Location!.ToString().Contains("/Cuenta/Login"),"Cambio de clave invalida otras sesiones");
    Check((await Login(normal,userName,"NuevaPrueba123!")).StatusCode==HttpStatusCode.Redirect,"Nueva contraseña permite iniciar sesión");
    Check(await db.Auditoria.AnyAsync(a=>a.Usuario=="admin"&&a.Entidad=="Modulo"&&a.Registro==groupCode)&&await db.Auditoria.AnyAsync(a=>a.Usuario=="admin"&&a.Entidad=="PermisoRol"&&a.Registro.StartsWith("rol:"+roleId+"/")),"Configuración y permisos conservan actor y auditoría");
    Check(!await db.Auditoria.AnyAsync(a=>(a.Antes!=null&&a.Antes.Contains("Prueba123!"))||(a.Despues!=null&&a.Despues.Contains("Prueba123!"))),"Auditoría no almacena contraseñas");
    var bulk=await Accesos(roleId,homeId,fixtureId);
    Check((await Post(admin,"/Configuracion/Permisos/GuardarAccesos",bulk,"/Configuracion/Permisos?rolId="+roleId)).StatusCode==HttpStatusCode.Redirect,"Módulos por rol guardados desde configuración");
    Check(await db.Permisos.AnyAsync(p=>p.RolId==roleId&&p.ModuloId==groupId&&p.Consultar)&&(await normal.GetAsync("/Pruebas/EndpointPrueba")).StatusCode==HttpStatusCode.OK,"Habilitar submódulo habilita su grupo y permite acceso");
    await Grant(roleId,fixtureId,"Consultar","Crear");
    var obsoleto=await Accesos(roleId,homeId,fixtureId);
    await Grant(roleId,fixtureId,"Consultar","Editar");
    await Post(admin,"/Configuracion/Permisos/GuardarAccesos",obsoleto,"/Configuracion/Permisos?rolId="+roleId);
    Check(await db.Permisos.AnyAsync(p=>p.RolId==roleId&&p.ModuloId==fixtureId&&p.Editar),"Guardado masivo rechaza versiones obsoletas sin sobrescribir acciones");
    await Post(admin,"/Configuracion/Permisos/GuardarAccesos",await Accesos(roleId,homeId),"/Configuracion/Permisos?rolId="+roleId);
    Check(Denied(await normal.GetAsync("/Pruebas/EndpointPrueba"))&&await db.Permisos.AnyAsync(p=>p.RolId==roleId&&p.ModuloId==fixtureId&&!p.Consultar&&!p.Editar),"Deshabilitar submódulo retira acceso y acciones por rol");
    Check(Denied(await Post(normal,"/Configuracion/Permisos/GuardarAccesos",await Accesos(roleId,fixtureId),"/Cuenta/Perfil")),"Usuario sin administración no puede cambiar accesos por rol");
    var ownRole=await db.Usuarios.Where(u=>u.usuario=="admin").Select(u=>u.idRol).SingleAsync();
    await Post(admin,"/Configuracion/Permisos/GuardarAccesos",await Accesos(ownRole),"/Configuracion/Permisos?rolId="+ownRole);
    Check((await admin.GetAsync("/Configuracion/Permisos")).StatusCode==HttpStatusCode.OK,"Guardado masivo protege el acceso administrativo del propio rol");
    var permModule=await db.Modulos.Where(m=>m.Codigo=="cfg.permisos").Select(m=>m.Id).SingleAsync();
    r1=await Grant(ownRole,permModule);Check((await Html(r1)).Contains("No puedes retirar a tu propio rol"),"Protección contra bloqueo de la administración de permisos");
    var riskModule=await db.Modulos.Where(m=>m.Codigo=="cal.riesgos").Select(m=>m.Id).SingleAsync();
    await Grant(roleId,riskModule,"Consultar");
    var temporal=new Sigav.Areas.Calidad.Models.CalRegistro{Tipo="riesgos",Codigo="NAV-"+tag,Titulo="Prueba de contador",Proceso="Pruebas",Responsable="Pruebas",Descripcion="Registro temporal",Estado="En revisión",Fecha=DateTime.Today.AddDays(-5),Vencimiento=DateTime.Today.AddDays(-1),DatosJson="{}"};
    db.CalRegistros.Add(temporal);await db.SaveChangesAsync();calRegistroId=temporal.Id;
    var limited=WebUtility.HtmlDecode(await normal.GetStringAsync("/Calidad/Riesgos"));
    Check(limited.Contains("data-code=\"cal.riesgos\"")&&!limited.Contains("data-code=\"cal.documentos\""),"Directorio y árbol excluyen funciones sin permiso");
    Check(Regex.IsMatch(limited,"data-code=\"cal.riesgos\"[\\s\\S]*?class=\"nav-count\""),"Contador basado en registros reales autorizados");
    Check(limited.Contains("aria-current=\"location\"")&&limited.Contains("aria-current=\"page\""),"Barra principal y función identifican selección actual");
    var tree=Regex.Match(limited,"id=\"institutionalMenu\"[\\s\\S]*?</nav>").Value;
    Check(!tree.Contains("cfg.")&&!tree.Contains("th.")&&!tree.Contains("inicio."),"Panel secundario contiene exclusivamente el módulo activo");
    var perfil=await normal.GetStringAsync("/Cuenta/Perfil");Check(perfil.Contains("data-module=\"cal\""),"Página de cuenta conserva módulo de trabajo por cookie");
    Check(Denied(await Post(normal,"/Preferencias/Modulo",new(){["codigo"]="cfg"},"/Cuenta/Perfil")),"Cambio de módulo valida acceso en servidor");
    Check(Denied(await Post(normal,"/Preferencias/Favorito",new(){["moduloId"]=userModule.ToString()},"/Cuenta/Perfil")),"Favoritos no permiten agregar rutas no autorizadas");
    var rutasAntes=await db.Modulos.OrderBy(m=>m.Id).Select(m=>new{m.Id,m.Area,m.Controlador,m.Accion}).ToListAsync();var permisosAntes=await db.Permisos.CountAsync();
    await InicializadorNavegacion.OrganizarAsync(db,root);await InicializadorNavegacion.OrganizarAsync(db,root);
    var rutasDespues=await db.Modulos.OrderBy(m=>m.Id).Select(m=>new{m.Id,m.Area,m.Controlador,m.Accion}).ToListAsync();
    Check(rutasAntes.SequenceEqual(rutasDespues)&&await db.Permisos.CountAsync()==permisosAntes,"Organización repetible conserva rutas y permisos");
}
finally
{
    await db.CalRegistros.Where(r=>r.Id==calRegistroId).ExecuteDeleteAsync();
    await db.Favoritos.Where(f=>f.UsuarioId==userId||f.ModuloId==fixtureId).ExecuteDeleteAsync();
    await db.Permisos.Where(p=>p.RolId==roleId||p.ModuloId==fixtureId||p.ModuloId==groupId||p.ModuloId==grandchildId).ExecuteDeleteAsync();
    await db.Usuarios.Where(u=>u.usuario==userName).ExecuteDeleteAsync();await db.Database.ExecuteSqlAsync($"DELETE dbo.TkPoliticaRol WHERE RolId IN(SELECT idRol FROM dbo.Roles WHERE nombre={roleName});DELETE dbo.TkRolArea WHERE RolId IN(SELECT idRol FROM dbo.Roles WHERE nombre={roleName});DELETE dbo.NavPermisos WHERE RolId IN(SELECT idRol FROM dbo.Roles WHERE nombre={roleName});");await db.Roles.Where(r=>r.nombre==roleName).ExecuteDeleteAsync();
    await db.Modulos.Where(m=>m.Id==grandchildId).ExecuteDeleteAsync();await db.Modulos.Where(m=>m.Id==fixtureId).ExecuteDeleteAsync();await db.Modulos.Where(m=>m.Id==groupId).ExecuteDeleteAsync();
    using var scope=app.Services.CreateScope();scope.ServiceProvider.GetRequiredService<NavegacionService>().Invalidar();
    Console.WriteLine("Datos temporales eliminados; se conserva la trazabilidad de las pruebas.");
    await app.StopAsync();
}
Console.WriteLine("RESULTADO: navegación dinámica, ocho permisos, auditoría y cambio de contraseña aprobados.");

[Area("Pruebas"),Modulo("test.fixture")]
public class EndpointPruebaController : Controller
{
    [HttpGet] public IActionResult Index()=>Content("OK");
    [HttpPost,Permiso(AccionPermiso.Crear)] public IActionResult Crear()=>Content("OK");
    [HttpPost,Permiso(AccionPermiso.Editar)] public IActionResult Editar()=>Content("OK");
    [HttpPost,Permiso(AccionPermiso.Eliminar)] public IActionResult Eliminar()=>Content("OK");
    [HttpPost,Permiso(AccionPermiso.Aprobar)] public IActionResult Aprobar()=>Content("OK");
    [HttpPost,Permiso(AccionPermiso.Anular)] public IActionResult Anular()=>Content("OK");
    [HttpPost,Permiso(AccionPermiso.Exportar)] public IActionResult Exportar()=>Content("OK");
    [HttpPost,Permiso(AccionPermiso.Imprimir)] public IActionResult Imprimir()=>Content("OK");
    [HttpPost] public IActionResult SinDeclarar()=>Content("ESTO NO DEBE EJECUTARSE");
}
