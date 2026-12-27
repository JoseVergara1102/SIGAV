using Microsoft.EntityFrameworkCore;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Services.TalentoHumano;
using Sigav.Services.Tickets;
namespace Sigav.Services.ActivoFijo;
public partial class ActivoFijoService
{
 public async Task DelegarOrden(int id,string version,int colaboradorId,string motivo)
 {
  if(!contexto.EsSistemas||!await nav.PuedeAsync("af.sistemas.delegacion",Sigav.Models.Navegacion.AccionPermiso.Crear))throw new ReglaThException("No tienes permiso para delegar tareas técnicas.");
  if(string.IsNullOrWhiteSpace(motivo)||motivo.Length>700)throw new ReglaThException("Describe el motivo de la asignación (hasta 700 caracteres).");
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
  await ControlDependenciasTicket.Bloquear(db);
  var orden=await db.AfMantenimientos.SingleOrDefaultAsync(o=>o.Id==id&&o.Estado==EstadoMantenimientoAf.Programado)??throw new ReglaThException("Solo se delegan órdenes programadas. Reprograma primero una intervención iniciada.");
  Version(orden,version);
  var tecnico=await db.ThEmpleados.Include(e=>e.Usuario).SingleOrDefaultAsync(e=>e.Id==colaboradorId&&e.Activo&&e.UsuarioId!=null&&e.Usuario!.estado&&e.Usuario.Rol.estado&&(e.Usuario.Rol.nombre=="Auxiliar de Sistemas"||e.Usuario.Rol.nombre=="Sistemas"))??throw new ReglaThException("Selecciona un auxiliar activo vinculado a una cuenta activa de Sistemas.");
  if(orden.UsuarioTecnicoId==tecnico.UsuarioId)throw new ReglaThException("La orden ya está asignada a este auxiliar. Su recepción se conserva.");
  var equipo=await Equipo(orden.EquipoId);var anterior=orden.Tecnico;
  orden.UsuarioTecnicoId=tecnico.UsuarioId;orden.Tecnico=tecnico.NombreCompleto.Length<=150?tecnico.NombreCompleto:tecnico.NombreCompleto[..150];orden.ProveedorId=null;orden.RecepcionTecnico=null;
  equipo.Actualizado=Ahora;var foto=FotoEstado(equipo);
  db.AfMovimientos.Add(new(){Equipo=equipo,OrdenId=orden.Id,Tipo=TipoMovimientoAf.Mantenimiento,Motivo=$"Delegación de MT-{orden.Id:D6}: {anterior} → {orden.Tecnico}. Motivo: {motivo.Trim()}",Antes=foto,Despues=foto,UsuarioId=UsuarioId,Fecha=Ahora});
  await SincronizacionGestion.DesdeOrden(db,orden,equipo.Especialidad,UsuarioId,"delegar");
  await db.SaveChangesAsync();await tx.CommitAsync();
 }
 // Valida la cuenta elegida en Mantenimiento o Biomédica y devuelve el nombre que se conserva en la orden.
 private async Task<string> CuentaTecnica(int usuarioTecnicoId)
 {
  if(usuarioTecnicoId!=UsuarioId&&!await nav.PuedeAsync(contexto.Codigo+".mantenimientos",Sigav.Models.Navegacion.AccionPermiso.Aprobar))throw new ReglaThException("Solo la coordinación del área puede asignar órdenes a otra cuenta.");
  var tecnico=(await TecnicosEspecialidad.Consultar(db,contexto.Especialidad,UsuarioId)).SingleOrDefault(t=>t.UsuarioId==usuarioTecnicoId)??throw new ReglaThException("Selecciona una cuenta activa con permiso para atender órdenes de esta área.");
  return tecnico.Nombre[..Math.Min(150,tecnico.Nombre.Length)];
 }
 /// <summary>Asigna una orden programada de Mantenimiento o Biomédica a una cuenta del área y actualiza el ticket vinculado.</summary>
 public async Task AsignarOrdenEspecialidad(int id,string version,int usuarioTecnicoId,string motivo)
 {
  if(contexto.EsSistemas||!await nav.PuedeAsync(contexto.Codigo+".mantenimientos",Sigav.Models.Navegacion.AccionPermiso.Aprobar))throw new ReglaThException("La asignación corresponde a la coordinación del área.");
  if(string.IsNullOrWhiteSpace(motivo)||motivo.Length>700)throw new ReglaThException("Describe las instrucciones o el motivo de la asignación (hasta 700 caracteres).");
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);await ControlDependenciasTicket.Bloquear(db);
  var orden=await db.AfMantenimientos.SingleOrDefaultAsync(o=>o.Id==id&&o.Estado==EstadoMantenimientoAf.Programado)??throw new ReglaThException("Solo se asignan órdenes programadas. Reprograma primero una intervención iniciada.");
  Version(orden,version);var nombre=await CuentaTecnica(usuarioTecnicoId);
  if(orden.UsuarioTecnicoId==usuarioTecnicoId)throw new ReglaThException("La orden ya está asignada a esta cuenta. Su recepción se conserva.");
  var equipo=await Equipo(orden.EquipoId);var anterior=orden.Tecnico;
  orden.UsuarioTecnicoId=usuarioTecnicoId;orden.Tecnico=nombre;orden.ProveedorId=null;orden.RecepcionTecnico=null;
  Movimiento(equipo,TipoMovimientoAf.Mantenimiento,$"Delegación de MT-{orden.Id:D6}: {anterior} → {nombre}. Motivo: {motivo.Trim()}",FotoEstado(equipo)).OrdenId=orden.Id;
  try{await SincronizacionGestion.DesdeOrden(db,orden,equipo.Especialidad,UsuarioId,"delegar");}catch(TicketException e){throw new ReglaThException(e.Message);}
  await db.SaveChangesAsync();await tx.CommitAsync();
 }
 private async Task ValidarResponsableOrden(AfMantenimiento o)
 {
  if(o.UsuarioTecnicoId.HasValue&&o.UsuarioTecnicoId!=UsuarioId)throw new ReglaThException("Solo la cuenta del técnico asignado puede atender esta orden y registrar su ejecución.");
  await ValidarGestionOrden(o);
 }
 private async Task ValidarGestionOrden(AfMantenimiento o)
 {
  if(contexto.EsSistemas&&await nav.EsAuxiliarSistemasAsync()&&o.UsuarioTecnicoId!=UsuarioId&&!(o.UsuarioTecnicoId==null&&o.RegistradoPorId==UsuarioId))throw new ReglaThException("Solo puedes modificar órdenes asignadas a tu cuenta o programadas por ti sin otro técnico asignado.");
 }
 private async Task<Sigav.Areas.TalentoHumano.Models.ThEmpleado?> TecnicoPropioAuxiliar()
 {
  if(!contexto.EsSistemas||!await nav.EsAuxiliarSistemasAsync())return null;
  return await db.ThEmpleados.AsNoTracking().SingleOrDefaultAsync(e=>e.UsuarioId==UsuarioId&&e.Activo&&e.Usuario!.estado&&e.Usuario.Rol.estado)??throw new ReglaThException("Tu cuenta debe estar vinculada a un colaborador activo para generar órdenes internas.");
 }
 public async Task ExigirAsignacionPropia(int id){if(!await db.AfMantenimientos.AnyAsync(o=>o.Id==id&&o.UsuarioTecnicoId==UsuarioId))throw new ReglaThException("La orden no está asignada a tu cuenta.");}
 public async Task RecibirOrdenTecnico(int id,string version)
 {
  await using var tx=db.Database.CurrentTransaction==null?await db.Database.BeginTransactionAsync():null;await ControlDependenciasTicket.Bloquear(db);
  var o=await db.AfMantenimientos.SingleOrDefaultAsync(o=>o.Id==id&&(o.Estado==EstadoMantenimientoAf.Programado||o.Estado==EstadoMantenimientoAf.EnCurso))??throw new ReglaThException("Orden no disponible.");
  await ExigirAsignacionPropia(id);Version(o,version);if(o.RecepcionTecnico!=null){if(tx!=null)await tx.CommitAsync();return;}
  o.RecepcionTecnico=Ahora;var e=await Equipo(o.EquipoId);Movimiento(e,TipoMovimientoAf.Mantenimiento,$"Recepción de orden MT-{o.Id:D6} por el técnico asignado.",FotoEstado(e));await SincronizacionGestion.DesdeOrden(db,o,e.Especialidad,UsuarioId,"recibir");await db.SaveChangesAsync();if(tx!=null)await tx.CommitAsync();
 }
 public async Task GuardarAvanceOrden(OrdenAvance x)
 {
  Validar(x);if(x.Costo.HasValue&&decimal.Round(x.Costo.Value,2)!=x.Costo.Value)throw new ReglaThException("Usa máximo dos decimales para el costo.");await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);var o=await db.AfMantenimientos.Include(o=>o.Comprobaciones).SingleOrDefaultAsync(o=>o.Id==x.Id&&o.Estado==EstadoMantenimientoAf.EnCurso)??throw new ReglaThException("Inicia la orden antes de registrar el trabajo.");
  await ValidarResponsableOrden(o);Version(o,x.Version);if(x.Costo.HasValue)o.Costo=x.Costo.Value;o.Diagnostico=x.Diagnostico?.Trim();o.Trabajo=x.Trabajo?.Trim();o.Repuestos=x.Repuestos?.Trim();o.Pruebas=x.Pruebas?.Trim();
  if(x.Comprobaciones!=null)AplicarComprobacionesCierre(o,x.Comprobaciones,true);
  var e=await Equipo(o.EquipoId);Movimiento(e,TipoMovimientoAf.Mantenimiento,$"Avance técnico guardado en orden MT-{o.Id:D6}.",FotoEstado(e));await db.SaveChangesAsync();await tx.CommitAsync();
 }
}
