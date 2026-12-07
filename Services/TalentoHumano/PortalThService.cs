using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
namespace Sigav.Services.TalentoHumano;
public class PortalThService(SigavSeguridadContext db,TalentoHumanoService th,TalentoIntegralService integral)
{
 public async Task<PortalVista>Inicio()
 {
  var empleado=await th.MiEmpleado();var model=new PortalVista{Empleado=empleado};
  model.Evaluaciones=await db.ThAsignacionesEvaluacion.AsNoTracking().Include(a=>a.Evaluacion).Include(a=>a.Empleado).Where(a=>a.EvaluadorId==th.UsuarioId&&a.Evaluacion.Estado!=EstadoProceso.Borrador).OrderByDescending(a=>a.Id).Take(100).ToListAsync();
  if(empleado==null)return model;
  var perfil=await db.Set<ThPerfilColaborador>().AsNoTracking().SingleOrDefaultAsync(p=>p.EmpleadoId==empleado.Id);
  model.Cumplimiento=await integral.Cumplimiento(empleado,perfil);
  model.Formacion=await db.Set<ThGestionIntegral>().AsNoTracking().Include(g=>g.Evidencias).Where(g=>g.Proceso=="formacion"&&g.EmpleadoId==empleado.Id&&(g.Estado==EstadoGestionTh.Aprobado||g.Estado==EstadoGestionTh.Finalizado)).OrderByDescending(g=>g.Fecha).Take(30).ToListAsync();
  model.Documentos=await db.ThDocumentos.AsNoTracking().Where(d=>d.EmpleadoId==empleado.Id&&d.Estado!=EstadoDocumento.Anulado&&(d.Estado==EstadoDocumento.Aprobado||d.SubidoPorId==th.UsuarioId)).OrderByDescending(d=>d.Fecha).Take(100).ToListAsync();
  model.Solicitudes=await db.ThSolicitudes.AsNoTracking().Where(s=>s.EmpleadoId==empleado.Id).OrderByDescending(s=>s.Fecha).Take(50).ToListAsync();
  model.Turnos=await db.ThTurnos.AsNoTracking().Where(t=>t.EmpleadoId==empleado.Id&&!t.Anulado&&t.Fin>=RelojTh.Inicio(RelojTh.Hoy)&&t.Inicio<RelojTh.Inicio(RelojTh.Hoy.AddDays(31))).OrderBy(t=>t.Inicio).ToListAsync();
  model.Inducciones=await db.ThAsignacionesInduccion.AsNoTracking().Include(a=>a.Ruta).Where(a=>a.EmpleadoId==empleado.Id&&a.Ruta.Activa).OrderByDescending(a=>a.Id).ToListAsync();
  model.Ausencias=await db.ThAusencias.AsNoTracking().Include(a=>a.Motivo).Where(a=>a.EmpleadoId==empleado.Id).OrderByDescending(a=>a.Inicio).Take(50).ToListAsync();model.Alertas=await th.Alertas(empleado.Id);return model;
 }
 public async Task<ResponderEvaluacion> Evaluacion(int id)
 {
  var a=await db.ThAsignacionesEvaluacion.AsNoTracking().Include(a=>a.Evaluacion).Include(a=>a.Empleado).SingleOrDefaultAsync(a=>a.Id==id&&a.EvaluadorId==th.UsuarioId&&a.Empleado.Activo)??throw new ReglaThException("La actividad no está asignada a tu cuenta.");
  if(a.Completada!=null||a.Evaluacion.Estado!=EstadoProceso.Abierto||RelojTh.Hoy<a.Evaluacion.Inicio||RelojTh.Hoy>a.Evaluacion.Fin)throw new ReglaThException("La actividad ya fue respondida o no está dentro del período habilitado.");
  var preguntas=await db.ThPreguntas.AsNoTracking().Where(p=>p.EvaluacionId==a.EvaluacionId).OrderBy(p=>p.Orden).ToListAsync();
  return new(){AsignacionId=a.Id,Asignacion=a,Preguntas=preguntas,Respuestas=preguntas.Select(p=>new RespuestaEntrada{PreguntaId=p.Id}).ToList()};
 }
 public async Task Responder(ResponderEvaluacion x)
 {
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);var model=await Evaluacion(x.AsignacionId);var ids=model.Preguntas.Select(p=>p.Id).Order().ToArray();
  if(x.Respuestas.Count!=ids.Length||!x.Respuestas.Select(r=>r.PreguntaId).Order().SequenceEqual(ids)||x.Respuestas.Any(r=>r.Puntaje is <1 or >5)||x.Observacion?.Length>1000)throw new ReglaThException("Responde una vez cada pregunta con una puntuación de 1 a 5.");
  var a=await db.ThAsignacionesEvaluacion.SingleAsync(a=>a.Id==x.AsignacionId);a.Completada=RelojTh.Ahora;a.Observacion=x.Observacion;
  db.ThRespuestas.AddRange(x.Respuestas.Select(r=>new ThRespuestaEvaluacion{AsignacionId=a.Id,PreguntaId=r.PreguntaId,Puntaje=r.Puntaje}));await db.SaveChangesAsync();await tx.CommitAsync();
 }
 public async Task<InduccionColaborador> Induccion(int id)
 {
  var empleado=await th.ExigirMiEmpleado();var asignacion=await db.ThAsignacionesInduccion.AsNoTracking().Include(a=>a.Ruta).SingleOrDefaultAsync(a=>a.Id==id&&a.EmpleadoId==empleado.Id&&a.Ruta.Activa)??throw new ReglaThException("Esta ruta no está asignada a tu cuenta.");
  return new(){Asignacion=asignacion,Pasos=await db.ThPasos.AsNoTracking().Where(p=>p.RutaId==asignacion.RutaId).OrderBy(p=>p.Orden).ToListAsync(),Completados=(await db.ThProgresos.Where(p=>p.AsignacionId==id).Select(p=>p.PasoId).ToListAsync()).ToHashSet()};
 }
 public async Task CompletarPaso(int asignacionId,int pasoId,string? respuesta,bool leido)
 {
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);var model=await Induccion(asignacionId);var siguiente=model.Pasos.FirstOrDefault(p=>!model.Completados.Contains(p.Id));
  if(siguiente==null||siguiente.Id!=pasoId||!leido)throw new ReglaThException("Confirma la lectura y completa los pasos en orden.");
  if(siguiente.RespuestaHash!=null&&RelojTh.Hash(RelojTh.Normalizar(respuesta??""))!=siguiente.RespuestaHash)throw new ReglaThException("La respuesta de verificación no es correcta. Revisa el contenido del paso.");
  db.ThProgresos.Add(new(){AsignacionId=asignacionId,PasoId=pasoId,Fecha=RelojTh.Ahora});if(model.Completados.Count+1==model.Pasos.Count){var a=await db.ThAsignacionesInduccion.SingleAsync(a=>a.Id==asignacionId);a.Completada=RelojTh.Ahora;}
  await db.SaveChangesAsync();await tx.CommitAsync();
 }
}
