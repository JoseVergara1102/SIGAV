using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Sigav.Data;
using Sigav.Models;
using Sigav.Areas.Tickets.Models;

var root=Path.GetFullPath(args.FirstOrDefault()??".");
var config=new ConfigurationBuilder().SetBasePath(root).AddJsonFile("appsettings.json").AddJsonFile("appsettings.Development.json",true).AddEnvironmentVariables().Build();
var builder=WebApplication.CreateBuilder(new WebApplicationOptions{ContentRootPath=root,ApplicationName=typeof(Sigav.Controllers.CuentaController).Assembly.GetName().Name,EnvironmentName="Development"});
builder.Logging.ClearProviders();builder.WebHost.UseUrls("http://127.0.0.1:5200");builder.Configuration["ConnectionStrings:SigavSeguridadContext"]=config.GetConnectionString("SigavSeguridadContext");
builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();builder.Services.AddSeguridadSigav(builder.Configuration);
await using var app=builder.Build();app.UseDeveloperExceptionPage();app.UseStaticFiles();app.UseRouting();app.UseAuthentication();app.UseAuthorization();app.MapRutasSigav();await app.StartAsync();
await using var db=new SigavSeguridadContext(new DbContextOptionsBuilder<SigavSeguridadContext>().UseSqlServer(config.GetConnectionString("SigavSeguridadContext")).Options);
var tag="TKTEST-"+Guid.NewGuid().ToString("N")[..8];var usuarios=new List<int>();var rolesPrueba=new List<int>();int sedeId=0,depId=0,avisoId=0;
if(args.Contains("--simular-actualizador"))
{
    // Ejecuta el actualizador dos veces, muestra las tablas que cambiarían y lo deshace todo.
    db.Database.SetCommandTimeout(120);await using var ensayo=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
    var tablas=await db.Database.SqlQueryRaw<string>("SELECT name AS [Value] FROM sys.tables WHERE schema_id=1").ToListAsync();
    async Task<Dictionary<string,string>> Huella(){var h=new Dictionary<string,string>();foreach(var t in tablas){
        // Sin columnas de versión: solo cuentan los cambios de datos.
        var columnas=await db.Database.SqlQueryRaw<string>("SELECT QUOTENAME(c.name) AS [Value] FROM sys.columns c JOIN sys.types y ON y.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID({0}) AND y.name NOT IN('timestamp','xml','text','ntext','image')","dbo."+t).ToListAsync();
        #pragma warning disable EF1002
        h[t]=await db.Database.SqlQueryRaw<string>($"SELECT CONCAT(COUNT(*),'/',CHECKSUM_AGG(BINARY_CHECKSUM({string.Join(",",columnas)}))) AS [Value] FROM dbo.[{t}]").SingleAsync();
        #pragma warning restore EF1002
    }return h;}
    var h0=await Huella();await InicializadorTickets.ActualizarAsync(db,root);var h1=await Huella();await InicializadorTickets.ActualizarAsync(db,root);var h2=await Huella();
    foreach(var t in tablas.Where(t=>h0[t]!=h1[t]))Console.WriteLine($"CAMBIA {t}: {h0[t]} -> {h1[t]}");
    var repetible=tablas.Where(t=>h1[t]!=h2[t]).ToList();var malos=await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS [Value] FROM sys.sql_modules m WHERE m.definition LIKE '%OUTPUT INSERTED%' AND m.definition NOT LIKE '%INTO @%' AND EXISTS(SELECT 1 FROM sys.triggers t WHERE OBJECT_NAME(m.object_id) LIKE 'usp[_]'+OBJECT_NAME(t.parent_id)+'[_]%')").SingleAsync();
    await ensayo.RollbackAsync();Console.WriteLine(repetible.Count==0?"OK: La segunda ejecución no cambia datos":"NO REPETIBLE: "+string.Join(", ",repetible));Console.WriteLine("Procedimientos incompatibles con disparadores: "+malos);await app.StopAsync();return;
}
HttpClient Client()=>new(new HttpClientHandler{AllowAutoRedirect=false,CookieContainer=new CookieContainer()}){BaseAddress=new Uri("http://127.0.0.1:5200")};
using var admin=Client();using var solicitante=Client();using var ajeno=Client();using var sistemas=Client();using var talento=Client();using var anonimo=Client();
void Check(bool ok,string texto){if(!ok)throw new Exception(texto);Console.WriteLine("OK: "+texto);}
string Input(string html,string name)=>WebUtility.HtmlDecode(Regex.Match(html,"name=\""+Regex.Escape(name)+"\"[^>]*value=\"([^\"]*)\"").Groups[1].Value);
async Task<HttpResponseMessage> Post(HttpClient client,string ruta,Dictionary<string,string> campos,string source="/Tickets/Panel")
{
    var html=await client.GetStringAsync(source);campos["__RequestVerificationToken"]=Input(html,"__RequestVerificationToken");return await client.PostAsync(ruta,new FormUrlEncodedContent(campos));
}
async Task Login(HttpClient c,string usuario,string clave)=>Check((await Post(c,"/Cuenta/Login",new(){["usuario"]=usuario,["pass"]=clave},"/Cuenta/Login")).StatusCode==HttpStatusCode.Redirect,"Sesión "+usuario);
async Task<string> Version(int id)=>Convert.ToBase64String(await db.TkTickets.Where(t=>t.Id==id).Select(t=>t.Version).SingleAsync());
bool Denied(HttpResponseMessage r)=>r.StatusCode==HttpStatusCode.Forbidden||(r.StatusCode==HttpStatusCode.Redirect&&r.Headers.Location!.ToString().Contains("AccesoDenegado"));
try
{
    var antes=await db.TkTickets.CountAsync();await InicializadorTickets.ActualizarAsync(db,root);await InicializadorTickets.ActualizarAsync(db,root);Check(await db.TkTickets.CountAsync()==antes,"Instalación repetible conserva tickets");
    await Login(admin,"admin","123");
    var tipo=await db.TiposIdentificacion.Select(x=>x.idTipoIdentificacion).FirstAsync();var rolUsuario=await db.Roles.Where(r=>r.nombre=="Usuario").Select(r=>r.idRol).SingleAsync();var rolAgente=await db.Roles.Where(r=>r.nombre=="Agente de tickets").Select(r=>r.idRol).SingleAsync();
    foreach(var nombre in new[]{"SIS","TH"})
    {
        var rol=new Rol{nombre=tag+nombre,estado=true};db.Roles.Add(rol);await db.SaveChangesAsync();rolesPrueba.Add(rol.idRol);
        foreach(var p in await db.Permisos.AsNoTracking().Where(p=>p.RolId==rolAgente).ToListAsync())db.Permisos.Add(new Sigav.Models.Navegacion.PermisoRol{RolId=rol.idRol,ModuloId=p.ModuloId,Consultar=p.Consultar,Crear=p.Crear,Editar=p.Editar,Anular=p.Anular,Exportar=p.Exportar});
        db.TkPoliticasRol.Add(new TkPoliticaRol{RolId=rol.idRol,Configurado=true});
        foreach(var area in await db.TkAreas.ToListAsync())db.TkRolesAreas.Add(new TkRolArea{RolId=rol.idRol,AreaId=area.Id,Perfil=area.Codigo==nombre?PerfilesTicket.Agente:PerfilesTicket.Solicitante,PuedeCrear=true,VerInternos=area.Codigo==nombre,VerIndicadores=area.Codigo==nombre,Exportar=area.Codigo==nombre,Cancelar=area.Codigo==nombre});
        await db.SaveChangesAsync();
    }
    foreach(var par in new[]{("solicitante",rolUsuario),("ajeno",rolUsuario),("sistemas",rolesPrueba[0]),("talento",rolesPrueba[1])})
    {
        var u=new Usuario{usuario=tag+par.Item1,nombre=tag+" "+par.Item1,numeroIdentificacion=tag+par.Item1,idRol=par.Item2,idTipoIdentificacion=tipo,pass=BCrypt.Net.BCrypt.HashPassword("PruebaTickets123!"),estado=true};db.Usuarios.Add(u);await db.SaveChangesAsync();usuarios.Add(u.idCliente);
    }
    await Login(solicitante,tag+"solicitante","PruebaTickets123!");await Login(ajeno,tag+"ajeno","PruebaTickets123!");await Login(sistemas,tag+"sistemas","PruebaTickets123!");await Login(talento,tag+"talento","PruebaTickets123!");
    var areaSis=await db.TkAreas.AsNoTracking().SingleAsync(a=>a.Codigo=="SIS");var areaTh=await db.TkAreas.AsNoTracking().SingleAsync(a=>a.Codigo=="TH");var prioridad=await db.TkPrioridades.Where(p=>p.Nombre=="Normal").Select(p=>p.Id).SingleAsync();
    Check((await Post(admin,"/Configuracion/MesaServicio/Agente",new(){["AreaId"]=areaSis.Id.ToString(),["UsuarioId"]=usuarios[2].ToString(),["Activo"]="true",["Coordina"]="false"},"/Configuracion/MesaServicio")).StatusCode==HttpStatusCode.Redirect,"Alta de agente Sistemas por configuración");
    Check((await Post(admin,"/Configuracion/MesaServicio/Agente",new(){["AreaId"]=areaTh.Id.ToString(),["UsuarioId"]=usuarios[3].ToString(),["Activo"]="true"},"/Configuracion/MesaServicio")).StatusCode==HttpStatusCode.Redirect,"Alta de agente Talento Humano");
    foreach(var path in new[]{"/Configuracion/Panel","/Configuracion/Parametros","/Configuracion/Sedes","/Configuracion/Dependencias","/Configuracion/Avisos","/Configuracion/MesaServicio","/Tickets/Panel","/Tickets/Casos","/Tickets/Bandeja","/Tickets/Indicadores"}){var response=await admin.GetAsync(path);if(response.StatusCode!=HttpStatusCode.OK){var detalle=await response.Content.ReadAsStringAsync();Console.WriteLine(detalle[..Math.Min(3500,detalle.Length)]);}Check(response.StatusCode==HttpStatusCode.OK,"Pantalla operativa "+path);}
    Check((await anonimo.GetAsync("/Tickets/Casos")).StatusCode==HttpStatusCode.Redirect,"Ticketera requiere autenticación");
    Check(Denied(await solicitante.GetAsync("/Configuracion/MesaServicio"))&&Denied(await solicitante.GetAsync("/Tickets/Bandeja")),"Funcionario no accede a configuración ni bandeja de agentes");
    var tickets=new Dictionary<string,int>();
    foreach(var area in await db.TkAreas.AsNoTracking().Where(a=>new[]{"SIS","TH","BIO","MNT"}.Contains(a.Codigo)).ToListAsync())
    {
        var categoria=await db.TkCategorias.Where(c=>c.AreaId==area.Id).Select(c=>c.Id).FirstAsync();
        var res=await Post(solicitante,"/Tickets/Casos/Registrar",new(){["Titulo"]=tag+" "+area.Codigo,["Descripcion"]="Detalle privado "+tag+" "+area.Codigo,["AreaId"]=area.Id.ToString(),["CategoriaId"]=categoria.ToString(),["PrioridadId"]=prioridad.ToString(),["SolicitanteId"]=usuarios[1].ToString()},"/Tickets/Casos/Registrar");
        if(res.StatusCode!=HttpStatusCode.Redirect)Console.WriteLine((await res.Content.ReadAsStringAsync())[..Math.Min(1500,(int)(res.Content.Headers.ContentLength??1500))]);
        Check(res.StatusCode==HttpStatusCode.Redirect,"Radicación en "+area.Nombre);
        var t=await db.TkTickets.AsNoTracking().SingleAsync(t=>t.Titulo==tag+" "+area.Codigo);tickets[area.Codigo]=t.Id;
        Check(t.SolicitanteId==usuarios[0]&&t.Estado==EstadosTicket.Nuevo,"Solicitante y estado impuestos por servidor "+area.Codigo);
        Check((await solicitante.GetAsync("/Tickets/Casos/Detalle/"+t.Id)).StatusCode==HttpStatusCode.OK,"Consulta de caso propio "+area.Codigo);
        Check((await ajeno.GetAsync("/Tickets/Casos/Detalle/"+t.Id)).StatusCode==HttpStatusCode.NotFound,"Aislamiento entre funcionarios "+area.Codigo);
    }
    var id=tickets["SIS"];var ticket=await db.TkTickets.AsNoTracking().SingleAsync(t=>t.Id==id);
    Check((await sistemas.GetAsync("/Tickets/Casos/Detalle/"+id)).StatusCode==HttpStatusCode.OK,"Agente accede a su área");
    Check((await Post(sistemas,"/Tickets/Casos/Asignar/"+id,new(){["areaId"]=areaTh.Id.ToString(),["categoriaId"]=ticket.CategoriaId.ToString(),["prioridadId"]=prioridad.ToString(),["asignadoId"]=usuarios[2].ToString(),["version"]=await Version(id)})).StatusCode==HttpStatusCode.Forbidden,"Agente no coordinador no transfiere casos entre áreas");
    Check((await sistemas.GetAsync("/Tickets/Casos/Detalle/"+tickets["TH"])).StatusCode==HttpStatusCode.NotFound,"Sistemas no accede a casos de Talento Humano");
    Check((await talento.GetAsync("/Tickets/Casos/Detalle/"+id)).StatusCode==HttpStatusCode.NotFound,"Talento Humano no accede a Sistemas");
    using(var peticion=new HttpRequestMessage(HttpMethod.Get,"/Tickets/Casos/Detalle/"+id)){peticion.Headers.Accept.ParseAdd("text/html");var respuesta=await talento.SendAsync(peticion);Check(respuesta.StatusCode==HttpStatusCode.NotFound&&(await respuesta.Content.ReadAsStringAsync()).Contains("No pudimos completar"),"Errores de navegador conservan diseño y código HTTP");}
    Check((await sistemas.PostAsync("/Tickets/Casos/Responder/"+id,new FormUrlEncodedContent(new Dictionary<string,string>{{"cuerpo","sin token"}}))).StatusCode==HttpStatusCode.BadRequest,"Antiforgery obligatorio");
    var version=await Version(id);
    Check((await Post(solicitante,"/Tickets/Casos/Responder/"+id,new(){["cuerpo"]="No debería ser interna",["interno"]="true",["version"]=version})).StatusCode==HttpStatusCode.Forbidden,"Solicitante no puede crear notas internas");
    Check((await Post(sistemas,"/Tickets/Casos/Asignar/"+id,new(){["areaId"]=ticket.AreaId.ToString(),["categoriaId"]=ticket.CategoriaId.ToString(),["prioridadId"]=prioridad.ToString(),["asignadoId"]=usuarios[2].ToString(),["version"]=version})).StatusCode==HttpStatusCode.Redirect,"Agente toma un caso sin asignar");
    Check((await db.TkTickets.AsNoTracking().SingleAsync(t=>t.Id==id)).VenceResolucion==ticket.VenceResolucion,"Asignación conserva el SLA de radicación");
    Check((await Post(sistemas,"/Tickets/Casos/Responder/"+id,new(){["cuerpo"]="Nota interna confidencial "+tag,["interno"]="true",["version"]=await Version(id)})).StatusCode==HttpStatusCode.Redirect,"Nota interna del equipo");
    Check((await db.TkTickets.AsNoTracking().SingleAsync(t=>t.Id==id)).PrimeraRespuesta==null,"Nota interna no cuenta como primera respuesta pública");
    Check(!(await solicitante.GetStringAsync("/Tickets/Casos/Detalle/"+id)).Contains("Nota interna confidencial"),"Contenido interno oculto al solicitante");
    version=await Version(id);
    Check((await Post(sistemas,"/Tickets/Casos/Responder/"+id,new(){["cuerpo"]="Respuesta pública de soporte",["version"]=version})).StatusCode==HttpStatusCode.Redirect,"Respuesta escrita pública");
    Check((await db.TkTickets.AsNoTracking().SingleAsync(t=>t.Id==id)).PrimeraRespuesta!=null,"Primera respuesta registrada");
    Check((await Post(sistemas,"/Tickets/Casos/Responder/"+id,new(){["cuerpo"]="Versión antigua",["version"]=version})).StatusCode==HttpStatusCode.Conflict,"Edición simultánea rechaza versión obsoleta");
    async Task<HttpResponseMessage> Subir(HttpClient client,string nombre,byte[] contenido,bool interno)
    {
        var html=await client.GetStringAsync("/Tickets/Casos/Detalle/"+id);using var form=new MultipartFormDataContent();form.Add(new StringContent(Input(html,"__RequestVerificationToken")),"__RequestVerificationToken");form.Add(new StringContent(await Version(id)),"version");form.Add(new StringContent(interno.ToString()),"interno");form.Add(new ByteArrayContent(contenido),"archivos",nombre);return await client.PostAsync("/Tickets/Casos/Adjuntar/"+id,form);
    }
    Check((await Subir(solicitante,"riesgo.exe",new byte[]{1,2,3},false)).StatusCode==HttpStatusCode.BadRequest,"Adjuntos rechazan ejecutables");
    Check((await Subir(solicitante,"falso.png",new byte[]{1,2,3},false)).StatusCode==HttpStatusCode.BadRequest,"Adjuntos verifican contenido");
    var png=Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+a2ioAAAAASUVORK5CYII=");
    Check((await Subir(solicitante,"evidencia.png",png,false)).StatusCode==HttpStatusCode.Redirect,"Funcionario carga imagen");
    var adjunto=await db.TkAdjuntos.AsNoTracking().SingleAsync(a=>a.TicketId==id);
    Check(adjunto.Sha256==Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(png)),"Integridad de imagen SHA-256");
    var imagen=await solicitante.GetAsync("/Tickets/Casos/Archivo/"+id+"?adjuntoId="+adjunto.Id+"&imagen=true");Check(imagen.StatusCode==HttpStatusCode.OK&&imagen.Content.Headers.ContentType?.MediaType=="image/png","Vista previa de imagen autorizada");
    Check((await ajeno.GetAsync("/Tickets/Casos/Archivo/"+id+"?adjuntoId="+adjunto.Id)).StatusCode==HttpStatusCode.NotFound,"Imagen privada no accesible a terceros");
    Check((await Subir(sistemas,"interna.png",png,true)).StatusCode==HttpStatusCode.Redirect,"Agente carga imagen interna");
    var interna=await db.TkAdjuntos.AsNoTracking().SingleAsync(a=>a.TicketId==id&&a.Interno);
    Check((await solicitante.GetAsync("/Tickets/Casos/Archivo/"+id+"?adjuntoId="+interna.Id)).StatusCode==HttpStatusCode.NotFound,"Adjunto interno no descargable por solicitante");
    Check((await Post(sistemas,"/Tickets/Casos/Estado/"+id,new(){["accion"]="esperar",["nota"]="Confirma la versión del aplicativo",["version"]=await Version(id)})).StatusCode==HttpStatusCode.Redirect,"Agente solicita información");
    Check((await Post(solicitante,"/Tickets/Casos/Responder/"+id,new(){["cuerpo"]="Versión confirmada",["version"]=await Version(id)})).StatusCode==HttpStatusCode.Redirect&&(await db.TkTickets.AsNoTracking().SingleAsync(t=>t.Id==id)).Estado==EstadosTicket.Atencion,"Respuesta del funcionario reactiva atención");
    Check((await Post(solicitante,"/Tickets/Casos/Estado/"+id,new(){["accion"]="resolver",["nota"]="Intento no autorizado",["version"]=await Version(id)})).StatusCode==HttpStatusCode.Forbidden,"Funcionario no puede resolver como agente");
    Check((await Post(sistemas,"/Tickets/Casos/Estado/"+id,new(){["accion"]="resolver",["nota"]="Se restableció el acceso y se verificó con el usuario",["version"]=await Version(id)})).StatusCode==HttpStatusCode.Redirect,"Resolución con solución escrita");
    Check((await Post(solicitante,"/Tickets/Casos/Estado/"+id,new(){["accion"]="cerrar",["nota"]="Confirmo solución",["version"]=await Version(id)})).StatusCode==HttpStatusCode.Redirect,"Solicitante confirma cierre");
    Check((await Post(solicitante,"/Tickets/Casos/Responder/"+id,new(){["cuerpo"]="No debe modificar cerrado",["version"]=await Version(id)})).StatusCode==HttpStatusCode.BadRequest,"Caso cerrado bloquea respuestas");
    Check((await Post(solicitante,"/Tickets/Casos/Calificar/"+id,new(){["valor"]="5",["comentario"]="Atención oportuna",["version"]=await Version(id)})).StatusCode==HttpStatusCode.Redirect,"Valoración de satisfacción");
    var reporte=await sistemas.GetAsync("/Tickets/Indicadores");Check(reporte.StatusCode==HttpStatusCode.OK,"Indicadores del equipo disponibles");var reporteHtml=WebUtility.HtmlDecode(await reporte.Content.ReadAsStringAsync());Check(reporteHtml.Contains("Sistemas")&&!reporteHtml.Contains("<strong>Talento Humano</strong>"),"Indicadores limitados a áreas autorizadas");
    var csv=await sistemas.GetAsync("/Tickets/Indicadores/Exportar");Check(csv.StatusCode==HttpStatusCode.OK&&csv.Content.Headers.ContentType?.MediaType=="text/csv","Exportación de indicadores por área");
    Check((await sistemas.GetAsync("/Tickets/Indicadores?desde=2026-01-01T00:00:00Z&hasta=2026-12-31T00:00:00Z")).StatusCode==HttpStatusCode.OK,"Períodos con fecha UTC se interpretan sin errores");
    Check((await sistemas.GetAsync("/Tickets/Indicadores?desde=fecha-invalida")).StatusCode==HttpStatusCode.BadRequest,"Filtro de fecha inválido rechazado");
    Check(Denied(await solicitante.GetAsync("/Tickets/Indicadores/Exportar")),"Exportación protegida por rol");
    Check((await Post(solicitante,"/Tickets/Casos/Estado/"+id,new(){["accion"]="reabrir",["nota"]="El inconveniente reapareció",["version"]=await Version(id)})).StatusCode==HttpStatusCode.Redirect&&(await db.TkTickets.AsNoTracking().SingleAsync(t=>t.Id==id)).Reaperturas==1,"Reapertura conserva trazabilidad");
    Check((await db.TkTickets.AsNoTracking().SingleAsync(t=>t.Id==id)).VenceResolucion==ticket.VenceResolucion,"Reapertura no reinicia el SLA original");
    Check(!await db.Auditoria.AnyAsync(a=>a.Entidad=="TkTicket"&&a.Despues!=null&&a.Despues.Contains("Detalle privado "+tag)),"Auditoría general no expone descripciones privadas");
    Check((await Post(admin,"/Configuracion/Sedes/Registrar",new(){["Codigo"]=tag,["Nombre"]=tag+" sede",["Activa"]="true"},"/Configuracion/Sedes/Registrar")).StatusCode==HttpStatusCode.Redirect,"Crear sede desde configuración general");sedeId=await db.Sedes.Where(x=>x.Codigo==tag).Select(x=>x.Id).SingleAsync();
    Check((await Post(admin,"/Configuracion/Dependencias/Registrar",new(){["Codigo"]=tag,["Nombre"]=tag+" dependencia",["SedeId"]=sedeId.ToString(),["Activa"]="true"},"/Configuracion/Dependencias/Registrar")).StatusCode==HttpStatusCode.Redirect,"Crear dependencia desde configuración");depId=await db.Dependencias.Where(x=>x.Codigo==tag).Select(x=>x.Id).SingleAsync();
    var sedeVersion=Convert.ToBase64String(await db.Sedes.Where(x=>x.Id==sedeId).Select(x=>x.Version).SingleAsync());
    var edicionSede=new Dictionary<string,string>{["Id"]=sedeId.ToString(),["Codigo"]=tag,["Nombre"]=tag+" sede editada",["Activa"]="true",["Version"]=sedeVersion};
    Check((await Post(admin,"/Configuracion/Sedes/Editar",edicionSede,"/Configuracion/Sedes/Editar/"+sedeId)).StatusCode==HttpStatusCode.Redirect,"Editar organización con versión vigente");
    Check((await Post(admin,"/Configuracion/Sedes/Editar",edicionSede,"/Configuracion/Sedes/Editar/"+sedeId)).StatusCode==HttpStatusCode.Conflict,"Organización evita sobrescrituras simultáneas");
    Check((await Post(admin,"/Configuracion/Avisos/Registrar",new(){["Titulo"]=tag,["Contenido"]="Aviso temporal de prueba",["Activo"]="true"},"/Configuracion/Avisos/Registrar")).StatusCode==HttpStatusCode.Redirect,"Publicar aviso institucional");avisoId=await db.Avisos.Where(x=>x.Titulo==tag).Select(x=>x.Id).SingleAsync();
    var parametros=await db.ParametrosSistema.AsNoTracking().SingleAsync();Check((await Post(admin,"/Configuracion/Parametros",new(){["SesionMinutos"]="1",["MaxArchivoMb"]="999",["NombreMesa"]="Prueba inválida",["Version"]=Convert.ToBase64String(parametros.Version)},"/Configuracion/Parametros")).StatusCode==HttpStatusCode.OK&&(await db.ParametrosSistema.AsNoTracking().SingleAsync()).MaxArchivoMb==parametros.MaxArchivoMb,"Parámetros rechazan valores fuera de rango");
    var acuerdo=await db.TkSlas.AsNoTracking().SingleAsync(x=>x.AreaId==areaSis.Id&&x.PrioridadId==prioridad);
    await Post(admin,"/Configuracion/MesaServicio/Sla",new(){["Id"]=acuerdo.Id.ToString(),["AreaId"]=areaTh.Id.ToString(),["PrioridadId"]=prioridad.ToString(),["RespuestaHoras"]=acuerdo.RespuestaHoras.ToString(),["ResolucionHoras"]=acuerdo.ResolucionHoras.ToString(),["Version"]=Convert.ToBase64String(acuerdo.Version)},"/Configuracion/MesaServicio");
    Check((await db.TkSlas.AsNoTracking().SingleAsync(x=>x.Id==acuerdo.Id)).AreaId==areaSis.Id,"Edición de SLA conserva área y prioridad originales");
    var membresia=await db.TkAgentes.AsNoTracking().SingleAsync(x=>x.UsuarioId==usuarios[2]&&x.AreaId==areaSis.Id);
    await Post(admin,"/Configuracion/MesaServicio/Agente",new(){["Id"]=membresia.Id.ToString(),["AreaId"]=areaTh.Id.ToString(),["UsuarioId"]=usuarios[2].ToString(),["Activo"]="true",["Version"]=Convert.ToBase64String(membresia.Version)},"/Configuracion/MesaServicio");
    Check((await db.TkAgentes.AsNoTracking().SingleAsync(x=>x.Id==membresia.Id)).AreaId==areaSis.Id,"Edición de membresía no cambia su ámbito de forma implícita");
    Check((await admin.GetAsync("/Configuracion/AccesosTickets?rolId="+rolesPrueba[0])).StatusCode==HttpStatusCode.OK,"Matriz de accesos disponible para administradores");
    Check(Denied(await sistemas.GetAsync("/Configuracion/AccesosTickets")),"Agente no administra la matriz de roles");
    async Task<Dictionary<string,string>> Matriz()
    {
        var p=await db.TkPoliticasRol.AsNoTracking().SingleAsync(p=>p.RolId==rolesPrueba[0]);
        var campos=new Dictionary<string,string>{["RolId"]=p.RolId.ToString(),["Version"]=Convert.ToBase64String(p.Version),["AdministradorGlobal"]="false"};
        var filas=await db.TkRolesAreas.AsNoTracking().Where(a=>a.RolId==p.RolId).OrderBy(a=>a.AreaId).ToListAsync();
        for(var i=0;i<filas.Count;i++)
        {
            var a=filas[i];var prefijo=$"Areas[{i}].";campos[prefijo+"AreaId"]=a.AreaId.ToString();campos[prefijo+"Perfil"]=a.Perfil;
            foreach(var nombre in new[]{"PuedeCrear","PuedeAsignar","PuedeTransferir","VerInternos","VerIndicadores","Exportar","Cancelar"})campos[prefijo+nombre]=((bool)typeof(TkRolArea).GetProperty(nombre)!.GetValue(a)!).ToString();
        }
        return campos;
    }
    string Prefijo(Dictionary<string,string> c,int area)=>c.Single(x=>x.Key.EndsWith(".AreaId")&&x.Value==area.ToString()).Key.Replace("AreaId","");
    async Task<HttpResponseMessage> Aplicar(Dictionary<string,string> c)=>await Post(admin,"/Configuracion/AccesosTickets/Guardar",c,"/Configuracion/AccesosTickets?rolId="+rolesPrueba[0]);
    var matriz=await Matriz();var sis=Prefijo(matriz,areaSis.Id);var th=Prefijo(matriz,areaTh.Id);
    var incompleta=new Dictionary<string,string>(matriz);incompleta.Remove(th+"AreaId");Check((await Aplicar(incompleta)).StatusCode==HttpStatusCode.BadRequest,"Matriz parcial rechazada sin cambios");
    var duplicada=new Dictionary<string,string>(matriz);duplicada[th+"AreaId"]=areaSis.Id.ToString();Check((await Aplicar(duplicada)).StatusCode==HttpStatusCode.BadRequest,"Áreas duplicadas rechazadas");
    var invalida=new Dictionary<string,string>(matriz);invalida[sis+"PuedeAsignar"]="true";Check((await Aplicar(invalida)).StatusCode==HttpStatusCode.BadRequest,"Agente no puede recibir permiso de asignación administrativa");
    var otrosAntes=await db.Permisos.AsNoTracking().Where(p=>p.RolId==rolesPrueba[0]&&!p.Modulo.Codigo.StartsWith("tk")).Select(p=>new{p.Id,p.Version}).ToListAsync();
    matriz[sis+"Perfil"]=PerfilesTicket.Administrador;matriz[sis+"PuedeAsignar"]="true";matriz[sis+"Exportar"]="false";
    var obsoleta=new Dictionary<string,string>(matriz);
    Check((await Aplicar(matriz)).StatusCode==HttpStatusCode.Redirect,"Administrador por área configurado desde formulario HTTP");
    Check((await Aplicar(obsoleta)).StatusCode==HttpStatusCode.Conflict,"Dos administradores no sobrescriben una matriz obsoleta");
    var otrosDespues=await db.Permisos.AsNoTracking().Where(p=>p.RolId==rolesPrueba[0]&&!p.Modulo.Codigo.StartsWith("tk")).Select(p=>new{p.Id,p.Version}).ToListAsync();
    Check(otrosAntes.Count==otrosDespues.Count&&otrosAntes.All(a=>otrosDespues.Any(d=>a.Id==d.Id&&a.Version.SequenceEqual(d.Version))),"Matriz conserva permisos de otros módulos");
    Check((await sistemas.GetAsync("/Tickets/Indicadores")).StatusCode==HttpStatusCode.OK,"Administrador de área consulta indicadores autorizados");
    Check(Denied(await sistemas.GetAsync("/Tickets/Indicadores/Exportar")),"Consulta de indicadores no concede exportación");
    Check((await sistemas.GetAsync("/Tickets/Indicadores?areaId="+areaTh.Id)).StatusCode==HttpStatusCode.Forbidden,"Filtro de área no evita restricciones de indicadores");
    Check((await sistemas.GetAsync("/Tickets/Casos/Detalle/"+tickets["TH"])).StatusCode==HttpStatusCode.NotFound,"Administrador de Sistemas no consulta casos ajenos de Talento Humano");
    async Task<HttpResponseMessage> AsignaSistema(int? usuario,int? area=null,int? categoria=null)=>await Post(sistemas,"/Tickets/Casos/Asignar/"+id,new(){["areaId"]=(area??areaSis.Id).ToString(),["categoriaId"]=(categoria??ticket.CategoriaId).ToString(),["prioridadId"]=prioridad.ToString(),["asignadoId"]=usuario?.ToString()??"",["version"]=await Version(id)});
    Check((await AsignaSistema(usuarios[3])).StatusCode==HttpStatusCode.BadRequest,"Asignación rechaza agente autorizado para otra área");
    await db.TkAgentes.Where(a=>a.UsuarioId==usuarios[2]).ExecuteDeleteAsync();
    Check((await AsignaSistema(usuarios[2])).StatusCode==HttpStatusCode.Redirect,"El rol autoriza agentes sin duplicar membresías individuales");
    var thCategoria=await db.TkCategorias.Where(c=>c.AreaId==areaTh.Id).Select(c=>c.Id).FirstAsync();
    Check((await AsignaSistema(usuarios[3],areaTh.Id,thCategoria)).StatusCode==HttpStatusCode.Forbidden,"Transferencia bloqueada fuera de áreas administradas");
    await db.TkAgentes.AddAsync(new TkAgente{AreaId=areaTh.Id,UsuarioId=usuarios[2],Activo=true,Coordina=true});await db.SaveChangesAsync();
    Check((await sistemas.GetAsync("/Tickets/Casos/Detalle/"+tickets["TH"])).StatusCode==HttpStatusCode.NotFound,"Membresía o coordinación individual no amplía el acceso por rol");
    await db.Permisos.Where(p=>p.RolId==rolesPrueba[0]&&p.Modulo.Codigo=="tk.global").ExecuteUpdateAsync(p=>p.SetProperty(x=>x.Consultar,true));
    Check((await sistemas.GetAsync("/Tickets/Casos/Detalle/"+tickets["TH"])).StatusCode==HttpStatusCode.NotFound,"Permiso global de menú no evita la política de áreas");
    matriz=await Matriz();matriz[sis+"PuedeTransferir"]="true";matriz[sis+"Exportar"]="true";matriz[th+"Perfil"]=PerfilesTicket.Administrador;matriz[th+"PuedeAsignar"]="true";matriz[th+"PuedeTransferir"]="true";matriz[th+"VerIndicadores"]="true";
    Check((await Aplicar(matriz)).StatusCode==HttpStatusCode.Redirect,"Administración de dos áreas configurada con transferencia explícita");
    Check((await AsignaSistema(usuarios[3],areaTh.Id,thCategoria)).StatusCode==HttpStatusCode.Redirect,"Transferencia permitida con administración en origen y destino");
    Check((await db.TkTickets.AsNoTracking().SingleAsync(t=>t.Id==id)).AreaId==areaTh.Id,"Transferencia guarda el área y agente autorizados");
    Check((await sistemas.GetAsync("/Tickets/Indicadores?areaId="+areaTh.Id)).StatusCode==HttpStatusCode.OK,"Indicadores habilitados por área adicional");
    Check((await sistemas.GetAsync("/Tickets/Indicadores/Exportar?areaId="+areaTh.Id)).StatusCode==HttpStatusCode.Forbidden,"Permiso de exportación en Sistemas no permite exportar Talento Humano");
    Check((await sistemas.GetAsync("/Tickets/Indicadores/Exportar?areaId="+areaSis.Id)).StatusCode==HttpStatusCode.OK,"Exportación disponible exclusivamente en el área autorizada");
    Check((await AsignaSistema(usuarios[2])).StatusCode==HttpStatusCode.Redirect,"Caso transferido puede regresar al equipo de origen autorizado");
    matriz=await Matriz();matriz[sis+"PuedeTransferir"]="false";matriz[sis+"Exportar"]="false";matriz[sis+"Cancelar"]="false";matriz[th+"Perfil"]=PerfilesTicket.Solicitante;matriz[th+"PuedeAsignar"]="false";matriz[th+"PuedeTransferir"]="false";matriz[th+"VerIndicadores"]="false";
    Check((await Aplicar(matriz)).StatusCode==HttpStatusCode.Redirect,"Permiso de cancelar puede retirarse a un administrador de área");
    Check((await Post(sistemas,"/Tickets/Casos/Estado/"+id,new(){["accion"]="cancelar",["nota"]="Intento sin permiso de cancelación",["version"]=await Version(id)})).StatusCode==HttpStatusCode.Forbidden,"Administración de área no permite cancelar sin autorización");
    matriz=await Matriz();matriz[sis+"VerInternos"]="false";
    Check((await Aplicar(matriz)).StatusCode==HttpStatusCode.Redirect,"Notas internas desactivadas por rol y área");
    Check((await sistemas.GetAsync("/Tickets/Casos/Archivo/"+id+"?adjuntoId="+interna.Id)).StatusCode==HttpStatusCode.NotFound,"Revocación impide descargar adjuntos internos con sesión abierta");
    Check((await Post(sistemas,"/Tickets/Casos/Responder/"+id,new(){["cuerpo"]="Intento interno bloqueado",["interno"]="true",["version"]=await Version(id)})).StatusCode==HttpStatusCode.Forbidden,"Servidor impide registrar notas internas sin permiso");
    Check((await Subir(sistemas,"denegada.png",png,true)).StatusCode==HttpStatusCode.Forbidden,"Servidor impide cargar archivos internos sin permiso");
    matriz=await Matriz();matriz[sis+"Perfil"]=PerfilesTicket.Consulta;matriz[sis+"PuedeAsignar"]="false";matriz[sis+"Cancelar"]="false";
    Check((await Aplicar(matriz)).StatusCode==HttpStatusCode.Redirect,"Perfil de consulta por área guardado");
    Check((await sistemas.GetAsync("/Tickets/Casos/Detalle/"+id)).StatusCode==HttpStatusCode.OK,"Consulta de área permite leer el caso");
    Check((await Post(sistemas,"/Tickets/Casos/Responder/"+id,new(){["cuerpo"]="Intento de escritura de lector",["version"]=await Version(id)})).StatusCode==HttpStatusCode.Forbidden,"Perfil de consulta no responde casos ajenos");
    matriz=await Matriz();matriz[sis+"Perfil"]=PerfilesTicket.Solicitante;matriz[sis+"VerIndicadores"]="false";matriz[sis+"PuedeCrear"]="false";
    Check((await Aplicar(matriz)).StatusCode==HttpStatusCode.Redirect,"Perfil solicitante sin radicación en Sistemas guardado");
    Check((await sistemas.GetAsync("/Tickets/Casos/Detalle/"+id)).StatusCode==HttpStatusCode.NotFound,"Rol solicitante pierde lectura de casos ajenos inmediatamente");
    Check(Denied(await sistemas.GetAsync("/Tickets/Bandeja")),"Navegación de bandeja revocada automáticamente");
    var crearDenegado=await Post(sistemas,"/Tickets/Casos/Registrar",new(){["Titulo"]=tag+" no autorizado",["Descripcion"]="Caso no autorizado",["AreaId"]=areaSis.Id.ToString(),["CategoriaId"]=ticket.CategoriaId.ToString(),["PrioridadId"]=prioridad.ToString()},"/Tickets/Casos/Registrar");
    Check(crearDenegado.StatusCode==HttpStatusCode.Forbidden,"Radicación valida el área en el servidor");
    var crearTh=await Post(sistemas,"/Tickets/Casos/Registrar",new(){["Titulo"]=tag+" propio TH",["Descripcion"]="Solicitud laboral propia",["AreaId"]=areaTh.Id.ToString(),["CategoriaId"]=thCategoria.ToString(),["PrioridadId"]=prioridad.ToString()},"/Tickets/Casos/Registrar");
    Check(crearTh.StatusCode==HttpStatusCode.Redirect,"Mismo rol conserva creación propia en otra área");
    var propioTh=await db.TkTickets.Where(t=>t.Titulo==tag+" propio TH").Select(t=>t.Id).SingleAsync();
    Check((await sistemas.GetAsync("/Tickets/Casos/Detalle/"+propioTh)).StatusCode==HttpStatusCode.OK,"Solicitante consulta su caso de Talento Humano");
    matriz=await Matriz();matriz[th+"Perfil"]=PerfilesTicket.Ninguno;matriz[th+"PuedeCrear"]="false";
    Check((await Aplicar(matriz)).StatusCode==HttpStatusCode.Redirect&&(await sistemas.GetAsync("/Tickets/Casos/Detalle/"+propioTh)).StatusCode==HttpStatusCode.NotFound,"Sin acceso revoca incluso lectura de casos propios del área");
    matriz=await Matriz();matriz[th+"Perfil"]=PerfilesTicket.Solicitante;matriz[th+"PuedeCrear"]="true";matriz["AdministradorGlobal"]="true";
    Check((await Aplicar(matriz)).StatusCode==HttpStatusCode.Redirect&&(await sistemas.GetAsync("/Tickets/Casos/Detalle/"+tickets["TH"])).StatusCode==HttpStatusCode.OK,"Administración global requiere habilitación explícita");
    matriz=await Matriz();matriz["AdministradorGlobal"]="false";matriz[sis+"Perfil"]=PerfilesTicket.Agente;matriz[sis+"PuedeCrear"]="true";matriz[sis+"VerInternos"]="true";matriz[sis+"VerIndicadores"]="true";matriz[sis+"Exportar"]="true";matriz[sis+"Cancelar"]="true";
    Check((await Aplicar(matriz)).StatusCode==HttpStatusCode.Redirect&&(await sistemas.GetAsync("/Tickets/Casos/Detalle/"+tickets["TH"])).StatusCode==HttpStatusCode.NotFound,"Retirar administración global restablece aislamiento de áreas");

    Console.WriteLine("RESULTADO: ticketera y configuración verificadas.");
    if(args.Contains("--visual"))
    {
        var carpeta=Path.Combine(root,"artifacts","tickets");Directory.CreateDirectory(carpeta);var flag=Path.Combine(carpeta,"finalizar-visual.flag");if(File.Exists(flag))File.Delete(flag);
        await File.WriteAllTextAsync(Path.Combine(carpeta,"visual.json"),System.Text.Json.JsonSerializer.Serialize(new{ticket=id,usuario=tag+"solicitante"}));
        Console.WriteLine("VISUAL_LISTO: http://127.0.0.1:5200");
        for(var n=0;n<300&&!File.Exists(flag);n++)await Task.Delay(1000);
    }
}
finally
{
    var ids=await db.TkTickets.Where(t=>t.Titulo.StartsWith(tag)).Select(t=>t.Id).ToListAsync();var adjuntos=await db.TkAdjuntos.Where(a=>ids.Contains(a.TicketId)).ToListAsync();foreach(var a in adjuntos){var ruta=Path.Combine(root,"App_Data","Tickets","Adjuntos",a.Clave);if(File.Exists(ruta))File.Delete(ruta);}
    await db.TkAdjuntos.Where(a=>ids.Contains(a.TicketId)).ExecuteDeleteAsync();await db.TkMensajes.Where(a=>ids.Contains(a.TicketId)).ExecuteDeleteAsync();await db.TkEventos.Where(a=>ids.Contains(a.TicketId)).ExecuteDeleteAsync();await db.TkTickets.Where(t=>ids.Contains(t.Id)).ExecuteDeleteAsync();await db.TkAgentes.Where(a=>usuarios.Contains(a.UsuarioId)).ExecuteDeleteAsync();
    await db.Favoritos.Where(f=>usuarios.Contains(f.UsuarioId)).ExecuteDeleteAsync();await db.Usuarios.Where(u=>usuarios.Contains(u.idCliente)).ExecuteDeleteAsync();await db.Dependencias.Where(x=>x.Id==depId).ExecuteDeleteAsync();await db.Sedes.Where(x=>x.Id==sedeId).ExecuteDeleteAsync();await db.Avisos.Where(x=>x.Id==avisoId).ExecuteDeleteAsync();await db.TkRolesAreas.Where(x=>rolesPrueba.Contains(x.RolId)).ExecuteDeleteAsync();await db.TkPoliticasRol.Where(x=>rolesPrueba.Contains(x.RolId)).ExecuteDeleteAsync();await db.Permisos.Where(x=>rolesPrueba.Contains(x.RolId)).ExecuteDeleteAsync();await db.Roles.Where(x=>rolesPrueba.Contains(x.idRol)).ExecuteDeleteAsync();await app.StopAsync();Console.WriteLine("Datos y archivos temporales retirados; auditoría conservada.");
}
