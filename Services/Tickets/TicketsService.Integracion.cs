using Microsoft.EntityFrameworkCore;
using Sigav.Areas.Tickets.Models;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Models.Navegacion;
namespace Sigav.Services.Tickets;
public partial class TicketsService
{
 private async Task DependenciaAtencion(TicketEntrada x)
 {
  var area = await db.TkAreas.AsNoTracking().Include(a => a.Dependencia).ThenInclude(d => d!.Sede).SingleOrDefaultAsync(a => a.Id == x.AreaId && a.Activa)
   ?? throw new TicketException(400, "Selecciona un área activa.");
  if ((area.Codigo is "TH" or "SIS") || ((area.Codigo is "MNT" or "BIO" or "CAL") && area.DependenciaId != null))
  {
   if (area.Dependencia is not { Activa:true, Sede.Activa:true } d) throw new TicketException(400, "El área no tiene una dependencia activa vinculada. Solicita su configuración en Mesa de servicio.");
   x.DependenciaId = d.Id; x.SedeId = d.SedeId;
  }
 }
 private async Task<string> DescripcionSolicitud(TicketEntrada x)
 {
  var categoria = await db.TkCategorias.AsNoTracking().SingleAsync(c => c.Id == x.CategoriaId && c.AreaId == x.AreaId);
  var servicio = ServiciosSolicitudTh.Buscar(categoria.ServicioCodigo);
  if (servicio == null)
  {
   // Mantenimiento y Biomédica necesitan saber dónde ocurre; la dependencia del caso corresponde al área que atiende.
   var lugar = x.LugarNovedad?.Trim();
   if (string.IsNullOrEmpty(lugar) || !await db.TkAreas.AnyAsync(a => a.Id == x.AreaId && (a.Codigo == "MNT" || a.Codigo == "BIO"))) return x.Descripcion.Trim();
   var conLugar = "Lugar de la novedad: " + lugar + "\n\n" + x.Descripcion.Trim();
   if (conLugar.Length > 8000) throw new TicketException(400, "Reduce la descripción para incluir el lugar dentro de 8000 caracteres.");
   return conLugar;
  }
  if (servicio.Periodo && (string.IsNullOrWhiteSpace(x.PeriodoSolicitado) || x.PeriodoSolicitado.Length > 30)) throw new TicketException(400, "Indica el período solicitado (hasta 30 caracteres).");
  if (servicio.Fechas && (x.FechaDesde == null || x.FechaHasta == null || x.FechaDesde.Value.Year < 1900 || x.FechaHasta < x.FechaDesde)) throw new TicketException(400, "Indica las fechas de inicio y fin de la solicitud, en orden válido.");
  var partes = new List<string> { x.Descripcion.Trim() };
  if (servicio.Periodo) partes.Add("Período solicitado: " + x.PeriodoSolicitado!.Trim());
  if (servicio.Fechas) partes.Add($"Fechas solicitadas: {x.FechaDesde:dd/MM/yyyy} a {x.FechaHasta:dd/MM/yyyy}.");
  if (servicio.TipoCertificado != null && !string.IsNullOrWhiteSpace(x.DirigidoA)) { if (x.DirigidoA.Length > 150) throw new TicketException(400, "El destinatario admite hasta 150 caracteres."); partes.Add("Dirigido a: " + x.DirigidoA.Trim()); }
  var texto = string.Join("\n\n", partes);
  if (texto.Length > 8000) throw new TicketException(400, "Reduce la descripción para incluir los datos de la solicitud dentro de 8000 caracteres.");
  return texto;
 }
 private async Task SincronizarSolicitud(TkTicket t)
 {
  var s = await db.ThSolicitudes.SingleOrDefaultAsync(s => s.TicketId == t.Id);
  var th = await db.TkAreas.AnyAsync(a => a.Id == t.AreaId && a.Codigo == "TH");
  if (!th) { if (s is { Estado:"Pendiente" }) s.Estado = "Trasladada"; return; }
  var categoria = await db.TkCategorias.AsNoTracking().SingleAsync(c => c.Id == t.CategoriaId);
  if (s == null)
  {
   var empleado = await db.ThEmpleados.AsNoTracking().Where(e => e.UsuarioId == t.SolicitanteId && e.Activo).Select(e => (int?)e.Id).SingleOrDefaultAsync();
   if (empleado == null) return; // El ticket permanece visible en la bandeja de TH aunque aún no tenga ficha.
   s = new ThSolicitudDocumento { TicketId = t.Id, EmpleadoId = empleado.Value, Fecha = t.Creado, Detalle = t.Descripcion };
   db.ThSolicitudes.Add(s);
  }
  if(string.IsNullOrEmpty(s.Tipo)||db.Entry(t).Property(x=>x.CategoriaId).IsModified)s.Tipo = ServiciosSolicitudTh.Buscar(categoria.ServicioCodigo)?.TipoCertificado ?? categoria.Nombre;
  s.Estado = t.Estado == EstadosTicket.Cancelado ? "Anulada" : EstadosTicket.Final(t.Estado) ? s.Estado == "Rechazada" ? "Rechazada" : "Atendida" : "Pendiente";
  var respuesta=db.ChangeTracker.Entries<TkMensaje>().Where(e=>e.State==EntityState.Added&&!e.Entity.Interno&&e.Entity.AutorId!=t.SolicitanteId&&(e.Entity.TicketId==t.Id||ReferenceEquals(e.Entity.Ticket,t))).Select(e=>e.Entity.Cuerpo).LastOrDefault();
  if(respuesta!=null)s.Respuesta=respuesta[..Math.Min(respuesta.Length,500)];
 }
 public async Task<List<TkTicket>> PendientesArea(string codigo, int maximo = 50, int? empleadoId = null)
 {
  var q = await Consulta(bandeja:true);
  return await Ficha(q).Where(t => t.Area.Codigo == codigo && (empleadoId==null||db.ThEmpleados.Any(e=>e.Id==empleadoId&&e.UsuarioId==t.SolicitanteId)) && t.Estado != EstadosTicket.Resuelto && t.Estado != EstadosTicket.Cerrado && t.Estado != EstadosTicket.Cancelado).OrderByDescending(t => t.Prioridad.Nivel).ThenBy(t => t.Creado).Take(maximo).ToListAsync();
 }
 public async Task<List<TkTicket>> AvisosArea()
 {
  if (!await nav.PuedeAsync("tk.bandeja", AccionPermiso.Editar)) return [];
  var global = await Global(); var accesos = await Accesos();
  var areas = accesos.Where(a => PerfilesTicket.Atiende(a.Perfil)).Select(a => a.AreaId).ToArray();
  var administradas = accesos.Where(a => a.Perfil == PerfilesTicket.Administrador).Select(a => a.AreaId).ToArray();
  return await Ficha(db.TkTickets.AsNoTracking()).Where(t => (global || areas.Contains(t.AreaId)) && t.SolicitanteId != UsuarioId && (global || administradas.Contains(t.AreaId) || t.AsignadoId == null || t.AsignadoId == UsuarioId) && t.Estado != EstadosTicket.Resuelto && t.Estado != EstadosTicket.Cerrado && t.Estado != EstadosTicket.Cancelado).OrderBy(t => t.Creado).Take(100).ToListAsync();
 }
 public async Task<int> SolicitarDesdePortal(string tipo, string? detalle)
 {
  await using var tx = db.Database.CurrentTransaction == null ? await db.Database.BeginTransactionAsync() : null;
  var codigo = ServiciosSolicitudTh.ParaTipo(tipo);
  var categoria = await db.TkCategorias.AsNoTracking().SingleOrDefaultAsync(c => c.ServicioCodigo == codigo && c.Activa && c.Area.Activa) ?? throw new TicketException(400, "El servicio laboral no está configurado.");
  var prioridad = await db.TkPrioridades.Where(p => p.Activa).OrderBy(p => p.Nombre == "Normal" ? 0 : 1).ThenBy(p => p.Nivel).Select(p => p.Id).FirstAsync();
  // El portal conserva su formulario documental; el período, si aplica, se solicita en la ticketera.
  var id = await Crear(new TicketEntrada { AreaId = categoria.AreaId, CategoriaId = categoria.Id, PrioridadId = prioridad, Titulo = tipo, Descripcion = string.IsNullOrWhiteSpace(detalle) ? "Solicitud de " + tipo + " desde el portal del colaborador." : detalle, PeriodoSolicitado = codigo == "th.certificado-ingresos" ? "Por precisar con el colaborador" : null });
  var solicitud = await db.ThSolicitudes.SingleOrDefaultAsync(s => s.TicketId == id);
  if (solicitud != null) { solicitud.Tipo = tipo; await db.SaveChangesAsync(); }
  if (tx != null) await tx.CommitAsync();
  return id;
 }
}
