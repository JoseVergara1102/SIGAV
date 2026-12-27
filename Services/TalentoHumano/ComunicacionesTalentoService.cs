using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using MimeKit;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
namespace Sigav.Services.TalentoHumano;

public class ComunicacionesTalentoService(SigavSeguridadContext db, CorreoTalentoService correo, ArchivoThService archivos, ILogger<ComunicacionesTalentoService> logger)
{
 public static void Validar(ComunicacionEntrada x)
 {
  if (!Validator.TryValidateObject(x, new ValidationContext(x), [], true) || x.Solicitud == Guid.Empty)
   throw new ReglaThException("Revisa el tipo, asunto y contenido de la comunicación.");
  var plantilla = PlantillasComunicacionTh.Obtener(x.Tipo);
  if (x.Asunto.Contains('\r') || x.Asunto.Contains('\n')) throw new ReglaThException("El asunto debe ocupar una sola línea.");
  if (x.Grupo && plantilla.Individual) throw new ReglaThException("Esta comunicación contiene información personal y requiere un solo colaborador.");
  if (x.Grupo && x.Adjunto != null) throw new ReglaThException("Los adjuntos se envían individualmente. Selecciona el colaborador dueño del documento.");
  if (!x.Grupo && x.EmpleadoId is not > 0) throw new ReglaThException("Selecciona un colaborador.");
 }
 public async Task<Guid> Crear(ComunicacionEntrada x, int usuarioId, CancellationToken ct)
 {
  Validar(x);
  var contenido=PlantillasComunicacionTh.ConPeriodo(x.Asunto,x.Cuerpo,x.Periodo);
  if (await db.ThComunicaciones.AnyAsync(c => c.Id == x.Solicitud, ct)) throw new ReglaThException("La comunicación ya fue guardada. Consúltala en el historial.");
  var consulta = db.ThEmpleados.AsNoTracking();
  consulta = x.Grupo ? consulta.Where(e => e.Activo && (x.DependenciaId == null || e.DependenciaId == x.DependenciaId)) : consulta.Where(e => e.Id == x.EmpleadoId);
  var empleados = await consulta.OrderBy(e => e.Id).Take(501).ToListAsync(ct);
  if (empleados.Count == 0) throw new ReglaThException("No hay colaboradores para la selección indicada.");
  if (empleados.Count > 500) throw new ReglaThException("Selecciona una dependencia de hasta 500 colaboradores por comunicación.");
  // No se omiten silenciosamente colaboradores sin correo.
  var destinos = empleados.Select(e => new ThComunicacionDestino { EmpleadoId = e.Id, Destinatario = CorreoTalentoService.Direccion(e.Email).Address }).ToList();
  var c = new ThComunicacion { Id = x.Solicitud, Tipo = x.Tipo, Asunto = contenido.Asunto, Cuerpo = contenido.Cuerpo, Creada = RelojTh.Ahora, CreadaPorId = usuarioId, Destinos = destinos };
  ThDocumento? adjunto = null;
  try
  {
   if (x.Adjunto != null)
   {
    adjunto = await archivos.Guardar(x.Adjunto, c.Asunto, "Comunicaciones", usuarioId, x.EmpleadoId, null);
    c.NombreAdjunto = adjunto.NombreOriginal; c.ClaveArchivo = adjunto.ClaveArchivo; c.TipoAdjunto = adjunto.TipoContenido; c.Sha256 = adjunto.Sha256; c.Longitud = adjunto.Longitud;
   }
   db.ThComunicaciones.Add(c);
   await db.SaveChangesAsync(ct);
   return c.Id;
  }
  catch { if (adjunto != null) archivos.Descartar(adjunto); throw; }
 }
 public async Task Editar(ComunicacionEdicion x, CancellationToken ct)
 {
  if (!Validator.TryValidateObject(x, new ValidationContext(x), [], true) || x.Asunto.Contains('\r') || x.Asunto.Contains('\n')) throw new ReglaThException("Revisa el asunto y el mensaje.");
  var c = await db.ThComunicaciones.SingleOrDefaultAsync(c => c.Id == x.Id, ct) ?? throw new ReglaThException("Comunicación no encontrada.");
  if (c.Estado != "Borrador" || Convert.ToBase64String(c.Version) != x.Version) throw new ReglaThException("El borrador cambió o ya fue autorizado. Recarga el detalle.");
  var contenido=PlantillasComunicacionTh.ConPeriodo(x.Asunto,x.Cuerpo,x.Periodo);
  c.Asunto = contenido.Asunto; c.Cuerpo = contenido.Cuerpo;
  await db.SaveChangesAsync(ct);
 }
 public async Task Programar(Guid id, string version, DateTimeOffset fecha, int usuarioId, CancellationToken ct)
 {
  var c = await db.ThComunicaciones.Include(c => c.Destinos).ThenInclude(d => d.Empleado).SingleOrDefaultAsync(c => c.Id == id, ct) ?? throw new ReglaThException("Comunicación no encontrada.");
  if (c.Estado != "Borrador" || Convert.ToBase64String(c.Version) != version) throw new ReglaThException("La comunicación cambió o ya fue autorizada. Recarga el detalle.");
  foreach(var d in c.Destinos)PlantillasComunicacionTh.ValidarEnvio(PlantillasComunicacionTh.PersonalizarAsunto(c.Asunto,d.Empleado),PlantillasComunicacionTh.Personalizar(c.Cuerpo,d.Empleado));
  if (fecha < RelojTh.Ahora.AddMinutes(-1)) throw new ReglaThException("La fecha de programación debe ser actual o futura.");
  await correo.Configuracion(ct);
  foreach (var d in c.Destinos)
   if (CorreoTalentoService.Direccion(d.Empleado.Email).Address != d.Destinatario) throw new ReglaThException("Cambió el correo de un colaborador. Crea una nueva comunicación para revisar el destinatario actualizado.");
  c.Estado = "Programada"; c.Programada = fecha; c.AprobadaPorId = usuarioId;
  await db.SaveChangesAsync(ct);
 }
 public async Task Anular(Guid id, string version, CancellationToken ct)
 {
  var c = await db.ThComunicaciones.SingleOrDefaultAsync(c => c.Id == id, ct) ?? throw new ReglaThException("Comunicación no encontrada.");
  if (c.Estado is not ("Borrador" or "Programada") || Convert.ToBase64String(c.Version) != version) throw new ReglaThException("Solo puedes anular borradores o envíos programados que no hayan iniciado. Recarga el detalle.");
  c.Estado = "Anulada";
  await db.SaveChangesAsync(ct);
 }
 public Task<byte[]> Adjunto(ThComunicacion c, CancellationToken ct) => File.ReadAllBytesAsync(archivos.Ruta(new ThDocumento { ClaveArchivo = c.ClaveArchivo ?? "" }), ct);

 public async Task Procesar(Guid id, CancellationToken ct)
 {
  var c = await db.ThComunicaciones.Include(c => c.Destinos).ThenInclude(d => d.Empleado).SingleOrDefaultAsync(c => c.Id == id, ct);
  if (c == null || c.Estado != "Programada" || c.Programada > RelojTh.Ahora) return;
  c.Estado = "Enviando"; c.Iniciada = RelojTh.Ahora;
  // Rowversion arbitra entre instancias y entre anulación y comienzo del envío.
  try { await db.SaveChangesAsync(ct); }
  catch (DbUpdateConcurrencyException) { db.ChangeTracker.Clear(); return; }
  try
  {
   var config = await correo.Configuracion(ct);
   var clave = correo.AbrirClave(config);
   byte[]? adjunto = null;
   if (c.ClaveArchivo != null)
   {
    if (c.Destinos.Count != 1) throw new ReglaThException("Los adjuntos requieren un solo destinatario.");
    adjunto = await Adjunto(c, ct);
    if (adjunto.Length != c.Longitud || Convert.ToHexString(SHA256.HashData(adjunto)) != c.Sha256) throw new ReglaThException("El adjunto cambió. Anula el envío y crea una nueva comunicación.");
   }
   foreach (var d in c.Destinos.OrderBy(d => d.Id))
   {
    if (d.Estado != "Pendiente") continue;
    var iniciado = false; var aceptado = false;
    try
    {
     // Consultar de nuevo para detectar cambios posteriores a la autorización.
     var empleado = await db.ThEmpleados.AsNoTracking().SingleAsync(e => e.Id == d.EmpleadoId, ct);
     var destino = CorreoTalentoService.Direccion(empleado.Email);
     if (destino.Address != d.Destinatario) throw new ReglaThException("El correo del colaborador cambió después de autorizar el envío.");
     using var mensaje = new MimeMessage();
     mensaje.From.Add(new MailboxAddress(config.NombreRemitente, config.Remitente));
     mensaje.To.Add(destino);
     mensaje.Subject = PlantillasComunicacionTh.PersonalizarAsunto(c.Asunto,empleado);
     var texto=PlantillasComunicacionTh.Personalizar(c.Cuerpo,empleado);
     PlantillasComunicacionTh.ValidarEnvio(mensaje.Subject,texto);
     var cuerpo = new BodyBuilder { TextBody = texto + "\n\n" + config.NombreRemitente };
     if (adjunto != null) cuerpo.Attachments.Add(c.NombreAdjunto!, adjunto, ContentType.Parse(c.TipoAdjunto!));
     mensaje.Body = cuerpo.ToMessageBody();
     d.Estado = "Enviando";
     await db.SaveChangesAsync(ct);
     using var plazo = CancellationTokenSource.CreateLinkedTokenSource(ct);
     plazo.CancelAfter(TimeSpan.FromSeconds(60));
     iniciado = true;
     await correo.Enviar(config, clave, mensaje, plazo.Token);
     aceptado = true; d.Estado = "Enviado"; d.Enviado = RelojTh.Ahora; d.Resultado = "Aceptado por el servidor de correo.";
     await db.SaveChangesAsync(CancellationToken.None);
    }
    catch (Exception ex)
    {
     logger.LogError(ex, "Error en comunicación {ComunicacionId}, destino {DestinoId}.", c.Id, d.Id);
     d.Estado = aceptado || iniciado && ex is not CorreoNoEnviadoException ? "Por confirmar" : "Fallido";
     d.Resultado = aceptado ? "El servidor aceptó el correo; verifica la recepción antes de reenviar." : ex is ReglaThException ? ex.Message : "No se pudo confirmar el envío. Verifica la recepción antes de crear otro envío.";
     await db.SaveChangesAsync(CancellationToken.None);
    }
   }
   c.Estado = c.Destinos.All(d => d.Estado == "Enviado") ? "Finalizada" : "Con incidencias";
  }
  catch (Exception ex)
  {
   logger.LogError(ex, "No se pudo completar la comunicación {ComunicacionId}.", c.Id);
   foreach (var d in c.Destinos.Where(d => d.Estado == "Pendiente")) { d.Estado = "Fallido"; d.Resultado = ex is ReglaThException ? ex.Message : "No se pudo preparar el envío. Revisa la configuración y el adjunto."; }
   // Si un guardado falla tras contactar SMTP, el estado persistido Enviando evita repetirlo.
   foreach (var d in c.Destinos.Where(d => d.Estado == "Enviando")) { d.Estado = "Por confirmar"; d.Resultado = "Verifica la recepción antes de reenviar."; }
   c.Estado = "Con incidencias";
  }
  c.Finalizada = RelojTh.Ahora;
  await db.SaveChangesAsync(CancellationToken.None);
 }
}
