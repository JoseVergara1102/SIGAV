using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using MimeKit;
using Sigav.Areas.Configuracion.Controllers;
using Sigav.Areas.Configuracion.Models;
using Sigav.Areas.TalentoHumano.Controllers;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services;
using Sigav.Services.TalentoHumano;

var root=Path.GetFullPath(args.FirstOrDefault()??".");
var builder=WebApplication.CreateBuilder(new WebApplicationOptions{ContentRootPath=root,ApplicationName=typeof(CertificadosController).Assembly.GetName().Name,EnvironmentName="Development"});
builder.Logging.ClearProviders();
builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
builder.Services.AddSeguridadSigav(builder.Configuration);
await using var app=builder.Build();
app.MapRutasSigav();
using var scope=app.Services.CreateScope();
var services=scope.ServiceProvider;
var db=services.GetRequiredService<SigavSeguridadContext>();
await using var tx=await db.Database.BeginTransactionAsync();
void Check(bool ok,string texto){if(!ok)throw new Exception(texto);Console.WriteLine("OK: "+texto);}
async Task Rechaza(Func<Task> accion,string texto){try{await accion();}catch(ReglaThException){Console.WriteLine("OK: "+texto);return;}throw new Exception(texto);}
var actor=await db.Usuarios.AsNoTracking().FirstAsync(u=>u.Rol.nombre=="Administrador"&&u.estado);
var http=new DefaultHttpContext{RequestServices=services,User=new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier,actor.idCliente.ToString()),new Claim(ClaimTypes.Name,"PruebaCorreo")],"Prueba"))};
http.Items["Sigav.RolId"]=actor.idRol;
services.GetRequiredService<IHttpContextAccessor>().HttpContext=http;
var context=new ActionContext(http,new RouteData(),new ControllerActionDescriptor{ControllerName="Certificados",ActionName="Enviar"});
context.RouteData.Values["area"]="TalentoHumano";context.RouteData.Values["controller"]="Certificados";context.RouteData.Values["action"]="Enviar";
var transporte=new CorreoFalso();
var correo=new CorreoTalentoService(db,services.GetRequiredService<IDataProtectionProvider>(),transporte);
var fakePdf=new PdfFalso();
var envios=new EnvioCertificadoService(db,correo,fakePdf,NullLogger<EnvioCertificadoService>.Instance);
var empleado=new ThEmpleado{TipoIdentificacionId=await db.TiposIdentificacion.Select(t=>t.idTipoIdentificacion).FirstAsync(),NumeroIdentificacion="MAIL"+Guid.NewGuid().ToString("N")[..12],Nombres="Prueba",Apellidos="Correo",Email="colaborador@example.invalid",FechaIngreso=RelojTh.Hoy,FechaRegistro=RelojTh.Ahora};
db.ThEmpleados.Add(empleado);await db.SaveChangesAsync();
var certificado=new ThCertificado{EmpleadoId=empleado.Id,Numero="MAIL-"+Guid.NewGuid().ToString("N")[..12],Tipo="Certificado laboral",Titulo="Certificado de prueba",Contenido="Documento de prueba, sin información personal.",Firmante="Firmante de prueba",CargoFirmante="Talento Humano",InstitucionJson=JsonSerializer.Serialize(new Institucion{Nombre="Institución de prueba"}),Fecha=RelojTh.Ahora,EmitidoPorId=actor.idCliente};
db.ThCertificados.Add(certificado);await db.SaveChangesAsync();
var config=await db.CorreoTalento.SingleOrDefaultAsync();
if(config==null){config=new CorreoTalentoConfiguracion();db.CorreoTalento.Add(config);}
config.Activo=true;config.Servidor="smtp.example.invalid";config.Puerto=587;config.Seguridad="StartTls";config.Remitente="talento@example.invalid";config.NombreRemitente="Talento Humano";config.Usuario=config.Remitente;config.ClaveProtegida=correo.Proteger("clave-exclusiva-de-prueba");
await db.SaveChangesAsync();
Check(config.ClaveProtegida!="clave-exclusiva-de-prueba"&&correo.AbrirClave(config)=="clave-exclusiva-de-prueba","La clave se guarda protegida y se recupera para SMTP");
Task Enviar(Guid solicitud,string? version=null,string? destino=null)=>envios.Enviar(context,certificado.Id,solicitud,version??Convert.ToBase64String(certificado.Version),destino??empleado.Email!,actor.idCliente,CancellationToken.None);
var solicitud=Guid.NewGuid();await Enviar(solicitud);
var enviado=await db.CertificadoEnvios.SingleAsync(e=>e.Id==solicitud);
Check(enviado.Estado=="Enviado"&&enviado.Enviado.HasValue&&transporte.Total==1,"El servidor aceptado queda registrado como Enviado");
Check(transporte.Destino==empleado.Email&&transporte.Remitente==config.Remitente&&transporte.Archivo==certificado.Numero+".pdf"&&Encoding.ASCII.GetString(transporte.Adjunto).StartsWith("%PDF-"),"El correo lleva un único destinatario y el PDF del certificado");
await Rechaza(()=>Enviar(solicitud),"Repetir la misma solicitud no duplica el correo");
Check(transporte.Total==1,"El transporte se invoca una vez ante el doble envío");
await Rechaza(()=>Enviar(Guid.NewGuid(),"version-antigua"),"Se rechazan certificados que cambiaron desde la confirmación");
await Rechaza(()=>Enviar(Guid.NewGuid(),destino:"otro@example.invalid"),"No se permite sustituir el correo registrado");
foreach(var invalido in new[]{"sin-correo","a@example.invalid,b@example.invalid","a@example.invalid\r\nBcc: b@example.invalid"})
 await Rechaza(()=>{CorreoTalentoService.Direccion(invalido);return Task.CompletedTask;},"Se rechaza un destinatario inválido o múltiple");
config.Activo=false;await db.SaveChangesAsync();
await Rechaza(()=>Enviar(Guid.NewGuid()),"La configuración deshabilitada impide nuevos envíos");
config.Activo=true;await db.SaveChangesAsync();
certificado.Anulado=true;await db.SaveChangesAsync();
await Rechaza(()=>Enviar(Guid.NewGuid()),"No se envían certificados anulados");
certificado.Anulado=false;await db.SaveChangesAsync();
fakePdf.Fallar=true;var falloPdf=Guid.NewGuid();await Rechaza(()=>Enviar(falloPdf),"Un error del PDF no contacta al servidor SMTP");
Check((await db.CertificadoEnvios.SingleAsync(e=>e.Id==falloPdf)).Estado=="Fallido"&&transporte.Total==1,"El error de preparación queda registrado sin enviar correo");
fakePdf.Fallar=false;transporte.Fallar=true;var incierto=Guid.NewGuid();await Rechaza(()=>Enviar(incierto),"Un fallo SMTP no se anuncia como correo entregado");
Check((await db.CertificadoEnvios.SingleAsync(e=>e.Id==incierto)).Estado=="Por confirmar","Un resultado SMTP incierto requiere verificación antes de reenviar");
transporte.Fallar=false;
transporte.SinConexion=true;var desconectado=Guid.NewGuid();await Rechaza(()=>Enviar(desconectado),"Un fallo antes de enviar devuelve un diagnóstico de conexión");
Check((await db.CertificadoEnvios.SingleAsync(e=>e.Id==desconectado)).Estado=="Fallido","Una conexión SMTP fallida no queda como entrega incierta");
transporte.SinConexion=false;
var totalAntesPrueba=transporte.Total;await correo.Probar(CancellationToken.None);
Check(transporte.Pruebas==1&&transporte.Total==totalAntesPrueba,"Comprobar conexión no envía mensajes");
var controlador=new CorreoTalentoController(db,correo,NullLogger<CorreoTalentoController>.Instance){ControllerContext=new ControllerContext(context),TempData=new TempDataDictionary(http,services.GetRequiredService<ITempDataProvider>())};
var entrada=new CorreoTalentoEntrada{Activo=true,Servidor=config.Servidor,Puerto=config.Puerto,Seguridad=config.Seguridad,Remitente=config.Remitente,NombreRemitente=config.NombreRemitente,Usuario=config.Usuario,Version=Convert.ToBase64String(config.Version)};
var protegida=config.ClaveProtegida;
Check(await controlador.Index(entrada) is RedirectToActionResult&&config.ClaveProtegida==protegida,"Dejar la clave vacía conserva la contraseña guardada");
entrada.Version="version-antigua";
Check(await controlador.Index(entrada) is ViewResult,"Se rechaza una configuración con versión antigua");
controlador.ModelState.Clear();entrada.Version=Convert.ToBase64String(config.Version);entrada.Clave="secreto-no-devolver";controlador.ModelState.AddModelError("Puerto","Puerto inválido");controlador.ModelState.SetModelValue("Clave",entrada.Clave,entrada.Clave);
var invalida=(ViewResult)await controlador.Index(entrada);
Check(((CorreoTalentoEntrada)invalida.Model!).Clave==null&&!controlador.ModelState.ContainsKey("Clave"),"Un formulario inválido no devuelve la contraseña en modelo ni ModelState");
Check(!await db.Auditoria.AnyAsync(a=>a.Entidad=="CorreoTalento"&&((a.Antes??"").Contains("clave-exclusiva-de-prueba")||(a.Despues??"").Contains("clave-exclusiva-de-prueba")||(a.Despues??"").Contains("ClaveProtegida"))),"La auditoría de configuración omite la contraseña y su valor protegido");
var nav=services.GetRequiredService<NavegacionService>();
Check(await nav.PuedeAsync("cfg.correo-th",AccionPermiso.Editar),"Administrador puede configurar el correo");
http.Items["Sigav.RolId"]=await db.Roles.Where(r=>r.nombre=="Usuario").Select(r=>r.idRol).SingleAsync();nav.Invalidar();
Check(!await nav.PuedeAsync("cfg.correo-th")&&!await nav.PuedeAsync("th.certificados",AccionPermiso.Aprobar),"Usuario no puede configurar ni enviar certificados institucionales");
http.Items["Sigav.RolId"]=actor.idRol;nav.Invalidar();
if(args.Contains("--pdf")){
 var real=services.GetRequiredService<IPdfCertificado>();var bytes=await real.Generar(context,certificado,CancellationToken.None);
 Check(bytes.Length>1000&&Encoding.ASCII.GetString(bytes,0,5)=="%PDF-","El formato real de certificado genera un PDF adjuntable");
}
await tx.RollbackAsync();
Console.WriteLine("Pruebas aprobadas. Datos temporales revertidos; ningún correo real enviado.");

sealed class PdfFalso : IPdfCertificado
{
 public bool Fallar;
 public Task<byte[]> Generar(ActionContext contexto,ThCertificado certificado,CancellationToken ct)=>Fallar?throw new IOException("PDF de prueba no disponible"):Task.FromResult(Encoding.ASCII.GetBytes("%PDF-1.4\n%%EOF"));
}
sealed class CorreoFalso : ITransporteCorreoTalento
{
 public int Total,Pruebas;public bool Fallar,SinConexion;public string? Destino,Remitente,Archivo;public byte[] Adjunto=[];
 public Task Probar(CorreoTalentoConfiguracion config,string clave,CancellationToken ct){Pruebas++;return Task.CompletedTask;}
 public async Task Enviar(CorreoTalentoConfiguracion config,string clave,MimeMessage mensaje,CancellationToken ct)
 {
  if(SinConexion)throw new CorreoNoEnviadoException("No se pudo conectar. No se envió ningún correo.");
  Total++;if(Fallar)throw new IOException("Fallo SMTP simulado");
  if(mensaje.To.Count!=1)throw new Exception("Debe existir un solo destinatario");
  Destino=((MailboxAddress)mensaje.To[0]).Address;Remitente=((MailboxAddress)mensaje.From[0]).Address;
  var adjunto=(MimePart)mensaje.Attachments.Single();Archivo=adjunto.FileName;
  using var buffer=new MemoryStream();await adjunto.Content!.DecodeToAsync(buffer,ct);Adjunto=buffer.ToArray();
 }
}
