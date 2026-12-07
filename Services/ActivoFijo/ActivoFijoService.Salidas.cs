using Microsoft.EntityFrameworkCore;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Services.TalentoHumano;
namespace Sigav.Services.ActivoFijo;
public partial class ActivoFijoService
{
 public async Task SinSalidaExterna(int equipoId)
 {
  if(await db.AfSalidas.AnyAsync(s=>s.EquipoId==equipoId&&s.Estado==EstadoSalidaAf.Fuera))throw new ReglaThException("El equipo tiene una salida externa pendiente. Registra su recepción antes de continuar.");
 }
 public async Task<int> SalidaExterna(SalidaEntradaAf x)
 {
  Validar(x);if(x.FechaSalida.Year<1900||x.FechaSalida>Hoy||x.RetornoPrevisto<x.FechaSalida||x.RetornoPrevisto.Year>2100)throw new ReglaThException("Revisa la fecha de salida y el retorno previsto.");
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
  var e=await Equipo(x.EquipoId);Version(e,x.VersionEquipo);await SinSalidaExterna(e.Id);
  if(!await db.AfProveedores.AnyAsync(p=>p.Id==x.ProveedorId&&p.Activo))throw new ReglaThException("Selecciona un proveedor activo de esta área.");
  if(x.OrdenId.HasValue&&!await db.AfMantenimientos.AnyAsync(o=>o.Id==x.OrdenId&&o.EquipoId==e.Id&&o.Estado==EstadoMantenimientoAf.EnCurso&&o.ProveedorId==x.ProveedorId))throw new ReglaThException("La orden debe estar en curso, pertenecer al equipo y tener el mismo proveedor.");
  if(e.Estado==EstadoEquipo.EnMantenimiento&&!x.OrdenId.HasValue)throw new ReglaThException("Vincula la orden en curso antes de sacar el equipo.");
  var antes=FotoEstado(e);var s=new AfSalidaEquipo{Codigo="SAL-"+Guid.NewGuid().ToString("N")[..12].ToUpperInvariant(),EquipoId=e.Id,ProveedorId=x.ProveedorId,OrdenId=x.OrdenId,EstadoPrevio=e.Estado,FechaSalida=x.FechaSalida,RetornoPrevisto=x.RetornoPrevisto,EntregadoPor=x.EntregadoPor.Trim(),RecibidoPorProveedor=x.RecibidoPorProveedor.Trim(),Destino=x.Destino.Trim(),Motivo=x.Motivo.Trim(),CondicionesSalida=x.CondicionesSalida.Trim(),Accesorios=x.Accesorios,UsuarioId=UsuarioId};
  db.AfSalidas.Add(s);e.Estado=EstadoEquipo.FueraServicio;Movimiento(e,TipoMovimientoAf.SalidaExterna,$"Salida {s.Codigo} a proveedor. {s.Motivo}",antes);await db.SaveChangesAsync();await tx.CommitAsync();return s.Id;
 }
 public async Task RecibirSalida(int id,string version,DateOnly fecha,string recibidoPor,string condiciones)
 {
  if(string.IsNullOrWhiteSpace(recibidoPor)||recibidoPor.Length>150||string.IsNullOrWhiteSpace(condiciones)||condiciones.Length>3000)throw new ReglaThException("Completa quién recibe y las condiciones del retorno.");
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
  var s=await db.AfSalidas.SingleOrDefaultAsync(s=>s.Id==id&&s.Estado==EstadoSalidaAf.Fuera)??throw new ReglaThException("La salida ya fue recibida o no existe.");Version(s,version);
  if(fecha<s.FechaSalida||fecha>Hoy)throw new ReglaThException("El retorno debe estar entre la salida y hoy.");
  var e=await Equipo(s.EquipoId);var antes=FotoEstado(e);s.Estado=EstadoSalidaAf.Recibido;s.FechaRetorno=fecha;s.RecibidoPorClinica=recibidoPor.Trim();s.CondicionesRetorno=condiciones.Trim();s.UsuarioRetornoId=UsuarioId;
  // Recibir físicamente no certifica funcionamiento: la liberación se documenta por su flujo técnico.
  e.Estado=await db.AfMantenimientos.AnyAsync(o=>o.EquipoId==e.Id&&o.Estado==EstadoMantenimientoAf.EnCurso)?EstadoEquipo.EnMantenimiento:EstadoEquipo.FueraServicio;
  Movimiento(e,TipoMovimientoAf.RetornoExterno,$"Recepción de {s.Codigo}. {s.CondicionesRetorno}",antes);await db.SaveChangesAsync();await tx.CommitAsync();
 }
}
