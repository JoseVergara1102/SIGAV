using Microsoft.EntityFrameworkCore;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Services.TalentoHumano;
namespace Sigav.Services.ActivoFijo;
public partial class ActivoFijoService
{
 public async Task DelegarOrden(int id,string version,int colaboradorId,string motivo)
 {
  if(!contexto.EsSistemas||!await nav.PuedeAsync("af.sistemas.delegacion",Sigav.Models.Navegacion.AccionPermiso.Crear))throw new ReglaThException("No tienes permiso para delegar tareas técnicas.");
  if(string.IsNullOrWhiteSpace(motivo)||motivo.Length>700)throw new ReglaThException("Describe el motivo de la asignación (hasta 700 caracteres).");
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
  var orden=await db.AfMantenimientos.SingleOrDefaultAsync(o=>o.Id==id&&o.Estado==EstadoMantenimientoAf.Programado)??throw new ReglaThException("Solo se delegan órdenes programadas. Reprograma primero una intervención iniciada.");
  Version(orden,version);
  var tecnico=await db.ThEmpleados.Include(e=>e.Usuario).SingleOrDefaultAsync(e=>e.Id==colaboradorId&&e.Activo&&e.UsuarioId!=null&&e.Usuario!.estado&&e.Usuario.Rol.estado&&(e.Usuario.Rol.nombre=="Auxiliar de Sistemas"||e.Usuario.Rol.nombre=="Sistemas"))??throw new ReglaThException("Selecciona un auxiliar activo vinculado a una cuenta activa de Sistemas.");
  if(orden.UsuarioTecnicoId==tecnico.UsuarioId)throw new ReglaThException("La orden ya está asignada a este auxiliar. Su recepción se conserva.");
  var equipo=await Equipo(orden.EquipoId);var anterior=orden.Tecnico;
  orden.UsuarioTecnicoId=tecnico.UsuarioId;orden.Tecnico=tecnico.NombreCompleto.Length<=150?tecnico.NombreCompleto:tecnico.NombreCompleto[..150];orden.ProveedorId=null;orden.RecepcionTecnico=null;
  equipo.Actualizado=Ahora;var foto=FotoEstado(equipo);
  db.AfMovimientos.Add(new(){Equipo=equipo,OrdenId=orden.Id,Tipo=TipoMovimientoAf.Mantenimiento,Motivo=$"Delegación de MT-{orden.Id:D6}: {anterior} → {orden.Tecnico}. Motivo: {motivo.Trim()}",Antes=foto,Despues=foto,UsuarioId=UsuarioId,Fecha=Ahora});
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
  var o=await db.AfMantenimientos.SingleOrDefaultAsync(o=>o.Id==id&&(o.Estado==EstadoMantenimientoAf.Programado||o.Estado==EstadoMantenimientoAf.EnCurso))??throw new ReglaThException("Orden no disponible.");
  await ExigirAsignacionPropia(id);Version(o,version);if(o.RecepcionTecnico!=null)return;
  o.RecepcionTecnico=Ahora;var e=await Equipo(o.EquipoId);Movimiento(e,TipoMovimientoAf.Mantenimiento,$"Recepción de orden MT-{o.Id:D6} por el técnico asignado.",FotoEstado(e));await db.SaveChangesAsync();
 }
 public async Task GuardarAvanceOrden(OrdenAvance x)
 {
  Validar(x);if(x.Costo.HasValue&&decimal.Round(x.Costo.Value,2)!=x.Costo.Value)throw new ReglaThException("Usa máximo dos decimales para el costo.");var o=await db.AfMantenimientos.SingleOrDefaultAsync(o=>o.Id==x.Id&&o.Estado==EstadoMantenimientoAf.EnCurso)??throw new ReglaThException("Inicia la orden antes de registrar el trabajo.");
  await ValidarResponsableOrden(o);Version(o,x.Version);if(x.Costo.HasValue)o.Costo=x.Costo.Value;o.Diagnostico=x.Diagnostico?.Trim();o.Trabajo=x.Trabajo?.Trim();o.Repuestos=x.Repuestos?.Trim();o.Pruebas=x.Pruebas?.Trim();
  var e=await Equipo(o.EquipoId);Movimiento(e,TipoMovimientoAf.Mantenimiento,$"Avance técnico guardado en orden MT-{o.Id:D6}.",FotoEstado(e));await db.SaveChangesAsync();
 }
}
