using System.Net;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Services.ActivoFijo;
public partial class EscenarioAf
{
 public async Task Agilidad()
 {
  await Preparar();
  await Redirect(await Post("/ActivoFijo/Equipos/Registrar",Equipo(Prefix+" Agilidad","AG"+Tag)),"Equipo temporal para flujo integrado");
  E1=await Db.AfEquipos.Where(e=>e.Nombre==Prefix+" Agilidad").Select(e=>e.Id).SingleAsync();
  var tipo=await Db.Usuarios.Where(u=>u.idCliente==Usr).Select(u=>u.idTipoIdentificacion).SingleAsync();
  var empleado=new ThEmpleado{UsuarioId=Usr,TipoIdentificacionId=tipo,NumeroIdentificacion=Prefix+"A",Nombres=Prefix,Apellidos="Técnico",FechaIngreso=ActivoFijoService.Hoy,FechaRegistro=ActivoFijoService.Ahora,Activo=true};Db.ThEmpleados.Add(empleado);await Db.SaveChangesAsync();
  var datos=new Dictionary<string,string>{["EquipoId"]=E1.ToString(),["Tipo"]="Correctivo",["Programada"]=ActivoFijoService.Hoy.ToString("yyyy-MM-dd"),["Descripcion"]=Prefix+" corrección",["modalidad"]="Interno",["tecnicoColaboradorId"]=empleado.Id.ToString()};
  var primera=await Post("/ActivoFijo/Mantenimientos/Registrar",datos);await Redirect(primera,"Programación de orden interna");
  var repetida=await Post("/ActivoFijo/Mantenimientos/Registrar",datos);await Redirect(repetida,"Reenvío reutiliza la misma orden");
  Check(primera.Headers.Location==repetida.Headers.Location&&await Db.AfMantenimientos.CountAsync(o=>o.EquipoId==E1)==1,"Un envío repetido no duplica programación ni actas");
  var orden=await Db.AfMantenimientos.AsNoTracking().SingleAsync(o=>o.EquipoId==E1);Orden=orden.Id;
  var incidencia=new AfIncidencia{EquipoId=E1,OrdenId=Orden,Codigo="AG"+Tag,Reportante="Prueba",Descripcion=Prefix,Estado=EstadoIncidenciaAf.EnAtencion,Fecha=ActivoFijoService.Ahora,UsuarioId=Usr};Db.AfIncidencias.Add(incidencia);await Db.SaveChangesAsync();
  await Redirect(await Post("/ActivoFijo/Mantenimientos/Iniciar",new(){["id"]=Orden.ToString(),["version"]=V(orden.Version)}),"Inicio confirma recepción en el mismo paso");
  orden=await Db.AfMantenimientos.AsNoTracking().SingleAsync(o=>o.Id==Orden);
  Check(orden.RecepcionTecnico.HasValue&&orden.Estado==EstadoMantenimientoAf.EnCurso,"Recepción y ejecución registradas sin repetir acción");
  Check((await Get("/ActivoFijo/Mantenimientos/Detalle/"+Orden)).Contains("id=\"cierreIntegrado\""),"Un formulario reúne comprobaciones y cierre técnico");
  async Task<Dictionary<string,string>> Entrada(bool completa)
  {
   var actual=await Db.AfMantenimientos.AsNoTracking().SingleAsync(o=>o.Id==Orden);var puntos=await Db.AfComprobaciones.AsNoTracking().Where(p=>p.OrdenId==Orden).OrderBy(p=>p.Id).ToListAsync();
   var x=new Dictionary<string,string>{["Id"]=Orden.ToString(),["Version"]=V(actual.Version),["Diagnostico"]="Diagnóstico que debe conservarse",["Trabajo"]="Trabajo realizado una sola vez",["Pruebas"]="Encendido y conectividad verificados",["Costo"]="0",["Operativo"]="true",["Comprobaciones.OrdenId"]=Orden.ToString(),["Comprobaciones.VersionOrden"]=V(actual.Version)};
   for(var n=0;n<puntos.Count;n++){x[$"Comprobaciones.Filas[{n}].Id"]=puntos[n].Id.ToString();x[$"Comprobaciones.Filas[{n}].Version"]=V(puntos[n].Version);x[$"Comprobaciones.Filas[{n}].Resultado"]=completa||n==0?"Cumple":"";x[$"Comprobaciones.Filas[{n}].Observacion"]="Observación conservada";}
   return x;
  }
  await Redirect(await Post("/ActivoFijo/Mantenimientos/GuardarAvance",await Entrada(false)),"Guarda avance y comprobaciones parciales juntos");
  Check(await Db.AfComprobaciones.CountAsync(p=>p.OrdenId==Orden&&p.Resultado==ResultadoComprobacionAf.Cumple)==1,"El borrador conserva resultados parciales");
  var incompleta=await Entrada(false);var error=await Post("/ActivoFijo/Mantenimientos/FinalizarAsignada",incompleta);var html=WebUtility.HtmlDecode(await error.Content.ReadAsStringAsync());
  Check(error.StatusCode==HttpStatusCode.OK&&html.Contains("Diagnóstico que debe conservarse")&&html.Contains("Trabajo realizado una sola vez"),"Un error de cierre conserva el texto para corregir sin repetirlo");
  Check(await Db.AfMantenimientos.AnyAsync(o=>o.Id==Orden&&o.Estado==EstadoMantenimientoAf.EnCurso)&&await Db.AfIncidencias.AnyAsync(i=>i.Id==incidencia.Id&&i.Estado==EstadoIncidenciaAf.EnAtencion),"Un cierre inválido no modifica orden ni incidencia");
  var noConforme=await Entrada(true);noConforme["Comprobaciones.Filas[0].Resultado"]="NoCumple";
  Check((await Post("/ActivoFijo/Mantenimientos/FinalizarAsignada",noConforme)).StatusCode==HttpStatusCode.OK,"No libera un equipo con comprobaciones no conformes");
  Check(await Db.AfComprobaciones.CountAsync(p=>p.OrdenId==Orden&&p.Resultado==ResultadoComprobacionAf.Cumple)==1,"La transacción revierte comprobaciones si falla el cierre");
  await Redirect(await Post("/ActivoFijo/Mantenimientos/FinalizarAsignada",await Entrada(true)),"Finaliza comprobaciones, mantenimiento y resolución de origen en un paso");
  Check(await Db.AfMantenimientos.AnyAsync(o=>o.Id==Orden&&o.Estado==EstadoMantenimientoAf.Finalizado)&&!await Db.AfComprobaciones.AnyAsync(p=>p.OrdenId==Orden&&p.Resultado!=ResultadoComprobacionAf.Cumple),"Cierre guarda todas las comprobaciones");
  Check(await Db.AfIncidencias.AnyAsync(i=>i.Id==incidencia.Id&&i.Estado==EstadoIncidenciaAf.Resuelta&&i.Resuelta!=null&&i.Solucion!.Contains("MT-")),"Incidencia resuelta enlaza el informe técnico sin copiarlo");
  Check(await Db.Set<AfRevisionOrden>().AnyAsync(r=>r.OrdenId==Orden),"La revisión del coordinador se conserva");
  datos["Descripcion"]=Prefix+" segunda intervención";
  await Redirect(await Post("/ActivoFijo/Mantenimientos/Registrar",datos),"Una intervención diferente crea una nueva orden");
  var segunda=await Db.AfMantenimientos.AsNoTracking().SingleAsync(o=>o.EquipoId==E1&&o.Estado==EstadoMantenimientoAf.Programado);Orden=segunda.Id;
  var pendiente=new AfIncidencia{EquipoId=E1,OrdenId=Orden,Codigo="AG2"+Tag,Reportante="Prueba",Descripcion=Prefix,Estado=EstadoIncidenciaAf.EnAtencion,Fecha=ActivoFijoService.Ahora,UsuarioId=Usr};Db.AfIncidencias.Add(pendiente);await Db.SaveChangesAsync();
  await Redirect(await Post("/ActivoFijo/Mantenimientos/Iniciar",new(){["id"]=Orden.ToString(),["version"]=V(segunda.Version)}),"Inicia segunda intervención");
  var fueraServicio=await Entrada(true);fueraServicio["Operativo"]="false";
  await Redirect(await Post("/ActivoFijo/Mantenimientos/FinalizarAsignada",fueraServicio),"Conserva cierre técnico con equipo fuera de servicio");
  Check(await Db.AfIncidencias.AnyAsync(i=>i.Id==pendiente.Id&&i.Estado==EstadoIncidenciaAf.EnAtencion)&&await Db.AfEquipos.AnyAsync(e=>e.Id==E1&&e.Estado==EstadoEquipo.FueraServicio),"No marca resuelta una incidencia si el equipo no quedó operativo");
  Console.WriteLine("RESULTADO: recepción, cierre integrado, borradores, rollback e incidencias sincronizadas aprobados.");
 }
}
