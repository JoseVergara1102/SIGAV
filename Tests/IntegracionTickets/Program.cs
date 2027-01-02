using System.Security.Claims;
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
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Sigav.Areas.TalentoHumano.Controllers;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Areas.Tickets.Models;
using Sigav.Data;
using Sigav.Models;
using Sigav.Services;
using Sigav.Services.TalentoHumano;
using Sigav.Services.Tickets;

var root=Path.GetFullPath(args.FirstOrDefault()??".");
var builder=WebApplication.CreateBuilder(new WebApplicationOptions{ContentRootPath=root,ApplicationName=typeof(TkTicket).Assembly.GetName().Name,EnvironmentName="Development"});
builder.Logging.ClearProviders();builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();builder.Services.AddSeguridadSigav(builder.Configuration);
await using var app=builder.Build();app.MapRutasSigav();using var scope=app.Services.CreateScope();var sp=scope.ServiceProvider;
var db=sp.GetRequiredService<SigavSeguridadContext>();
void Check(bool ok,string mensaje){if(!ok)throw new Exception(mensaje);Console.WriteLine("OK: "+mensaje);}
async Task Rechaza(Func<Task> tarea,string mensaje){try{await tarea();}catch(TicketException ex)when(ex.Status is 400 or 403 or 404){Console.WriteLine("OK: "+mensaje);return;}throw new Exception(mensaje);}
await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
try{
 var sql=InicializadorIntegracionTickets.Generar(db);
 await db.Database.ExecuteSqlRawAsync(sql);var categoriasAntes=await db.TkCategorias.CountAsync();var solicitudesAntes=await db.ThSolicitudes.CountAsync();
 await db.Database.ExecuteSqlRawAsync(sql);
 Check(categoriasAntes==await db.TkCategorias.CountAsync()&&solicitudesAntes==await db.ThSolicitudes.CountAsync(),"La instalación repetida conserva categorías y no duplica solicitudes");
 var areaTh=await db.TkAreas.Include(a=>a.Dependencia).SingleAsync(a=>a.Codigo=="TH");var areaSis=await db.TkAreas.Include(a=>a.Dependencia).SingleAsync(a=>a.Codigo=="SIS");
 Check(areaTh.Dependencia!=null&&areaSis.Dependencia!=null,"Talento Humano y Sistemas tienen una dependencia institucional vinculada");
 Check(await db.TkCategorias.CountAsync(c=>c.AreaId==areaTh.Id&&c.Activa&&c.ServicioCodigo!=null)==ServiciosSolicitudTh.Todos.Length,"El catálogo de Talento Humano incluye todos los servicios detallados");
 var tipoId=await db.TiposIdentificacion.Select(t=>t.idTipoIdentificacion).FirstAsync();
 async Task<Usuario> UsuarioPrueba(string rol,bool ficha=false){var token="INT"+Guid.NewGuid().ToString("N")[..16];var u=new Usuario{usuario=token,nombre=rol+" de prueba",numeroIdentificacion=token,idTipoIdentificacion=tipoId,idRol=await db.Roles.Where(r=>r.nombre==rol).Select(r=>r.idRol).SingleAsync(),pass="no-se-utiliza-autenticacion-en-esta-prueba",estado=true};db.Usuarios.Add(u);if(ficha)db.ThEmpleados.Add(new(){Usuario=u,TipoIdentificacionId=tipoId,NumeroIdentificacion=token,Nombres="Prueba",Apellidos=rol,FechaIngreso=RelojTh.Hoy,FechaRegistro=RelojTh.Ahora});await db.SaveChangesAsync();return u;}
 var solicitante=await UsuarioPrueba("Usuario",true);var ajeno=await UsuarioPrueba("Usuario",true);var talento=await UsuarioPrueba("Talento Humano");var sistemas=await UsuarioPrueba("Coordinador de Sistemas");var auxiliar=await UsuarioPrueba("Auxiliar de Sistemas");var admin=await UsuarioPrueba("Administrador");var sinFicha=await UsuarioPrueba("Usuario");
 var parametros=await db.ParametrosSistema.SingleAsync();parametros.RecibirTickets=true;await db.SaveChangesAsync();
 var prioridad=await db.TkPrioridades.Where(p=>p.Activa&&p.Nombre=="Normal").Select(p=>p.Id).SingleAsync();
 var env=sp.GetRequiredService<IWebHostEnvironment>();
 (TicketsService Tickets,NavegacionService Nav,TalentoHumanoService Th,NotificacionesService Avisos,DefaultHttpContext Http) Sesion(Usuario u){var http=new DefaultHttpContext{RequestServices=sp,User=new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier,u.idCliente.ToString()),new Claim(ClaimTypes.Name,u.usuario)],"Prueba"))};var acceso=new AccesoPrueba{HttpContext=http};var nav=new NavegacionService(db,acceso);var tickets=new TicketsService(db,nav,env);var th=new TalentoHumanoService(db,nav);return(tickets,nav,th,new NotificacionesService(db,nav,th,tickets,new Sigav.Services.ActivoFijo.IndicadoresSistemasService(new Sigav.Services.ProcesosSp(db,nav,acceso))),http);}
 async Task<TicketEntrada> Entrada(string servicio){var c=await db.TkCategorias.SingleAsync(c=>c.ServicioCodigo==servicio);return new(){AreaId=c.AreaId,CategoriaId=c.Id,PrioridadId=prioridad,Titulo="Solicitud de prueba "+servicio,Descripcion="Detalle reservado de la solicitud de prueba."};}
 var usuario=Sesion(solicitante);var entrada=await Entrada("th.certificado-laboral");entrada.DependenciaId=areaSis.DependenciaId;entrada.SedeId=999999;
 var idTh=await usuario.Tickets.Crear(entrada);var ticketTh=await db.TkTickets.SingleAsync(t=>t.Id==idTh);var solicitud=await db.ThSolicitudes.SingleAsync(s=>s.TicketId==idTh);
 Check(ticketTh.DependenciaId==areaTh.DependenciaId&&ticketTh.SedeId==areaTh.Dependencia!.SedeId,"El servidor impone la dependencia del área, aunque el formulario envíe otra");
 Check(solicitud.Tipo=="Certificado laboral"&&solicitud.Estado=="Pendiente","El ticket de certificado genera una solicitud documental vinculada");
 Check(solicitud.EmpleadoId==(await usuario.Th.ExigirMiEmpleado()).Id,"La solicitud laboral corresponde a la ficha del solicitante");
 var sisEntrada=await Entrada("sis.hardware");var idSis=await usuario.Tickets.Crear(sisEntrada);
 Check(!await db.ThSolicitudes.AnyAsync(s=>s.TicketId==idSis),"Los tickets de Sistemas no generan solicitudes de Talento Humano");
 Check((await db.TkTickets.SingleAsync(t=>t.Id==idSis)).DependenciaId==areaSis.DependenciaId,"Sistemas utiliza automáticamente su dependencia");
 var thSesion=Sesion(talento);var sisSesion=Sesion(sistemas);var auxSesion=Sesion(auxiliar);
 var thAvisos=await thSesion.Avisos.Pendientes();var sisAvisos=await sisSesion.Avisos.Pendientes();
 Check(thAvisos.Any(a=>a.Destino==$"/Tickets/Casos/Detalle/{idTh}")&&!thAvisos.Any(a=>a.Destino==$"/Tickets/Casos/Detalle/{idSis}"),"La campana de Talento Humano recibe sus tickets y excluye los de Sistemas");
 Check(sisAvisos.Any(a=>a.Destino==$"/Tickets/Casos/Detalle/{idSis}")&&!sisAvisos.Any(a=>a.Destino==$"/Tickets/Casos/Detalle/{idTh}"),"El coordinador de Sistemas recibe solo avisos de su área");
 Check((await auxSesion.Avisos.Pendientes()).Any(a=>a.Destino==$"/Tickets/Casos/Detalle/{idSis}"),"El auxiliar autorizado recibe casos de Sistemas sin asignar");
 Check((await sisSesion.Tickets.PendientesArea("SIS")).Any(t=>t.Id==idSis)&&!(await sisSesion.Tickets.PendientesArea("TH")).Any(t=>t.Id==idTh),"La bandeja integrada de Sistemas respeta el aislamiento entre áreas");
 await Rechaza(()=>sisSesion.Tickets.Obtener(idTh),"Sistemas no puede abrir un expediente laboral ajeno");
 await Rechaza(()=>Sesion(ajeno).Tickets.Obtener(idTh),"Otro solicitante no puede consultar el ticket laboral");
 var clave=thAvisos.Single(a=>a.Destino==$"/Tickets/Casos/Detalle/{idTh}").Clave;await thSesion.Avisos.MarcarLeida(clave);
 Check(!(await thSesion.Avisos.Pendientes()).Any(a=>a.Clave==clave),"Leer un aviso lo retira solo de la cuenta actual");
 await usuario.Tickets.Responder(idTh,"Agrego información para Talento Humano.",false,ticketTh.Version);
 Check((await thSesion.Avisos.Pendientes()).Any(a=>a.Destino==$"/Tickets/Casos/Detalle/{idTh}"&&a.Clave!=clave),"Una respuesta nueva genera otro aviso al área");
 await thSesion.Tickets.Responder(idTh,"Estamos preparando tu certificado.",false,ticketTh.Version);
 Check(solicitud.Respuesta=="Estamos preparando tu certificado.","La respuesta pública del ticket también aparece en la solicitud del portal");
 var total=await db.TkTickets.CountAsync();var nomina=await Entrada("th.nomina");await Rechaza(()=>usuario.Tickets.Crear(nomina),"Nómina exige indicar el período solicitado");nomina.PeriodoSolicitado="diciembre de 2026";var idNomina=await usuario.Tickets.Crear(nomina);
 Check((await db.ThSolicitudes.SingleAsync(s=>s.TicketId==idNomina)).Detalle!.Contains("diciembre de 2026"),"El período queda guardado en el ticket y la solicitud laboral");
 var vacaciones=await Entrada("th.vacaciones");vacaciones.FechaDesde=RelojTh.Hoy;vacaciones.FechaHasta=RelojTh.Hoy.AddDays(-1);await Rechaza(()=>usuario.Tickets.Crear(vacaciones),"Vacaciones rechaza un rango de fechas invertido");vacaciones.FechaHasta=RelojTh.Hoy.AddDays(5);var idVacaciones=await usuario.Tickets.Crear(vacaciones);
 Check((await db.ThSolicitudes.SingleAsync(s=>s.TicketId==idVacaciones)).Tipo=="Vacaciones","Vacaciones se clasifica para revisión, sin aprobación automática");
 var idSinFicha=await Sesion(sinFicha).Tickets.Crear(await Entrada("th.documentos"));
 Check(!await db.ThSolicitudes.AnyAsync(s=>s.TicketId==idSinFicha)&&(await thSesion.Tickets.PendientesArea("TH")).Any(t=>t.Id==idSinFicha),"Un usuario sin ficha puede radicar y el área sigue viendo su solicitud");
 var idPortal=await usuario.Tickets.SolicitarDesdePortal("Certificado de tiempo de servicio","Documento solicitado en el portal.");
 Check((await db.ThSolicitudes.SingleAsync(s=>s.TicketId==idPortal)).Tipo=="Certificado de tiempo de servicio","Una solicitud del portal genera su ticket y conserva el tipo documental");
 var doc=new ThDocumento{EmpleadoId=solicitud.EmpleadoId,Titulo="Certificado de prueba",Categoria="Laboral",NombreOriginal="prueba.pdf",ClaveArchivo=Guid.NewGuid().ToString("N")+".pdf",TipoContenido="application/pdf",Sha256=new string('A',64),Longitud=100,SubidoPorId=talento.idCliente,Fecha=RelojTh.Ahora,Estado=EstadoDocumento.Aprobado};db.ThDocumentos.Add(doc);await db.SaveChangesAsync();
 var controlador=new DocumentosController(db,thSesion.Nav,thSesion.Th,sp.GetRequiredService<ArchivoThService>(),NullLogger<DocumentosController>.Instance){ControllerContext=new ControllerContext(new ActionContext(thSesion.Http,new RouteData(),new ControllerActionDescriptor{ControllerName="Documentos",ActionName="ResponderSolicitud"})),TempData=new TempDataDictionary(thSesion.Http,sp.GetRequiredService<ITempDataProvider>())};
 await controlador.ResponderSolicitud(solicitud.Id,doc.Id,"Tu certificado está disponible.",Convert.ToBase64String(solicitud.Version));
 async Task<List<DocumentoEntregado>> Ver((TicketsService Tickets,NavegacionService Nav,TalentoHumanoService Th,NotificacionesService Avisos,DefaultHttpContext Http) s,int ticket){var d=await s.Tickets.Detalle(ticket);return await s.Tickets.Entregados(d.Ticket,d.Adjuntos);}
 Check((await Ver(usuario,idTh)).Any(d=>d.Tipo=="documento"&&d.Id==doc.Id)&&(await usuario.Tickets.DocumentoEntregado(idTh,doc.Id)).Id==doc.Id,"El solicitante descarga en el ticket el documento con que respondieron");
 var certificado=new ThCertificado{EmpleadoId=solicitud.EmpleadoId,Numero="CERT-INT-"+Guid.NewGuid().ToString("N")[..12],Tipo="Certificado laboral",Titulo="Certificado laboral",Contenido="Contenido",Firmante="Firmante",CargoFirmante="Cargo",InstitucionJson="{}",Fecha=RelojTh.Ahora,EmitidoPorId=talento.idCliente,SolicitudId=solicitud.Id};db.ThCertificados.Add(certificado);await db.SaveChangesAsync();
 Check((await Ver(usuario,idTh)).Any(d=>d.Tipo=="certificado"&&d.Id==certificado.Id)&&(await usuario.Tickets.CertificadoEntregado(idTh,certificado.Id)).Id==certificado.Id,"El solicitante descarga en el ticket el certificado emitido");
 await Rechaza(()=>Sesion(ajeno).Tickets.CertificadoEntregado(idTh,certificado.Id),"Otra persona no descarga el certificado");await Rechaza(()=>usuario.Tickets.CertificadoEntregado(idSis,certificado.Id),"El certificado solo se abre desde su propio ticket");
 certificado.Anulado=true;await db.SaveChangesAsync();Check(!(await Ver(usuario,idTh)).Any(d=>d.Tipo=="certificado"),"Un certificado anulado deja de ofrecerse");
 // Archivos entregados después de resolver. Se guardan en disco: se retiran al terminar.
 IFormFile Archivo(string nombre,byte[] datos)=>new FormFile(new MemoryStream(datos),0,datos.Length,"archivos",nombre);
 byte[] Word(bool macro=false){using var m=new MemoryStream();using(var z=new System.IO.Compression.ZipArchive(m,System.IO.Compression.ZipArchiveMode.Create,true)){z.CreateEntry("word/document.xml");if(macro)z.CreateEntry("word/vbaProject.bin");}return m.ToArray();}
 var creados=new List<string>();
 try
 {
  var mensajes=await db.TkMensajes.CountAsync(m=>m.TicketId==idTh);
  await thSesion.Tickets.Adjuntar(idTh,[Archivo("carta.pdf","%PDF-1.4"u8.ToArray()),Archivo("formato.docx",Word())],false,ticketTh.Version);
  creados.AddRange(await db.TkAdjuntos.Where(a=>a.TicketId==idTh).Select(a=>a.Clave).ToListAsync());
  var entregados=(await Ver(usuario,idTh)).Where(d=>d.Tipo=="archivo").ToList();
  Check(ticketTh.Estado==EstadosTicket.Resuelto&&entregados.Count==2&&await db.TkMensajes.CountAsync(m=>m.TicketId==idTh)==mensajes+1,"Quien atiende entrega archivos en un caso resuelto y el solicitante recibe el aviso");
  foreach(var e in entregados)await usuario.Tickets.Archivo(idTh,e.Id);Console.WriteLine("OK: El solicitante descarga los archivos entregados, incluido Word");
  await Rechaza(()=>usuario.Tickets.Adjuntar(idTh,[Archivo("otra.pdf","%PDF-1.4"u8.ToArray())],false,ticketTh.Version),"El solicitante no agrega archivos a un caso resuelto sin reabrirlo");
  await Rechaza(()=>thSesion.Tickets.Adjuntar(idTh,[Archivo("macro.docx",Word(true))],false,ticketTh.Version),"No se reciben documentos con macros");
  await Rechaza(()=>thSesion.Tickets.Adjuntar(idTh,[Archivo("falso.docx","%PDF-1.4"u8.ToArray())],false,ticketTh.Version),"El contenido debe corresponder a la extensión");
  await thSesion.Tickets.Adjuntar(idTh,[Archivo("interno.pdf","%PDF-1.4"u8.ToArray())],true,ticketTh.Version);creados.AddRange(await db.TkAdjuntos.Where(a=>a.TicketId==idTh).Select(a=>a.Clave).ToListAsync());
  Check(!(await Ver(usuario,idTh)).Any(d=>d.Nombre=="interno.pdf"),"Un archivo interno no se entrega al solicitante");
 }
 finally{foreach(var x in creados.Distinct())File.Delete(Path.Combine(env.ContentRootPath,"App_Data","Tickets","Adjuntos",x));}
 Check(solicitud.Estado=="Atendida"&&ticketTh.Estado==EstadosTicket.Resuelto,"Responder en Documentos resuelve el ticket dentro de la misma operación");
 Check((await usuario.Avisos.Pendientes()).Any(a=>a.Destino==$"/Tickets/Casos/Detalle/{idTh}"),"El colaborador recibe un aviso de la respuesta documental");
 Check(!(await thSesion.Tickets.AvisosArea()).Any(t=>t.Id==idTh),"Un caso resuelto deja de aparecer como pendiente del área");
 await usuario.Tickets.Estado(idTh,"reabrir","Necesito corregir el destinatario.",ticketTh.Version);
 Check(solicitud.Estado=="Pendiente","Reabrir el ticket devuelve la solicitud laboral a pendientes");
 var tNomina=await db.TkTickets.SingleAsync(t=>t.Id==idNomina);await usuario.Tickets.Estado(idNomina,"cancelar","No requiero el documento.",tNomina.Version);
 Check((await db.ThSolicitudes.SingleAsync(s=>s.TicketId==idNomina)).Estado=="Anulada","Cancelar el ticket cancela su solicitud laboral");
 var global=Sesion(admin);var tVac=await db.TkTickets.SingleAsync(t=>t.Id==idVacaciones);var catSis=await db.TkCategorias.FirstAsync(c=>c.AreaId==areaSis.Id&&c.Activa);
 await global.Tickets.Asignar(idVacaciones,areaSis.Id,catSis.Id,prioridad,null,tVac.Version);
 Check((await db.ThSolicitudes.SingleAsync(s=>s.TicketId==idVacaciones)).Estado=="Trasladada"&&tVac.DependenciaId==areaSis.DependenciaId,"Trasladar el caso actualiza su dependencia y lo retira de la gestión laboral pendiente");
 Check(await db.ThSolicitudes.CountAsync(s=>s.TicketId==idTh)==1,"El seguimiento y las respuestas no duplican la solicitud documental");

 // Redacción de los certificados con la estructura de las cartas de Talento Humano.
 var hoy=new DateOnly(2027,1,1);var persona=new ThEmpleado{Nombres="Ana María",Apellidos="Peña",NumeroIdentificacion="1003048119",TipoIdentificacion=new TipoIdentificacion{codigo="CC"},FechaIngreso=new(2024,2,1),Cargo=new ThCargo{Nombre="Auxiliar"},Activo=true};
 var contrato=new ThContrato{Numero="C1",Tipo=TipoContrato.Indefinido,Inicio=new(2024,2,1)};
 var borrador=RedaccionCertificado.Borrador("Certificado laboral",persona,contrato,null,"Montería",hoy);
 Check(RedaccionCertificado.Certifica(borrador)&&borrador.Contains("ANA MARÍA PEÑA")&&borrador.Contains("1.003.048.119")&&borrador.Contains("TÉRMINO INDEFINIDO")&&borrador.Contains("Montería el 1 de enero de 2027")&&!borrador.Contains("[Completa"),"El certificado laboral sale completo con contrato, cargo, ciudad y fecha");
 Check(RedaccionCertificado.Partes(borrador).Where(x=>x.Negrita).Select(x=>x.Texto).SequenceEqual(["ANA MARÍA PEÑA","1.003.048.119","TRABAJO A TÉRMINO INDEFINIDO","AUXILIAR"])&&string.Concat(RedaccionCertificado.Partes(borrador).Select(x=>x.Texto))==borrador,"Nombre, documento, contrato y cargo se destacan sin alterar el texto");
 Check(!RedaccionCertificado.Borrador("Certificado laboral",persona,null,null,null,hoy).Contains("contrato")&&RedaccionCertificado.Aviso(persona,null,hoy)!=null,"Sin contrato registrado no se afirma uno y se avisa a quien firma");
 contrato.Tipo=TipoContrato.Fijo;contrato.Fin=new(2026,5,15);Check(RedaccionCertificado.Aviso(persona,contrato,hoy)!.Contains("15 de mayo de 2026"),"Un contrato vencido que sigue activo se advierte");
 persona.Activo=false;contrato.Fin=null;Check(RedaccionCertificado.Borrador("Certificado laboral",persona,contrato,null,null,hoy).Contains("[Completa aquí la fecha de retiro]"),"Una persona retirada sin fecha de retiro no se certifica incompleta");
 Check(TiposCertificado.Todos.Where(x=>x is not "Certificado laboral" and not "Certificado de tiempo de servicio").All(x=>RedaccionCertificado.Borrador(x,persona,contrato,null,null,hoy).Contains("[Completa aquí")),"Los demás documentos señalan lo que falta por verificar");

 persona.Activo=true;contrato.Tipo=TipoContrato.Indefinido;
 Check(RedaccionCertificado.Borrador("Certificado laboral",persona,contrato,null,null,hoy,true,1750905).Contains("Que devenga un salario básico mensual de $ 1.750.905 (UN MILLÓN SETECIENTOS CINCUENTA MIL NOVECIENTOS CINCO PESOS M/CTE).")&&!RedaccionCertificado.Borrador("Certificado laboral",persona,contrato,null,null,hoy).Contains("salario"),"El salario aparece en cifras y letras solo cuando se elige incluirlo");
 Check(RedaccionCertificado.Borrador("Certificado laboral",persona,contrato,null,null,hoy,true,null).Contains("[Completa aquí el valor"),"Sin salario registrado no se emite un valor vacío");
 Check(new (long,string)[]{(1,"UN PESO"),(1000,"MIL PESOS"),(21000,"VEINTIÚN MIL PESOS"),(1000000,"UN MILLÓN DE PESOS"),(2100000,"DOS MILLONES CIEN MIL PESOS"),(31416231,"TREINTA Y UN MILLONES CUATROCIENTOS DIECISÉIS MIL DOSCIENTOS TREINTA Y UN PESOS"),(100000000,"CIEN MILLONES DE PESOS")}.All(x=>RedaccionCertificado.EnLetras(x.Item1)==x.Item2),"Los valores en letras se escriben correctamente");
 var gestionTh=ActivatorUtilities.CreateInstance<GestionLaboralService>(sp,thSesion.Nav);
 db.Add(new ThSalario{EmpleadoId=solicitud.EmpleadoId,SalarioBase=2100000,VigenteDesde=RelojTh.Hoy,Origen="Manual",ActualizadoPorId=talento.idCliente,Actualizado=RelojTh.Ahora});await db.SaveChangesAsync();
 Check((await gestionTh.Borrador(solicitud.EmpleadoId,"Certificado laboral",null,true)).Contenido.Contains("DOS MILLONES CIEN MIL PESOS")&&!(await gestionTh.Borrador(solicitud.EmpleadoId,"Certificado laboral",null,false)).Contenido.Contains("2.100.000"),"Talento Humano elige si el certificado lleva el salario registrado");
 var gestionSis=ActivatorUtilities.CreateInstance<GestionLaboralService>(sp,sisSesion.Nav);var negado=false;try{await gestionSis.Borrador(solicitud.EmpleadoId,"Certificado laboral",null,true);}catch(ReglaThException){negado=true;}Check(negado,"Sin permiso de salarios no se obtiene el salario");

 // Renderizar el formulario real para validar rutas, metadatos y protección del envío.
 var http=usuario.Http;http.Request.Scheme="http";http.Request.Host=new HostString("localhost");http.Request.Method="GET";http.SetEndpoint(new Endpoint(_=>Task.CompletedTask,new EndpointMetadataCollection(),"Formulario de prueba"));sp.GetRequiredService<IHttpContextAccessor>().HttpContext=http;
 var rutas=new RouteData();rutas.Values["area"]="Tickets";rutas.Values["controller"]="Casos";rutas.Values["action"]="Registrar";
 var accion=new ActionContext(http,rutas,new ControllerActionDescriptor{ControllerName="Casos",ActionName="Registrar"});var vista=sp.GetRequiredService<IRazorViewEngine>().GetView(null,"~/Areas/Tickets/Views/Casos/Registrar.cshtml",false);
 var datosVista=new ViewDataDictionary(new EmptyModelMetadataProvider(),new ModelStateDictionary()){Model=new TicketFormulario(new(),await usuario.Tickets.Opciones())};using var escritor=new StringWriter();
 await vista.View!.RenderAsync(new ViewContext(accion,vista.View,datosVista,new TempDataDictionary(http,sp.GetRequiredService<ITempDataProvider>()),escritor,new HtmlHelperOptions()));var html=escritor.ToString();
 Check(html.Contains("data-dependencia=\""+areaTh.DependenciaId+"\"")&&html.Contains("data-periodo=\"true\"")&&html.Contains("data-fechas=\"true\"")&&html.Contains("__RequestVerificationToken"),"El formulario real incluye la dependencia automática, campos dinámicos y CSRF");
 var carpeta=Path.Combine(root,"artifacts","integracion-tickets-ui");Directory.CreateDirectory(carpeta);await File.WriteAllTextAsync(Path.Combine(carpeta,"formulario.html"),"<!doctype html><html><body>"+html+"<script>"+await File.ReadAllTextAsync(Path.Combine(root,"wwwroot","js","tickets.js"))+"</script></body></html>");
 Console.WriteLine("Pruebas de integración aprobadas. Todos los datos temporales se revierten; no se envían correos.");
}catch(Exception ex){Console.Error.WriteLine(ex);Environment.ExitCode=1;}finally{await tx.RollbackAsync();}

sealed class AccesoPrueba : IHttpContextAccessor { public HttpContext? HttpContext { get; set; } }
