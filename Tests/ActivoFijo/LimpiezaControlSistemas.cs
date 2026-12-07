using Microsoft.EntityFrameworkCore;
using Sigav.Areas.ActivoFijo.Models;
public partial class EscenarioAf
{
 private async Task LimpiarControlSistemas(List<int> ids)
 {
  await Db.Set<AfEvidenciaOrden>().Where(x=>ids.Contains(x.Orden.EquipoId)).ExecuteDeleteAsync();
  await Db.Set<AfRevisionOrden>().Where(x=>ids.Contains(x.Orden.EquipoId)).ExecuteDeleteAsync();
  await Db.Set<AfCierreAnual>().Where(x=>ids.Contains(x.EquipoId)).ExecuteDeleteAsync();
  await Db.Set<AfAceptacionMovimiento>().Where(x=>ids.Contains(x.Movimiento.EquipoId)).ExecuteDeleteAsync();
  await Db.Set<AfVinculoTicket>().Where(x=>ids.Contains(x.EquipoId)).ExecuteDeleteAsync();
  await Db.Set<AfPropuestaRenovacion>().Where(x=>ids.Contains(x.EquipoId)).ExecuteDeleteAsync();
  await Db.Set<AfVerificacionSoftware>().Where(x=>ids.Contains(x.EquipoId)).ExecuteDeleteAsync();
 }
}
