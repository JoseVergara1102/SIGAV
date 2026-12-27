using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Sigav.Data;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Models.Navegacion;
namespace Sigav.Services.TalentoHumano;
public partial class AdministracionThService
{
 private record PlanEliminacion(List<object> Registros,List<AfEquipo> Equipos,List<object> Relaciones,Dictionary<string,int> Efectos,string? Reemplazo,string Huella);
 private async Task<PlanEliminacion> Plan(object raiz)
 {
  List<object> registros=[];HashSet<string> vistos=[];
  async Task Visitar(object x)
  {
   if(!vistos.Add(x.GetType().Name+":"+IdTexto(x)))return;if(vistos.Count>20000)throw new ReglaThException("La eliminación afecta más de 20000 registros. Divide la operación.");
   foreach(var fk in Meta(x.GetType()).GetReferencingForeignKeys().Where(f=>InicializadorTalentoIntegral.Tipos.Contains(f.DeclaringEntityType.ClrType)||f.DeclaringEntityType.ClrType==typeof(Sigav.Areas.Tickets.Models.TkGestionLaboral)))
   {
    var condiciones=fk.Properties.Select((p,i)=>new{p.Name,Valor=fk.PrincipalKey.Properties[i].PropertyInfo!.GetValue(x)}).ToDictionary(p=>p.Name,p=>p.Valor);
    if((await Consultar(fk.DeclaringEntityType.ClrType,condiciones,limite:1)).Count>0)throw new ReglaThException("El registro tiene información relacionada de Talento Humano integral o de la ticketera que debe conservarse. Utiliza la desactivación o gestiona la relación desde su proceso autorizado.");
   }
   if(x is not Sede and not Dependencia)foreach(var fk in Meta(x.GetType()).GetReferencingForeignKeys().Where(f=>Tipos.Any(t=>t.Entidad==f.DeclaringEntityType.ClrType)))
   {
    var condiciones=fk.Properties.Select((p,i)=>new{p.Name,Valor=fk.PrincipalKey.Properties[i].PropertyInfo!.GetValue(x)}).ToDictionary(p=>p.Name,p=>p.Valor);
    foreach(var hijo in await Consultar(fk.DeclaringEntityType.ClrType,condiciones))await Visitar(hijo);
   }
   registros.Add(x);
  }
  await Visitar(raiz);var empleados=registros.OfType<ThEmpleado>().Select(e=>e.Id).ToList();var equipos=await db.AfEquipos.Include(e=>e.Ubicacion).ThenInclude(u=>u.Dependencia).ThenInclude(d=>d.Sede).Where(e=>e.ResponsableId!=null&&empleados.Contains(e.ResponsableId.Value)).ToListAsync();
  List<object> relaciones=[];Dictionary<string,int> efectos=[];string? reemplazo=null;
  if(equipos.Count>0)efectos["Activos conservados; se retirará la asignación al colaborador"]=equipos.Count;
  if(raiz is Sede sede)
  {
   var dependencias=await db.Dependencias.Where(d=>d.SedeId==sede.Id).ToListAsync();var accesos=await db.UsuarioSedes.Where(u=>u.SedeId==sede.Id).ToListAsync();relaciones.AddRange(dependencias);relaciones.AddRange(accesos);
   if(dependencias.Count>0){efectos["Dependencias que se trasladarán a la sede de reemplazo"]=dependencias.Count;reemplazo="Sede";}
   if(accesos.Count>0)efectos["Accesos a la sede que se retirarán (usuarios conservados)"]=accesos.Count;
  }
  if(raiz is Dependencia dependencia)
  {
   var personas=await db.ThEmpleados.Where(e=>e.DependenciaId==dependencia.Id).ToListAsync();var ubicaciones=await db.AfUbicaciones.Where(u=>u.DependenciaId==dependencia.Id).ToListAsync();relaciones.AddRange(personas);relaciones.AddRange(ubicaciones);
   if(personas.Count>0||ubicaciones.Count>0){reemplazo="Dependencia";efectos["Colaboradores que se reasignarán (se conservan)"]=personas.Count;efectos["Ubicaciones de Activo Fijo que se reasignarán (se conservan)"]=ubicaciones.Count;}
  }
  var instantanea=registros.Cast<object>().Concat(equipos).Concat(relaciones).Select(x=>x.GetType().Name+":"+Huella(x)).Order();var huella=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("|",instantanea))));return new(registros,equipos,relaciones,efectos,reemplazo,huella);
 }
 public async Task Eliminar(string tipo,string id,string huella,string confirmacion,int? reemplazoId)
 {
  if(confirmacion!="ELIMINAR")throw new ReglaThException("Escribe ELIMINAR para confirmar.");await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
  var raiz=await Buscar(tipo,id);var plan=await Plan(raiz);if(plan.Huella!=huella)throw new ReglaThException("El registro o sus relaciones cambiaron. Revisa nuevamente la eliminación.");
  if(plan.Reemplazo!=null)
  {
   if(reemplazoId==null||reemplazoId.ToString()==id)throw new ReglaThException("Selecciona un reemplazo para conservar los registros relacionados.");
   if(raiz is Sede){if(!await db.Sedes.AnyAsync(s=>s.Id==reemplazoId&&s.Activa))throw new ReglaThException("Selecciona una sede activa.");foreach(var d in plan.Relaciones.OfType<Dependencia>())d.SedeId=reemplazoId.Value;}
   else{if(!await db.Dependencias.AnyAsync(d=>d.Id==reemplazoId&&d.Activa&&d.Sede.Activa))throw new ReglaThException("Selecciona una dependencia activa.");foreach(var e in plan.Relaciones.OfType<ThEmpleado>())e.DependenciaId=reemplazoId;foreach(var u in plan.Relaciones.OfType<AfUbicacion>())u.DependenciaId=reemplazoId.Value;}
  }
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
  await tx.CommitAsync();foreach(var documento in plan.Registros.OfType<ThDocumento>())RetirarArchivo(documento);
 }
}
