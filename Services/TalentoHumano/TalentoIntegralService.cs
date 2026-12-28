using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
namespace Sigav.Services.TalentoHumano;
public class TalentoIntegralService(SigavSeguridadContext db,SigavNominaContext nomina,NavegacionService nav,TalentoHumanoService th)
{
 public async Task Exigir(string modulo,AccionPermiso accion=AccionPermiso.Consultar)
 {if(!await nav.PuedeAsync(modulo,accion))throw new ReglaThException("Tu perfil no tiene autorización para esta operación.");}
 public static void Validar(object x){var errores=new List<ValidationResult>();if(!Validator.TryValidateObject(x,new ValidationContext(x),errores,true))throw new ReglaThException(errores[0].ErrorMessage??"Revisa el formulario.");}
 public async Task Auditar(string entidad,string operacion,string referencia)
 {
  db.Auditoria.Add(new(){Entidad=entidad,Operacion=operacion,Registro=referencia,Usuario=(await db.Usuarios.AsNoTracking().Where(u=>u.idCliente==nav.UsuarioId).Select(u=>u.usuario).SingleAsync()),Fecha=RelojTh.Ahora});await db.SaveChangesAsync();
 }
 public static bool Aplica(ThRequisitoPersonal r,ThEmpleado e,ThPerfilColaborador? p)=>r.Activo&&(!r.CargoId.HasValue||r.CargoId==e.CargoId)&&(!r.DependenciaId.HasValue||r.DependenciaId==e.DependenciaId)&&(string.IsNullOrWhiteSpace(r.Profesion)||string.Equals(r.Profesion.Trim(),p?.Profesion?.Trim(),StringComparison.OrdinalIgnoreCase));
 /// <summary>La profesión se registra en la ficha compartida de Nómina; el texto del perfil solo se usa si esta no la tiene.</summary>
 public static async Task CompletarProfesion(SigavSeguridadContext db,List<ThPerfilColaborador> perfiles,int? empleadoId=null)
 {
  var datos=await db.Database.SqlQuery<ProfesionTh>($"SELECT e.Id AS EmpleadoId,c.Nombre AS Profesion FROM sigavnomina.dbo.NmEmpleado e JOIN sigavnomina.dbo.NmCatalogo c ON c.Id=e.ProfesionId WHERE {empleadoId} IS NULL OR e.Id={empleadoId}").ToListAsync();
  var actuales=perfiles.ToDictionary(p=>p.EmpleadoId);
  foreach(var d in datos)if(actuales.TryGetValue(d.EmpleadoId,out var p))p.Profesion=d.Profesion;else perfiles.Add(new(){EmpleadoId=d.EmpleadoId,Profesion=d.Profesion});
 }
 public record ProfesionTh(int EmpleadoId,string Profesion);
 private static async Task<ThPerfilColaborador?> ConProfesion(SigavSeguridadContext db,int empleadoId,ThPerfilColaborador? perfil)
 {var lista=perfil==null?new List<ThPerfilColaborador>():[perfil];await CompletarProfesion(db,lista,empleadoId);return lista.FirstOrDefault();}
 public static string EstadoCumplimiento(ThRequisitoPersonal r,ThVerificacionPersonal? v,DateOnly hoy)
 {
  if(v==null)return "Faltante";
  if(!v.Conforme||v.DocumentoId.HasValue&&v.Documento?.Estado!=EstadoDocumento.Aprobado)return "No cumple";
  if(r.RequiereVencimiento&&!v.Vencimiento.HasValue)return "No cumple";
  if(v.Vencimiento<hoy)return "Vencido";
  return v.Vencimiento<=hoy.AddDays(r.DiasAlerta)?"Por vencer":"Cumple";
 }
 public async Task<List<CeldaCumplimientoTh>> Cumplimiento(ThEmpleado e,ThPerfilColaborador? perfil)
 {
  perfil=await ConProfesion(db,e.Id,perfil);
  var reglas=await db.Set<ThRequisitoPersonal>().AsNoTracking().Where(r=>r.Activo).OrderBy(r=>r.Nombre).ToListAsync();
  var registros=await db.Set<ThVerificacionPersonal>().AsNoTracking().Include(v=>v.Documento).Where(v=>v.EmpleadoId==e.Id).OrderByDescending(v=>v.Registrado).ThenByDescending(v=>v.Id).ToListAsync();
  return reglas.Where(r=>Aplica(r,e,perfil)).Select(r=>{var v=registros.FirstOrDefault(v=>v.RequisitoId==r.Id);return new CeldaCumplimientoTh(r,v,EstadoCumplimiento(r,v,RelojTh.Hoy));}).ToList();
 }
 public async Task<FichaIntegralTh> Ficha(int id,bool portal=false)
 {
  if(portal){await Exigir("th.portal");if((await th.ExigirMiEmpleado()).Id!=id)throw new ReglaThException("La ficha no está vinculada a tu cuenta.");}else await Exigir("th.empleados");
  var e=await db.ThEmpleados.AsNoTracking().Include(e=>e.Cargo).Include(e=>e.TipoIdentificacion).Include(e=>e.Dependencia).ThenInclude(d=>d!.Sede).SingleOrDefaultAsync(e=>e.Id==id)??throw new ReglaThException("Colaborador no encontrado.");
  var m=new FichaIntegralTh{Empleado=e,EsPortal=portal,Perfil=await db.Set<ThPerfilColaborador>().AsNoTracking().Include(p=>p.Jefe).SingleOrDefaultAsync(p=>p.EmpleadoId==id)??new(){EmpleadoId=id}};
  m.Persona=await nomina.Empleados.AsNoTracking().Include(p=>p.Profesion).Include(p=>p.NivelEstudio).Include(p=>p.Genero).Include(p=>p.EstadoCivil).Include(p=>p.TipoSangre).Include(p=>p.MunicipioResidencia).Include(p=>p.MunicipioNacimiento).SingleOrDefaultAsync(p=>p.Id==id);
  m.Nomina=await nomina.Contratos.AsNoTracking().Include(c=>c.Cargo).Include(c=>c.CentroCosto).Include(c=>c.Unidad).Include(c=>c.Vinculacion).Include(c=>c.Municipio).Include(c=>c.Eps).Include(c=>c.Pension).Include(c=>c.Cesantias).Include(c=>c.Arl).Include(c=>c.Caja).Where(c=>c.EmpleadoId==id&&c.Activo).OrderByDescending(c=>c.Inicio).ThenByDescending(c=>c.Id).FirstOrDefaultAsync();
  m.PuedeConsultarSalario=!portal&&await nav.PuedeAsync("th.salarios");
  if(m.PuedeConsultarSalario)m.Salario=await db.Set<ThSalario>().AsNoTracking().SingleOrDefaultAsync(s=>s.EmpleadoId==id);
  m.Trayectoria=await db.Set<ThTrayectoriaColaborador>().AsNoTracking().Where(t=>t.EmpleadoId==id).OrderByDescending(t=>t.Inicio).ThenByDescending(t=>t.Id).Take(300).ToListAsync();
  if(portal||await nav.PuedeAsync("th.contratos"))m.Contratos=await db.ThContratos.AsNoTracking().Where(c=>c.EmpleadoId==id).OrderByDescending(c=>c.Inicio).Take(100).ToListAsync();
  if(portal||await nav.PuedeAsync("th.documentos"))m.Documentos=await db.ThDocumentos.AsNoTracking().Where(d=>d.EmpleadoId==id&&d.Estado!=EstadoDocumento.Anulado&&(!portal||d.Estado==EstadoDocumento.Aprobado||d.SubidoPorId==nav.UsuarioId)).OrderByDescending(d=>d.Fecha).Take(200).ToListAsync();
  if(portal||await nav.PuedeAsync("th.induccion"))m.Inducciones=await db.ThAsignacionesInduccion.AsNoTracking().Include(a=>a.Ruta).Where(a=>a.EmpleadoId==id).OrderByDescending(a=>a.Id).Take(100).ToListAsync();
  if(portal||await nav.PuedeAsync("th.vacaciones"))m.Vacaciones=await db.ThVacaciones.AsNoTracking().Where(v=>v.EmpleadoId==id).OrderByDescending(v=>v.Inicio).Take(100).ToListAsync();
  if(portal||await nav.PuedeAsync("th.turnos")){var inicio=RelojTh.Inicio(RelojTh.Hoy);m.Turnos=await db.ThTurnos.AsNoTracking().Where(t=>t.EmpleadoId==id&&!t.Anulado&&t.Fin>inicio&&t.Inicio<inicio.AddDays(31)).OrderBy(t=>t.Inicio).ToListAsync();}
  if(portal||await nav.PuedeAsync("th.habilitacion"))m.Cumplimiento=await Cumplimiento(e,m.Perfil);
  if(portal||await nav.PuedeAsync("th.vencimientos")||await nav.PuedeAsync("th.capacitaciones"))m.Vencimientos=await db.ThVencimientos.AsNoTracking().Where(v=>v.EmpleadoId==id&&v.Activo).OrderBy(v=>v.FechaVencimiento).ToListAsync();
  await Auditar("ThFichaIntegral","Consulta",$"colaborador:{id}");return m;
 }
 public async Task GuardarPerfil(ThPerfilColaborador x,string? version)
 {
  await Exigir("th.empleados",AccionPermiso.Editar);Validar(x);
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
  if(!await db.ThEmpleados.AnyAsync(e=>e.Id==x.EmpleadoId))throw new ReglaThException("Colaborador no encontrado.");
  if(x.JefeId.HasValue){if(x.JefeId==x.EmpleadoId||!await db.ThEmpleados.AnyAsync(e=>e.Id==x.JefeId&&e.Activo))throw new ReglaThException("Selecciona otro colaborador activo como jefe.");var visitados=new HashSet<int>{x.EmpleadoId};var jefe=x.JefeId;while(jefe.HasValue){if(!visitados.Add(jefe.Value))throw new ReglaThException("La asignación crea un ciclo en el organigrama.");jefe=await db.Set<ThPerfilColaborador>().Where(p=>p.EmpleadoId==jefe).Select(p=>p.JefeId).SingleOrDefaultAsync();}}
  if(x.FotoId.HasValue&&!await db.ThDocumentos.AnyAsync(d=>d.Id==x.FotoId&&d.EmpleadoId==x.EmpleadoId&&d.Estado==EstadoDocumento.Aprobado&&(d.TipoContenido=="image/png"||d.TipoContenido=="image/jpeg")))throw new ReglaThException("La fotografía debe ser una imagen aprobada del expediente del colaborador.");
  var actual=await db.Set<ThPerfilColaborador>().SingleOrDefaultAsync(p=>p.EmpleadoId==x.EmpleadoId);
  if(actual==null){if(!string.IsNullOrEmpty(version))throw new ReglaThException("Recarga la ficha antes de guardar.");actual=new(){EmpleadoId=x.EmpleadoId};db.Add(actual);}else th.Version(actual,version);
  actual.Profesion=x.Profesion?.Trim();actual.Especialidad=x.Especialidad?.Trim();actual.CentroCostos=x.CentroCostos?.Trim();actual.TipoVinculacion=x.TipoVinculacion?.Trim();actual.JefeId=x.JefeId;actual.ContactoEmergencia=x.ContactoEmergencia?.Trim();actual.TelefonoEmergencia=x.TelefonoEmergencia?.Trim();actual.ParentescoEmergencia=x.ParentescoEmergencia?.Trim();actual.Eps=x.Eps?.Trim();actual.Arl=x.Arl?.Trim();actual.Afp=x.Afp?.Trim();actual.CajaCompensacion=x.CajaCompensacion?.Trim();actual.FotoId=x.FotoId;actual.Actualizado=RelojTh.Ahora;
  await db.SaveChangesAsync();await tx.CommitAsync();
 }
 public async Task Trayectoria(ThTrayectoriaColaborador x)
 {
  await Exigir("th.empleados",AccionPermiso.Editar);Validar(x);if(!Enum.IsDefined(x.Tipo)||x.Inicio.Year is <1900 or >2100||x.Fin<x.Inicio||x.Fin?.Year>2100||!await db.ThEmpleados.AnyAsync(e=>e.Id==x.EmpleadoId))throw new ReglaThException("Revisa el tipo, las fechas y el colaborador.");
  db.Add(new ThTrayectoriaColaborador{EmpleadoId=x.EmpleadoId,Tipo=x.Tipo,Titulo=x.Titulo.Trim(),Institucion=x.Institucion?.Trim(),Inicio=x.Inicio,Fin=x.Fin,Detalle=x.Detalle,RegistradoPorId=nav.UsuarioId,Registrado=RelojTh.Ahora});await db.SaveChangesAsync();
 }
 public async Task GuardarRequisito(ThRequisitoPersonal x,string? version)
 {
  await Exigir("th.habilitacion",x.Id==0?AccionPermiso.Crear:AccionPermiso.Editar);Validar(x);
  if(!System.Text.RegularExpressions.Regex.IsMatch(x.Codigo,@"^[A-Za-z0-9_-]{1,40}$"))throw new ReglaThException("El código admite letras, números, guion y guion bajo.");
  if(x.CargoId.HasValue&&!await db.ThCargos.AnyAsync(c=>c.Id==x.CargoId&&c.Activo)||x.DependenciaId.HasValue&&!await db.Dependencias.AnyAsync(d=>d.Id==x.DependenciaId&&d.Activa))throw new ReglaThException("Selecciona cargo y servicio activos.");
  if(await db.Set<ThRequisitoPersonal>().AnyAsync(r=>r.Id!=x.Id&&r.Codigo==x.Codigo.Trim()))throw new ReglaThException("El código del requisito ya existe.");
  var r=x.Id==0?new ThRequisitoPersonal():await db.Set<ThRequisitoPersonal>().SingleOrDefaultAsync(r=>r.Id==x.Id)??throw new ReglaThException("Requisito no encontrado.");
  if(x.Id>0)th.Version(r,version);r.Codigo=x.Codigo.Trim();r.Nombre=x.Nombre.Trim();r.Descripcion=x.Descripcion;r.Categoria=x.Categoria.Trim();r.CargoId=x.CargoId;r.DependenciaId=x.DependenciaId;r.Profesion=x.Profesion?.Trim();r.Fuente=x.Fuente.Trim();r.RequiereVencimiento=x.RequiereVencimiento;r.DiasAlerta=x.DiasAlerta;r.Activo=x.Activo;if(x.Id==0)db.Add(r);await db.SaveChangesAsync();
 }
 public async Task Verificar(VerificacionPersonalEntrada x)
 {
  await Exigir("th.habilitacion",AccionPermiso.Aprobar);Validar(x);
  var e=await db.ThEmpleados.SingleOrDefaultAsync(e=>e.Id==x.EmpleadoId)??throw new ReglaThException("Colaborador no encontrado.");
  var r=await db.Set<ThRequisitoPersonal>().SingleOrDefaultAsync(r=>r.Id==x.RequisitoId)??throw new ReglaThException("Requisito no encontrado.");
  var perfil=await ConProfesion(db,e.Id,await db.Set<ThPerfilColaborador>().AsNoTracking().SingleOrDefaultAsync(p=>p.EmpleadoId==e.Id));
  if(!Aplica(r,e,perfil)||x.Verificada.Year<1900||x.Verificada>RelojTh.Hoy||x.Vencimiento<x.Verificada||x.Vencimiento?.Year>2100||x.Conforme&&r.RequiereVencimiento&&!x.Vencimiento.HasValue)throw new ReglaThException("Revisa aplicabilidad, verificación y vencimiento del requisito.");
  if(x.DocumentoId.HasValue&&!await db.ThDocumentos.AnyAsync(d=>d.Id==x.DocumentoId&&d.EmpleadoId==e.Id&&d.Estado==EstadoDocumento.Aprobado))throw new ReglaThException("El soporte debe ser un documento aprobado del colaborador.");
  db.Add(new ThVerificacionPersonal{EmpleadoId=e.Id,RequisitoId=r.Id,DocumentoId=x.DocumentoId,Verificada=x.Verificada,Vencimiento=x.Vencimiento,Referencia=x.Referencia.Trim(),Conforme=x.Conforme,VerificadoPorId=nav.UsuarioId,Registrado=RelojTh.Ahora});await db.SaveChangesAsync();
 }
 public async Task<MatrizPersonalTh> Matriz(string? q,int pagina=1,int? empleadoId=null)
 {
  await Exigir("th.habilitacion");var query=db.ThEmpleados.AsNoTracking().Include(e=>e.Cargo).Include(e=>e.Dependencia).Where(e=>e.Activo);
  if(empleadoId.HasValue)query=query.Where(e=>e.Id==empleadoId);
  if(!string.IsNullOrWhiteSpace(q))query=query.Where(e=>e.Nombres.Contains(q)||e.Apellidos.Contains(q)||e.NumeroIdentificacion.Contains(q));
  var m=new MatrizPersonalTh{Q=q,Total=await query.CountAsync()};m.Pagina=Math.Clamp(pagina,1,m.Paginas);
  m.Requisitos=await db.Set<ThRequisitoPersonal>().AsNoTracking().Where(r=>r.Activo).OrderBy(r=>r.Nombre).ToListAsync();
  var empleados=await query.OrderBy(e=>e.Apellidos).ThenBy(e=>e.Nombres).Skip((m.Pagina-1)*15).Take(15).ToListAsync();var ids=empleados.Select(e=>e.Id).ToArray();
  var perfiles=await db.Set<ThPerfilColaborador>().AsNoTracking().Where(p=>ids.Contains(p.EmpleadoId)).ToListAsync();await CompletarProfesion(db,perfiles);
  var verificaciones=await db.Set<ThVerificacionPersonal>().AsNoTracking().Include(v=>v.Documento).Where(v=>ids.Contains(v.EmpleadoId)).OrderByDescending(v=>v.Registrado).ThenByDescending(v=>v.Id).ToListAsync();
  foreach(var e in empleados)m.Filas.Add((e,m.Requisitos.Where(r=>Aplica(r,e,perfiles.FirstOrDefault(p=>p.EmpleadoId==e.Id))).Select(r=>{var v=verificaciones.FirstOrDefault(v=>v.EmpleadoId==e.Id&&v.RequisitoId==r.Id);return new CeldaCumplimientoTh(r,v,EstadoCumplimiento(r,v,RelojTh.Hoy));}).ToList()));
  await Auditar("ThMatrizPersonal","Consulta","pagina:"+m.Pagina);return m;
 }
}
