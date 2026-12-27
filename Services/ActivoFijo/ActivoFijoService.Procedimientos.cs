using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using Sigav.Services.TalentoHumano;
using Sigav.Services.Tickets;
namespace Sigav.Services.ActivoFijo;

public partial class ActivoFijoService
{
 public async Task GestionarProgramacion(int id,string version,DateOnly? fecha,string motivo,string? tecnico=null,bool eliminar=false)
 {
  await using var tx=db.Database.CurrentTransaction==null?await db.Database.BeginTransactionAsync():null;await ControlDependenciasTicket.Bloquear(db);
  var gestion=await db.AfMantenimientos.AsNoTracking().SingleOrDefaultAsync(o=>o.Id==id)??throw new ReglaThException("Orden no encontrada.");
  if(eliminar&&await db.Set<Sigav.Areas.ActivoFijo.Models.AfVinculoTicket>().AnyAsync(v=>v.OrdenId==id))throw new ReglaThException("La orden está vinculada a una solicitud. Usa la cancelación con motivo para conservar el seguimiento entre módulos.");
  await ValidarGestionOrden(gestion);
  var asignada=await db.AfMantenimientos.AsNoTracking().SingleOrDefaultAsync(o=>o.Id==id);if(asignada?.UsuarioTecnicoId!=null&&!string.IsNullOrWhiteSpace(tecnico)&&tecnico.Trim()!=asignada.Tecnico)throw new ReglaThException("La cuenta responsable está vinculada a esta orden. No cambies el técnico por texto libre.");
  byte[] original;
  try { original=Convert.FromBase64String(version??""); }
  catch(FormatException) { throw new ReglaThException("Recarga la orden antes de guardar."); }
  if(original.Length!=8)throw new ReglaThException("Recarga la orden antes de guardar.");
  try
  {
   await db.Database.ExecuteSqlInterpolatedAsync($"EXEC dbo.usp_AfMantenimiento_GestionarProgramacion @Id={id},@Version={original},@UsuarioId={UsuarioId},@Especialidad={contexto.Especialidad.ToString()},@Fecha={fecha},@Motivo={motivo},@Tecnico={tecnico},@Eliminar={eliminar}");
  }
  catch(SqlException ex)when(ex.Number==50001) {throw new ReglaThException(ex.Message);}
  if(!eliminar){var actual=await db.AfMantenimientos.AsNoTracking().SingleAsync(o=>o.Id==id);await SincronizacionGestion.DesdeOrden(db,actual,contexto.Especialidad,UsuarioId,"reprogramar");await db.SaveChangesAsync();}
  if(tx!=null)await tx.CommitAsync();
 }
}
