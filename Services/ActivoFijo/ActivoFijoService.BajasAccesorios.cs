using Microsoft.EntityFrameworkCore;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Services.TalentoHumano;
namespace Sigav.Services.ActivoFijo;
public partial class ActivoFijoService
{
 private async Task<string> DetalleAccesorio(AfEquipo e,AfBaja b)
 {
  switch(b.Elemento)
  {
   case ElementoBajaAf.Monitor:
    if(!new[]{e.MonitorMarca,e.MonitorModelo,e.MonitorSerie,e.MonitorTamano,e.MonitorResolucion,e.MonitorConexion,e.MonitorObservaciones}.Any(s=>!string.IsNullOrWhiteSpace(s)))throw new ReglaThException("El equipo no tiene un monitor asociado registrado.");
    return $"Marca: {e.MonitorMarca} · Modelo: {e.MonitorModelo} · Serie: {e.MonitorSerie} · Tamaño: {e.MonitorTamano} · Resolución: {e.MonitorResolucion} · Conexión: {e.MonitorConexion} · Observaciones: {e.MonitorObservaciones}";
   case ElementoBajaAf.Teclado when e.ManejaTeclado:return "Teclado asociado";
   case ElementoBajaAf.Mouse when e.ManejaMouse:return "Mouse asociado";
   case ElementoBajaAf.Componente:
    var c=await db.AfComponentes.SingleOrDefaultAsync(c=>c.Id==b.ComponenteId&&c.EquipoId==e.Id&&!c.Retirado)??throw new ReglaThException("Selecciona un accesorio o componente vigente del mismo equipo.");
    return $"Componente {c.Id} · {c.Tipo} · {c.Descripcion} · Serie: {c.Serie} · Observaciones: {c.Observacion}";
   default:throw new ReglaThException("El equipo no tiene ese accesorio asociado registrado.");
  }
 }
 private async Task AprobarBajaAccesorio(AfBaja b)
 {
  var e=await Equipo(b.EquipoId??0);await SinSalidaExterna(e.Id);
  if(e.Especialidad!=EspecialidadAf.Sistemas)throw new ReglaThException("La baja de accesorios está disponible en Sistemas.");
  if(await DetalleAccesorio(e,b)!=b.DetalleElemento)throw new ReglaThException("El accesorio cambió desde la solicitud. Recházala y registra una nueva para el accesorio actual.");
  var antes=FotoEstado(e);
  switch(b.Elemento)
  {
   case ElementoBajaAf.Monitor:
    e.MonitorMarca=null;e.MonitorModelo=null;e.MonitorSerie=null;e.MonitorTamano=null;e.MonitorResolucion=null;e.MonitorConexion=null;e.MonitorObservaciones=null;break;
   case ElementoBajaAf.Teclado:e.ManejaTeclado=false;break;
   case ElementoBajaAf.Mouse:e.ManejaMouse=false;break;
   case ElementoBajaAf.Componente:
    (await db.AfComponentes.SingleAsync(c=>c.Id==b.ComponenteId)).Retirado=true;break;
  }
  Movimiento(e,TipoMovimientoAf.Baja,$"Baja de {b.ElementoNombre} BJ-{b.Id:D6}. Consulta el acta para el motivo y la identificación del accesorio.",antes);
 }
}
