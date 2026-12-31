using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Hosting;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Areas.Calidad.Controllers;
using Sigav.Areas.Calidad.Models;
using Sigav.Areas.Tickets.Models;
using Sigav.Data;
using Sigav.Models;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services;
using Sigav.Services.ActivoFijo;
using Sigav.Services.Tickets;

var root=Path.GetFullPath(args.FirstOrDefault()??".");
var builder=WebApplication.CreateBuilder(new WebApplicationOptions{ContentRootPath=root,EnvironmentName="Development",ApplicationName=typeof(TkTicket).Assembly.GetName().Name});
builder.Logging.ClearProviders();builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();builder.Services.AddSeguridadSigav(builder.Configuration);
builder.WebHost.UseUrls("http://127.0.0.1:0");
foreach(var worker in builder.Services.Where(s=>s.ServiceType==typeof(IHostedService)&&s.ImplementationType==typeof(Sigav.Services.TalentoHumano.ComunicacionesTalentoWorker)).ToArray())builder.Services.Remove(worker);
builder.Configuration["ActivoFijo:RutaDocumentos"]=Path.Combine(root,"artifacts","integracion-mesa-evidencias");
await using var app=builder.Build();app.MapRutasSigav();await app.StartAsync();await using var scope=app.Services.CreateAsyncScope();var sp=scope.ServiceProvider;
var db=sp.GetRequiredService<SigavSeguridadContext>();var access=sp.GetRequiredService<IHttpContextAccessor>();var env=sp.GetRequiredService<IWebHostEnvironment>();
var archivos=sp.GetRequiredService<ArchivoActivoService>();var temporales=new List<AfAdjunto>();var tag="IM"+Guid.NewGuid().ToString("N")[..10];var checks=0;
void Check(bool ok,string texto){if(!ok)throw new Exception(texto);Console.WriteLine("OK: "+texto);checks++;}
var conexion=new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(db.Database.GetConnectionString());
if(conexion.InitialCatalog!="SigavSeguridad"||!new[]{"DESKTOP-1PSCFFQ","lpc:DESKTOP-1PSCFFQ"}.Contains(conexion.DataSource))throw new Exception("Pruebas exclusivas de la base local.");
await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
async Task Rechaza(Func<Task> accion,string texto)
{
 await tx.CreateSavepointAsync("rechazo");bool rechazo=false;
 try{await accion();}catch(TicketException e)when(e.Status is 400 or 403 or 404 or 409){rechazo=true;}
 finally{await tx.RollbackToSavepointAsync("rechazo");db.ChangeTracker.Clear();}
 Check(rechazo,texto);
}
(TicketsService Tickets,ActivoFijoService Af,NavegacionService Nav,DefaultHttpContext Http) Sesion(Usuario u,string? codigo=null)
{
 var http=new DefaultHttpContext{RequestServices=sp,User=new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier,u.idCliente.ToString()),new Claim(ClaimTypes.Name,u.usuario)],"Prueba"))};
 http.Request.RouteValues=new RouteValueDictionary(new{area=codigo==null?"Tickets":"ActivoFijo",controller="Casos"});
 http.Request.Scheme="http";http.Request.Host=new HostString("localhost");
 http.SetEndpoint(new Endpoint(_=>Task.CompletedTask,new EndpointMetadataCollection(),"Ticket de prueba"));
 if(codigo!=null)http.SetEndpoint(new Endpoint(_=>Task.CompletedTask,new EndpointMetadataCollection(new ModuloAttribute(SincronizacionGestion.Prefijo(codigo)!)),"Especialidad de prueba"));
 access.HttpContext=http;var nav=new NavegacionService(db,access);return(new(db,nav,env),new(db,nav,new ContextoAf(access)),nav,http);
}
Task<TkTicket> T(int id)=>db.TkTickets.AsNoTracking().SingleAsync(t=>t.Id==id);
Task<AfMantenimiento> O(int id)=>db.AfMantenimientos.AsNoTracking().SingleAsync(o=>o.Id==id);
string V(byte[] bytes)=>Convert.ToBase64String(bytes);
async Task<string> Pagina(string ruta,object model,DefaultHttpContext http,string controlador,string accionNombre)
{
 // Cada página usa servicios propios de su sesión, como una petición real, sobre el mismo contexto transaccional.
 var propio=new NavegacionService(db,access);http.RequestServices=new ServiciosPagina(sp,new(){[typeof(NavegacionService)]=propio,[typeof(TicketsService)]=new TicketsService(db,propio,env),[typeof(Sigav.Services.TalentoHumano.BusquedaColaboradoresService)]=new Sigav.Services.TalentoHumano.BusquedaColaboradoresService(db,propio)});
 var datos=new RouteData();datos.Values["area"]="Tickets";datos.Values["controller"]=controlador;datos.Values["action"]=accionNombre;
 var accion=new ActionContext(http,datos,new ControllerActionDescriptor{ControllerName=controlador,ActionName=accionNombre});var vista=sp.GetRequiredService<IRazorViewEngine>().GetView(null,ruta,false);
 using var texto=new StringWriter();await vista.View!.RenderAsync(new ViewContext(accion,vista.View,new ViewDataDictionary(new EmptyModelMetadataProvider(),new ModelStateDictionary()){Model=model},new TempDataDictionary(http,sp.GetRequiredService<ITempDataProvider>()),texto,new HtmlHelperOptions()));return System.Net.WebUtility.HtmlDecode(texto.ToString());
}
async Task<string> Render(GestionIntegradaTicket model,DefaultHttpContext http)
{
 var ruta=new RouteData();ruta.Values["area"]="Tickets";ruta.Values["controller"]="Casos";ruta.Values["action"]="Detalle";
 var accion=new ActionContext(http,ruta,new ControllerActionDescriptor{ControllerName="Casos",ActionName="Detalle"});var vista=sp.GetRequiredService<IRazorViewEngine>().GetView(null,"~/Areas/Tickets/Views/Casos/_GestionIntegrada.cshtml",false);
 using var texto=new StringWriter();await vista.View!.RenderAsync(new ViewContext(accion,vista.View,new ViewDataDictionary(new EmptyModelMetadataProvider(),new ModelStateDictionary()){Model=model},new TempDataDictionary(http,sp.GetRequiredService<ITempDataProvider>()),texto,new HtmlHelperOptions()));return texto.ToString();
}
try
{
 await InicializadorIntegracionMesa.Preparar(db,root);var antes=await db.TkCategorias.CountAsync();var rolesAntes=await db.TkRolesAreas.CountAsync();await InicializadorIntegracionMesa.Preparar(db,root);
 Check(antes==await db.TkCategorias.CountAsync()&&rolesAntes==await db.TkRolesAreas.CountAsync(),"La instalación repetida conserva catálogos, perfiles y vínculos históricos");
 var areas=await db.TkAreas.Where(a=>new[]{"SIS","MNT","BIO","CAL","TH"}.Contains(a.Codigo)).ToDictionaryAsync(a=>a.Codigo);
 Check(areas.Count==5,"Las cinco áreas institucionales están disponibles");
 Check(await db.CalVinculos.AllAsync(v=>!v.Sincronizar),"Los vínculos históricos de evidencia no se convierten automáticamente en gestiones");
 var usuarios=new Dictionary<string,Usuario>();var tipo=await db.TiposIdentificacion.Select(t=>t.idTipoIdentificacion).FirstAsync();
 foreach(var item in new[]{("SIS","Coordinador de Sistemas"),("MNT","Mantenimiento"),("BIO","Biomédica"),("CAL","Calidad"),("TH","Talento Humano")})
 {
  var original=await db.Roles.SingleAsync(r=>r.nombre==item.Item2);var rol=new Rol{nombre=tag+item.Item1,estado=true};db.Roles.Add(rol);await db.SaveChangesAsync();
  var permisos=await db.Permisos.AsNoTracking().Where(p=>p.RolId==original.idRol).ToListAsync();
  db.Permisos.AddRange(permisos.Select(p=>new PermisoRol{RolId=rol.idRol,ModuloId=p.ModuloId,Consultar=p.Consultar,Crear=p.Crear,Editar=p.Editar,Eliminar=p.Eliminar,Aprobar=p.Aprobar,Anular=p.Anular,Exportar=p.Exportar,Imprimir=p.Imprimir}));
  db.TkRolesAreas.Add(new(){RolId=rol.idRol,AreaId=areas[item.Item1].Id,Perfil=PerfilesTicket.Administrador,PuedeCrear=true,PuedeAsignar=true,PuedeTransferir=true,VerInternos=true,VerIndicadores=true,Cancelar=true});
  foreach(var otra in areas.Values.Where(a=>a.Codigo!=item.Item1))db.TkRolesAreas.Add(new(){RolId=rol.idRol,AreaId=otra.Id,Perfil=PerfilesTicket.Solicitante,PuedeCrear=true});
  var u=new Usuario{usuario=tag+item.Item1,nombre="Responsable de prueba "+item.Item1,numeroIdentificacion=tag+item.Item1,idTipoIdentificacion=tipo,idRol=rol.idRol,estado=true,pass="solo-prueba-directa"};usuarios.Add(item.Item1,u);db.Usuarios.Add(u);await db.SaveChangesAsync();
 }
 var calidad=usuarios["CAL"];var pcal=await db.Permisos.SingleAsync(p=>p.RolId==calidad.idRol&&p.Modulo.Codigo=="cal.mejoramiento");pcal.Crear=true;pcal.Editar=true;pcal.Aprobar=true;pcal.Anular=true;
 var tecnico=new Usuario{usuario=tag+"TECNICO",nombre="Técnico de prueba",numeroIdentificacion=tag+"TEC",idTipoIdentificacion=tipo,idRol=usuarios["SIS"].idRol,estado=true,pass="solo-prueba-directa"};db.Usuarios.Add(tecnico);
 var parametros=await db.ParametrosSistema.SingleAsync();parametros.RecibirTickets=true;await db.SaveChangesAsync();
 var prioridad=await db.TkPrioridades.Where(p=>p.Activa&&p.Nombre=="Normal").Select(p=>p.Id).SingleAsync();var solicitante=usuarios["TH"];
 async Task<int> Crear(string codigo)
 {
  var ses=Sesion(solicitante);var categoria=await db.TkCategorias.FirstAsync(c=>c.AreaId==areas[codigo].Id&&c.Activa);
  return await ses.Tickets.Crear(new(){AreaId=areas[codigo].Id,CategoriaId=categoria.Id,PrioridadId=prioridad,Titulo=tag+" solicitud "+codigo,Descripcion="DESCRIPCION_PRIVADA_NO_COPIAR"});
 }
 var equipos=new Dictionary<string,int>();
 foreach(var codigo in new[]{"SIS","MNT","BIO"})
 {
  Sesion(usuarios[codigo]);var especialidad=SincronizacionGestion.Especialidad(codigo)!.Value;
  var categoria=new AfCategoria{Nombre=tag+codigo,Especialidad=especialidad};var ubicacion=new AfUbicacion{Nombre=tag+codigo,Especialidad=especialidad,DependenciaId=await db.Dependencias.Where(d=>d.Activa).Select(d=>d.Id).FirstAsync()};
  var equipo=new AfEquipo{Codigo=tag+codigo,Nombre="Activo de prueba "+codigo,Marca="Prueba",Modelo="Prueba",Categoria=categoria,Ubicacion=ubicacion,Especialidad=especialidad,FechaRegistro=DateTimeOffset.UtcNow,Actualizado=DateTimeOffset.UtcNow};db.AfEquipos.Add(equipo);await db.SaveChangesAsync();equipos[codigo]=equipo.Id;
 }
 var ids=new Dictionary<string,int>();foreach(var codigo in new[]{"SIS","MNT","BIO","CAL"})ids[codigo]=await Crear(codigo);
 foreach(var codigo in ids.Keys)
 {
  var ses=Sesion(usuarios[codigo]);Check((await ses.Tickets.PendientesArea(codigo)).Any(t=>t.Id==ids[codigo]),codigo+" recibe su solicitud en el módulo del área");
  foreach(var otra in ids.Keys.Where(c=>c!=codigo))await Rechaza(()=>Sesion(usuarios[codigo]).Tickets.Obtener(ids[otra]),codigo+" no abre solicitudes ajenas de "+otra);
 }
 foreach(var codigo in new[]{"MNT","BIO","SIS"})
 {
  var usuario=usuarios[codigo];var id=ids[codigo];var otro=codigo=="SIS"?"BIO":"SIS";var ses=Sesion(usuario);
  Check((await ses.Tickets.BuscarEquiposGestion(id,tag)).Count==1,"La búsqueda de activos respeta la especialidad "+codigo);
  if(codigo=="MNT")
  {
   var html=await Render(await ses.Tickets.GestionIntegrada(id),ses.Http);
   var carpeta=Path.Combine(root,"artifacts","integracion-mesa-ui");Directory.CreateDirectory(carpeta);
   var datos=JsonSerializer.Serialize(await ses.Tickets.BuscarEquiposGestion(id,tag));
   var stub="window.fetch=async url=>{await new Promise(r=>setTimeout(r,120));return new Response(JSON.stringify(String(url).includes('BuscarEquipos')?"+datos+":[]),{headers:{'content-type':'application/json'}});};";
   await File.WriteAllTextAsync(Path.Combine(carpeta,"equipo.html"),"<!doctype html><html lang='es'><meta charset='utf-8'><body>"+html+"<script>"+stub+"</script><script>"+await File.ReadAllTextAsync(Path.Combine(root,"wwwroot","js","tickets-integracion.js"))+"</script></body></html>");
   Check(html.Contains("data-ticket-equipo"),"La vista real presenta la búsqueda de activos del área");Check(html.Contains("__RequestVerificationToken"),"El formulario de integración incluye protección de envío");Check(html.Contains("BuscarEquipos"),"La vista incluye la ruta de búsqueda autorizada");
  }
  await Rechaza(async()=>await Sesion(usuario).Tickets.VincularEquipoGestion(id,equipos[otro],null,(await T(id)).Version),"No admite activos de otra especialidad: "+codigo);
  ses=Sesion(usuario);await ses.Tickets.VincularEquipoGestion(id,equipos[codigo],null,(await T(id)).Version);
  Check((await Render(await ses.Tickets.GestionIntegrada(id),ses.Http)).Contains("Crear orden y sincronizar asignación"),"La vista vinculada ofrece orden con responsables autorizados: "+codigo);
  await Rechaza(async()=>await Sesion(usuario).Tickets.VincularEquipoGestion(id,equipos[codigo],null,(await T(id)).Version),"No duplica vínculo: "+codigo);
  ses=Sesion(usuario);var responsable=codigo=="SIS"?tecnico:usuario;await ses.Tickets.CrearOrdenGestion(id,responsable.idCliente,ActivoFijoService.Hoy,"Diagnosticar y reparar el activo.",(await T(id)).Version);
  var ordenId=await db.Set<AfVinculoTicket>().Where(v=>v.TicketId==id).Select(v=>v.OrdenId!.Value).SingleAsync();var t=await T(id);
  Check(t.AsignadoId==responsable.idCliente&&t.Estado==EstadosTicket.Asignado,"La creación sincroniza el responsable y el estado: "+codigo);
  if(codigo=="SIS")await Rechaza(async()=>await Sesion(usuario).Tickets.Recibir(id,(await T(id)).Version),"La coordinación no confirma recepción técnica de otra cuenta");
  await Rechaza(async()=>await Sesion(usuario).Tickets.CrearOrdenGestion(id,responsable.idCliente,ActivoFijoService.Hoy,"Duplicada",(await T(id)).Version),"No duplica orden vigente: "+codigo);
  await Rechaza(async()=>await Sesion(usuario).Tickets.Estado(id,"resolver","No debe saltar el proceso",(await T(id)).Version),"No permite resolver con orden pendiente: "+codigo);
  await Rechaza(async()=>await Sesion(usuario).Tickets.RetirarEquipoGestion(id,"No retirar una intervención activa",(await T(id)).Version),"Protege el vínculo de una orden activa: "+codigo);
  await Rechaza(async()=>{var ticket=await T(id);await Sesion(usuario).Tickets.Asignar(id,ticket.AreaId,ticket.CategoriaId,ticket.PrioridadId,null,ticket.Version);},"La reasignación manual no separa al responsable de la orden: "+codigo);
  if(codigo=="MNT")
  {
   var plazos=await T(id);ses=Sesion(responsable,codigo);await ses.Af.ReprogramarOrden(ordenId,V((await O(ordenId)).Version),ActivoFijoService.Hoy.AddDays(1),"Reprogramación de prueba");db.ChangeTracker.Clear();
   Check((await O(ordenId)).Programada==ActivoFijoService.Hoy.AddDays(1)&&(await T(id)).VenceResolucion==plazos.VenceResolucion,"Reprogramar informa al ticket y conserva su plazo original");
  }
  var primeraAntes=(await T(id)).PrimeraRespuesta;ses=Sesion(responsable,codigo);await ses.Af.RecibirOrdenTecnico(ordenId,V((await O(ordenId)).Version));t=await T(id);
  Check(t.Recibido!=null&&t.RecibidoPorId==responsable.idCliente&&t.PrimeraRespuesta==primeraAntes,"La recepción se sincroniza sin falsear primera respuesta: "+codigo);
  ses=Sesion(responsable,codigo);await ses.Af.IniciarOrden(ordenId,V((await O(ordenId)).Version));
  Check((await T(id)).Estado==EstadosTicket.Atencion&&(await T(id)).PrimeraRespuesta!=null,"Iniciar la orden informa la atención: "+codigo);
  var comprobaciones=await db.AfComprobaciones.Where(c=>c.OrdenId==ordenId).ToListAsync();foreach(var c in comprobaciones)c.Resultado=ResultadoComprobacionAf.Cumple;await db.SaveChangesAsync();
  if(codigo=="MNT")
  {
   var dep=await Crear(codigo);Sesion(usuario);var relacion=new TkRelacionTicket{PrincipalId=id,RelacionadoId=dep,Obligatoria=true,AutorId=usuario.idCliente,Motivo="Dependencia de prueba"};db.TkRelacionesTicket.Add(relacion);await db.SaveChangesAsync();
   await Rechaza(async()=>await Sesion(responsable,codigo).Af.CerrarOrden(new(){Id=ordenId,Version=V((await O(ordenId)).Version),Diagnostico="Falla",Trabajo="Corrección",Pruebas="Verificado",Operativo=true}),"Una dependencia pendiente bloquea el cierre integrado de Mantenimiento");
   Check((await O(ordenId)).Estado==EstadoMantenimientoAf.EnCurso&&(await T(id)).Estado==EstadosTicket.Atencion,"El rechazo conserva juntos la orden en curso y el ticket abierto");
   await db.TkRelacionesTicket.Where(r=>r.Id==relacion.Id).ExecuteDeleteAsync();
  }
  ses=Sesion(responsable,codigo);await ses.Af.CerrarOrden(new(){Id=ordenId,Version=V((await O(ordenId)).Version),Diagnostico="Falla de prueba",Trabajo="Corrección comprobada",Pruebas="Pruebas satisfactorias",Operativo=codigo!="BIO"});
  if(codigo=="MNT")Check((await T(id)).Estado==EstadosTicket.Resuelto,"Mantenimiento operativo resuelve su ticket");
  if(codigo=="BIO")
  {
   Check((await T(id)).Estado==EstadosTicket.Atencion,"Biomédica fuera de servicio conserva el ticket pendiente");
   await Rechaza(async()=>await Sesion(usuario).Tickets.Estado(id,"resolver","No operativo",(await T(id)).Version),"Un equipo fuera de servicio impide resolver manualmente");
   ses=Sesion(usuario);await ses.Tickets.CrearOrdenGestion(id,usuario.idCliente,ActivoFijoService.Hoy,"Segunda intervención",(await T(id)).Version);
   Check(await db.AfMantenimientos.CountAsync(o=>o.EquipoId==equipos[codigo])==2,"Una intervención finalizada permite crear seguimiento sin borrar la anterior");
   var segunda=await db.AfMantenimientos.AsNoTracking().SingleAsync(o=>o.EquipoId==equipos[codigo]&&o.Estado==EstadoMantenimientoAf.Programado);ses=Sesion(usuario,codigo);await ses.Af.CancelarOrden(segunda.Id,V(segunda.Version));
   Check((await T(id)).Estado==EstadosTicket.Asignado,"Cancelar una orden no cancela ni resuelve la solicitud pendiente");
  }
  if(codigo=="SIS")
  {
   Check((await T(id)).Estado==EstadosTicket.Atencion,"Sistemas espera la revisión del coordinador");
   await Rechaza(async()=>await Sesion(usuario).Tickets.Estado(id,"resolver","Revisión pendiente",(await T(id)).Version),"La resolución manual exige revisión técnica aprobada");
   var bytes=Encoding.ASCII.GetBytes("%PDF-1.4\nInforme de prueba\n%%EOF");using var stream=new MemoryStream(bytes);var adj=await archivos.Guardar(new FormFile(stream,0,bytes.Length,"archivo","prueba.pdf"),equipos[codigo],CategoriaAdjuntoAf.Mantenimiento,tecnico.idCliente);temporales.Add(adj);db.Set<AfEvidenciaOrden>().Add(new(){OrdenId=ordenId,Adjunto=adj,Fase="Informe"});await db.SaveChangesAsync();
   var revision=await db.Set<AfRevisionOrden>().SingleAsync(r=>r.OrdenId==ordenId);ses=Sesion(usuario,"SIS");var control=new ControlSistemasService(db,ses.Nav,ses.Af,archivos,ses.Tickets);await control.Revisar(revision.Id,V(revision.Version),true,"Informe y pruebas verificados");
   Check((await T(id)).Estado==EstadosTicket.Resuelto,"La aprobación de Sistemas resuelve el ticket vinculado");
   Check(!(await Sesion(usuario).Tickets.PendientesArea(codigo)).Any(t=>t.Id==id),"El ticket resuelto deja los pendientes del área");
  }
 }
 var idRec=await Crear("MNT");var mnt=Sesion(usuarios["MNT"]);await mnt.Tickets.VincularEquipoGestion(idRec,equipos["MNT"],null,(await T(idRec)).Version);await mnt.Tickets.CrearOrdenGestion(idRec,usuarios["MNT"].idCliente,ActivoFijoService.Hoy,"Comprobar recepción desde ticket",(await T(idRec)).Version);
 var recibida=await db.Set<AfVinculoTicket>().Where(v=>v.TicketId==idRec).Select(v=>v.OrdenId!.Value).SingleAsync();mnt=Sesion(usuarios["MNT"]);await mnt.Tickets.Recibir(idRec,(await T(idRec)).Version);
 Check((await O(recibida)).RecepcionTecnico==(await T(idRec)).Recibido&&(await T(idRec)).PrimeraRespuesta==null,"Recibir desde el ticket confirma también su orden sin falsear respuesta");
 var idCal=ids["CAL"];var cal=Sesion(calidad);await cal.Tickets.CrearGestionCalidad(idCal,"mejoramiento",(await T(idCal)).Version);
 var vinculo=await db.CalVinculos.Include(v=>v.Registro).SingleAsync(v=>v.OrigenId==idCal&&v.Sincronizar);var registro=vinculo.Registro;
 Check(registro.Estado=="Borrador"&&!registro.Descripcion.Contains("DESCRIPCION_PRIVADA_NO_COPIAR"),"Calidad crea un borrador sin copiar datos privados del ticket");
 await Rechaza(async()=>await Sesion(calidad).Tickets.CrearGestionCalidad(idCal,"mejoramiento",(await T(idCal)).Version),"No duplica la gestión de Calidad");
 await Rechaza(async()=>await Sesion(calidad).Tickets.Estado(idCal,"resolver","Gestión pendiente",(await T(idCal)).Version),"El proceso de Calidad pendiente bloquea resolver manualmente");
 registro=await db.CalRegistros.SingleAsync(r=>r.Id==registro.Id);registro.Analisis="Análisis privado";registro.Control="Acción verificada";registro.DatosJson=JsonSerializer.Serialize(new Dictionary<string,string>{{"origen","Prueba"},{"clase","Correctiva"},{"causa","Causa documentada"},{"eficacia","Verificada"}});await db.SaveChangesAsync();
 cal=Sesion(calidad);var controller=new MejoramientoController(db){ControllerContext=new ControllerContext(new ActionContext(cal.Http,new RouteData(),new ControllerActionDescriptor{ControllerName="Mejoramiento",ActionName="Seguimiento"})),TempData=new TempDataDictionary(cal.Http,sp.GetRequiredService<ITempDataProvider>())};
 var cambio=await controller.Seguimiento(registro.Id,"Gestión en curso","En gestión",registro.Version);Check(cambio is RedirectToActionResult&&(await T(idCal)).Estado==EstadosTicket.Atencion,"El seguimiento real de Calidad actualiza el ticket");
 await controller.Seguimiento(registro.Id,"Lista para revisión","En revisión",registro.Version);var cierre=await controller.Cerrar(registro.Id,"Cierre aprobado",registro.Version);
 Check(cierre is RedirectToActionResult&&(await T(idCal)).Estado==EstadosTicket.Resuelto,"Aprobar el cierre en Calidad resuelve el ticket");
 Check(!await db.TkMensajes.AnyAsync(m=>m.TicketId==idCal&&(m.Cuerpo.Contains("Análisis privado")||m.Cuerpo.Contains("Acción verificada"))),"La sincronización no publica análisis ni controles reservados de Calidad");
 // Talento Humano: del ticket al registro laboral y de la decisión al ticket.
 var th=usuarios["TH"];foreach(var modulo in new[]{"th.novedades","th.vacaciones"}){var p=await db.Permisos.SingleAsync(p=>p.RolId==th.idRol&&p.Modulo.Codigo==modulo);p.Consultar=p.Crear=p.Aprobar=p.Anular=true;}
 var colaborador=usuarios["CAL"];var ficha=new Sigav.Areas.TalentoHumano.Models.ThEmpleado{UsuarioId=colaborador.idCliente,TipoIdentificacionId=tipo,NumeroIdentificacion=colaborador.numeroIdentificacion,Nombres="Colaborador",Apellidos=tag,FechaRegistro=DateTimeOffset.UtcNow,Activo=true};db.ThEmpleados.Add(ficha);await db.SaveChangesAsync();
 var hoyTh=Sigav.Services.TalentoHumano.RelojTh.Hoy;var motivoTh=await db.ThMotivos.Where(m=>m.Codigo=="PERMISO"&&m.Activo).Select(m=>m.Id).SingleAsync();
 async Task<int> CrearTh(string servicio,int dia)
 {
  var c=await db.TkCategorias.SingleAsync(c=>c.ServicioCodigo==servicio);
  return await Sesion(colaborador).Tickets.Crear(new(){AreaId=c.AreaId,CategoriaId=c.Id,PrioridadId=prioridad,Titulo=tag+" laboral",Descripcion="Solicitud laboral",FechaDesde=hoyTh.AddDays(dia),FechaHasta=hoyTh.AddDays(dia+1)});
 }
 Sigav.Areas.TalentoHumano.Models.AusenciaEntrada Novedad(int dia)=>new(){EmpleadoId=ficha.Id,MotivoId=motivoTh,Inicio=hoyTh.AddDays(dia).ToDateTime(new(7,0)),Fin=hoyTh.AddDays(dia).ToDateTime(new(15,0)),Horas=8,Observacion="OBSERVACION_RESERVADA"};
 Sigav.Services.TalentoHumano.TalentoHumanoService Th(NavegacionService n)=>new(db,n);
 async Task RechazaTh(Func<Task> accion,string texto){await tx.CreateSavepointAsync("rechazo");var ok=false;try{await accion();}catch(Sigav.Services.TalentoHumano.ReglaThException){ok=true;}finally{await tx.RollbackToSavepointAsync("rechazo");db.ChangeTracker.Clear();}Check(ok,texto);}
 var idPermiso=await CrearTh("th.permisos",40);var talento=Sesion(th);var gestionTh=await talento.Tickets.GestionIntegrada(idPermiso);
 Check(gestionTh.RegistrarNovedad&&gestionTh.EmpleadoId==ficha.Id&&gestionTh.Desde==hoyTh.AddDays(40)&&gestionTh.Hasta==hoyTh.AddDays(41),"Talento Humano recibe el formulario con el colaborador y las fechas de la solicitud");
 var htmlTh=await Render(gestionTh,talento.Http);Check(htmlTh.Contains("novedad.MotivoId")&&htmlTh.Contains("vacaciones.SabadoLaboral")&&htmlTh.Contains("name=\"novedad.EmpleadoId\""),"La vista ofrece registrar la novedad o las vacaciones con el buscador de colaboradores");
 Check(!(await Sesion(colaborador).Tickets.GestionIntegrada(idPermiso)).RegistrarNovedad,"El solicitante no registra su propia decisión laboral desde el ticket");
 await Rechaza(async()=>await Sesion(colaborador).Tickets.RegistrarNovedadLaboral(idPermiso,Novedad(40),(await T(idPermiso)).Version),"Otra área no crea registros laborales");
 talento=Sesion(th);await talento.Tickets.RegistrarNovedadLaboral(idPermiso,Novedad(40),(await T(idPermiso)).Version);
 var laboral=await db.TkGestionesLaborales.AsNoTracking().Include(g=>g.Ausencia).SingleAsync(g=>g.TicketId==idPermiso);
 Check(laboral.Ausencia!.Estado==Sigav.Areas.TalentoHumano.Models.EstadoNovedad.Pendiente&&(await T(idPermiso)).Estado==EstadosTicket.Atencion,"El registro queda pendiente de decisión y el ticket pasa a atención");
 Check(!await db.TkMensajes.AnyAsync(m=>m.TicketId==idPermiso&&m.Cuerpo.Contains("OBSERVACION_RESERVADA"))&&!await db.TkEventos.AnyAsync(e=>e.TicketId==idPermiso&&e.Detalle.Contains("OBSERVACION_RESERVADA")),"La observación laboral no se publica en el ticket");
 await Rechaza(async()=>await Sesion(th).Tickets.RegistrarNovedadLaboral(idPermiso,Novedad(45),(await T(idPermiso)).Version),"No duplica un registro laboral pendiente");
 await Rechaza(async()=>await Sesion(th).Tickets.Estado(idPermiso,"resolver","Sin decidir",(await T(idPermiso)).Version),"No resuelve el ticket con la decisión laboral pendiente");
 await Rechaza(async()=>await Sesion(colaborador).Tickets.Estado(idPermiso,"cancelar","Sin decidir",(await T(idPermiso)).Version),"No cancela el ticket con un registro laboral pendiente");
 talento=Sesion(th);await Th(talento.Nav).EstadoAusencia(laboral.AusenciaId!.Value,V(laboral.Ausencia.Version),false);
 Check((await T(idPermiso)).Estado==EstadosTicket.Atencion,"Anular el registro conserva la solicitud pendiente de respuesta");
 talento=Sesion(th);await talento.Tickets.RegistrarNovedadLaboral(idPermiso,Novedad(40),(await T(idPermiso)).Version);
 laboral=await db.TkGestionesLaborales.AsNoTracking().Include(g=>g.Ausencia).Where(g=>g.TicketId==idPermiso).OrderByDescending(g=>g.Id).FirstAsync();
 talento=Sesion(th);await Th(talento.Nav).EstadoAusencia(laboral.AusenciaId!.Value,V(laboral.Ausencia!.Version),true);
 Check((await T(idPermiso)).Estado==EstadosTicket.Resuelto&&await db.ThSolicitudes.AnyAsync(s=>s.TicketId==idPermiso&&s.Estado=="Atendida"),"Aprobar la novedad resuelve el ticket y atiende la solicitud");
 await RechazaTh(async()=>await Th(Sesion(th).Nav).EstadoAusencia(laboral.AusenciaId!.Value,V((await db.ThAusencias.AsNoTracking().SingleAsync(a=>a.Id==laboral.AusenciaId)).Version),true),"Una novedad aprobada no se decide dos veces");
 var idVac=await CrearTh("th.vacaciones",60);talento=Sesion(th);
 await Rechaza(async()=>await Sesion(th).Tickets.RegistrarVacacionesLaboral(idVac,new(){EmpleadoId=ficha.Id,CausacionInicio=hoyTh.AddYears(-1),CausacionFin=hoyTh,Inicio=hoyTh.AddDays(61),Fin=hoyTh.AddDays(60),Reintegro=hoyTh.AddDays(62),DiasHabiles=1},(await T(idVac)).Version),"Las vacaciones desde el ticket conservan las validaciones del módulo");
 talento=Sesion(th);await talento.Tickets.RegistrarVacacionesLaboral(idVac,new(){EmpleadoId=ficha.Id,CausacionInicio=hoyTh.AddYears(-1),CausacionFin=hoyTh,Inicio=hoyTh.AddDays(60),Fin=hoyTh.AddDays(61),Reintegro=hoyTh.AddDays(62),DiasHabiles=2},(await T(idVac)).Version);
 var vac=await db.TkGestionesLaborales.AsNoTracking().Include(g=>g.Vacacion).SingleAsync(g=>g.TicketId==idVac);
 talento=Sesion(th);await new Sigav.Services.TalentoHumano.GestionLaboralService(db,Th(talento.Nav),talento.Nav).EstadoVacacion(vac.VacacionId!.Value,V(vac.Vacacion!.Version),true);
 Check((await T(idVac)).Estado==EstadosTicket.Resuelto,"Aprobar las vacaciones resuelve su ticket");
 var portal=Sesion(colaborador);Check(await portal.Tickets.RecibeNovedades(),"El portal reconoce el acceso del colaborador a la ticketera");
 var idPortal=await portal.Tickets.ReportarNovedadPortal(Novedad(80),ficha.Id);
 Check((await T(idPortal)).Estado==EstadosTicket.Nuevo&&await db.TkGestionesLaborales.AnyAsync(g=>g.TicketId==idPortal&&g.Ausencia!.EmpleadoId==ficha.Id)&&!(await T(idPortal)).Descripcion.Contains("OBSERVACION_RESERVADA"),"La novedad del portal nace como ticket con su registro vinculado y sin copiar la observación");
 // Apoyo entre áreas: el caso de origen y el derivado avanzan enlazados.
 var idOrigen=await Crear("BIO");var bio=usuarios["BIO"];var catCal=await db.TkCategorias.SingleAsync(c=>c.ServicioCodigo=="cal.seguridad");var catVac=await db.TkCategorias.SingleAsync(c=>c.ServicioCodigo=="th.vacaciones");
 var derivables=(await Sesion(bio).Tickets.GestionIntegrada(idOrigen)).Derivables;
 Check(derivables.Any(c=>c.Id==catCal.Id)&&derivables.All(c=>c.AreaId!=areas["BIO"].Id)&&derivables.All(c=>c.Id!=catVac.Id),"El apoyo ofrece servicios de otras áreas y excluye los trámites personales");
 await Rechaza(async()=>await Sesion(solicitante).Tickets.Derivar(idOrigen,catCal.Id,"Apoyo","Detalle",true,(await T(idOrigen)).Version),"El solicitante no deriva el caso que atiende otra área");
 await Rechaza(async()=>await Sesion(bio).Tickets.Derivar(idOrigen,catVac.Id,"Apoyo","Detalle",true,(await T(idOrigen)).Version),"No deriva a un trámite personal aunque se fuerce el envío");
 var idApoyo=await Sesion(bio).Tickets.Derivar(idOrigen,catCal.Id,tag+" evaluar evento","Evaluar el riesgo del equipo",true,(await T(idOrigen)).Version);
 var apoyo=await T(idApoyo);Check(apoyo.AreaId==areas["CAL"].Id&&apoyo.SolicitanteId==bio.idCliente&&apoyo.Impacto==(await T(idOrigen)).Impacto&&!apoyo.Descripcion.Contains("DESCRIPCION_PRIVADA_NO_COPIAR"),"El apoyo llega a Calidad con la misma afectación y sin copiar la solicitud original");
 Check((await Sesion(bio).Tickets.Relaciones(idOrigen)).Any(r=>r.Id==idApoyo&&r.Obligatoria),"El caso de origen muestra el apoyo solicitado");
 Check((await Sesion(calidad).Tickets.PendientesArea("CAL")).Any(t=>t.Id==idApoyo),"Calidad recibe el apoyo en sus pendientes");
 await Rechaza(async()=>await Sesion(bio).Tickets.Estado(idOrigen,"resolver","Apoyo pendiente",(await T(idOrigen)).Version),"El apoyo obligatorio pendiente impide resolver el caso de origen");
 await tx.CreateSavepointAsync("apoyo");
 await Sesion(calidad).Tickets.Estado(idApoyo,"resolver","Riesgo evaluado",(await T(idApoyo)).Version);await Sesion(bio).Tickets.Estado(idOrigen,"resolver","Equipo revisado",(await T(idOrigen)).Version);
 Check((await T(idOrigen)).Estado==EstadosTicket.Resuelto,"Resuelto el apoyo, el caso de origen puede finalizar");
 await tx.RollbackToSavepointAsync("apoyo");db.ChangeTracker.Clear();
 var seguimientoBio=await Sesion(bio).Tickets.Seguimiento(null,null);
 Check(seguimientoBio.Areas.All(a=>a.Codigo=="BIO")&&seguimientoBio.Casos.All(c=>c.Ticket.AreaId==areas["BIO"].Id),"El seguimiento respeta las áreas autorizadas");
 Check(seguimientoBio.Casos.Any(c=>c.Ticket.Id==ids["BIO"]&&c.Proceso.StartsWith("Orden MT-")),"El seguimiento muestra la orden que atiende cada caso");
 foreach(var u in new[]{bio,th,calidad})
 {
  var resumen=await Sesion(u).Tickets.Seguimiento(null,null);var suma=0;
  foreach(var etapa in RecorridoTicket.Etapas)
  {
   var pagina=await Sesion(u).Tickets.Seguimiento(null,etapa.Codigo);suma+=pagina.Total;
   if(pagina.Casos.Any(c=>RecorridoTicket.Etapa(c.Ticket)!=etapa.Codigo))throw new Exception("La etapa consultada no coincide con la mostrada: "+etapa.Codigo);
   var columna=resumen.Areas.Sum(a=>etapa.Codigo switch{"recibir"=>a.PorRecibir,"gestion"=>a.EnGestion,"espera"=>a.EnEspera,_=>a.PorConfirmar});
   if(columna!=pagina.Total)throw new Exception("El resumen por área no coincide con el listado: "+etapa.Codigo);
  }
  Check(suma==resumen.Total,"Las etapas cubren todos los casos vigentes, sin repetir ni omitir: "+u.usuario[tag.Length..]);
 }
 var paginaSeg=Sesion(bio);var htmlSeg=await Pagina("~/Areas/Tickets/Views/Bandeja/Seguimiento.cshtml",await paginaSeg.Tickets.Seguimiento(areas["BIO"].Id,"recibir"),paginaSeg.Http,"Bandeja","Seguimiento");
 Check(htmlSeg.Contains("Siguiente paso")&&htmlSeg.Contains("etapa=recibir"),"La página de seguimiento se presenta con sus filtros");
 var detalle=Sesion(bio);var htmlDet=await Pagina("~/Areas/Tickets/Views/Casos/Detalle.cshtml",await detalle.Tickets.Detalle(idOrigen),detalle.Http,"Casos","Detalle");
 Check(htmlDet.Contains("tk-recorrido")&&htmlDet.Contains("Siguiente paso:"),"El detalle muestra el recorrido y el siguiente paso");
 // Páginas reales para la revisión visual: sin datos institucionales, solo los casos temporales de esta prueba.
 var salida=Path.Combine(root,"artifacts","integracion-mesa-ui");Directory.CreateDirectory(salida);
 await File.WriteAllTextAsync(Path.Combine(salida,"seguimiento.html"),htmlSeg);await File.WriteAllTextAsync(Path.Combine(salida,"detalle.html"),htmlDet);
 var idVista=await CrearTh("th.permisos",90);talento=Sesion(th);await File.WriteAllTextAsync(Path.Combine(salida,"laboral.html"),await Pagina("~/Areas/Tickets/Views/Casos/Detalle.cshtml",await talento.Tickets.Detalle(idVista),talento.Http,"Casos","Detalle"));
 await tx.CreateSavepointAsync("cancelado");
 await db.TkTickets.Where(t=>t.Id==idApoyo).ExecuteUpdateAsync(s=>s.SetProperty(t=>t.Estado,EstadosTicket.Cancelado));db.ChangeTracker.Clear();
 var rel=(await Sesion(bio).Tickets.Relaciones(idOrigen)).Single(r=>r.Id==idApoyo);Check(rel.PuedeRetirar,"Un apoyo cancelado por la otra área se puede retirar desde el origen");
 Console.WriteLine($"RESULTADO: {checks} verificaciones de integración transversal aprobadas; se revierten todos los datos de prueba.");
}
catch(Exception e){Console.Error.WriteLine(e);Environment.ExitCode=1;}
finally{await tx.RollbackAsync();foreach(var a in temporales)archivos.Descartar(a);access.HttpContext=null;}

sealed class ServiciosPagina(IServiceProvider origen,Dictionary<Type,object> propios):IServiceProvider{public object? GetService(Type tipo)=>propios.GetValueOrDefault(tipo)??(tipo==typeof(IServiceProvider)?this:origen.GetService(tipo));}
