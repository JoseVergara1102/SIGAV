using System.Net;
using System.Security.Claims;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Hosting;
using Sigav.Areas.Tickets.Models;
using Sigav.Data;
using Sigav.Models;
using Sigav.Models.Navegacion;

var root=Path.GetFullPath(args.FirstOrDefault()??".");
var builder=WebApplication.CreateBuilder(new WebApplicationOptions{ContentRootPath=root,EnvironmentName="Development",ApplicationName=typeof(Sigav.Controllers.CuentaController).Assembly.GetName().Name});
builder.Logging.ClearProviders();builder.WebHost.UseUrls("http://127.0.0.1:5231");builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();builder.Services.AddSeguridadSigav(builder.Configuration);
foreach(var worker in builder.Services.Where(s=>s.ServiceType==typeof(IHostedService)&&s.ImplementationType==typeof(Sigav.Services.TalentoHumano.ComunicacionesTalentoWorker)).ToArray())builder.Services.Remove(worker);
await using var app=builder.Build();app.UseDeveloperExceptionPage();app.UseStaticFiles();app.UseRouting();app.UseAuthentication();app.UseAuthorization();app.MapRutasSigav();
await using var scope=app.Services.CreateAsyncScope();var db=scope.ServiceProvider.GetRequiredService<SigavSeguridadContext>();var conexion=new SqlConnectionStringBuilder(db.Database.GetConnectionString());
if(conexion.InitialCatalog!="SigavSeguridad"||!new[]{"DESKTOP-1PSCFFQ","lpc:DESKTOP-1PSCFFQ"}.Contains(conexion.DataSource))throw new Exception("Solo se permite la base local de trabajo.");
var tag="MS_"+Guid.NewGuid().ToString("N")[..8];var roles=new List<Rol>();var cuentas=new List<Usuario>();var areas=new List<TkArea>();var pruebas=0;
var originales=await db.TkTickets.AsNoTracking().Select(t=>new{t.Id,t.Version}).ToDictionaryAsync(t=>t.Id,t=>Convert.ToHexString(t.Version));
var slaOriginal=JsonSerializer.Serialize(await db.TkSlas.AsNoTracking().OrderBy(s=>s.Id).Select(s=>new{s.Id,s.AreaId,s.PrioridadId,s.RespuestaHoras,s.ResolucionHoras,s.Version}).ToListAsync());
var permisosOriginales=await db.Permisos.CountAsync();
void Check(bool ok,string texto){if(!ok)throw new Exception(texto);Console.WriteLine("OK: "+texto);pruebas++;}
HttpClient Client(Usuario? usuario=null,string? nombreRol=null)
{
    var c=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,CookieContainer=new CookieContainer()}){BaseAddress=new Uri("http://127.0.0.1:5231")};
    if(usuario!=null){var o=app.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(CookieAuthenticationDefaults.AuthenticationScheme);var p=new ClaimsPrincipal(new ClaimsIdentity(new[]{new Claim(ClaimTypes.NameIdentifier,usuario.idCliente.ToString()),new Claim(ClaimTypes.Name,usuario.usuario),new Claim(ClaimTypes.Role,nombreRol??roles.Single(r=>r.idRol==usuario.idRol).nombre),new Claim("credencial",Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(usuario.pass))))},CookieAuthenticationDefaults.AuthenticationScheme));var ticket=new AuthenticationTicket(p,new AuthenticationProperties{ExpiresUtc=DateTimeOffset.UtcNow.AddMinutes(30)},CookieAuthenticationDefaults.AuthenticationScheme);c.DefaultRequestHeaders.Add("Cookie",o.Cookie.Name+"="+o.TicketDataFormat.Protect(ticket));}
    return c;
}
static string Input(string html,string nombre)=>WebUtility.HtmlDecode(Regex.Match(html,"name=\""+Regex.Escape(nombre)+"\"[^>]*value=\"([^\"]*)\"").Groups[1].Value);
async Task<HttpResponseMessage> Post(HttpClient c,string ruta,Dictionary<string,string> campos)
{
    campos["__RequestVerificationToken"]=Input(await c.GetStringAsync("/Cuenta/SeleccionarModulo"),"__RequestVerificationToken");
    var r=await c.PostAsync(ruta,new FormUrlEncodedContent(campos));
    if((int)r.StatusCode>=500)throw new Exception(ruta+" "+await r.Content.ReadAsStringAsync());
    return r;
}
async Task<TkTicket> Ticket(int id)=>await db.TkTickets.AsNoTracking().SingleAsync(t=>t.Id==id);
async Task VerificarPanel(Usuario usuario,int[]? areasPermitidas,bool atencion,string escenario)
{
    await using var servicio=app.Services.CreateAsyncScope();
    var acceso=servicio.ServiceProvider.GetRequiredService<IHttpContextAccessor>();var anterior=acceso.HttpContext;
    TicketPanel panel;
    try
    {
        acceso.HttpContext=new DefaultHttpContext{User=new ClaimsPrincipal(new ClaimsIdentity(new[]{new Claim(ClaimTypes.NameIdentifier,usuario.idCliente.ToString())},"PruebaPanel"))};
        panel=await servicio.ServiceProvider.GetRequiredService<Sigav.Services.Tickets.TicketsService>().Panel();
    }
    finally{acceso.HttpContext=anterior;}
    var consulta=db.TkTickets.AsNoTracking().AsQueryable();
    if(areasPermitidas!=null)consulta=consulta.Where(t=>areasPermitidas.Contains(t.AreaId));
    if(!atencion)consulta=consulta.Where(t=>t.SolicitanteId==usuario.idCliente);
    var esperados=await consulta.ToListAsync();var abiertos=esperados.Where(t=>!EstadosTicket.Final(t.Estado)).ToList();
    var ahora=DateTimeOffset.UtcNow;var local=ahora.ToOffset(TimeSpan.FromHours(-5));var mes=new DateTimeOffset(local.Year,local.Month,1,0,0,0,TimeSpan.FromHours(-5));
    Check(panel.EsAtencion==atencion&&panel.Total==esperados.Count&&panel.Abiertos==abiertos.Count&&panel.Vencidos==abiertos.Count(t=>t.VenceResolucion<ahora)&&panel.Espera==esperados.Count(t=>t.Estado==EstadosTicket.Espera)&&panel.SinAsignar==abiertos.Count(t=>t.AsignadoId==null)&&panel.SinRespuesta==abiertos.Count(t=>t.PrimeraRespuesta==null)&&panel.RespuestaVencida==abiertos.Count(t=>t.PrimeraRespuesta==null&&t.VenceRespuesta<ahora)&&panel.PorVencer==abiertos.Count(t=>t.VenceResolucion>=ahora&&t.VenceResolucion<=ahora.AddHours(24))&&panel.RadicadosMes==esperados.Count(t=>t.Creado>=mes&&t.Creado<=ahora)&&panel.ResueltosMes==esperados.Count(t=>(t.Estado==EstadosTicket.Resuelto||t.Estado==EstadosTicket.Cerrado)&&t.Resuelto>=mes&&t.Resuelto<=ahora),"Todas las cifras del panel respetan el alcance: "+escenario);
    var ids=esperados.Select(t=>t.Id).ToHashSet();var idsAbiertos=abiertos.Select(t=>t.Id).ToHashSet();
    Check(panel.Recientes.Count==Math.Min(8,esperados.Count)&&panel.Prioritarios.Count==Math.Min(6,abiertos.Count)&&panel.Recientes.All(t=>ids.Contains(t.Id))&&panel.Prioritarios.All(t=>idsAbiertos.Contains(t.Id)),"Actividad reciente y seguimiento respetan el alcance: "+escenario);
}
async Task<Dictionary<string,string>> ConVersion(int id,Dictionary<string,string> datos){datos["version"]=Convert.ToBase64String((await Ticket(id)).Version);return datos;}
async Task<HttpResponseMessage> Accion(HttpClient c,int id,string accion)=>await Post(c,"/Tickets/Casos/Estado",await ConVersion(id,new(){["id"]=id.ToString(),["accion"]=accion,["nota"]="Resultado de prueba "+accion}));
async Task<int> Crear(HttpClient c,TkArea area,TkCategoria categoria,int prioridad,string asunto,bool riesgo=false,int impacto=2,int urgencia=2,int? tipo=null)
{
    var r=await Post(c,"/Tickets/Casos/Registrar",new(){["Entrada.Titulo"]=tag+" "+asunto,["Entrada.Descripcion"]="Verificación funcional sin datos personales.",["Entrada.AreaId"]=area.Id.ToString(),["Entrada.CategoriaId"]=categoria.Id.ToString(),["Entrada.PrioridadId"]=prioridad.ToString(),["Entrada.RiesgoAsistencial"]=riesgo.ToString(),["Entrada.Impacto"]=impacto.ToString(),["Entrada.Urgencia"]=urgencia.ToString(),["Entrada.TipoSolicitudId"]=tipo?.ToString()??""});
    Check(r.StatusCode==HttpStatusCode.Redirect,"Radicación compatible: "+asunto);
    return int.Parse(Regex.Match(r.Headers.Location!.ToString(),@"\d+$").Value);
}
async Task<PrioridadServicio> EvaluarAutomatico(HttpClient c,int area,int categoria,int impacto,int situacion,bool alternativa=false,bool riesgo=false,int? tipo=null)
{
    var r=await c.GetAsync($"/Tickets/Casos/Evaluar?areaId={area}&categoriaId={categoria}&impacto={impacto}&situacionServicio={situacion}&alternativaDisponible={alternativa}&riesgo={riesgo}&tipoSolicitudId={tipo}");
    if(r.StatusCode!=HttpStatusCode.OK)throw new Exception(await r.Content.ReadAsStringAsync());
    return JsonSerializer.Deserialize<PrioridadServicio>(await r.Content.ReadAsStringAsync(),new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
}
try
{
    var prioridades=await db.TkPrioridades.AsNoTracking().Where(p=>p.Activa).OrderBy(p=>p.Nivel).ToListAsync();var baja=prioridades.First();var alta=prioridades.Last();
    foreach(var sufijo in new[]{"A","B","C"}){var a=new TkArea{Codigo=tag+sufijo,Nombre=tag+" Área "+sufijo,Activa=true};areas.Add(a);db.TkAreas.Add(a);}
    await db.SaveChangesAsync();var areaA=areas[0];var areaB=areas[1];var areaC=areas[2];
    var catA=new TkCategoria{AreaId=areaA.Id,Nombre="Soporte",Activa=true};var otraA=new TkCategoria{AreaId=areaA.Id,Nombre="General",Activa=true};var catB=new TkCategoria{AreaId=areaB.Id,Nombre="Administrativo privado",Activa=true};var catC=new TkCategoria{AreaId=areaC.Id,Nombre="Restringido",Activa=true};db.TkCategorias.AddRange(catA,otraA,catB,catC);
    foreach(var a in areas)foreach(var p in prioridades)db.TkSlas.Add(new(){AreaId=a.Id,PrioridadId=p.Id,RespuestaHoras=8,ResolucionHoras=48});await db.SaveChangesAsync();
    foreach(var nombre in new[]{"solicitante","coordinador","agente","externo"}){var r=new Rol{nombre=tag+" "+nombre,estado=true};roles.Add(r);db.Roles.Add(r);}await db.SaveChangesAsync();
    var modulos=await db.Modulos.AsNoTracking().Where(m=>new[]{"tk.mis","tk.bandeja","tk.dashboard","cfg.tickets"}.Contains(m.Codigo)).ToListAsync();
    for(var i=0;i<roles.Count;i++)
    {
        var rol=roles[i];foreach(var modulo in modulos.Where(m=>m.Codigo is "tk.mis" or "tk.dashboard"||i is 1 or 2&&m.Codigo=="tk.bandeja"||i==1&&m.Codigo=="cfg.tickets"))db.Permisos.Add(new(){RolId=rol.idRol,ModuloId=modulo.Id,Consultar=true,Crear=i!=2,Editar=true,Anular=true});
        foreach(var a in i==1?new[]{areaA,areaB}:new[]{i==3?areaC:areaA})db.TkRolesAreas.Add(new(){RolId=rol.idRol,AreaId=a.Id,Perfil=i==1?PerfilesTicket.Administrador:i==2?PerfilesTicket.Agente:PerfilesTicket.Solicitante,PuedeCrear=true,PuedeAsignar=i==1,PuedeTransferir=i==1,VerInternos=i==1,VerIndicadores=i==1,Cancelar=i==1});
        var u=new Usuario{usuario=tag+"_"+i,nombre="Prueba mesa de servicios "+i,numeroIdentificacion=tag+i,idTipoIdentificacion=await db.TiposIdentificacion.Select(t=>t.idTipoIdentificacion).FirstAsync(),idRol=rol.idRol,estado=true,fechaRegistro=DateTimeOffset.UtcNow,pass=BCrypt.Net.BCrypt.HashPassword(Guid.NewGuid().ToString("N"))};cuentas.Add(u);db.Usuarios.Add(u);
    }
    foreach(var rol in roles.Take(3))db.TkRolesAreas.Add(new(){RolId=rol.idRol,AreaId=areaC.Id,Perfil=PerfilesTicket.Solicitante,PuedeCrear=true});
    await db.SaveChangesAsync();await app.StartAsync();using var solicitante=Client(cuentas[0]);using var coordinador=Client(cuentas[1]);using var agente=Client(cuentas[2]);using var externo=Client(cuentas[3]);using var anonimo=Client();
    Check((await anonimo.GetAsync("/Tickets/Bandeja/Kanban")).StatusCode==HttpStatusCode.Redirect,"Kanban requiere autenticación");
    Check((await coordinador.GetAsync("/Tickets/Bandeja/Seguimiento")).StatusCode==HttpStatusCode.OK&&(await coordinador.GetAsync("/Tickets/Bandeja/Seguimiento?etapa=gestion&areaId="+areaB.Id)).StatusCode==HttpStatusCode.OK,"Seguimiento de casos disponible para la atención, también con filtros ajenos");
    Check((await solicitante.GetAsync("/Tickets/Bandeja/Seguimiento")).StatusCode==HttpStatusCode.Redirect,"Solicitante sin bandeja no accede al seguimiento");
    Check((await solicitante.GetAsync("/Tickets/Casos/Registrar?codigoArea=NOEXISTE&referencia=PRUEBA")).StatusCode==HttpStatusCode.OK,"Radicar con un área desconocida abre el formulario sin error");
    Check((await solicitante.GetAsync("/Tickets/Bandeja/Kanban")).StatusCode==HttpStatusCode.Redirect,"Solicitante sin bandeja no accede al Kanban");
    var htmlRegistro=await solicitante.GetStringAsync("/Tickets/Casos/Registrar");Check(htmlRegistro.Contains("Entrada.TipoSolicitudId")&&htmlRegistro.Contains("Entrada.RiesgoAsistencial")&&htmlRegistro.Contains("data-ticket-contexto"),"Formulario conserva contexto existente y suma evaluación del servicio");
    var legado=await Crear(solicitante,areaA,otraA,baja.Id,"Acuerdo actual");var ticketLegado=await Ticket(legado);
    Check(ticketLegado.TipoSolicitudId==null&&ticketLegado.Impacto==2&&ticketLegado.VenceRespuesta==ticketLegado.Creado.AddHours(8),"Compatibilidad con tipo opcional y SLA existente en horas");
    Check((await coordinador.GetAsync("/Configuracion/MesaServicio/Integral")).StatusCode==HttpStatusCode.OK,"Configuración de reglas accesible con permiso existente");
    Check((await Post(solicitante,"/Configuracion/MesaServicio/Tipo",new(){["Codigo"]="NO",["Nombre"]="No permitido",["Activo"]="true"})).StatusCode==HttpStatusCode.Redirect,"Solicitante no cambia configuración");
    var reglaGeneral=await Post(coordinador,"/Configuracion/MesaServicio/Regla",new(){["AreaId"]=areaA.Id.ToString(),["PrioridadId"]=baja.Id.ToString(),["RespuestaMinutos"]="30",["ResolucionMinutos"]="300",["Activa"]="true"});Check(reglaGeneral.StatusCode==HttpStatusCode.Redirect&&await db.TkReglasServicio.AnyAsync(r=>r.AreaId==areaA.Id&&r.CategoriaId==null),"Acuerdo general configurable en minutos");
    var reglaEspecifica=await Post(coordinador,"/Configuracion/MesaServicio/Regla",new(){["AreaId"]=areaA.Id.ToString(),["CategoriaId"]=catA.Id.ToString(),["PrioridadId"]=baja.Id.ToString(),["RespuestaMinutos"]="5",["ResolucionMinutos"]="60",["Activa"]="true"});Check(reglaEspecifica.StatusCode==HttpStatusCode.Redirect&&await db.TkReglasServicio.AnyAsync(r=>r.AreaId==areaA.Id&&r.CategoriaId==catA.Id),"Acuerdo específico por categoría");
    await Post(coordinador,"/Configuracion/MesaServicio/Regla",new(){["AreaId"]=areaA.Id.ToString(),["CategoriaId"]=catB.Id.ToString(),["PrioridadId"]=alta.Id.ToString(),["RespuestaMinutos"]="5",["ResolucionMinutos"]="60",["Activa"]="true"});Check(!await db.TkReglasServicio.AnyAsync(r=>r.AreaId==areaA.Id&&r.CategoriaId==catB.Id),"Una categoría ajena no puede formar un acuerdo");
    var tipo=await db.TkTiposSolicitud.AsNoTracking().FirstAsync(t=>t.Codigo=="INCIDENTE");var especifico=await Crear(solicitante,areaA,catA,baja.Id,"SLA específico",tipo:tipo.Id);var te=await Ticket(especifico);
    Check(te.TipoSolicitudId==tipo.Id&&te.RespuestaObjetivoMinutos==5&&te.VenceRespuesta==te.Creado.AddMinutes(5)&&te.VenceResolucion==te.Creado.AddMinutes(60),"El acuerdo específico prevalece y fija los vencimientos exactos");
    var general=await Crear(solicitante,areaA,otraA,baja.Id,"SLA general");Check((await Ticket(general)).RespuestaObjetivoMinutos==30,"Se aplica acuerdo general cuando no hay uno específico");
    Check((await Ticket(legado)).VenceRespuesta==ticketLegado.VenceRespuesta,"Parametrizar no modifica los plazos de casos existentes");
    await Post(coordinador,"/Configuracion/MesaServicio/Matriz",new(){["AreaId"]=areaA.Id.ToString(),["Impacto"]="3",["Urgencia"]="3",["PrioridadId"]=alta.Id.ToString(),["Activa"]="true"});
    var calculado=await Crear(solicitante,areaA,catA,baja.Id,"Matriz",impacto:3,urgencia:3);Check((await Ticket(calculado)).PrioridadId==alta.Id,"El servidor aplica la matriz por encima de la prioridad enviada");
    var riesgo=await Crear(solicitante,areaA,catA,baja.Id,"Riesgo",riesgo:true,impacto:1,urgencia:1);Check((await Ticket(riesgo)).PrioridadId==alta.Id,"El riesgo asistencial eleva la prioridad independientemente de la matriz");
    var preview=await solicitante.GetAsync($"/Tickets/Casos/Evaluar?areaId={areaA.Id}&categoriaId={catA.Id}&prioridadId={baja.Id}&impacto=2&urgencia=2");using(var j=JsonDocument.Parse(await preview.Content.ReadAsStringAsync()))Check(preview.StatusCode==HttpStatusCode.OK&&j.RootElement.GetProperty("respuestaMinutos").GetInt32()==5,"Previsualización coincide con el cálculo definitivo");
    Check((await externo.GetAsync($"/Tickets/Casos/Evaluar?areaId={areaA.Id}&categoriaId={catA.Id}&prioridadId={baja.Id}")).StatusCode==HttpStatusCode.Forbidden,"La previsualización respeta permisos del área");
    foreach(var (situacion,alternativa,urgencia) in new[]{(1,false,1),(1,true,1),(2,false,2),(2,true,1),(3,false,3),(3,true,2)})
    {
        for(var impacto=1;impacto<=3;impacto++)
        {
            var evaluacion=await EvaluarAutomatico(coordinador,areaB.Id,catB.Id,impacto,situacion,alternativa);
            Check(evaluacion.Automatica&&evaluacion.Calculada&&evaluacion.Impacto==impacto&&evaluacion.Urgencia==urgencia&&evaluacion.RespuestaMinutos==480&&evaluacion.ResolucionMinutos==2880&&evaluacion.RespuestaEstimada<evaluacion.ResolucionEstimada&&!string.IsNullOrWhiteSpace(evaluacion.Motivo),$"Cálculo automático: estado {situacion}, alternativa {alternativa}, impacto {impacto}, urgencia {urgencia}");
        }
    }
    var programable=await EvaluarAutomatico(coordinador,areaB.Id,catB.Id,1,1);
    var detenido=await EvaluarAutomatico(coordinador,areaB.Id,catB.Id,3,3);
    Check(programable.PrioridadId==baja.Id&&detenido.PrioridadId==alta.Id,"Sin matriz institucional, el alcance y la urgencia determinan las prioridades extremas");
    var matrizAuto=await EvaluarAutomatico(solicitante,areaA.Id,catA.Id,3,3);
    Check(matrizAuto.PrioridadId==alta.Id&&matrizAuto.Motivo.Contains("matriz configurada"),"La matriz institucional prevalece en el cálculo automático");
    var riesgoAuto=await EvaluarAutomatico(solicitante,areaA.Id,catA.Id,1,1,true,true);
    Check(riesgoAuto.Urgencia==3&&riesgoAuto.PrioridadId==alta.Id&&riesgoAuto.RiesgoAsistencial,"El riesgo eleva urgencia y prioridad aunque exista alternativa y el servicio funcione");
    var emergencia=await db.TkTiposSolicitud.AsNoTracking().SingleAsync(t=>t.Codigo=="EMERGENCIA");
    var emergenciaAuto=await EvaluarAutomatico(solicitante,areaA.Id,catA.Id,1,1,true,false,emergencia.Id);
    Check(emergenciaAuto.Urgencia==3&&emergenciaAuto.PrioridadId==alta.Id&&!emergenciaAuto.RiesgoAsistencial,"Una emergencia eleva la atención sin inventar riesgo asistencial");
    Check((await externo.GetAsync($"/Tickets/Casos/Evaluar?areaId={areaA.Id}&categoriaId={catA.Id}&impacto=2&situacionServicio=3")).StatusCode==HttpStatusCode.Forbidden,"El cálculo automático respeta el acceso al área");
    Check((await solicitante.GetAsync($"/Tickets/Casos/Evaluar?areaId={areaA.Id}&categoriaId={catA.Id}&impacto=2&situacionServicio=4")).StatusCode==HttpStatusCode.BadRequest,"El servidor rechaza estados de servicio inexistentes");
    var antesGuardar=await EvaluarAutomatico(coordinador,areaB.Id,catB.Id,2,3);
    var guardarAuto=await Post(coordinador,"/Tickets/Casos/Registrar",new(){["Entrada.Titulo"]=tag+" Caso automático",["Entrada.Descripcion"]="Servicio detenido sin alternativa de operación.",["Entrada.AreaId"]=areaB.Id.ToString(),["Entrada.CategoriaId"]=catB.Id.ToString(),["Entrada.Impacto"]="2",["Entrada.SituacionServicio"]="3",["Entrada.PrioridadId"]=baja.Id.ToString(),["Entrada.Urgencia"]="1"});
    Check(guardarAuto.StatusCode==HttpStatusCode.Redirect,"La radicación automática no necesita que el usuario elija urgencia o prioridad");
    var idAuto=int.Parse(Regex.Match(guardarAuto.Headers.Location!.ToString(),@"\d+$").Value);var creadoAuto=await Ticket(idAuto);
    Check(creadoAuto.Urgencia==antesGuardar.Urgencia&&creadoAuto.PrioridadId==antesGuardar.PrioridadId&&creadoAuto.VenceRespuesta==creadoAuto.Creado.AddMinutes(antesGuardar.RespuestaMinutos)&&creadoAuto.VenceResolucion==creadoAuto.Creado.AddMinutes(antesGuardar.ResolucionMinutos),"El servidor recalcula urgencia, prioridad y plazos e ignora resultados manipulados");
    Check(await db.TkEventos.AnyAsync(e=>e.TicketId==idAuto&&e.Detalle.Contains("Evaluación automática")&&e.Detalle.Contains("sin alternativa")||e.TicketId==idAuto&&e.Detalle.Contains("Evaluación automática")&&e.Detalle.Contains("no disponible")),"La evaluación automática conserva los hechos y el motivo en el historial");
    var recibir=await Post(agente,"/Tickets/Casos/Recibir",await ConVersion(especifico,new(){["id"]=especifico.ToString()}));var recibido=await Ticket(especifico);
    Check(recibir.StatusCode==HttpStatusCode.Redirect&&recibido.RecibidoPorId==cuentas[2].idCliente&&recibido.AsignadoId==cuentas[2].idCliente&&recibido.PrimeraRespuesta==null,"Recepción asigna al agente y no falsea primera respuesta");
    Check((await Post(agente,"/Tickets/Casos/Recibir",await ConVersion(especifico,new(){["id"]=especifico.ToString()}))).StatusCode==HttpStatusCode.BadRequest,"La recepción no puede duplicarse");
    Check((await Post(solicitante,"/Tickets/Casos/Recibir",await ConVersion(general,new(){["id"]=general.ToString()}))).StatusCode==HttpStatusCode.Forbidden,"El solicitante no confirma recepción técnica");
    var vieja=Convert.ToBase64String(recibido.Version);await Post(agente,"/Tickets/Casos/Responder",await ConVersion(especifico,new(){["id"]=especifico.ToString(),["cuerpo"]="Primera respuesta efectiva."}));
    Check((await Ticket(especifico)).PrimeraRespuesta!=null&&await db.TkEventos.AnyAsync(e=>e.TicketId==especifico&&e.EstadoAnterior==EstadosTicket.Nuevo&&e.EstadoNuevo==EstadosTicket.Atencion),"La respuesta pública registra primera atención y transición estructurada");
    Check((await Post(agente,"/Tickets/Casos/Estado",new(){["id"]=especifico.ToString(),["accion"]="esperar",["nota"]="Versión anterior",["version"]=vieja})).StatusCode==HttpStatusCode.Conflict,"Control de concurrencia conserva las actualizaciones");
    Check((await Post(coordinador,"/Tickets/Casos/Reevaluar",await ConVersion(general,new(){["id"]=general.ToString(),["impacto"]="3",["urgencia"]="3",["riesgo"]="true",["prioridadId"]=baja.Id.ToString(),["motivo"]="Riesgo detectado durante atención"}))).StatusCode==HttpStatusCode.Redirect&&(await Ticket(general)).PrioridadId==alta.Id,"Coordinación puede evaluar riesgo con justificación");
    Check((await Ticket(general)).VenceRespuesta==(await Ticket(general)).Creado.AddHours(8),"Reevaluación conserva origen del SLA en la radicación");
    var privado=await Crear(coordinador,areaB,catB,baja.Id,"Información de otra área");
    Check((await Post(coordinador,"/Tickets/Casos/Relacionar",await ConVersion(legado,new(){["id"]=legado.ToString(),["relacionadoId"]=privado.ToString(),["obligatoria"]="true",["motivo"]="Dependencia de prueba"}))).StatusCode==HttpStatusCode.Redirect,"Dependencia entre áreas con coordinación en ambas");
    var detallePropio=WebUtility.HtmlDecode(await solicitante.GetStringAsync("/Tickets/Casos/Detalle/"+legado));Check(!detallePropio.Contains(tag+" Información de otra área"),"El vínculo no revela título de un caso ajeno al solicitante");
    Check((await Accion(coordinador,legado,"resolver")).StatusCode==HttpStatusCode.BadRequest,"Un principal no se resuelve con dependencias pendientes");
    Check((await Post(coordinador,"/Tickets/Casos/Relacionar",await ConVersion(privado,new(){["id"]=privado.ToString(),["relacionadoId"]=legado.ToString(),["obligatoria"]="true",["motivo"]="Ciclo no permitido"}))).StatusCode==HttpStatusCode.BadRequest,"Las dependencias cíclicas se rechazan");
    Check((await Post(solicitante,"/Tickets/Casos/Relacionar",await ConVersion(general,new(){["id"]=general.ToString(),["relacionadoId"]=privado.ToString(),["motivo"]="Sin autorización"}))).StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.NotFound,"Solicitante no crea relaciones entre casos");
    Check((await coordinador.GetStringAsync($"/Tickets/Casos/BuscarRelacion?id={legado}&buscar={privado}")).Contains(privado.ToString())&&(await externo.GetAsync($"/Tickets/Casos/BuscarRelacion?id={legado}&buscar={privado}")).StatusCode==HttpStatusCode.NotFound,"Búsqueda de vínculos limitada por permisos de caso");
    Check((await Accion(coordinador,privado,"resolver")).StatusCode==HttpStatusCode.Redirect&&(await Accion(coordinador,legado,"resolver")).StatusCode==HttpStatusCode.Redirect,"Principal puede resolverse tras completar la dependencia");
    Check((await Accion(coordinador,privado,"reabrir")).StatusCode==HttpStatusCode.BadRequest,"Reapertura de dependencias exige reabrir primero el principal");
    Check((await Accion(solicitante,legado,"cerrar")).StatusCode==HttpStatusCode.Redirect,"Solicitante conserva confirmación y cierre del caso");
    Check((await Post(solicitante,"/Tickets/Casos/Calificar",await ConVersion(legado,new(){["id"]=legado.ToString(),["valor"]="5",["comentario"]="Atención verificada"}))).StatusCode==HttpStatusCode.Redirect,"Encuesta actual continúa operativa");
    var otro=await Crear(solicitante,areaA,catA,baja.Id,"Vínculo opcional");
    await Post(coordinador,"/Tickets/Casos/Relacionar",await ConVersion(otro,new(){["id"]=otro.ToString(),["relacionadoId"]=riesgo.ToString(),["motivo"]="Misma situación"}));var relacion=await db.TkRelacionesTicket.AsNoTracking().SingleAsync(r=>r.PrincipalId==otro);
    Check((await Post(coordinador,"/Tickets/Casos/RetirarRelacion",await ConVersion(otro,new(){["id"]=otro.ToString(),["relacionId"]=relacion.Id.ToString(),["motivo"]="Se descarta relación"}))).StatusCode==HttpStatusCode.Redirect&&await db.TkRelacionesTicket.AnyAsync(r=>r.Id==relacion.Id&&!r.Activa&&r.RetiradaPorId==cuentas[1].idCliente),"Retiro justificado conserva el registro de la relación");
    var kanban=WebUtility.HtmlDecode(await agente.GetStringAsync("/Tickets/Bandeja/Kanban"));Check(kanban.Contains("ops-kanban")&&kanban.Contains(tag+" SLA específico")&&!kanban.Contains(tag+" Información de otra área"),"Kanban conserva aislamiento de áreas");
    // La campana conserva avisos de casos sin asignar aunque la bandeja esté filtrada.
    var mios=WebUtility.HtmlDecode(await agente.GetStringAsync("/Tickets/Bandeja/Kanban?mios=true"));
    var tarjetas=string.Join("",Regex.Matches(mios,@"<a\b[^>]*class=""ops-kanban-ticket\b[^""]*""[^>]*>.*?</a>",RegexOptions.Singleline).Select(m=>m.Value));
    Check(tarjetas.Contains(tag+" SLA específico")&&!tarjetas.Contains(tag+" Matriz"),"Kanban filtra asignados al técnico actual");
    var listaMios=WebUtility.HtmlDecode(await agente.GetStringAsync("/Tickets/Bandeja?mios=true"));
    var filas=Regex.Match(listaMios,@"<tbody>.*?</tbody>",RegexOptions.Singleline).Value;
    Check(filas.Contains(tag+" SLA específico")&&!filas.Contains(tag+" Matriz"),"La lista conserva el filtro de asignados a mí");
    var filtrado=await agente.GetStringAsync($"/Tickets/Bandeja/Kanban?mios=true&areaId={areaA.Id}&buscar={Uri.EscapeDataString(tag)}");
    var listaUrl=WebUtility.HtmlDecode(Regex.Match(filtrado,@"<a\b[^>]*href=""([^""]*)""[^>]*>Vista de lista</a>").Groups[1].Value);
    Check(listaUrl.Contains("mios=True",StringComparison.OrdinalIgnoreCase)&&listaUrl.Contains("areaId="+areaA.Id)&&listaUrl.Contains("buscar="+tag),"Cambiar del tablero a la lista conserva área, búsqueda y asignación");
    var guardarKb=await Post(coordinador,"/Tickets/Conocimiento/Editar",new(){["AreaId"]=areaA.Id.ToString(),["CategoriaId"]=catA.Id.ToString(),["Titulo"]=tag+" Guía",["Contenido"]="Instrucciones generales <script>alert(1)</script>",["Estado"]="Borrador"});Check(guardarKb.StatusCode==HttpStatusCode.Redirect,"Coordinador crea borradores de conocimiento");
    var articulo=await db.TkConocimientos.AsNoTracking().SingleAsync(k=>k.AreaId==areaA.Id);Check((await solicitante.GetAsync("/Tickets/Conocimiento/Detalle/"+articulo.Id)).StatusCode==HttpStatusCode.NotFound,"Los borradores no se publican a solicitantes");
    await Post(coordinador,"/Tickets/Conocimiento/Editar",new(){["Id"]=articulo.Id.ToString(),["Version"]=Convert.ToBase64String(articulo.Version),["AreaId"]=areaA.Id.ToString(),["CategoriaId"]=catA.Id.ToString(),["Titulo"]=articulo.Titulo,["Contenido"]=articulo.Contenido,["Estado"]="Publicado"});
    var kb=await solicitante.GetStringAsync("/Tickets/Conocimiento/Detalle/"+articulo.Id);Check(kb.Contains("&lt;script&gt;")&&!kb.Contains("<script>alert(1)</script>"),"Las soluciones se muestran como texto seguro");
    Check((await externo.GetAsync("/Tickets/Conocimiento/Detalle/"+articulo.Id)).StatusCode==HttpStatusCode.NotFound,"La base de conocimiento respeta las áreas autorizadas");
    Check((await Post(solicitante,"/Tickets/Conocimiento/Editar",new(){["AreaId"]=areaA.Id.ToString(),["Titulo"]="No permitido",["Contenido"]="Contenido",["Estado"]="Publicado"})).StatusCode==HttpStatusCode.Forbidden,"Solicitantes no publican soluciones");
    Check((await solicitante.GetStringAsync("/Tickets/Conocimiento?buscar=NoExiste"+tag)).Contains("No hay artículos"),"Búsqueda de conocimiento filtra resultados en el servidor");
    Check((await Post(coordinador,"/Tickets/Conocimiento/Editar",new(){["Id"]=articulo.Id.ToString(),["Version"]=Convert.ToBase64String(articulo.Version),["AreaId"]=areaA.Id.ToString(),["Titulo"]=articulo.Titulo,["Contenido"]="Edición obsoleta",["Estado"]="Publicado"})).StatusCode==HttpStatusCode.Conflict,"Una edición obsoleta no sobrescribe conocimiento publicado");
    articulo=await db.TkConocimientos.AsNoTracking().SingleAsync(k=>k.Id==articulo.Id);
    Check((await Post(coordinador,"/Tickets/Conocimiento/Editar",new(){["Id"]=articulo.Id.ToString(),["Version"]=Convert.ToBase64String(articulo.Version),["AreaId"]=areaA.Id.ToString(),["CategoriaId"]=catA.Id.ToString(),["Titulo"]=articulo.Titulo,["Contenido"]=articulo.Contenido,["Estado"]="Archivado"})).StatusCode==HttpStatusCode.Redirect,"Coordinación puede archivar un artículo");
    Check((await solicitante.GetAsync("/Tickets/Conocimiento/Detalle/"+articulo.Id)).StatusCode==HttpStatusCode.NotFound&&(await coordinador.GetAsync("/Tickets/Conocimiento/Detalle/"+articulo.Id)).StatusCode==HttpStatusCode.OK,"Los artículos archivados quedan disponibles solo para coordinación");
    Check((await coordinador.PostAsync("/Tickets/Casos/Recibir",new FormUrlEncodedContent(new Dictionary<string,string>{["id"]=otro.ToString(),["version"]=Convert.ToBase64String((await Ticket(otro)).Version)}))).StatusCode==HttpStatusCode.BadRequest,"Se exige antifalsificación en las nuevas operaciones");
    var personalCoordinador=await Crear(coordinador,areaC,catC,baja.Id,"Solicitud personal del coordinador a otra área");
    var personalAgente=await Crear(externo,areaC,catC,baja.Id,"Solicitud personal del agente a otra área");
    await db.TkTickets.Where(t=>t.Id==personalAgente).ExecuteUpdateAsync(s=>s.SetProperty(t=>t.SolicitanteId,cuentas[2].idCliente));
    var personalSolicitante=await Crear(solicitante,areaC,catC,baja.Id,"Solicitud personal del solicitante a otra área");
    await db.TkTickets.Where(t=>t.Id==personalCoordinador||t.Id==personalAgente||t.Id==personalSolicitante).ExecuteUpdateAsync(s=>s.SetProperty(t=>t.Estado,EstadosTicket.Espera).SetProperty(t=>t.Creado,DateTimeOffset.UtcNow.AddDays(-3)).SetProperty(t=>t.VenceRespuesta,DateTimeOffset.UtcNow.AddDays(-2)).SetProperty(t=>t.VenceResolucion,DateTimeOffset.UtcNow.AddDays(-1)));
    await VerificarPanel(cuentas[1],[areaA.Id,areaB.Id],true,"coordinación de dos áreas excluye sus solicitudes personales a otra área");
    await VerificarPanel(cuentas[2],[areaA.Id],true,"agente de una sola área excluye sus solicitudes personales a otra área");
    await VerificarPanel(cuentas[0],[areaA.Id,areaC.Id],false,"solicitante conserva únicamente sus casos");
    var htmlPanel=WebUtility.HtmlDecode(await agente.GetStringAsync("/Tickets/Panel"));
    var tablasPanel=string.Join("",Regex.Matches(htmlPanel,@"<tbody>.*?</tbody>",RegexOptions.Singleline).Select(m=>m.Value));
    Check(htmlPanel.Contains("Áreas de atención:")&&htmlPanel.Contains(areaA.Nombre)&&!tablasPanel.Contains("Solicitud personal")&&!tablasPanel.Contains(tag+" Información de otra área"),"El panel HTTP muestra el área autorizada y sus tablas no incluyen casos de otras áreas");
    Check(WebUtility.HtmlDecode(await coordinador.GetStringAsync("/Tickets/Casos")).Contains("Solicitud personal del coordinador"),"Mis solicitudes conserva los tickets personales fuera del área de atención");
    var permisoGlobal=new PermisoRol{RolId=roles[1].idRol,ModuloId=await db.Modulos.Where(m=>m.Codigo=="tk.global").Select(m=>m.Id).SingleAsync(),Consultar=true};db.Permisos.Add(permisoGlobal);await db.SaveChangesAsync();
    await VerificarPanel(cuentas[1],[areaA.Id,areaB.Id],true,"un permiso de menú global sin política global no amplía el panel");
    var politicaGlobal=new TkPoliticaRol{RolId=roles[1].idRol,AdministradorGlobal=true,Configurado=true};db.TkPoliticasRol.Add(politicaGlobal);await db.SaveChangesAsync();
    await VerificarPanel(cuentas[1],null,true,"administración global explícita conserva todas las áreas");
    politicaGlobal.AdministradorGlobal=false;await db.SaveChangesAsync();
    await VerificarPanel(cuentas[1],[areaA.Id,areaB.Id],true,"retirar administración global restablece el aislamiento");
    // Eliminación definitiva: cuenta temporal con el rol Administrador; el rol institucional no se agrega a la limpieza.
    var cuentaAdmin=new Usuario{usuario=tag+"_admin",nombre="Prueba administrador",numeroIdentificacion=tag+"adm",idTipoIdentificacion=cuentas[0].idTipoIdentificacion,idRol=await db.Roles.Where(r=>r.nombre=="Administrador").Select(r=>r.idRol).SingleAsync(),estado=true,fechaRegistro=DateTimeOffset.UtcNow,pass=BCrypt.Net.BCrypt.HashPassword(Guid.NewGuid().ToString("N"))};
    await using var permiso=await ParametroEliminacion.Permitir(db.Database.GetConnectionString()!);
    cuentas.Add(cuentaAdmin);db.Usuarios.Add(cuentaAdmin);await db.SaveChangesAsync();using var administrador=Client(cuentaAdmin,"Administrador");
    var carpetaAdjuntos=Path.Combine(root,"App_Data","Tickets","Adjuntos");Directory.CreateDirectory(carpetaAdjuntos);var claveAdjunto=Guid.NewGuid().ToString("N")+".pdf";var rutaAdjunto=Path.Combine(carpetaAdjuntos,claveAdjunto);
    await File.WriteAllTextAsync(rutaAdjunto,"%PDF-prueba");
    try
    {
        db.TkAdjuntos.Add(new(){TicketId=legado,AutorId=cuentas[0].idCliente,Nombre="prueba.pdf",Clave=claveAdjunto,Tipo="application/pdf",Bytes=11,Sha256=""});await db.SaveChangesAsync();
        Check(!(await coordinador.GetStringAsync("/Tickets/Casos/Detalle/"+legado)).Contains("Casos/Eliminar/")&&(await administrador.GetStringAsync("/Tickets/Casos/Detalle/"+legado)).Contains("Casos/Eliminar/"),"Solo el Administrador ve la opción de eliminar");
        foreach(var c in new[]{solicitante,agente,coordinador}){var r=await Post(c,"/Tickets/Casos/Eliminar",await ConVersion(legado,new(){["id"]=legado.ToString()}));Check((r.StatusCode==HttpStatusCode.Forbidden||r.Headers.Location?.ToString().Contains("AccesoDenegado")==true)&&await db.TkTickets.AnyAsync(t=>t.Id==legado),"El servidor impide eliminar a otros roles");}
        await permiso.Cambiar("N");var bloqueado=await Post(administrador,"/Tickets/Casos/Eliminar",await ConVersion(legado,new(){["id"]=legado.ToString()}));
        Check(bloqueado.Headers.Location?.ToString().Contains("AccesoDenegado")==true&&await db.TkTickets.AnyAsync(t=>t.Id==legado)&&!(await administrador.GetStringAsync("/Tickets/Casos/Detalle/"+legado)).Contains("Casos/Eliminar/"),"Con el parámetro en N el Administrador no ve ni ejecuta la eliminación de tickets");await permiso.Cambiar("S");
        Check((await Post(administrador,"/Tickets/Casos/Eliminar",new(){["id"]=legado.ToString(),["version"]=Convert.ToBase64String(new byte[8])})).StatusCode==HttpStatusCode.Conflict&&File.Exists(rutaAdjunto),"Eliminar exige la versión vigente");
        var borrado=await Post(administrador,"/Tickets/Casos/Eliminar",await ConVersion(legado,new(){["id"]=legado.ToString()}));
        Check(borrado.StatusCode==HttpStatusCode.Redirect&&borrado.Headers.Location!.ToString().Contains("/Tickets/Bandeja")&&!await db.TkTickets.AnyAsync(t=>t.Id==legado),"Administrador elimina un caso cerrado con historial");
        Check(!await db.TkMensajes.AnyAsync(m=>m.TicketId==legado)&&!await db.TkEventos.AnyAsync(e=>e.TicketId==legado)&&!await db.TkAdjuntos.AnyAsync(x=>x.TicketId==legado)&&!await db.TkRelacionesTicket.AnyAsync(r=>r.PrincipalId==legado||r.RelacionadoId==legado)&&!File.Exists(rutaAdjunto),"No quedan mensajes, eventos, adjuntos, relaciones ni archivos");
        Check(await db.TkTickets.AnyAsync(t=>t.Id==privado)&&await db.TkEventos.AnyAsync(e=>e.TicketId==privado&&e.Detalle.Contains("eliminado por administración")),"El caso vinculado se conserva y registra el retiro");
        Check(await db.Auditoria.AnyAsync(x=>x.Entidad=="TkTicket"&&x.Operacion=="Deleted"&&x.Registro==legado.ToString()&&x.Usuario==cuentaAdmin.usuario),"La auditoría identifica quién eliminó el caso");
        Check((await administrador.GetAsync("/Tickets/Bandeja")).StatusCode==HttpStatusCode.OK&&(await administrador.GetAsync("/Tickets/Casos/Detalle/"+legado)).StatusCode==HttpStatusCode.NotFound,"La bandeja sigue disponible y el caso ya no existe");
    }
    finally{if(File.Exists(rutaAdjunto))File.Delete(rutaAdjunto);}
    Check((await db.TkTickets.AsNoTracking().Where(t=>originales.Keys.Contains(t.Id)).Select(t=>new{t.Id,t.Version}).ToListAsync()).All(t=>originales[t.Id]==Convert.ToHexString(t.Version)),"Ningún caso institucional existente fue modificado");
    var areasIds=areas.Select(a=>a.Id).ToArray();Check(slaOriginal==JsonSerializer.Serialize(await db.TkSlas.AsNoTracking().Where(s=>!areasIds.Contains(s.AreaId)).OrderBy(s=>s.Id).Select(s=>new{s.Id,s.AreaId,s.PrioridadId,s.RespuestaHoras,s.ResolucionHoras,s.Version}).ToListAsync()),"SLA institucionales previos conservados íntegramente");
    Console.WriteLine($"RESULTADO: {pruebas} comprobaciones correctas.");
    if(args.Contains("--visual"))
    {
        var folder=Path.Combine(root,"artifacts","mesa-servicios-ui");Directory.CreateDirectory(folder);var stop=Path.Combine(folder,"detener");if(File.Exists(stop))File.Delete(stop);
        var cfg=app.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(CookieAuthenticationDefaults.AuthenticationScheme);
        var usuario=cuentas[1];var principal=new ClaimsPrincipal(new ClaimsIdentity(new[]{new Claim(ClaimTypes.NameIdentifier,usuario.idCliente.ToString()),new Claim(ClaimTypes.Name,usuario.usuario),new Claim(ClaimTypes.Role,roles[1].nombre),new Claim("credencial",Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(usuario.pass))))},CookieAuthenticationDefaults.AuthenticationScheme));
        var cookie=cfg.TicketDataFormat.Protect(new AuthenticationTicket(principal,new AuthenticationProperties{ExpiresUtc=DateTimeOffset.UtcNow.AddMinutes(30)},CookieAuthenticationDefaults.AuthenticationScheme));
        await File.WriteAllTextAsync(Path.Combine(folder,"sesion.json"),JsonSerializer.Serialize(new{cookie=cfg.Cookie.Name,value=cookie,ticket=general,tag,area=areaA.Id,categoria=catA.Id,baja=baja.Id}));
        Console.WriteLine("VISUAL_LISTO: http://127.0.0.1:5231");for(var n=0;n<600&&!File.Exists(stop);n++)await Task.Delay(1000);File.Delete(Path.Combine(folder,"sesion.json"));if(File.Exists(stop))File.Delete(stop);
    }
}
finally
{
    await app.StopAsync();db.ChangeTracker.Clear();var areaIds=areas.Select(a=>a.Id).Where(id=>id>0).ToArray();var userIds=cuentas.Select(u=>u.idCliente).Where(id=>id>0).ToArray();var rolIds=roles.Select(r=>r.idRol).Where(id=>id>0).ToArray();var tickets=await db.TkTickets.Where(t=>areaIds.Contains(t.AreaId)).Select(t=>t.Id).ToArrayAsync();
    await db.TkRelacionesTicket.Where(r=>tickets.Contains(r.PrincipalId)||tickets.Contains(r.RelacionadoId)).ExecuteDeleteAsync();await db.TkAdjuntos.Where(a=>tickets.Contains(a.TicketId)).ExecuteDeleteAsync();await db.TkMensajes.Where(a=>tickets.Contains(a.TicketId)).ExecuteDeleteAsync();await db.TkEventos.Where(a=>tickets.Contains(a.TicketId)).ExecuteDeleteAsync();await db.TkTickets.Where(t=>tickets.Contains(t.Id)).ExecuteDeleteAsync();
    await db.TkConocimientos.Where(c=>areaIds.Contains(c.AreaId)).ExecuteDeleteAsync();await db.TkMatrizPrioridades.Where(c=>areaIds.Contains(c.AreaId)).ExecuteDeleteAsync();await db.TkReglasServicio.Where(c=>areaIds.Contains(c.AreaId)).ExecuteDeleteAsync();await db.TkSlas.Where(c=>areaIds.Contains(c.AreaId)).ExecuteDeleteAsync();await db.TkAgentes.Where(a=>areaIds.Contains(a.AreaId)).ExecuteDeleteAsync();await db.TkRolesAreas.Where(r=>rolIds.Contains(r.RolId)).ExecuteDeleteAsync();await db.TkPoliticasRol.Where(r=>rolIds.Contains(r.RolId)).ExecuteDeleteAsync();await db.TkCategorias.Where(c=>areaIds.Contains(c.AreaId)).ExecuteDeleteAsync();await db.TkAreas.Where(a=>areaIds.Contains(a.Id)).ExecuteDeleteAsync();
    await db.Favoritos.Where(f=>userIds.Contains(f.UsuarioId)).ExecuteDeleteAsync();await db.Usuarios.Where(u=>userIds.Contains(u.idCliente)).ExecuteDeleteAsync();await db.Permisos.Where(p=>rolIds.Contains(p.RolId)).ExecuteDeleteAsync();await db.Roles.Where(r=>rolIds.Contains(r.idRol)).ExecuteDeleteAsync();
    Check(await db.Permisos.CountAsync()==permisosOriginales,"Permisos institucionales conservados tras retirar las pruebas");Console.WriteLine("Datos temporales retirados; auditoría conservada.");
}
