using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Data;
using Sigav.Services.TalentoHumano;
namespace Sigav.Services.ActivoFijo;

public class GestionInformacionService(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af)
{
 public async Task<AfGestionInformacion> Obtener(int id)=>await db.AfGestionesInformacion.Include(g=>g.Equipo).Include(g=>g.Usuario).Include(g=>g.CerradoPor).Include(g=>g.Seguimientos).ThenInclude(s=>s.Usuario).Include(g=>g.Evidencias).SingleOrDefaultAsync(g=>g.Id==id)??throw new ReglaThException("Registro de gestión no encontrado.");
 private static void Abierto(AfGestionInformacion g){if(g.Estado is EstadoGi.Finalizado or EstadoGi.Anulado)throw new ReglaThException("El registro está cerrado. Sus datos y evidencias se conservan para consulta.");}
 private void Historia(AfGestionInformacion g,string accion,string nota){g.Actualizado=ActivoFijoService.Ahora;g.Seguimientos.Add(new(){Accion=accion,Nota=nota,DatosJson=g.DatosJson,Fecha=g.Actualizado,UsuarioId=nav.UsuarioId});}
 private async Task Validar(GestionGiEntrada x)
 {
  ActivoFijoService.Validar(x);_=ProcedimientosGi.Obtener(x.Proceso);
  if(x.Id>0&&await db.Set<AfActividadPlanSistemas>().AnyAsync(a=>a.GestionId==x.Id&&(a.Anio!=x.Fecha.Year||a.Anio!=x.Limite.Year)))throw new ReglaThException("La actividad pertenece a un plan anual. Sus fechas deben conservar el año del plan.");
  if(x.Fecha.Year is <2000 or >2099||x.Limite.Year>2099||x.Limite<x.Fecha)throw new ReglaThException("Revisa el inicio y la fecha límite; usa años entre 2000 y 2099.");
  if(x.ProximaFecha.HasValue&&(x.ProximaFecha<=x.Limite||x.ProximaFecha.Value.Year>2099))throw new ReglaThException("La próxima ejecución debe ser posterior a la fecha límite y anterior al año 2100.");
  if(x.EquipoId.HasValue){var equipo=await af.Equipo(x.EquipoId.Value);if(equipo.Especialidad!=EspecialidadAf.Sistemas)throw new ReglaThException("Selecciona un equipo de Sistemas.");}
  x.Datos=ProcedimientosGi.Validar(x.Proceso,x.Datos,false);
 }
 public async Task<int> Guardar(GestionGiEntrada x)
 {
  await Validar(x);await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
  var g=x.Id==0?new AfGestionInformacion{Proceso=x.Proceso,Registrado=ActivoFijoService.Ahora,UsuarioId=nav.UsuarioId}:await Obtener(x.Id);
  if(x.Id!=0){Abierto(g);af.Version(g,x.Version);if(g.Proceso!=x.Proceso)throw new ReglaThException("El procedimiento no se puede cambiar después del registro.");}
  var cambios=x.Id==0?"Actividad programada.":$"Formulario actualizado. Inicio: {g.Fecha:dd/MM/yyyy} → {x.Fecha:dd/MM/yyyy}. Límite: {g.Limite:dd/MM/yyyy} → {x.Limite:dd/MM/yyyy}. Responsable: {g.Responsable} → {x.Responsable.Trim()}.";
  g.Titulo=x.Titulo.Trim();g.Responsable=x.Responsable.Trim();g.Unidad=x.Unidad.Trim();g.Solicitante=x.Solicitante.Trim();g.Descripcion=x.Descripcion.Trim();g.Fecha=x.Fecha;g.Limite=x.Limite;g.ProximaFecha=x.ProximaFecha;g.EquipoId=x.EquipoId;g.DatosJson=JsonSerializer.Serialize(x.Datos);
  if(x.Id==0)db.AfGestionesInformacion.Add(g);
  Historia(g,x.Id==0?"Registro":"Actualización",cambios);
  await db.SaveChangesAsync();await tx.CommitAsync();return g.Id;
 }
 public async Task Seguir(int id,string version,string nota)
 {
  if(string.IsNullOrWhiteSpace(nota)||nota.Length>4000)throw new ReglaThException("Registra una nota de seguimiento de hasta 4000 caracteres.");
  var g=await Obtener(id);Abierto(g);af.Version(g,version);Historia(g,"Seguimiento",nota.Trim());await db.SaveChangesAsync();
 }
 public async Task Cambiar(int id,string version,EstadoGi estado,string? resultado)
 {
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
  var g=await Obtener(id);Abierto(g);af.Version(g,version);
  if(estado==EstadoGi.EnCurso){if(g.Estado!=EstadoGi.Programado)throw new ReglaThException("Solo puedes iniciar una actividad programada.");if(g.Fecha>ActivoFijoService.Hoy)throw new ReglaThException("La fecha de inicio aún es futura. Ajusta la programación antes de iniciar.");Historia(g,"Inicio","Actividad en ejecución.");}
  else if(estado==EstadoGi.Finalizado){
   if(g.Estado!=EstadoGi.EnCurso)throw new ReglaThException("Inicia la actividad antes de finalizarla.");
   _=ProcedimientosGi.Validar(g.Proceso,g.Datos,true);
   if(g.Evidencias.Count==0)throw new ReglaThException("Adjunta al menos una evidencia antes de finalizar.");
   if(string.IsNullOrWhiteSpace(resultado)||resultado.Length>4000)throw new ReglaThException("Documenta el resultado y las conclusiones, hasta 4000 caracteres.");
   if(g.Proceso==ProcesoGi.Respaldos&&DateOnly.ParseExact(g.Datos["ejecucion"],"yyyy-MM-dd")<g.Fecha)throw new ReglaThException("La ejecución de la copia no puede ser anterior al inicio de esta actividad.");
   g.Resultado=resultado.Trim();g.Ejecutada=g.Proceso==ProcesoGi.Respaldos?DateOnly.ParseExact(g.Datos["ejecucion"],"yyyy-MM-dd"):ActivoFijoService.Hoy;g.Cierre=ActivoFijoService.Ahora;g.CerradoPorId=nav.UsuarioId;Historia(g,"Finalización",g.Resultado);
  }else if(estado==EstadoGi.Anulado){if(string.IsNullOrWhiteSpace(resultado)||resultado.Length>4000)throw new ReglaThException("Indica el motivo de anulación, hasta 4000 caracteres.");g.Resultado=resultado.Trim();g.Cierre=ActivoFijoService.Ahora;g.CerradoPorId=nav.UsuarioId;Historia(g,"Anulación",g.Resultado);}
  else throw new ReglaThException("Transición de estado no permitida.");
  g.Estado=estado;await db.SaveChangesAsync();await tx.CommitAsync();
 }
 public async Task Adjuntar(int id,string version,AfAdjunto archivo)
 {
  var g=await Obtener(id);Abierto(g);af.Version(g,version);
  g.Evidencias.Add(new(){Nombre=archivo.Nombre,Clave=archivo.Clave,TipoContenido=archivo.TipoContenido,Sha256=archivo.Sha256,Longitud=archivo.Longitud,Fecha=ActivoFijoService.Ahora,UsuarioId=nav.UsuarioId});
  Historia(g,"Evidencia","Documento incorporado: "+archivo.Nombre);await db.SaveChangesAsync();
 }
 public static GestionGiEntrada Entrada(AfGestionInformacion g)=>new(){Id=g.Id,Version=Convert.ToBase64String(g.Version),Proceso=g.Proceso,Titulo=g.Titulo,Responsable=g.Responsable,Unidad=g.Unidad,Solicitante=g.Solicitante,Descripcion=g.Descripcion,Fecha=g.Fecha,Limite=g.Limite,ProximaFecha=g.ProximaFecha,EquipoId=g.EquipoId,Datos=g.Datos};
}
