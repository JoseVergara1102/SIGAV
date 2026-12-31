using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Sigav.Data;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Models.Navegacion;
namespace Sigav.Services.TalentoHumano;
public partial class AdministracionThService
{
 private record PlanEliminacion(List<object> Registros,List<AfEquipo> Equipos,List<object> Relaciones,Dictionary<string,int> Efectos,string? Reemplazo,string Huella,List<(object Registro,string Campo)> Sueltos);
 /// <summary>Registros sin administración propia que solo existen por su registro principal y se eliminan con él.</summary>
 private static readonly TipoAdministracionTh[] Dependientes=[new("TkGestionLaboral","Vínculos con la ticketera (el ticket se conserva)",typeof(Sigav.Areas.Tickets.Models.TkGestionLaboral))];
 /// <summary>Asociaciones opcionales: al eliminar el registro principal, estos se conservan sin el vínculo.</summary>
 private static readonly (Type Tipo,string Campo,string Efecto)[] Desvinculables=[
  (typeof(ThPerfilColaborador),"JefeId","Perfiles que quedarán sin jefe inmediato"),(typeof(ThPerfilColaborador),"FotoId","Perfiles que quedarán sin fotografía"),
  (typeof(ThVerificacionPersonal),"DocumentoId","Verificaciones que quedarán sin documento de soporte"),(typeof(ThTurno),"TipoTurnoId","Turnos programados que conservarán su horario sin este tipo")];
 private static string NombreTipo(object x)=>Eliminables.Concat(Dependientes).Single(t=>t.Entidad==x.GetType()).Nombre;
 private async Task<PlanEliminacion> Plan(object raiz)
 {
  if(raiz is ThCargo cargo&&await db.ThEmpleados.CountAsync(e=>e.CargoId==cargo.Id) is var ocupantes and >0)throw new ReglaThException($"El cargo tiene {ocupantes} {(ocupantes==1?"colaborador asignado":"colaboradores asignados")}. Cámbiales el cargo antes de eliminarlo.");
  if(raiz is ThComunicacion{Estado:"Enviando"} envio&&envio.Iniciada>RelojTh.Ahora.AddHours(-1))throw new ReglaThException("La comunicación se está enviando. Espera a que termine para eliminarla.");
  List<object> registros=[];HashSet<string> vistos=[];List<(object Registro,string Campo)> sueltos=[];
  async Task Visitar(object x)
  {
   if(!vistos.Add(x.GetType().Name+":"+IdTexto(x)))return;if(vistos.Count>20000)throw new ReglaThException("La eliminación afecta más de 20000 registros. Divide la operación.");
   if(x is not Sede and not Dependencia)foreach(var fk in Meta(x.GetType()).GetReferencingForeignKeys().Where(f=>Eliminables.Concat(Dependientes).Any(t=>t.Entidad==f.DeclaringEntityType.ClrType)))
   {
    var condiciones=fk.Properties.Select((p,i)=>new{p.Name,Valor=fk.PrincipalKey.Properties[i].PropertyInfo!.GetValue(x)}).ToDictionary(p=>p.Name,p=>p.Valor);
    var suelto=Desvinculables.Any(d=>d.Tipo==fk.DeclaringEntityType.ClrType&&d.Campo==fk.Properties[0].Name);
    foreach(var hijo in await Consultar(fk.DeclaringEntityType.ClrType,condiciones)){if(suelto)sueltos.Add((hijo,fk.Properties[0].Name));else await Visitar(hijo);}
   }
   registros.Add(x);
  }
  await Visitar(raiz);var empleados=registros.OfType<ThEmpleado>().Select(e=>e.Id).ToList();var equipos=await db.AfEquipos.Include(e=>e.Ubicacion).ThenInclude(u=>u.Dependencia).ThenInclude(d=>d.Sede).Where(e=>e.ResponsableId!=null&&empleados.Contains(e.ResponsableId.Value)).ToListAsync();
  List<object> relaciones=[];Dictionary<string,int> efectos=[];string? reemplazo=null;
  sueltos.RemoveAll(s=>registros.Contains(s.Registro));foreach(var g in sueltos.GroupBy(s=>(s.Registro.GetType(),s.Campo)))efectos[Desvinculables.Single(d=>d.Tipo==g.Key.Item1&&d.Campo==g.Key.Campo).Efecto]=g.Count();
  if(equipos.Count>0)efectos["Activos conservados; se retirará la asignación al colaborador"]=equipos.Count;
  if(raiz is Sede sede)
  {
   var dependencias=await db.Dependencias.Where(d=>d.SedeId==sede.Id).ToListAsync();var accesos=await db.UsuarioSedes.Where(u=>u.SedeId==sede.Id).ToListAsync();relaciones.AddRange(dependencias);relaciones.AddRange(accesos);
   if(dependencias.Count>0){efectos["Dependencias que se trasladarán a la sede de reemplazo"]=dependencias.Count;reemplazo="Sede";}
   if(accesos.Count>0)efectos["Accesos a la sede que se retirarán (usuarios conservados)"]=accesos.Count;
  }
  if(raiz is Dependencia dependencia)
  {
   var personas=await db.ThEmpleados.Where(e=>e.DependenciaId==dependencia.Id).ToListAsync();var ubicaciones=await db.AfUbicaciones.Where(u=>u.DependenciaId==dependencia.Id).ToListAsync();var requisitos=await db.Set<ThRequisitoPersonal>().Where(r=>r.DependenciaId==dependencia.Id).ToListAsync();relaciones.AddRange(personas);relaciones.AddRange(ubicaciones);relaciones.AddRange(requisitos);
   if(requisitos.Count>0){reemplazo="Dependencia";efectos["Requisitos de personal que se reasignarán (se conservan)"]=requisitos.Count;}
   if(personas.Count>0||ubicaciones.Count>0){reemplazo="Dependencia";efectos["Colaboradores que se reasignarán (se conservan)"]=personas.Count;efectos["Ubicaciones de Activo Fijo que se reasignarán (se conservan)"]=ubicaciones.Count;}
  }
  var instantanea=registros.Cast<object>().Concat(equipos).Concat(relaciones).Concat(sueltos.Select(s=>s.Registro)).Select(x=>x.GetType().Name+":"+Huella(x)).Order();var huella=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("|",instantanea))));return new(registros,equipos,relaciones,efectos,reemplazo,huella,sueltos);
 }
 public async Task Eliminar(string tipo,string id,string huella,string confirmacion,int? reemplazoId)
 {
  try{await EliminarPlan(tipo,id,huella,confirmacion,reemplazoId);}
  catch(DbUpdateException ex)when(ex is not DbUpdateConcurrencyException&&ex.GetBaseException() is SqlException{Number:547 or >=50000} sql)
  {
   logger.LogWarning(ex,"Eliminación rechazada por registros relacionados.");
   throw new ReglaThException(sql.Number==547?"No se eliminó: el registro todavía se usa en otro módulo (por ejemplo, contratos o periodos de Nómina). Elimina o cambia primero esa información.":"No se eliminó: "+sql.Errors[0].Message);
  }
 }
 private async Task EliminarPlan(string tipo,string id,string huella,string confirmacion,int? reemplazoId)
 {
  if(confirmacion!="ELIMINAR")throw new ReglaThException("Escribe ELIMINAR para confirmar.");await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
  var raiz=await Buscar(tipo,id);var plan=await Plan(raiz);if(plan.Huella!=huella)throw new ReglaThException("El registro o sus relaciones cambiaron. Revisa nuevamente la eliminación.");
  if(raiz is ThPrestamo or ThAbonoPrestamo&&plan.Registros.OfType<ThAbonoPrestamo>().Any(a=>a.DeNomina&&!a.Anulado))throw new ReglaThException("Tiene abonos descontados en Nómina. Reversa allá la liquidación antes de eliminarlo.");
  var prestamo=raiz as ThPrestamo??(raiz is ThAbonoPrestamo ab?await db.ThPrestamos.AsNoTracking().SingleAsync(p=>p.Id==ab.PrestamoId):null);
  if(plan.Reemplazo!=null)
  {
   if(reemplazoId==null||reemplazoId.ToString()==id)throw new ReglaThException("Selecciona un reemplazo para conservar los registros relacionados.");
   if(raiz is Sede){if(!await db.Sedes.AnyAsync(s=>s.Id==reemplazoId&&s.Activa))throw new ReglaThException("Selecciona una sede activa.");foreach(var d in plan.Relaciones.OfType<Dependencia>())d.SedeId=reemplazoId.Value;}
   else{if(!await db.Dependencias.AnyAsync(d=>d.Id==reemplazoId&&d.Activa&&d.Sede.Activa))throw new ReglaThException("Selecciona una dependencia activa.");foreach(var e in plan.Relaciones.OfType<ThEmpleado>())e.DependenciaId=reemplazoId;foreach(var u in plan.Relaciones.OfType<AfUbicacion>())u.DependenciaId=reemplazoId.Value;foreach(var r in plan.Relaciones.OfType<ThRequisitoPersonal>())r.DependenciaId=reemplazoId;}
  }
  foreach(var (registro,campo) in plan.Sueltos)registro.GetType().GetProperty(campo)!.SetValue(registro,null);
  foreach(var acceso in plan.Relaciones.OfType<UsuarioSede>())db.UsuarioSedes.Remove(acceso);
  foreach(var e in plan.Equipos)
  {
   var custodio=plan.Registros.OfType<ThEmpleado>().Single(p=>p.Id==e.ResponsableId).NombreCompleto;
   var antes=JsonSerializer.Serialize(new{e.Codigo,e.Nombre,e.ResponsableId,Estado=e.Estado.ToString(),Responsable=custodio,Ubicacion=e.Ubicacion.Descripcion});e.ResponsableId=null;e.Responsable=null;if(e.Estado==EstadoEquipo.Asignado)e.Estado=EstadoEquipo.FueraServicio;e.Actualizado=RelojTh.Ahora;
   db.AfMovimientos.Add(new(){EquipoId=e.Id,Tipo=TipoMovimientoAf.Actualizacion,Motivo="Desvinculación de custodio por eliminación administrativa del colaborador.",Antes=antes,Despues=JsonSerializer.Serialize(new{e.Codigo,e.Nombre,e.ResponsableId,Estado=e.Estado.ToString(),Responsable="Sin responsable",Ubicacion=e.Ubicacion.Descripcion}),UsuarioId=nav.UsuarioId,Fecha=RelojTh.Ahora});
  }
  // Retirar un contrato renueva la versión de la persona en el maestro compartido. Las personas se eliminan al final,
  // con la versión releída dentro de esta misma transacción; la huella ya confirmó que nadie más las modificó.
  foreach(var x in plan.Registros.Where(x=>x is not ThEmpleado)){AuditarAuxiliares(x,"Deleted");db.Remove(x);}await db.SaveChangesAsync();
  var personasRetiradas=plan.Registros.OfType<ThEmpleado>().ToList();
  foreach(var e in personasRetiradas){await db.Entry(e).ReloadAsync();AuditarAuxiliares(e,"Deleted");db.Remove(e);}
  if(personasRetiradas.Count>0)await db.SaveChangesAsync();
  if(prestamo!=null)await PrestamosNomina.Sincronizar(db,prestamo.EmpleadoId,nav.UsuarioId);
  await tx.CommitAsync();foreach(var documento in plan.Registros.OfType<ThDocumento>())RetirarArchivo(documento);
  foreach(var evidencia in plan.Registros.OfType<ThEvidenciaIntegral>())RetirarArchivo(new(){ClaveArchivo=evidencia.ClaveArchivo});
  foreach(var clave in plan.Registros.OfType<ThComunicacion>().Select(c=>c.ClaveArchivo).OfType<string>())RetirarArchivo(new(){ClaveArchivo=clave});
 }
}
