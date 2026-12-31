using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Hosting;
using Sigav.Areas.Calidad.Models;
using Sigav.Data;
using Sigav.Services.Calidad;
using Sigav.Models;
using Sigav.Models.Navegacion;

if(args.Contains("--catalogo")){CatalogoIntegralCalidad.Validar();return;}
var root=Path.GetFullPath(args.FirstOrDefault(a=>!a.StartsWith("--"))??".");
var config=new ConfigurationBuilder().SetBasePath(root).AddJsonFile("appsettings.json").AddJsonFile("appsettings.Development.json",true).AddEnvironmentVariables().Build();
var builder=WebApplication.CreateBuilder(new WebApplicationOptions{ContentRootPath=root,ApplicationName=typeof(Sigav.Controllers.CuentaController).Assembly.GetName().Name,EnvironmentName="Development"});
builder.Logging.ClearProviders();builder.WebHost.UseUrls("http://127.0.0.1:5198");
builder.Configuration["ConnectionStrings:SigavSeguridadContext"]=config.GetConnectionString("SigavSeguridadContext");
builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();builder.Services.AddSeguridadSigav(builder.Configuration);
await using var app=builder.Build();var fin="/__pruebas/calidad/fin/"+Guid.NewGuid().ToString("N");if(args.Contains("--servir"))app.MapPost(fin,()=>{app.Lifetime.StopApplication();return Microsoft.AspNetCore.Http.Results.Ok();});app.UseDeveloperExceptionPage();app.UseStaticFiles();app.UseRouting();app.UseAuthentication();app.UseAuthorization();app.MapRutasSigav();await app.StartAsync();
await using var db=new SigavSeguridadContext(new DbContextOptionsBuilder<SigavSeguridadContext>().UseSqlServer(config.GetConnectionString("SigavSeguridadContext")).Options);
HttpClient Client()=>new(new HttpClientHandler{AllowAutoRedirect=false,CookieContainer=new CookieContainer()}){BaseAddress=new Uri("http://127.0.0.1:5198")};
using var admin=Client();using var anon=Client();
void Check(bool ok,string mensaje){if(!ok)throw new Exception(mensaje);Console.WriteLine("OK: "+mensaje);}
string Input(string html,string name)=>WebUtility.HtmlDecode(Regex.Match(html,"name=\""+name+"\"[^>]*value=\"([^\"]*)\"").Groups[1].Value);
async Task<HttpResponseMessage> Post(string path,Dictionary<string,string> fields,string source="/Calidad/Panel")
{
    var html=await admin.GetStringAsync(source);fields["__RequestVerificationToken"]=Input(html,"__RequestVerificationToken");return await admin.PostAsync(path,new FormUrlEncodedContent(fields));
}
var tag="CALTEST-"+Guid.NewGuid().ToString("N")[..8];
var creados=new List<int>();
int rolId=0,usuarioId=0;
Dictionary<string,string> Campos(string tipo)
{
    var campos=new Dictionary<string,string>{["Tipo"]=tipo,["Codigo"]=tag+"-"+tipo,["Titulo"]="Prueba funcional de "+tipo,["Proceso"]="Pruebas de calidad",["Responsable"]="Equipo de pruebas",["Fecha"]="2026-11-01",["Vencimiento"]="2026-11-02",["Prioridad"]="Alta",["Descripcion"]="Registro temporal de prueba.",["Analisis"]="Evaluación de causas y resultado.",["Control"]="Verificación documentada de eficacia.",["Revision"]="1.0",["Numerador"]="75",["Denominador"]="100",["Meta"]="80",["MetaMinima"]="true",["Probabilidad"]="3",["Impacto"]="4"};
    foreach(var campo in FichasCalidad.Campos[tipo])campos["Campos["+campo.Clave+"]"]=campo.Tipo switch{"select"=>campo.Opciones![0],"score"=>"3","integer"=>"10","date"=>"2026-11-02",_=>"Contenido de prueba"};
    return campos;
}
try
{
    var before=await db.CalRegistros.CountAsync();
    await InicializadorCalidad.ActualizarAsync(db,root);await InicializadorCalidad.ActualizarAsync(db,root);
    Check(await db.CalRegistros.CountAsync()==before,"Instalación repetible conserva datos");
    var menuCalidad=await db.Modulos.Where(x=>x.Area=="Calidad"&&x.Controlador!=null&&x.Implementado&&x.Visible).OrderBy(x=>x.Orden).Select(x=>x.Nombre).ToListAsync();
    Check(menuCalidad.Count==CatalogoCalidad.Modulos.Count+7&&menuCalidad[0]=="Dashboard de calidad"&&menuCalidad[1]=="Tablero de indicadores"&&menuCalidad[2]=="Gestión de procesos"&&menuCalidad[^1]=="Documentación y manual","28 apartados ordenados y operativos");
    Check((await anon.GetAsync("/Calidad/Panel")).StatusCode==HttpStatusCode.Redirect,"Acceso anónimo requiere sesión");
    Check((await Post("/Cuenta/Login",new(){["usuario"]="admin",["pass"]=Environment.GetEnvironmentVariable("SIGAV_CLAVE_ADMIN")??"123"},"/Cuenta/Login")).StatusCode==HttpStatusCode.Redirect,"Administrador autenticado");
    foreach(var tipo in CatalogoCalidad.Modulos.Keys)
    {
        var ctrl=char.ToUpper(tipo[0])+tipo[1..];var path="/Calidad/"+ctrl;
        Check((await admin.GetAsync(path)).StatusCode==HttpStatusCode.OK,"Listado "+tipo);
        Check((await admin.GetAsync(path+"/Registrar")).StatusCode==HttpStatusCode.OK,"Formulario "+tipo);
        var res=await Post(path+"/Registrar",Campos(tipo));
        Check(res.StatusCode==HttpStatusCode.Redirect,"Creación "+tipo+" ("+(int)res.StatusCode+")");
        var id=await db.CalRegistros.Where(x=>x.Codigo==tag+"-"+tipo).Select(x=>x.Id).SingleAsync();creados.Add(id);
        Check((await admin.GetAsync(path+"/Detalle/"+id)).StatusCode==HttpStatusCode.OK,"Detalle "+tipo);
        Check((await admin.GetAsync(path+"/Editar/"+id)).StatusCode==HttpStatusCode.OK,"Edición "+tipo);
        Check((await Post(path+"/Registrar",Campos(tipo))).StatusCode==HttpStatusCode.OK,"Código duplicado rechazado "+tipo);
        var vacio=Campos(tipo);vacio["Codigo"]=tag+"-vacio";foreach(var campo in FichasCalidad.Campos[tipo])vacio.Remove("Campos["+campo.Clave+"]");
        Check((await Post(path+"/Registrar",vacio)).StatusCode==HttpStatusCode.OK&&!await db.CalRegistros.AnyAsync(x=>x.Codigo==tag+"-vacio"),"Ficha obligatoria validada en servidor "+tipo);
    }
    var doc=await db.CalRegistros.Where(x=>x.Codigo==tag+"-documentos").Select(x=>x.Id).SingleAsync();var original=await db.CalRegistros.AsNoTracking().SingleAsync(x=>x.Id==doc);var version=Convert.ToBase64String(original.Version);
    Check((await admin.PostAsync("/Calidad/Documentos/Seguimiento/"+doc,new FormUrlEncodedContent(new Dictionary<string,string>{{"nota","Sin token"}}))).StatusCode==HttpStatusCode.BadRequest,"Protección antifalsificación");
    var cambio=Campos("documentos");cambio["Version"]=version;cambio["Titulo"]="Documento revisado";
    Check((await Post("/Calidad/Documentos/Editar/"+doc,cambio)).StatusCode==HttpStatusCode.Redirect,"Actualización persistente");
    Check((await Post("/Calidad/Documentos/Editar/"+doc,cambio)).StatusCode==HttpStatusCode.Conflict,"Conflicto de versión evita sobrescritura");
    var revisionGuardada=await db.CalRevisiones.AsNoTracking().SingleAsync(x=>x.RegistroId==doc);
    Check(System.Text.Json.JsonSerializer.Deserialize<CalRegistro>(revisionGuardada.DatosJson)!.Titulo==original.Titulo,"Versión anterior conserva información original");
    Check((await admin.GetAsync("/Calidad/Documentos/VersionAnterior/"+doc+"?revisionId="+revisionGuardada.Id)).StatusCode==HttpStatusCode.OK,"Consulta de versiones anteriores");
    var current=await db.CalRegistros.AsNoTracking().SingleAsync(x=>x.Id==doc);
    Check((await Post("/Calidad/Documentos/Cerrar/"+doc,new(){["nota"]="Cierre temprano",["version"]=Convert.ToBase64String(current.Version)})).StatusCode==HttpStatusCode.BadRequest,"Cierre requiere revisión previa");
    Check((await Post("/Calidad/Documentos/Seguimiento/"+doc,new(){["nota"]="Listo para revisión",["estado"]="En revisión",["version"]=Convert.ToBase64String(current.Version)})).StatusCode==HttpStatusCode.Redirect,"Seguimiento a revisión");
    current=await db.CalRegistros.AsNoTracking().SingleAsync(x=>x.Id==doc);
    Check((await Post("/Calidad/Documentos/Cerrar/"+doc,new(){["nota"]="Eficacia verificada",["version"]=Convert.ToBase64String(current.Version)})).StatusCode==HttpStatusCode.Redirect,"Cierre aprobado con evidencia");
    Check((await Post("/Calidad/Documentos/Editar/"+doc,cambio)).StatusCode==HttpStatusCode.BadRequest,"Registro cerrado protegido");
    Check((await admin.GetAsync("/Calidad/Riesgos/Detalle/"+doc)).StatusCode==HttpStatusCode.NotFound,"Aislamiento entre submódulos");
    var invalido=Campos("riesgos");invalido["Codigo"]=tag+"-invalido";invalido["Probabilidad"]="8";
    Check((await Post("/Calidad/Riesgos/Registrar",invalido)).StatusCode==HttpStatusCode.OK&&!await db.CalRegistros.AnyAsync(x=>x.Codigo==tag+"-invalido"),"Valoración inválida no se guarda");
    Check((await admin.GetAsync("/Calidad/Panel")).StatusCode==HttpStatusCode.OK,"Panel operativo");
    var report=await admin.GetAsync("/Calidad/Reportes");Check(report.StatusCode==HttpStatusCode.OK,"Reporte por estados");
    var export=await admin.GetAsync("/Calidad/Reportes/Exportar");Check(export.StatusCode==HttpStatusCode.OK&&export.Content.Headers.ContentType?.MediaType=="text/csv","Exportación CSV");
    Check(ConsultaCalidad.CeldaCsv(" =1+1").StartsWith("\"'"),"CSV neutraliza fórmulas");
    Check(await db.CalSeguimientos.CountAsync(x=>x.RegistroId==doc)==4,"Historial conserva creación, edición, revisión y cierre");
    Check(await db.Auditoria.AnyAsync(x=>x.Entidad=="CalRegistro"&&x.Operacion=="Modified"&&x.Despues!.Contains("Documento revisado")),"Auditoría institucional de cambios");
    var riesgo=await db.CalRegistros.AsNoTracking().SingleAsync(x=>x.Codigo==tag+"-riesgos");
    var riesgoPath="/Calidad/Riesgos/";var riesgoVersion=Convert.ToBase64String(riesgo.Version);
    Check((await Post(riesgoPath+"Compromiso/"+riesgo.Id,new(){["descripcion"]="Validar control del riesgo",["responsable"]="Equipo de calidad",["vencimiento"]="2026-12-01",["version"]=riesgoVersion})).StatusCode==HttpStatusCode.Redirect,"Asignación de compromiso con responsable y plazo");
    Check((await Post(riesgoPath+"Compromiso/"+riesgo.Id,new(){["descripcion"]="Edición simultánea",["responsable"]="Equipo",["vencimiento"]="2026-12-01",["version"]=riesgoVersion})).StatusCode==HttpStatusCode.Conflict,"Compromisos respetan concurrencia del registro");
    riesgo=await db.CalRegistros.AsNoTracking().SingleAsync(x=>x.Id==riesgo.Id);
    Check((await Post(riesgoPath+"Seguimiento/"+riesgo.Id,new(){["nota"]="Revisión del riesgo",["estado"]="En revisión",["version"]=Convert.ToBase64String(riesgo.Version)})).StatusCode==HttpStatusCode.Redirect,"Riesgo enviado a revisión");
    riesgo=await db.CalRegistros.AsNoTracking().SingleAsync(x=>x.Id==riesgo.Id);
    Check((await Post(riesgoPath+"Cerrar/"+riesgo.Id,new(){["nota"]="Intento con pendientes",["version"]=Convert.ToBase64String(riesgo.Version)})).StatusCode==HttpStatusCode.BadRequest,"Cierre bloqueado por compromisos pendientes");
    var compromiso=await db.CalCompromisos.AsNoTracking().SingleAsync(x=>x.RegistroId==riesgo.Id);
    Check((await Post(riesgoPath+"CompletarCompromiso/"+riesgo.Id,new(){["compromisoId"]=compromiso.Id.ToString(),["resultado"]="Control implementado y verificado",["compromisoVersion"]=Convert.ToBase64String(compromiso.Version),["version"]=Convert.ToBase64String(riesgo.Version)})).StatusCode==HttpStatusCode.Redirect,"Cumplimiento de compromiso con resultado");
    async Task<HttpResponseMessage> Subir(string nombre,byte[] datos,string versionArchivo)
    {
        var html=await admin.GetStringAsync("/Calidad/Panel");using var form=new MultipartFormDataContent();
        form.Add(new StringContent(Input(html,"__RequestVerificationToken")),"__RequestVerificationToken");form.Add(new StringContent(versionArchivo),"version");form.Add(new ByteArrayContent(datos),"archivo",nombre);
        return await admin.PostAsync(riesgoPath+"Adjuntar/"+riesgo.Id,form);
    }
    riesgo=await db.CalRegistros.AsNoTracking().SingleAsync(x=>x.Id==riesgo.Id);riesgoVersion=Convert.ToBase64String(riesgo.Version);
    Check((await Subir("script.exe",new byte[]{1,2,3},riesgoVersion)).StatusCode==HttpStatusCode.BadRequest,"Adjuntos rechazan extensiones no autorizadas");
    Check((await Subir("falso.pdf",new byte[]{1,2,3},riesgoVersion)).StatusCode==HttpStatusCode.BadRequest,"Adjuntos validan firma del contenido");
    var pdf=System.Text.Encoding.ASCII.GetBytes("%PDF-1.4\n% prueba temporal\n%%EOF");
    Check((await Subir("evidencia.pdf",pdf,riesgoVersion)).StatusCode==HttpStatusCode.Redirect,"Evidencia PDF adjunta");
    var evidencia=await db.CalEvidencias.AsNoTracking().SingleAsync(x=>x.RegistroId==riesgo.Id);
    Check(evidencia.Sha256==Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(pdf)),"Huella de integridad SHA-256 verificada");
    var descarga=await admin.GetAsync(riesgoPath+"DescargarEvidencia/"+riesgo.Id+"?evidenciaId="+evidencia.Id);
    Check(descarga.StatusCode==HttpStatusCode.OK&&(await descarga.Content.ReadAsByteArrayAsync()).SequenceEqual(pdf),"Descarga autorizada conserva contenido");
    Check((await admin.GetAsync("/App_Data/Calidad/Evidencias/"+evidencia.Clave)).StatusCode!=HttpStatusCode.OK,"Evidencia inaccesible desde carpeta pública");
    Check((await admin.GetAsync("/Calidad/Riesgos/DescargarEvidencia/"+doc+"?evidenciaId="+evidencia.Id)).StatusCode==HttpStatusCode.NotFound,"Adjuntos aislados por registro y submódulo");
    var futura=Campos("pqrsf");futura["Codigo"]=tag+"-futura";futura["Fecha"]="9999-12-31";futura.Remove("Vencimiento");
    Check((await Post("/Calidad/Pqrsf/Registrar",futura)).StatusCode==HttpStatusCode.OK&&!await db.CalRegistros.AnyAsync(x=>x.Codigo==tag+"-futura"),"PQRSF rechaza fecha extrema sin desbordar el plazo");
    var capacitacionInvalida=Campos("capacitaciones");capacitacionInvalida["Codigo"]=tag+"-asistencia";capacitacionInvalida["Campos[asistentes]"]="11";
    Check((await Post("/Calidad/Capacitaciones/Registrar",capacitacionInvalida)).StatusCode==HttpStatusCode.OK&&!await db.CalRegistros.AnyAsync(x=>x.Codigo==tag+"-asistencia"),"Asistencia no supera convocatoria");
    var pqrsf=await db.CalRegistros.AsNoTracking().SingleAsync(x=>x.Codigo==tag+"-pqrsf");var pqrsCambio=Campos("pqrsf");pqrsCambio["Campos[respuesta]"]="";pqrsCambio["Version"]=Convert.ToBase64String(pqrsf.Version);
    await Post("/Calidad/Pqrsf/Editar/"+pqrsf.Id,pqrsCambio);pqrsf=await db.CalRegistros.AsNoTracking().SingleAsync(x=>x.Id==pqrsf.Id);
    await Post("/Calidad/Pqrsf/Seguimiento/"+pqrsf.Id,new(){["nota"]="Revisión",["estado"]="En revisión",["version"]=Convert.ToBase64String(pqrsf.Version)});pqrsf=await db.CalRegistros.AsNoTracking().SingleAsync(x=>x.Id==pqrsf.Id);
    Check((await Post("/Calidad/Pqrsf/Cerrar/"+pqrsf.Id,new(){["nota"]="Intento sin respuesta",["version"]=Convert.ToBase64String(pqrsf.Version)})).StatusCode==HttpStatusCode.BadRequest,"PQRSF exige respuesta antes del cierre");
    var configHtml=await admin.GetStringAsync("/Calidad/Configuracion");
    Check(configHtml.Contains("DiasAlerta")&&configHtml.Contains("MaxArchivoMb"),"Configuración de calidad disponible");
    var configAntes=await db.CalConfiguraciones.AsNoTracking().SingleAsync();
    Check((await Post("/Calidad/Configuracion",new(){["DiasAlerta"]="0",["DiasPqrsf"]="15",["MaxArchivoMb"]="100",["Version"]=Convert.ToBase64String(configAntes.Version)})).StatusCode==HttpStatusCode.OK&&(await db.CalConfiguraciones.AsNoTracking().SingleAsync()).MaxArchivoMb==configAntes.MaxArchivoMb,"Configuración rechaza límites inválidos sin modificar parámetros");
    Check((await admin.GetAsync("/Calidad/Reportes/Exportar?desde=2026-12-31&hasta=2026-01-01")).StatusCode==HttpStatusCode.BadRequest,"Reportes validan intervalo de fechas");
    await CalidadIntegralPruebas.Validar(admin,db,tag,root,Post,Check);
    await DocumentosCalidadPruebas.Validar(admin,db,tag,root,Campos,Post,Check);
    var rol=new Rol{nombre=tag,estado=true};db.Roles.Add(rol);await db.SaveChangesAsync();rolId=rol.idRol;
    var usuario=new Usuario{usuario=tag,nombre="Prueba permisos calidad",numeroIdentificacion=tag,idTipoIdentificacion=await db.TiposIdentificacion.Select(x=>x.idTipoIdentificacion).FirstAsync(),idRol=rolId,estado=true,pass=BCrypt.Net.BCrypt.HashPassword("PruebaCalidad123!")};
    db.Usuarios.Add(usuario);await db.SaveChangesAsync();usuarioId=usuario.idCliente;
    var modules=await db.Modulos.Where(x=>x.Codigo=="cal.dashboard"||x.Codigo=="cal.reportes"||x.Codigo=="cal.riesgos"||x.Codigo=="cal.integracion"||x.Codigo=="cal.agenda"||x.Codigo=="cal.documentacion").ToListAsync();
    foreach(var m in modules)db.Permisos.Add(new PermisoRol{RolId=rolId,ModuloId=m.Id,Consultar=true});await db.SaveChangesAsync();
    using var limitado=Client();var loginHtml=await limitado.GetStringAsync("/Cuenta/Login");
    var login=await limitado.PostAsync("/Cuenta/Login",new FormUrlEncodedContent(new Dictionary<string,string>{{"usuario",tag},{"pass","PruebaCalidad123!"},{"__RequestVerificationToken",Input(loginHtml,"__RequestVerificationToken")}}));
    Check(login.StatusCode==HttpStatusCode.Redirect,"Usuario de consulta autenticado");
    bool Denegado(HttpResponseMessage r)=>r.StatusCode==HttpStatusCode.Forbidden||(r.StatusCode==HttpStatusCode.Redirect&&r.Headers.Location!.ToString().Contains("AccesoDenegado"));
    Check(Denegado(await limitado.GetAsync("/Calidad/Documentos")),"Permiso por submódulo impide consulta no autorizada");
    Check(Denegado(await limitado.GetAsync("/Calidad/Riesgos/Registrar")),"Consulta no concede creación");
    var panelLimitado=await limitado.GetStringAsync("/Calidad/Panel");
    Check(!panelLimitado.Contains(tag+"-documentos")&&panelLimitado.Contains(tag+"-riesgos"),"Panel filtra registros según permisos");
    var reporteLimitado=WebUtility.HtmlDecode(await limitado.GetStringAsync("/Calidad/Reportes"));
    Check(!reporteLimitado.Contains("<td>Gestión documental</td>")&&reporteLimitado.Contains("<td>Gestión de riesgos</td>"),"Reportes excluyen submódulos no autorizados");
    Check(Denegado(await limitado.GetAsync("/Calidad/Reportes/Exportar")),"Exportación requiere permiso específico");
    Check(Denegado(await limitado.GetAsync("/Calidad/Configuracion")),"Configuración exige autorización propia");
    Check((await limitado.GetAsync("/Calidad/Documentacion")).StatusCode==HttpStatusCode.OK,"Consulta del manual autorizada sin operaciones adicionales");
    Check(Denegado(await limitado.GetAsync("/Calidad/Documentacion/Imprimir?pdf=1")),"PDF del manual exige Imprimir");
    Check(Denegado(await limitado.GetAsync("/Calidad/Riesgos/Expediente/"+riesgo.Id+"?pdf=1")),"PDF del expediente exige Exportar");
    var controlLimitado=await limitado.GetStringAsync("/Calidad/Integracion");Check(controlLimitado.Contains("No hay fuentes operativas autorizadas")&&!controlLimitado.Contains("cal-control-number"),"Control integrado no expone cifras sin permiso de origen");
    var detalleLimitado=WebUtility.HtmlDecode(await limitado.GetStringAsync("/Calidad/Riesgos/Detalle/"+riesgo.Id));Check(detalleLimitado.Contains("Origen no disponible o sin permiso actual")&&!detalleLimitado.Contains("Documento revisado"),"Vínculo oculta título de origen no autorizado");
    Check(Denegado(await limitado.GetAsync("/Calidad/Documentos/DescargarEvidencia/"+doc+"?evidenciaId="+evidencia.Id)),"Descarga impide acceso cruzado a submódulos no autorizados");
    var notaLimitada=new Dictionary<string,string>{{"nota","Intento sin permiso"},{"estado","En revisión"},{"__RequestVerificationToken",Input(panelLimitado,"__RequestVerificationToken")}};
    Check(Denegado(await limitado.PostAsync("/Calidad/Riesgos/Seguimiento/"+(await db.CalRegistros.Where(x=>x.Codigo==tag+"-riesgos").Select(x=>x.Id).SingleAsync()),new FormUrlEncodedContent(notaLimitada))),"Consulta no permite modificar seguimiento");
    Console.WriteLine("RESULTADO: Calidad verificada.");
    if(args.Contains("--servir")){var output=Path.Combine(root,"artifacts","calidad-integral");Directory.CreateDirectory(output);await File.WriteAllTextAsync(Path.Combine(output,"sesion.json"),System.Text.Json.JsonSerializer.Serialize(new{baseUrl="http://127.0.0.1:5198",fin}));Console.WriteLine("HOST VISUAL LISTO");await app.WaitForShutdownAsync();}
}
finally
{
    await db.Favoritos.Where(x=>x.UsuarioId==usuarioId).ExecuteDeleteAsync();
    await db.Permisos.Where(x=>x.RolId==rolId).ExecuteDeleteAsync();
    await db.Usuarios.Where(x=>x.idCliente==usuarioId).ExecuteDeleteAsync();
    await db.Roles.Where(x=>x.idRol==rolId).ExecuteDeleteAsync();
    var ids=await db.CalRegistros.Where(x=>x.Codigo.StartsWith(tag)).Select(x=>x.Id).ToListAsync();
    await db.Database.ExecuteSqlInterpolatedAsync($"DELETE l FROM dbo.CalLecturas l JOIN dbo.CalRegistros r ON r.Id=l.RegistroId WHERE r.Codigo LIKE {tag+"%"}");
    await db.CalVinculos.Where(x=>ids.Contains(x.RegistroId)).ExecuteDeleteAsync();
    await db.CalCompromisos.Where(x=>ids.Contains(x.RegistroId)).ExecuteDeleteAsync();
    await db.CalRevisiones.Where(x=>ids.Contains(x.RegistroId)).ExecuteDeleteAsync();
    var evidencias=await db.CalEvidencias.Where(x=>ids.Contains(x.RegistroId)).ToListAsync();
    foreach(var evidencia in evidencias){var archivo=Path.Combine(root,"App_Data","Calidad","Evidencias",evidencia.Clave);if(File.Exists(archivo))File.Delete(archivo);}
    await db.CalEvidencias.Where(x=>ids.Contains(x.RegistroId)).ExecuteDeleteAsync();
    await db.CalSeguimientos.Where(x=>ids.Contains(x.RegistroId)).ExecuteDeleteAsync();await db.CalRegistros.Where(x=>ids.Contains(x.Id)).ExecuteDeleteAsync();
    await app.StopAsync();Console.WriteLine("Registros temporales retirados; auditoría conservada.");
}
