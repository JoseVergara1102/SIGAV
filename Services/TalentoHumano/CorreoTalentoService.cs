using System.Security.Cryptography;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using MimeKit;
using Sigav.Areas.Configuracion.Models;
using Sigav.Data;
namespace Sigav.Services.TalentoHumano;

public interface ITransporteCorreoTalento
{
 Task Enviar(CorreoTalentoConfiguracion config, string clave, MimeMessage mensaje, CancellationToken cancelacion);
 Task Probar(CorreoTalentoConfiguracion config, string clave, CancellationToken cancelacion);
}
public class CorreoNoEnviadoException(string mensaje) : ReglaThException(mensaje);

public class TransporteCorreoTalento(ILogger<TransporteCorreoTalento> logger) : ITransporteCorreoTalento
{
 private async Task<SmtpClient> Conectar(CorreoTalentoConfiguracion config, string clave, CancellationToken cancelacion)
 {
  var seguridad = config.Seguridad switch { "StartTls" => SecureSocketOptions.StartTls, "SslOnConnect" => SecureSocketOptions.SslOnConnect, _ => throw new CorreoNoEnviadoException("Selecciona una conexión SMTP segura en Configuración.") };
  var smtp = new SmtpClient { Timeout = 20000 };
  using var plazo = CancellationTokenSource.CreateLinkedTokenSource(cancelacion);
  plazo.CancelAfter(TimeSpan.FromSeconds(25));
  try
  {
   await smtp.ConnectAsync(config.Servidor, config.Puerto, seguridad, plazo.Token);
   await smtp.AuthenticateAsync(config.Usuario, clave, plazo.Token);
   return smtp;
  }
  catch(Exception ex) when(ex is System.Net.Sockets.SocketException or IOException or TimeoutException or OperationCanceledException or MailKit.Security.AuthenticationException or SslHandshakeException or SmtpCommandException or SmtpProtocolException or MailKit.ServiceNotAuthenticatedException)
  {
   logger.LogWarning(ex,"Fallo conectando o autenticando el correo en {Servidor}:{Puerto}.",config.Servidor,config.Puerto);
   smtp.Dispose();
   var mensaje = ex is MailKit.Security.AuthenticationException or MailKit.ServiceNotAuthenticatedException
    ? "El servidor de correo rechazó la autenticación. Revisa el usuario y la clave de aplicación en Configuración / Correo de Talento Humano. No se envió ningún correo."
    : ex is SslHandshakeException
    ? "No se pudo establecer la conexión segura del correo. Revisa el puerto, el tipo de seguridad y el certificado del servidor. No se envió ningún correo."
    : $"No se pudo conectar o autenticar con {config.Servidor} por el puerto {config.Puerto}. Revisa la salida SMTP del servidor, el firewall y la configuración de correo. No se envió ningún correo.";
   throw new CorreoNoEnviadoException(mensaje);
  }
  catch { smtp.Dispose(); throw; }
 }
 public async Task Probar(CorreoTalentoConfiguracion config, string clave, CancellationToken cancelacion)
 {
  using var smtp = await Conectar(config, clave, cancelacion);
  // Solo conexión y autenticación; no se crea ni se envía ningún mensaje.
 }
 public async Task Enviar(CorreoTalentoConfiguracion config, string clave, MimeMessage mensaje, CancellationToken cancelacion)
 {
  using var smtp = await Conectar(config, clave, cancelacion);
  await smtp.SendAsync(mensaje, cancelacion);
  // Una desconexión posterior no convierte en fallido un mensaje ya aceptado.
 }
}

public class CorreoTalentoService(SigavSeguridadContext db, IDataProtectionProvider proteccion, ITransporteCorreoTalento transporte)
{
 private readonly IDataProtector protector = proteccion.CreateProtector("SigavCCV.CorreoTalento.Clave.v1");
 public string Proteger(string clave) => protector.Protect(clave);
 public string AbrirClave(CorreoTalentoConfiguracion config)
 {
  try { return protector.Unprotect(config.ClaveProtegida); }
  catch (CryptographicException) { throw new ReglaThException("No se pudo leer la clave del correo. Guárdala nuevamente desde Configuración / Correo de Talento Humano."); }
 }
 public async Task<CorreoTalentoConfiguracion> Configuracion(CancellationToken ct)
 {
  var config = await db.CorreoTalento.AsNoTracking().SingleOrDefaultAsync(ct);
  if (config is not { Activo: true } || string.IsNullOrWhiteSpace(config.ClaveProtegida)) throw new ReglaThException("El correo de Talento Humano está deshabilitado o incompleto. Configúralo en el módulo Configuración.");
  return config;
 }
 public static MailboxAddress Direccion(string? valor)
 {
  if (string.IsNullOrWhiteSpace(valor) || !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(valor.Trim()) || valor.Contains('\r') || valor.Contains('\n') || !MailboxAddress.TryParse(valor, out var direccion) || !string.Equals(direccion.Address, valor.Trim(), StringComparison.OrdinalIgnoreCase))
   throw new ReglaThException("El colaborador no tiene un correo electrónico válido. Actualiza su ficha antes de enviar.");
  return direccion;
 }
 public Task Enviar(CorreoTalentoConfiguracion config, string clave, MimeMessage mensaje, CancellationToken ct) => transporte.Enviar(config, clave, mensaje, ct);
 public async Task Probar(CancellationToken ct)
 {
  var config = await Configuracion(ct);
  await transporte.Probar(config, AbrirClave(config), ct);
 }
}
