using Microsoft.EntityFrameworkCore;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Services.TalentoHumano;
namespace Sigav.Services.ActivoFijo;
public partial class ActivoFijoService
{
 private List<AfComprobacion> ListaComprobacion(string? actividades=null)
 {
  var lista=(actividades??"").Split(['\n','\r'],StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
  if(lista.Count==0)lista=TecnicosEspecialidad.Actividades(contexto.Especialidad).ToList();
  if(lista.Count>30||lista.Any(a=>a.Length>300))throw new ReglaThException("Registra hasta 30 actividades, una por línea y con máximo 300 caracteres cada una.");
  return lista.Select(a=>new AfComprobacion{Actividad=a}).ToList();
 }
 public async Task VerificarActividad(int id,string version,ResultadoComprobacionAf resultado,string? observacion)
 {
  if(!Enum.IsDefined(resultado)||resultado==ResultadoComprobacionAf.Pendiente||observacion?.Length>1000)throw new ReglaThException("Indica un resultado válido y una observación de hasta 1000 caracteres.");
  if(resultado is ResultadoComprobacionAf.NoCumple or ResultadoComprobacionAf.NoAplica&&string.IsNullOrWhiteSpace(observacion))throw new ReglaThException("Explica por qué la actividad no cumple o no aplica.");
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
  var p=await db.AfComprobaciones.Include(p=>p.Orden).SingleOrDefaultAsync(p=>p.Id==id)??throw new ReglaThException("Actividad no encontrada.");
  if(p.Orden.Estado!=EstadoMantenimientoAf.EnCurso)throw new ReglaThException("Las comprobaciones solo se registran durante una orden en curso.");
  await ValidarResponsableOrden(p.Orden);Version(p,version);p.Resultado=resultado;p.Observacion=observacion?.Trim();p.UsuarioId=UsuarioId;p.Fecha=Ahora;await db.SaveChangesAsync();await tx.CommitAsync();
 }
 public async Task GuardarComprobaciones(GrupoComprobacionesEntrada x,int? actividadId)
 {
  if(x.Filas.Count is <1 or >30)throw new ReglaThException("Envía entre 1 y 30 actividades.");
  if(x.Filas.Select(f=>f.Id).Distinct().Count()!=x.Filas.Count)throw new ReglaThException("Hay actividades repetidas.");
  var seleccionadas=actividadId.HasValue?x.Filas.Where(f=>f.Id==actividadId.Value).ToList():x.Filas;
  if(seleccionadas.Count==0)throw new ReglaThException("Selecciona una actividad válida.");
  foreach(var f in seleccionadas){
   if(!f.Resultado.HasValue||!Enum.IsDefined(f.Resultado.Value)||f.Resultado==ResultadoComprobacionAf.Pendiente||f.Observacion?.Length>1000)throw new ReglaThException("Completa el resultado de cada actividad y respeta el límite de 1000 caracteres.");
   if(f.Resultado is ResultadoComprobacionAf.NoCumple or ResultadoComprobacionAf.NoAplica&&string.IsNullOrWhiteSpace(f.Observacion))throw new ReglaThException("Explica cada resultado no cumple o no aplica.");
  }
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
  var orden=await db.AfMantenimientos.Include(o=>o.Comprobaciones).SingleOrDefaultAsync(o=>o.Id==x.OrdenId&&o.Estado==EstadoMantenimientoAf.EnCurso)??throw new ReglaThException("La orden debe estar en curso.");
  await ValidarResponsableOrden(orden);Version(orden,x.VersionOrden);if(Convert.ToBase64String(orden.Version)!=x.VersionOrden)throw new ReglaThException("La orden cambió. Recarga antes de guardar.");
  var puntos=orden.Comprobaciones.ToDictionary(p=>p.Id);
  if(x.Filas.Any(f=>!puntos.ContainsKey(f.Id))||!actividadId.HasValue&&x.Filas.Count!=puntos.Count)throw new ReglaThException("Las actividades no coinciden con la orden. Recarga antes de guardar.");
  foreach(var f in seleccionadas)Version(puntos[f.Id],f.Version);
  var fecha=Ahora;
  foreach(var f in seleccionadas){var punto=puntos[f.Id];punto.Resultado=f.Resultado!.Value;punto.Observacion=f.Observacion?.Trim();punto.UsuarioId=UsuarioId;punto.Fecha=fecha;}
  await db.SaveChangesAsync();await tx.CommitAsync();
 }
 public Task ReprogramarOrden(int id,string version,DateOnly fecha,string motivo)=>GestionarProgramacion(id,version,fecha,motivo);
 private void AplicarComprobacionesCierre(AfMantenimiento orden,GrupoComprobacionesEntrada x,bool borrador=false)
 {
  if(x.OrdenId!=orden.Id||x.VersionOrden!=Convert.ToBase64String(orden.Version))throw new ReglaThException("Las comprobaciones pertenecen a otra versión de la orden. Recarga antes de finalizar.");
  if(x.Filas.Count!=orden.Comprobaciones.Count||x.Filas.Count>30||x.Filas.Select(f=>f.Id).Distinct().Count()!=x.Filas.Count)throw new ReglaThException("Revisa todas las comprobaciones de la orden.");
  var puntos=orden.Comprobaciones.ToDictionary(p=>p.Id);
  foreach(var f in x.Filas)
  {
   if(!puntos.TryGetValue(f.Id,out var punto))throw new ReglaThException("Una comprobación no pertenece a esta orden.");
   if((f.Resultado.HasValue&&!Enum.IsDefined(f.Resultado.Value))||(!borrador&&(!f.Resultado.HasValue||f.Resultado==ResultadoComprobacionAf.Pendiente))||f.Observacion?.Length>1000)throw new ReglaThException("Completa cada resultado y usa observaciones de hasta 1000 caracteres.");
   if(!borrador&&(f.Resultado is ResultadoComprobacionAf.NoCumple or ResultadoComprobacionAf.NoAplica)&&string.IsNullOrWhiteSpace(f.Observacion))throw new ReglaThException("Explica cada resultado no cumple o no aplica.");
   Version(punto,f.Version);punto.Resultado=f.Resultado??ResultadoComprobacionAf.Pendiente;punto.Observacion=f.Observacion?.Trim();punto.UsuarioId=UsuarioId;punto.Fecha=Ahora;
  }
 }
}
