using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MimeKit;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
namespace Sigav.Services.TalentoHumano;

public class EnvioCertificadoService(SigavSeguridadContext db, CorreoTalentoService correo, IPdfCertificado pdf, ILogger<EnvioCertificadoService> logger)
{
 public async Task Enviar(ActionContext contexto, int id, Guid solicitud, string version, string destinatarioConfirmado, int usuarioId, CancellationToken ct)
 {
  if (solicitud == Guid.Empty) throw new ReglaThException("Recarga la confirmación antes de enviar.");
  if (await db.CertificadoEnvios.AnyAsync(e => e.Id == solicitud, ct)) throw new ReglaThException("Este envío ya fue registrado. Consulta su estado en el historial antes de volver a enviar.");
  var c = await db.ThCertificados.AsNoTracking().Include(c => c.Empleado).SingleOrDefaultAsync(c => c.Id == id && !c.Anulado, ct) ?? throw new ReglaThException("El certificado no existe o fue anulado.");
  if (Convert.ToBase64String(c.Version) != version) throw new ReglaThException("El certificado cambió. Recarga la confirmación antes de enviar.");
  var destino = CorreoTalentoService.Direccion(c.Empleado.Email);
  if (destino.Address != destinatarioConfirmado) throw new ReglaThException("El correo del colaborador cambió. Revisa nuevamente el destinatario.");
  var config = await correo.Configuracion(ct);
  var clave = correo.AbrirClave(config);
  var envio = new ThCertificadoEnvio { Id=solicitud,CertificadoId=id,Destinatario=destino.Address,UsuarioId=usuarioId,Fecha=RelojTh.Ahora };
  db.CertificadoEnvios.Add(envio);
  try { await db.SaveChangesAsync(ct); }
  catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.SqlClient.SqlException sql && sql.Number is 2601 or 2627)
  { throw new ReglaThException("Este envío ya está en curso. Consulta su estado en el historial."); }
  var iniciado = false;
  var aceptado = false;
  try
  {
   var bytes = await pdf.Generar(contexto, c, ct);
   using var mensaje = new MimeMessage();
   mensaje.From.Add(new MailboxAddress(config.NombreRemitente, config.Remitente));
   mensaje.To.Add(destino);
   mensaje.Subject = $"Talento Humano · {c.Numero}";
   var cuerpo = new BodyBuilder { TextBody=$"Hola, {c.Empleado.NombreCompleto}.\n\nAdjuntamos el documento {c.Titulo}, número {c.Numero}, emitido por Talento Humano.\n\nTambién puedes consultarlo en el portal del colaborador.\n\n{config.NombreRemitente}" };
   cuerpo.Attachments.Add($"{c.Numero}.pdf",bytes,new ContentType("application","pdf"));
   mensaje.Body=cuerpo.ToMessageBody();
   // Revalidar después de generar el PDF y antes de contactar al servidor de correo.
   var vigente = await db.ThCertificados.AsNoTracking().AnyAsync(x => x.Id==id && !x.Anulado && x.Version==c.Version && x.Empleado.Email==envio.Destinatario, ct);
   if (!vigente) throw new ReglaThException("El certificado o el destinatario cambió durante la preparación. Revisa los datos antes de enviar.");
   envio.Estado="Enviando";
   await db.SaveChangesAsync(ct);
   using var plazo=CancellationTokenSource.CreateLinkedTokenSource(ct);
   plazo.CancelAfter(TimeSpan.FromSeconds(60));
   iniciado=true;
   await correo.Enviar(config,clave,mensaje,plazo.Token);
   aceptado=true;
   envio.Estado="Enviado";envio.Enviado=RelojTh.Ahora;
   await db.SaveChangesAsync(CancellationToken.None);
  }
  catch (Exception ex)
  {
   logger.LogError(ex,"Error en el envío {EnvioId} del certificado {CertificadoId}.",solicitud,id);
   if (aceptado) throw new ReglaThException("El servidor aceptó el correo, pero no se pudo actualizar el historial. No repitas el envío sin verificarlo con el colaborador.");
   envio.Estado=iniciado && ex is not CorreoNoEnviadoException ? "Por confirmar" : "Fallido";
   try { await db.SaveChangesAsync(CancellationToken.None); } catch (Exception registro) { logger.LogError(registro,"No se pudo registrar el estado del envío {EnvioId}.",solicitud); }
   if (ex is ReglaThException) throw;
   throw new ReglaThException(iniciado ? "No se pudo confirmar el envío con el servidor de correo. Verifica el historial y la recepción antes de reenviar; revisa también la configuración SMTP." : "No se pudo preparar el PDF para el correo. Revisa la configuración de impresión del servidor.");
  }
 }
}
