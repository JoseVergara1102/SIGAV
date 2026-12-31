using System.Data;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
namespace Sigav.Services.TalentoHumano;
public class GestionIntegralThService(SigavSeguridadContext db,NavegacionService nav,TalentoHumanoService th,TalentoIntegralService integral,ArchivoThService archivos,ProcesosSp sp,ClavesFormatos claves)
{
 public async Task<ProcesoIntegralTh> Exigir(string codigo,AccionPermiso accion=AccionPermiso.Consultar){var p=ProcesosTalentoIntegral.Obtener(codigo);await integral.Exigir(p.Modulo,accion);return p;}
 public async Task<ThGestionIntegral> Obtener(int id)
 {
  var g=await db.Set<ThGestionIntegral>().AsNoTracking().Include(g=>g.Empleado).SingleOrDefaultAsync(g=>g.Id==id)??throw new ReglaThException("Registro no encontrado.");await Exigir(g.Proceso);
  if(g.Proceso.StartsWith("fmt-")&&FormatosInstitucionalesTh.Obtener(g.Proceso[4..]) is var f&&ClavesFormatos.Lleva(f))claves.Preparar(f,g,await nav.PuedeAsync(f.Modulo,AccionPermiso.Editar)||await nav.PuedeAsync(f.Modulo,AccionPermiso.Imprimir));
  g.Seguimientos=await db.Set<ThSeguimientoIntegral>().AsNoTracking().Where(s=>s.GestionId==id).OrderByDescending(s=>s.Fecha).ToListAsync();
  g.Evidencias=await db.Set<ThEvidenciaIntegral>().AsNoTracking().Where(s=>s.GestionId==id).OrderByDescending(s=>s.Fecha).ToListAsync();
  await integral.Auditar("ThGestionIntegral","Consulta",$"gestion:{g.Proceso}:{id}");return g;
 }
 public async Task<int> Guardar(GestionIntegralEntrada x)
 {
  var p=await Exigir(x.Proceso,x.Id==0?AccionPermiso.Crear:AccionPermiso.Editar);
  if(x.Proceso.StartsWith("fmt-")&&FormatosInstitucionalesTh.Obtener(x.Proceso[4..]) is {ConDatos:true} f)FormatosSistemasService.Firmar(f,x.Datos??=[],await FormatosSistemasService.Firmante(sp,f.Modulo),x.Id==0?null:(await Obtener(x.Id)).Datos);
  FormatosInstitucionalesTh.Completar(x);TalentoIntegralService.Validar(x);var datos=ProcesosTalentoIntegral.Validar(p,x.Datos);
  if(x.Proceso.StartsWith("fmt-"))claves.Cifrar(FormatosInstitucionalesTh.Obtener(x.Proceso[4..]),datos);
  var r=await sp.Guardar("usp_ThGestionIntegral_Guardar",ProcesosSp.P("@Modulo",SqlDbType.NVarChar,p.Modulo,80),ProcesosSp.P("@Individual",SqlDbType.Bit,p.Individual),ProcesosSp.P("@Id",SqlDbType.Int,x.Id),ProcesosSp.P("@Version",SqlDbType.Binary,ProcesosSp.Version(x.Version),8),ProcesosSp.P("@Proceso",SqlDbType.NVarChar,p.Codigo,40),ProcesosSp.P("@EmpleadoId",SqlDbType.Int,x.EmpleadoId),
   ProcesosSp.P("@Titulo",SqlDbType.NVarChar,x.Titulo,200),ProcesosSp.P("@Descripcion",SqlDbType.NVarChar,x.Descripcion,3000),ProcesosSp.P("@Responsable",SqlDbType.NVarChar,x.Responsable,150),ProcesosSp.P("@Fecha",SqlDbType.Date,x.Fecha),ProcesosSp.P("@Limite",SqlDbType.Date,x.Limite),ProcesosSp.P("@DatosJson",SqlDbType.NVarChar,JsonSerializer.Serialize(datos),-1));
  return Convert.ToInt32(r.Tables[0].Rows[0]["Id"]);
 }
 public async Task Seguimiento(int id,string? version,EstadoGestionTh estado,string nota)
 {
  var proceso=await db.Set<ThGestionIntegral>().AsNoTracking().Where(g=>g.Id==id).Select(g=>g.Proceso).SingleOrDefaultAsync()??throw new ReglaThException("Registro no encontrado.");
  var accion=estado==EstadoGestionTh.Anulado?AccionPermiso.Anular:estado is EstadoGestionTh.Aprobado or EstadoGestionTh.Finalizado?AccionPermiso.Aprobar:AccionPermiso.Editar;
  var p=await Exigir(proceso,accion);
  if(nota is {Length:>2000})throw new ReglaThException("Describe la actuación entre 10 y 2000 caracteres.");
  await sp.Guardar("usp_ThGestionIntegral_Avanzar",ProcesosSp.P("@Modulo",SqlDbType.NVarChar,p.Modulo,80),ProcesosSp.P("@Id",SqlDbType.Int,id),ProcesosSp.P("@Version",SqlDbType.Binary,ProcesosSp.Version(version),8),ProcesosSp.P("@Estado",SqlDbType.NVarChar,estado.ToString(),30),ProcesosSp.P("@Nota",SqlDbType.NVarChar,nota,2000));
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
 public static GestionIntegralEntrada Entrada(ThGestionIntegral g)=>new(){Id=g.Id,Proceso=g.Proceso,EmpleadoId=g.EmpleadoId,Titulo=g.Titulo,Descripcion=g.Descripcion,Responsable=g.Responsable,Fecha=g.Fecha,Limite=g.Limite,Datos=g.Proceso.StartsWith("fmt-")?FormatosInstitucionalesTh.Compatibles(FormatosInstitucionalesTh.Obtener(g.Proceso[4..]),g.Datos,g.Fecha):g.Datos,Version=Convert.ToBase64String(g.Version)};
}
