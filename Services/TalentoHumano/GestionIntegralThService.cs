using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
namespace Sigav.Services.TalentoHumano;
public class GestionIntegralThService(SigavSeguridadContext db,NavegacionService nav,TalentoHumanoService th,TalentoIntegralService integral,ArchivoThService archivos)
{
 public async Task<ProcesoIntegralTh> Exigir(string codigo,AccionPermiso accion=AccionPermiso.Consultar){var p=ProcesosTalentoIntegral.Obtener(codigo);await integral.Exigir(p.Modulo,accion);return p;}
 public async Task<ThGestionIntegral> Obtener(int id)
 {
  var g=await db.Set<ThGestionIntegral>().AsNoTracking().Include(g=>g.Empleado).SingleOrDefaultAsync(g=>g.Id==id)??throw new ReglaThException("Registro no encontrado.");await Exigir(g.Proceso);
  g.Seguimientos=await db.Set<ThSeguimientoIntegral>().AsNoTracking().Where(s=>s.GestionId==id).OrderByDescending(s=>s.Fecha).ToListAsync();
  g.Evidencias=await db.Set<ThEvidenciaIntegral>().AsNoTracking().Where(s=>s.GestionId==id).OrderByDescending(s=>s.Fecha).ToListAsync();
  await integral.Auditar("ThGestionIntegral","Consulta",$"gestion:{g.Proceso}:{id}");return g;
 }
 public async Task<int> Guardar(GestionIntegralEntrada x)
 {
  var p=await Exigir(x.Proceso,x.Id==0?AccionPermiso.Crear:AccionPermiso.Editar);TalentoIntegralService.Validar(x);var datos=ProcesosTalentoIntegral.Validar(p,x.Datos);
  if(x.Fecha.Year is <1900 or >2100||x.Limite<x.Fecha||x.Limite.Year>2100)throw new ReglaThException("Revisa las fechas y el plazo.");
  if(p.Individual&&!x.EmpleadoId.HasValue)throw new ReglaThException("Este proceso requiere un colaborador.");
  if(x.EmpleadoId.HasValue&&!await db.ThEmpleados.AnyAsync(e=>e.Id==x.EmpleadoId))throw new ReglaThException("Selecciona un colaborador registrado.");
  var g=x.Id==0?new ThGestionIntegral{Proceso=p.Codigo,RegistradoPorId=nav.UsuarioId,Registrado=RelojTh.Ahora}:await db.Set<ThGestionIntegral>().SingleOrDefaultAsync(g=>g.Id==x.Id&&g.Proceso==p.Codigo)??throw new ReglaThException("Registro no encontrado.");
  if(x.Id>0){th.Version(g,x.Version);if(g.Estado is not (EstadoGestionTh.Programado or EstadoGestionTh.EnCurso))throw new ReglaThException("Solo se editan registros programados o en ejecución.");}
  g.EmpleadoId=x.EmpleadoId;g.Titulo=x.Titulo.Trim();g.Descripcion=x.Descripcion.Trim();g.Responsable=x.Responsable.Trim();g.Fecha=x.Fecha;g.Limite=x.Limite;g.DatosJson=JsonSerializer.Serialize(datos);g.Actualizado=RelojTh.Ahora;
  g.Seguimientos.Add(new(){Nota=x.Id==0?"Registro programado.":"Alcance y programación actualizados.",Estado=g.Estado,UsuarioId=nav.UsuarioId,Fecha=RelojTh.Ahora});if(x.Id==0)db.Add(g);await db.SaveChangesAsync();return g.Id;
 }
 public async Task Seguimiento(int id,string? version,EstadoGestionTh estado,string nota)
 {
  var g=await db.Set<ThGestionIntegral>().Include(g=>g.Evidencias).SingleOrDefaultAsync(g=>g.Id==id)??throw new ReglaThException("Registro no encontrado.");
  var accion=estado==EstadoGestionTh.Anulado?AccionPermiso.Anular:estado is EstadoGestionTh.Aprobado or EstadoGestionTh.Finalizado?AccionPermiso.Aprobar:AccionPermiso.Editar;
  await Exigir(g.Proceso,accion);th.Version(g,version);
  if(string.IsNullOrWhiteSpace(nota)||nota.Trim().Length<10||nota.Length>2000)throw new ReglaThException("Describe la actuación entre 10 y 2000 caracteres.");
  if(estado==g.Estado){if(g.Estado is EstadoGestionTh.Finalizado or EstadoGestionTh.Anulado)throw new ReglaThException("El expediente cerrado se conserva sin nuevas actuaciones.");}
  else ProcesosTalentoIntegral.ValidarTransicion(g.Estado,estado,g.Evidencias.Count>0,g.RegistradoPorId==nav.UsuarioId,g.Proceso!="retiros"||new[]{"accesos","activos","contratos","documentos"}.All(k=>g.Datos.GetValueOrDefault(k)=="true"));
  if(estado==EstadoGestionTh.Aprobado&&g.Estado!=EstadoGestionTh.Aprobado)g.AprobadoPorId=nav.UsuarioId;
  g.Estado=estado;g.Actualizado=RelojTh.Ahora;g.Seguimientos.Add(new(){Nota=nota.Trim(),Estado=estado,UsuarioId=nav.UsuarioId,Fecha=RelojTh.Ahora});await db.SaveChangesAsync();
 }
 public async Task Cargar(int id,string? version,IFormFile archivo)
 {
  var g=await db.Set<ThGestionIntegral>().SingleOrDefaultAsync(g=>g.Id==id)??throw new ReglaThException("Registro no encontrado.");await Exigir(g.Proceso,AccionPermiso.Editar);th.Version(g,version);
  if(g.Estado is not (EstadoGestionTh.Programado or EstadoGestionTh.EnCurso or EstadoGestionTh.EnRevision))throw new ReglaThException("El registro ya no admite nuevos soportes.");
  if(await db.Set<ThEvidenciaIntegral>().CountAsync(e=>e.GestionId==id)>=100)throw new ReglaThException("El expediente admite hasta cien soportes.");
  var f=await archivos.Guardar(archivo,"Evidencia del proceso","Integral",nav.UsuarioId,null,null);
  try{db.Add(new ThEvidenciaIntegral{GestionId=id,NombreOriginal=f.NombreOriginal,ClaveArchivo=f.ClaveArchivo,TipoContenido=f.TipoContenido,Sha256=f.Sha256,Longitud=f.Longitud,UsuarioId=nav.UsuarioId,Fecha=RelojTh.Ahora});g.Actualizado=RelojTh.Ahora;await db.SaveChangesAsync();}catch{archivos.Descartar(f);throw;}
 }
 public async Task<ThEvidenciaIntegral> Descargar(int id)
 {
  var f=await db.Set<ThEvidenciaIntegral>().AsNoTracking().Include(e=>e.Gestion).SingleOrDefaultAsync(e=>e.Id==id)??throw new ReglaThException("Soporte no encontrado.");await Exigir(f.Gestion.Proceso);
  await integral.Auditar("ThEvidenciaIntegral","Descarga",$"gestion:{f.Gestion.Proceso}:{f.GestionId}/evidencia:{id}");return f;
 }
 public static GestionIntegralEntrada Entrada(ThGestionIntegral g)=>new(){Id=g.Id,Proceso=g.Proceso,EmpleadoId=g.EmpleadoId,Titulo=g.Titulo,Descripcion=g.Descripcion,Responsable=g.Responsable,Fecha=g.Fecha,Limite=g.Limite,Datos=g.Datos,Version=Convert.ToBase64String(g.Version)};
}
