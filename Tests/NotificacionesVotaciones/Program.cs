using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Sigav.Areas.TalentoHumano.Controllers;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
using Sigav.Models;
using Sigav.Models.Navegacion;
using Sigav.Services;
using Sigav.Services.TalentoHumano;
using Sigav.Services.Tickets;

var root=Path.GetFullPath(args.FirstOrDefault()??".");
var builder=WebApplication.CreateBuilder(new WebApplicationOptions{ContentRootPath=root,EnvironmentName="Development"});
builder.Logging.ClearProviders();builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();builder.Services.AddSeguridadSigav(builder.Configuration);
await using var app=builder.Build();using var scope=app.Services.CreateScope();var sp=scope.ServiceProvider;var db=sp.GetRequiredService<SigavSeguridadContext>();
void Check(bool ok,string texto){if(!ok)throw new Exception(texto);Console.WriteLine("OK: "+texto);}
await using var tx=await db.Database.BeginTransactionAsync();
try{
 var tipo=await db.TiposIdentificacion.Select(t=>t.idTipoIdentificacion).FirstAsync();var rol=await db.Roles.Where(r=>r.nombre=="Usuario").Select(r=>r.idRol).SingleAsync();
 async Task<(Usuario Usuario,ThEmpleado? Empleado)> Crear(bool ficha=true,bool activo=true,int? rolId=null){var token="VOT"+Guid.NewGuid().ToString("N")[..17];var u=new Usuario{usuario=token,nombre="Prueba de avisos",numeroIdentificacion=token,idTipoIdentificacion=tipo,idRol=rolId??rol,pass="credencial-inutilizada-en-esta-prueba",estado=true};db.Usuarios.Add(u);ThEmpleado? e=null;if(ficha){e=new(){Usuario=u,TipoIdentificacionId=tipo,NumeroIdentificacion=token,Nombres="Prueba",Apellidos="Votación",FechaIngreso=RelojTh.Hoy,FechaRegistro=RelojTh.Ahora,Activo=activo};db.ThEmpleados.Add(e);}await db.SaveChangesAsync();return(u,e);}
 var a=await Crear();var b=await Crear();var inactivo=await Crear(activo:false);var sinFicha=await Crear(ficha:false);var rolSinAcceso=new Rol{nombre="SinAvisos_"+Guid.NewGuid().ToString("N")[..10]};db.Roles.Add(rolSinAcceso);await db.SaveChangesAsync();var sinPermiso=await Crear(rolId:rolSinAcceso.idRol);
 (NotificacionesService Avisos,NavegacionService Nav,TalentoHumanoService Th,DefaultHttpContext Http) Sesion(Usuario u){var http=new DefaultHttpContext{RequestServices=sp,User=new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier,u.idCliente.ToString()),new Claim(ClaimTypes.Name,u.usuario)],"Prueba"))};var nav=new NavegacionService(db,new AccesoPrueba{HttpContext=http});var th=new TalentoHumanoService(db,nav);return(new NotificacionesService(db,nav,th,new TicketsService(db,nav,sp.GetRequiredService<IWebHostEnvironment>()),new Sigav.Services.ActivoFijo.IndicadoresSistemasService(new Sigav.Services.ProcesosSp(db,nav,new AccesoPrueba{HttpContext=http}))),nav,th,http);}
 var sa=Sesion(a.Usuario);var sb=Sesion(b.Usuario);
 var eleccion=new ThEleccion{Titulo="Aviso de apertura de prueba",Inicio=RelojTh.Hoy,Fin=RelojTh.Hoy.AddDays(3)};db.ThElecciones.Add(eleccion);await db.SaveChangesAsync();db.ThPostulaciones.AddRange(new ThPostulacion{EleccionId=eleccion.Id,EmpleadoId=a.Empleado!.Id},new ThPostulacion{EleccionId=eleccion.Id,EmpleadoId=b.Empleado!.Id});await db.SaveChangesAsync();
 string destino="/TalentoHumano/Elecciones/Participar/"+eleccion.Id;
 async Task<NotificacionPendienteVista?> Aviso(NotificacionesService n)=> (await n.Pendientes()).SingleOrDefault(n=>n.Destino==destino);
 Check(await Aviso(sa.Avisos)==null,"Un borrador no notifica al personal");
 var publicador=Sesion(await db.Usuarios.FirstAsync(u=>u.estado&&u.Rol.estado&&u.Rol.nombre=="Administrador"));
 var controlador=new EleccionesController(db,publicador.Nav,publicador.Th,NullLogger<EleccionesController>.Instance){ControllerContext=new ControllerContext(new ActionContext(publicador.Http,new RouteData(),new ControllerActionDescriptor{ControllerName="Elecciones",ActionName="Publicar"})),TempData=new TempDataDictionary(publicador.Http,sp.GetRequiredService<ITempDataProvider>())};
 await controlador.Publicar(eleccion.Id,Convert.ToBase64String(eleccion.Version));
 var avisoA=await Aviso(sa.Avisos);var avisoB=await Aviso(sb.Avisos);
 Check(eleccion.Estado==EstadoProceso.Abierto&&avisoA!=null&&avisoB!=null,"Publicar una elección vigente genera el aviso para ambos colaboradores");
 Check(avisoA!.Titulo.Contains(eleccion.Titulo)&&avisoA.Detalle.Contains("Se abrió una votación interna")&&avisoA.Detalle.Contains(eleccion.Fin.ToString("dd/MM/yyyy")),"El aviso informa la apertura, el título y la fecha de cierre");
 Check((await sa.Avisos.Pendientes()).Count(n=>n.Destino==destino)==1,"Recargar la cuenta no duplica el aviso");
 Check(await sa.Avisos.MarcarLeida(avisoA.Clave)&&await Aviso(sa.Avisos)==null&&await Aviso(sb.Avisos)!=null,"Marcar como leída afecta solo a la cuenta que la leyó");
 Check(await Aviso(Sesion(inactivo.Usuario).Avisos)==null&&await Aviso(Sesion(sinFicha.Usuario).Avisos)==null,"El aviso se dirige a cuentas con ficha activa de personal");
 Check(await Aviso(Sesion(sinPermiso.Usuario).Avisos)==null,"No se anuncian enlaces de votación a roles sin acceso");
 db.ThVotos.Add(new(){EleccionId=eleccion.Id,VotanteId=b.Empleado!.Id,CandidatoId=await db.ThPostulaciones.Where(p=>p.EleccionId==eleccion.Id&&p.EmpleadoId==a.Empleado!.Id).Select(p=>p.Id).SingleAsync(),Fecha=RelojTh.Ahora});await db.SaveChangesAsync();
 Check(await Aviso(sb.Avisos)==null,"El aviso desaparece cuando el colaborador ya votó");
 var c=await Crear();var sc=Sesion(c.Usuario);Check(await Aviso(sc.Avisos)!=null,"Una cuenta habilitada durante la elección también ve el aviso vigente");
 eleccion.Inicio=RelojTh.Hoy.AddDays(1);await db.SaveChangesAsync();Check(await Aviso(sc.Avisos)==null,"Una elección programada no se anuncia como abierta antes del inicio");
 eleccion.Inicio=RelojTh.Hoy.AddDays(-3);eleccion.Fin=RelojTh.Hoy.AddDays(-1);await db.SaveChangesAsync();Check(await Aviso(sc.Avisos)==null,"Una elección vencida deja de notificar");
 eleccion.Fin=RelojTh.Hoy;await db.SaveChangesAsync();Check(await Aviso(sc.Avisos)!=null,"El último día de la votación sigue habilitado para avisar");
 eleccion.Estado=EstadoProceso.Cerrado;await db.SaveChangesAsync();Check(await Aviso(sc.Avisos)==null,"Cerrar la elección retira el aviso pendiente");
 Console.WriteLine("Pruebas aprobadas. Datos de prueba revertidos, sin votos o avisos de prueba permanentes.");
}catch(Exception ex){Console.Error.WriteLine(ex);Environment.ExitCode=1;}finally{await tx.RollbackAsync();}

sealed class AccesoPrueba:IHttpContextAccessor{public HttpContext? HttpContext{get;set;}}
