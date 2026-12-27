using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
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
using MimeKit;
using Sigav.Areas.Configuracion.Models;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Services.TalentoHumano;

void Check(bool ok, string texto) { if (!ok) throw new Exception(texto); Console.WriteLine("OK: " + texto); }
async Task Rechaza(Func<Task> accion, string texto) { try { await accion(); } catch (ReglaThException) { Console.WriteLine("OK: " + texto); return; } throw new Exception(texto); }
var entrada = new ComunicacionEntrada { Tipo = "nomina", Asunto = "Nómina", Cuerpo = "Hola, {nombre}.", EmpleadoId = 1 };
Check(PlantillasComunicacionTh.Todas.Length == 12, "Hay plantillas para las doce categorías solicitadas");
var personaEjemplo=new ThEmpleado{Nombres="María",Apellidos="Pérez"};
Check(PlantillasComunicacionTh.Personalizar("Información del período.",personaEjemplo)=="Hola, María Pérez.\n\nInformación del período.","El saludo carga el nombre completo sin escribir marcadores");
Check(PlantillasComunicacionTh.Personalizar("Hola, {NOMBRE}. Tu información.",personaEjemplo)=="Hola, María Pérez. Tu información.","Borradores anteriores reconocen NOMBRE en mayúsculas sin duplicar el saludo");
Check(PlantillasComunicacionTh.PersonalizarAsunto("Información de {Nombre}",personaEjemplo)=="Información de María Pérez","El asunto también carga el nombre real");
Check(PlantillasComunicacionTh.Meses.SequenceEqual(new[]{"Enero","Febrero","Marzo","Abril","Mayo","Junio","Julio","Agosto","Septiembre","Octubre","Noviembre","Diciembre"}),"Se ofrecen los doce meses del año sin restringir el período actual");
foreach(var plantilla in PlantillasComunicacionTh.Todas)PlantillasComunicacionTh.ValidarEnvio(plantilla.Asunto,PlantillasComunicacionTh.Personalizar(plantilla.Cuerpo,personaEjemplo));
Check(PlantillasComunicacionTh.Todas.All(p=>!p.Cuerpo.Contains('{')&&!p.Cuerpo.Contains('[')&&!p.Asunto.Contains('[')),"Las plantillas nuevas no presentan marcadores pendientes");
foreach(var mes in PlantillasComunicacionTh.Meses){var contenido=PlantillasComunicacionTh.ConPeriodo("Comprobante","Tu información",mes);Check(contenido.Asunto.EndsWith(" · "+mes)&&PlantillasComunicacionTh.LeerPeriodo(contenido.Cuerpo)==mes,"Período libre: "+mes);}
var libre=PlantillasComunicacionTh.ConPeriodo("Comprobante","Tu información","Primera quincena de febrero 2027");
var repetido=PlantillasComunicacionTh.ConPeriodo(libre.Asunto,libre.Cuerpo,"Primera quincena de febrero 2027");
Check(libre==repetido,"El guardado y la vista previa no duplican el período");
var cambiadoPeriodo=PlantillasComunicacionTh.ConPeriodo(libre.Asunto,libre.Cuerpo,"Diciembre");
Check(cambiadoPeriodo.Asunto=="Comprobante · Diciembre"&&cambiadoPeriodo.Cuerpo=="Período: Diciembre\n\nTu información","Cambiar el período conserva el mensaje y reemplaza el anterior");
await Rechaza(()=>{PlantillasComunicacionTh.ValidarEnvio("Asunto","Hola, {CARGO}.");return Task.CompletedTask;},"No se autoriza un marcador desconocido sin resolver");
await Rechaza(()=>{PlantillasComunicacionTh.ConPeriodo("Asunto","Texto","Enero\nBcc: otro");return Task.CompletedTask;},"El período no permite introducir cabeceras ni saltos de línea");
foreach (var p in PlantillasComunicacionTh.Todas.Where(p => p.Individual))
 await Rechaza(() => { ComunicacionesTalentoService.Validar(new() { Tipo = p.Codigo, Asunto = "Asunto", Cuerpo = "Texto", Grupo = true }); return Task.CompletedTask; }, $"{p.Nombre} rechaza envíos grupales");
entrada.Asunto = "Asunto\r\nBcc: otro@example.invalid";
await Rechaza(() => { ComunicacionesTalentoService.Validar(entrada); return Task.CompletedTask; }, "Se impide inyectar cabeceras desde el asunto");
Check(!AuditoriaTalentoIntegral.Permitir(new ThComunicacion(), "Cuerpo") && !AuditoriaTalentoIntegral.Permitir(new ThComunicacion(), "Sha256") && !AuditoriaTalentoIntegral.Permitir(new ThComunicacionDestino(), "Destinatario"), "La auditoría general excluye contenido, archivo y correo");
var root = Path.GetFullPath(args.FirstOrDefault(a => !a.StartsWith("--")) ?? ".");
var builder = WebApplication.CreateBuilder(new WebApplicationOptions { ContentRootPath = root, ApplicationName = typeof(ThComunicacion).Assembly.GetName().Name, EnvironmentName = "Development" });
builder.Logging.ClearProviders();
builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
builder.Services.AddSeguridadSigav(builder.Configuration);
await using var app = builder.Build();
app.MapRutasSigav();
using var scope = app.Services.CreateScope(); var services = scope.ServiceProvider;
var db = services.GetRequiredService<SigavSeguridadContext>();
var sql = InicializadorComunicacionesTalento.Generar(db);
Check(sql.Contains("CREATE TABLE [ThComunicacion]") && sql.Contains("usp_ThComunicacionDestino_Actualizar") && sql.Contains("[Version]=@Version_Original"), "Esquema y procedimientos incorporan control de concurrencia");
if (!args.Contains("--integracion")) { Console.WriteLine("Pruebas sin conexión aprobadas. Usa --integracion para verificar persistencia y transporte simulado."); return; }
await using var tx = await db.Database.BeginTransactionAsync();
var archivos = services.GetRequiredService<ArchivoThService>();
var temporales = new List<ThDocumento>();
try
{
 await db.Database.ExecuteSqlRawAsync(sql);
 await db.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(Path.Combine(root, "Database", "ActualizarCorreoTalento.sql")));
 await db.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(Path.Combine(root, "Database", "ComunicacionesTalento-Navegacion.sql")));
 var actor = await db.Usuarios.AsNoTracking().FirstAsync(u => u.Rol.nombre == "Administrador" && u.estado);
 services.GetRequiredService<IHttpContextAccessor>().HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, actor.idCliente.ToString()), new Claim(ClaimTypes.Name, "PruebaComunicaciones")], "Prueba")) };
 var transporte = new TransporteFalso();
 var correo = new CorreoTalentoService(db, services.GetRequiredService<IDataProtectionProvider>(), transporte);
 var service = new ComunicacionesTalentoService(db, correo, archivos, NullLogger<ComunicacionesTalentoService>.Instance);
 var config = await db.CorreoTalento.SingleOrDefaultAsync();
 if (config == null) { config = new(); db.CorreoTalento.Add(config); }
 config.Activo = true; config.Servidor = "smtp.example.invalid"; config.Usuario = "talento@example.invalid"; config.Remitente = config.Usuario; config.NombreRemitente = "Talento Humano"; config.ClaveProtegida = correo.Proteger("solo-pruebas");
 var sede = new Sede { Codigo = Guid.NewGuid().ToString("N")[..10], Nombre = "Prueba comunicaciones" };
 var dep = new Dependencia { Sede = sede, Codigo = "TEST", Nombre = "Prueba comunicaciones" }; db.Dependencias.Add(dep);
 var tipoId = await db.TiposIdentificacion.Select(t => t.idTipoIdentificacion).FirstAsync();
 ThEmpleado Empleado(string nombre) => new() { TipoIdentificacionId = tipoId, NumeroIdentificacion = "COM" + Guid.NewGuid().ToString("N")[..15], Nombres = nombre, Apellidos = "Prueba", Email = nombre.ToLowerInvariant() + "@example.invalid", FechaIngreso = RelojTh.Hoy, FechaRegistro = RelojTh.Ahora, Dependencia = dep };
 var uno = Empleado("Uno"); var dos = Empleado("Dos"); db.ThEmpleados.AddRange(uno, dos); await db.SaveChangesAsync();
 async Task<ThComunicacion> Crear(string tipo = "comunicados", IFormFile? adjunto = null, bool grupo = false)
 {
  var id = await service.Crear(new() { Tipo = tipo, EmpleadoId = uno.Id, Grupo = grupo, DependenciaId = dep.Id, Asunto = "Prueba de " + tipo, Cuerpo = "Hola, {nombre}. Contenido privado de prueba.", Adjunto = adjunto }, actor.idCliente, CancellationToken.None);
  var c = await db.ThComunicaciones.Include(c => c.Destinos).SingleAsync(c => c.Id == id);
  if (c.ClaveArchivo != null) temporales.Add(new() { ClaveArchivo = c.ClaveArchivo });
  return c;
 }
 Task Autorizar(ThComunicacion c, DateTimeOffset? fecha = null) => service.Programar(c.Id, Convert.ToBase64String(c.Version), fecha ?? RelojTh.Ahora, actor.idCliente, CancellationToken.None);
 foreach (var p in PlantillasComunicacionTh.Todas)
 {
  var c = await Crear(p.Codigo); var antes = transporte.Mensajes.Count;
  Check(c.Estado == "Borrador" && transporte.Mensajes.Count == antes, $"{p.Nombre}: guardar no envía");
  await Autorizar(c); await service.Procesar(c.Id, CancellationToken.None);
  Check(c.Estado == "Finalizada" && c.Destinos.Single().Estado == "Enviado" && transporte.Mensajes.Count == antes + 1, $"{p.Nombre}: envío individual aceptado y registrado");
  await service.Procesar(c.Id, CancellationToken.None);
  Check(transporte.Mensajes.Count == antes + 1, "Procesar otra vez no duplica un correo aceptado");
 }
 var grupo = await Crear(grupo: true); await Autorizar(grupo); var inicioGrupo = transporte.Mensajes.Count; await service.Procesar(grupo.Id, CancellationToken.None);
 Check(grupo.Destinos.Count == 2 && transporte.Mensajes.Count == inicioGrupo + 2 && transporte.Mensajes.TakeLast(2).All(m => m.To.Mailboxes.Count() == 1 && m.Cc.Count == 0 && m.Bcc.Count == 0), "Los grupos generan mensajes separados y ocultan otros destinatarios");
 Check(transporte.Mensajes[^2].TextBody!.Contains("Uno Prueba") && transporte.Mensajes[^1].TextBody!.Contains("Dos Prueba"), "El saludo se personaliza por colaborador");
var mensualId=await service.Crear(new(){Tipo="nomina",EmpleadoId=uno.Id,Asunto="Información de {NOMBRE}",Cuerpo="Tu información de nómina.",Periodo="Febrero"},actor.idCliente,CancellationToken.None);
var mensual=await db.ThComunicaciones.Include(c=>c.Destinos).SingleAsync(c=>c.Id==mensualId);await Autorizar(mensual);await service.Procesar(mensual.Id,CancellationToken.None);
Check(transporte.Mensajes[^1].Subject=="Información de Uno Prueba · Febrero"&&transporte.Mensajes[^1].TextBody!.Replace("\r\n","\n").StartsWith("Hola, Uno Prueba.\n\nPeríodo: Febrero")&&!transporte.Mensajes[^1].TextBody!.Contains("{NOMBRE}"),"El transporte recibe nombre real y mes libre en asunto y mensaje");
var grupoNuevoId=await service.Crear(new(){Tipo="comunicados",Grupo=true,DependenciaId=dep.Id,Asunto="Información mensual",Cuerpo="Mensaje general",Periodo="Diciembre"},actor.idCliente,CancellationToken.None);
var grupoNuevo=await db.ThComunicaciones.Include(c=>c.Destinos).SingleAsync(c=>c.Id==grupoNuevoId);await Autorizar(grupoNuevo);await service.Procesar(grupoNuevo.Id,CancellationToken.None);
Check(transporte.Mensajes[^2].TextBody!.StartsWith("Hola, Uno Prueba.")&&transporte.Mensajes[^1].TextBody!.StartsWith("Hola, Dos Prueba.")&&transporte.Mensajes.TakeLast(2).All(m=>m.Subject?.EndsWith("Diciembre")==true),"Un grupo sin marcadores recibe saludos distintos con el mismo período");
 using var pdf = new MemoryStream(Encoding.ASCII.GetBytes("%PDF-1.4\n%%EOF"));
 var archivo = new FormFile(pdf, 0, pdf.Length, "Adjunto", "nomina.pdf");
 var conAdjunto = await Crear("nomina", archivo); await Autorizar(conAdjunto); await service.Procesar(conAdjunto.Id, CancellationToken.None);
 Check(transporte.Mensajes[^1].Attachments.OfType<MimePart>().Single().FileName == "nomina.pdf", "Se adjunta el archivo validado del colaborador");
 var futuro = await Crear(); await Autorizar(futuro, RelojTh.Ahora.AddDays(1)); var antesFuturo = transporte.Mensajes.Count; await service.Procesar(futuro.Id, CancellationToken.None);
 Check(futuro.Estado == "Programada" && transporte.Mensajes.Count == antesFuturo, "No se envían comunicaciones antes de la fecha programada");
 await service.Anular(futuro.Id, Convert.ToBase64String(futuro.Version), CancellationToken.None); await service.Procesar(futuro.Id, CancellationToken.None);
 Check(transporte.Mensajes.Count == antesFuturo && futuro.Estado == "Anulada", "Anular cancela un envío programado");
 var cambiado = await Crear(); await Autorizar(cambiado); uno.Email = "cambio@example.invalid"; await db.SaveChangesAsync(); await service.Procesar(cambiado.Id, CancellationToken.None);
 Check(cambiado.Destinos.Single().Estado == "Fallido" && transporte.Mensajes.Count == antesFuturo, "Cambiar el destinatario después de autorizar bloquea el envío");
 uno.Email = "uno@example.invalid"; await db.SaveChangesAsync();
 var fallo = await Crear(); await Autorizar(fallo); transporte.Fallo = "conexion"; await service.Procesar(fallo.Id, CancellationToken.None);
 Check(fallo.Destinos.Single().Estado == "Fallido", "Una conexión rechazada se registra como Fallido");
 var incierto = await Crear(); await Autorizar(incierto); transporte.Fallo = "incierto"; await service.Procesar(incierto.Id, CancellationToken.None);
 Check(incierto.Destinos.Single().Estado == "Por confirmar", "Un fallo durante SMTP queda Por confirmar y no se reintenta");
 transporte.Fallo = null;
 var deshabilitado = await Crear(); await Autorizar(deshabilitado); config.Activo = false; await db.SaveChangesAsync(); await service.Procesar(deshabilitado.Id, CancellationToken.None);
 Check(deshabilitado.Destinos.Single().Estado == "Fallido", "Deshabilitar la cuenta bloquea correos pendientes");
 config.Activo = true; await db.SaveChangesAsync();
 var duplicada = new ComunicacionEntrada { EmpleadoId = uno.Id, Asunto = "Duplicada", Cuerpo = "Prueba" }; await service.Crear(duplicada, actor.idCliente, CancellationToken.None);
 await Rechaza(() => service.Crear(duplicada, actor.idCliente, CancellationToken.None), "La misma solicitud no guarda dos comunicaciones");
 var editable = await Crear(); var versionAntigua = Convert.ToBase64String(editable.Version);
 await service.Editar(new() { Id = editable.Id, Version = versionAntigua, Asunto = "Asunto corregido", Cuerpo = "Hola, {nombre}. Fecha: [fecha]." }, CancellationToken.None);
 await Rechaza(() => service.Programar(editable.Id, versionAntigua, RelojTh.Ahora, actor.idCliente, CancellationToken.None), "Un formulario anterior a la edición no autoriza el contenido nuevo");
 await Rechaza(() => Autorizar(editable), "No se envían plantillas con campos entre corchetes sin completar");
 await service.Editar(new() { Id = editable.Id, Version = Convert.ToBase64String(editable.Version), Asunto = "Asunto corregido", Cuerpo = "Hola, {nombre}. Fecha: 22 de diciembre." }, CancellationToken.None);
 await Autorizar(editable);
 await Rechaza(() => service.Editar(new() { Id = editable.Id, Version = Convert.ToBase64String(editable.Version), Asunto = "Cambio tardío", Cuerpo = "Texto" }, CancellationToken.None), "El contenido autorizado queda inmutable");
 using var pdfAlterado = new MemoryStream(Encoding.ASCII.GetBytes("%PDF-1.4\n%%EOF"));
 var alterado = await Crear("nomina", new FormFile(pdfAlterado, 0, pdfAlterado.Length, "Adjunto", "alterado.pdf"));
 await Autorizar(alterado); await File.AppendAllTextAsync(archivos.Ruta(new() { ClaveArchivo = alterado.ClaveArchivo! }), "cambio"); var antesAlterado = transporte.Mensajes.Count;
 await service.Procesar(alterado.Id, CancellationToken.None);
 Check(alterado.Destinos.Single().Estado == "Fallido" && transporte.Mensajes.Count == antesAlterado, "Un adjunto alterado después de autorizar no se envía");
 var nav = services.GetRequiredService<Sigav.Services.NavegacionService>();
 Check(await nav.PuedeAsync("th.comunicaciones", AccionPermiso.Aprobar), "El Administrador puede autorizar comunicaciones");
 var http = services.GetRequiredService<IHttpContextAccessor>().HttpContext!; http.RequestServices = services; http.Request.Scheme = "http"; http.Request.Host = new HostString("localhost"); http.Request.Method = "GET";
 http.SetEndpoint(new Endpoint(_ => Task.CompletedTask, new EndpointMetadataCollection(new Sigav.Security.ModuloAttribute("th.comunicaciones")), "Prueba comunicaciones"));
 var ruta = new RouteData(); ruta.Values["area"] = "TalentoHumano"; ruta.Values["controller"] = "Comunicaciones"; ruta.Values["action"] = "Index";
 var action = new ActionContext(http, ruta, new ControllerActionDescriptor { ControllerName = "Comunicaciones", ActionName = "Index" });
 async Task<string> Render(string nombre, object modelo)
 {
  ruta.Values["action"] = nombre;
  var vista = services.GetRequiredService<IRazorViewEngine>().GetView(null, "~/Areas/TalentoHumano/Views/Comunicaciones/" + nombre + ".cshtml", false);
  Check(vista.Success, "Vista Razor disponible: " + nombre);
  var datos = new ViewDataDictionary(new EmptyModelMetadataProvider(), new ModelStateDictionary()) { Model = modelo };
  datos["Dependencias"] = new SelectList(new[] { new { dep.Id, dep.Nombre } }, "Id", "Nombre");
  using var salida = new StringWriter();
  await vista.View.RenderAsync(new ViewContext(action, vista.View, datos, new TempDataDictionary(http, services.GetRequiredService<ITempDataProvider>()), salida, new HtmlHelperOptions()));
  return salida.ToString();
 }
 Check((await Render("Index", new ComunicacionLista { Comunicaciones = [conAdjunto], Total = 1, Pagina = 1 })).Contains("Revisar / historial"), "El historial renderiza sus acciones");
 var crearHtml = await Render("Crear", new ComunicacionEntrada { EmpleadoId = uno.Id, Asunto = "Asunto", Cuerpo = "Texto" });
 Check(crearHtml.Contains("colaborador-") && crearHtml.Contains("__RequestVerificationToken") && crearHtml.Contains("multipart/form-data"), "El formulario incorpora buscador, protección CSRF y adjunto");
 Check(crearHtml.Contains("mesesComunicacion")&&PlantillasComunicacionTh.Meses.All(m=>crearHtml.Contains("value=\""+m+"\""))&&crearHtml.Contains("data-editor-preview"),"El formulario ofrece enero a diciembre, período libre y vista previa");
 Check((await Render("Detalle", editable)).Contains("Destinatarios e historial"), "El detalle renderiza destinatarios y seguimiento");
 Check((await Render("Detalle",grupoNuevo)).Contains("data-preview-recipient"),"El detalle permite revisar el mensaje de cada colaborador del grupo");
 Check((await Render("Editar", new ComunicacionEdicion { Id = editable.Id, Version = Convert.ToBase64String(editable.Version), Asunto = "Texto <script>alert(1)</script>", Cuerpo = "Mensaje" })).Contains("&lt;script&gt;"), "El editor escapa contenido HTML del asunto");
 services.GetRequiredService<IHttpContextAccessor>().HttpContext!.Items["Sigav.RolId"] = await db.Roles.Where(r => r.nombre == "Usuario").Select(r => r.idRol).SingleAsync(); nav.Invalidar();
 Check(!await nav.PuedeAsync("th.comunicaciones", AccionPermiso.Aprobar), "El rol Usuario no recibe permiso para autorizar comunicaciones");
 Check(!await db.Auditoria.AnyAsync(a => (a.Entidad == "ThComunicacion" || a.Entidad == "ThComunicacionDestino") && (a.Despues ?? "").Contains("Contenido privado de prueba")), "El contenido personal no aparece en la auditoría general");
 Console.WriteLine("Pruebas de integración aprobadas. Transporte simulado; ningún correo real enviado.");
}
finally
{
 await tx.RollbackAsync();
 foreach (var d in temporales) archivos.Descartar(d);
}

sealed class TransporteFalso : ITransporteCorreoTalento
{
 public string? Fallo;
 public List<MimeMessage> Mensajes { get; } = [];
 public Task Probar(CorreoTalentoConfiguracion config, string clave, CancellationToken ct) => Task.CompletedTask;
 public async Task Enviar(CorreoTalentoConfiguracion config, string clave, MimeMessage mensaje, CancellationToken ct)
 {
  if (Fallo == "conexion") throw new CorreoNoEnviadoException("Conexión simulada rechazada.");
  if (Fallo == "incierto") throw new IOException("Resultado SMTP simulado incierto.");
  using var buffer = new MemoryStream(); await mensaje.WriteToAsync(buffer, ct); buffer.Position = 0;
  Mensajes.Add(await MimeMessage.LoadAsync(buffer, ct));
 }
}
