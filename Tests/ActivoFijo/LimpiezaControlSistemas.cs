using Microsoft.EntityFrameworkCore;
using Sigav.Areas.ActivoFijo.Models;
public partial class EscenarioAf
{
 // Los tickets de prueba dejan eventos y mensajes de seguimiento que deben retirarse antes que el caso.
 private async Task LimpiarTicketsPrueba()
 {
  var casos=await Db.TkTickets.Where(t=>t.Titulo.StartsWith(Prefix)).Select(t=>t.Id).ToListAsync();if(casos.Count==0)return;
  await Db.Set<AfVinculoTicket>().Where(v=>casos.Contains(v.TicketId)).ExecuteDeleteAsync();
  await Db.TkMensajes.Where(m=>casos.Contains(m.TicketId)).ExecuteDeleteAsync();await Db.TkEventos.Where(e=>casos.Contains(e.TicketId)).ExecuteDeleteAsync();
  await Db.TkTickets.Where(t=>casos.Contains(t.Id)).ExecuteDeleteAsync();
 }
 private async Task LimpiarControlSistemas(List<int> ids)
 {
  await LimpiarTicketsPrueba();
  // Permisos y accesos del rol temporal, si la prueba se interrumpió antes de retirarlos.
  await Db.TkRolesAreas.Where(r=>Db.Roles.Any(x=>x.idRol==r.RolId&&x.nombre==Prefix)).ExecuteDeleteAsync();await Db.Permisos.Where(p=>Db.Roles.Any(x=>x.idRol==p.RolId&&x.nombre==Prefix)).ExecuteDeleteAsync();
  await Db.Set<AfEvidenciaOrden>().Where(x=>ids.Contains(x.Orden.EquipoId)).ExecuteDeleteAsync();
  await Db.Set<AfRevisionOrden>().Where(x=>ids.Contains(x.Orden.EquipoId)).ExecuteDeleteAsync();
  await Db.Set<AfCierreAnual>().Where(x=>ids.Contains(x.EquipoId)).ExecuteDeleteAsync();
  await Db.Set<AfAceptacionMovimiento>().Where(x=>ids.Contains(x.Movimiento.EquipoId)).ExecuteDeleteAsync();
  await Db.Set<AfVinculoTicket>().Where(x=>ids.Contains(x.EquipoId)).ExecuteDeleteAsync();
  await Db.Set<AfPropuestaRenovacion>().Where(x=>ids.Contains(x.EquipoId)).ExecuteDeleteAsync();
  await Db.Set<AfVerificacionSoftware>().Where(x=>ids.Contains(x.EquipoId)).ExecuteDeleteAsync();
 }
}
