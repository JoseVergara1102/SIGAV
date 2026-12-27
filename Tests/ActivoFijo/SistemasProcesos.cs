using Microsoft.EntityFrameworkCore;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Services.ActivoFijo;
using System.Net;
public partial class EscenarioAf
{
 public async Task SistemasProcesos()
 {
  await Preparar();await Equipos();var hoy=ActivoFijoService.Hoy;
  var entidades=Db.Model.GetEntityTypes().Where(e=>e.ClrType.Namespace==typeof(AfEquipo).Namespace).ToList();
  Check(entidades.All(e=>e.GetInsertStoredProcedure()!=null&&e.GetUpdateStoredProcedure()!=null&&e.GetDeleteStoredProcedure()!=null),"Todas las entidades de Activo Fijo tienen contratos SP de escritura");
  await Redirect(await Post("/ActivoFijo/Mantenimientos/Registrar",new(){["EquipoId"]=E1.ToString(),["Tipo"]="Preventivo",["Programada"]=hoy.ToString("yyyy-MM-dd"),["Descripcion"]=Prefix+" SP",["modalidad"]="Externo",["ProveedorId"]=await ProveedorPrueba("Inicial")}),"Programar orden para reasignación");
  var orden=await Db.AfMantenimientos.AsNoTracking().SingleAsync(o=>o.EquipoId==E1);
  Dictionary<string,string> Cambio(string motivo)=>new(){["id"]=orden.Id.ToString(),["version"]=V(orden.Version),["fecha"]=hoy.AddDays(2).ToString("yyyy-MM-dd"),["tecnico"]="Nuevo técnico",["motivo"]=motivo};
  await Post("/ActivoFijo/Mantenimientos/Reprogramar",Cambio(""));
  Check(await Db.AfMantenimientos.AnyAsync(o=>o.Id==orden.Id&&o.Programada==hoy),"SP rechaza reprogramación sin motivo");
  await Post("/ActivoFijo/Mantenimientos/Reprogramar",Cambio("Equipo ocupado por el servicio"));
  var actual=await Db.AfMantenimientos.AsNoTracking().SingleAsync(o=>o.Id==orden.Id);
  Check(actual.Programada==hoy.AddDays(2)&&actual.Tecnico=="Nuevo técnico","Sistemas puede cambiar fecha y responsable");
  Check(await Db.AfMovimientos.AnyAsync(m=>m.OrdenId==orden.Id&&m.UsuarioId==Usr&&m.Antes.Contains("Inicial")&&m.Despues.Contains("Nuevo técnico")),"Hoja de vida conserva asignaciones anterior y nueva con actor");
  var historial=await Db.AfMovimientos.CountAsync(m=>m.OrdenId==orden.Id);
  await Post("/ActivoFijo/Mantenimientos/Reprogramar",Cambio("Segundo cambio con versión vencida"));
  Check(historial>0&&await Db.AfMovimientos.CountAsync(m=>m.OrdenId==orden.Id)==historial&&!await Db.AfMovimientos.AnyAsync(m=>m.OrdenId==orden.Id&&m.Motivo.Contains("versión vencida")),"Versión vencida no escribe historial duplicado");
  var denegado=await Post("/ActivoFijo/Mantenimientos/Eliminar",new(){["id"]=orden.Id.ToString(),["version"]=V(actual.Version),["motivo"]="No autorizado"});
  Check(denegado.StatusCode==HttpStatusCode.Forbidden||denegado.StatusCode==HttpStatusCode.Redirect&&denegado.Headers.Location!.ToString().Contains("AccesoDenegado"),"Sistemas no puede eliminar mantenimientos");
  var detalle=await Get("/ActivoFijo/Mantenimientos/Detalle/"+orden.Id);Check(detalle.Contains("Equipo ocupado")&&detalle.Contains("Nuevo técnico"),"Detalle de orden presenta historial de no ejecución");
  await Post("/ActivoFijo/Mantenimientos/Iniciar",new(){["id"]=orden.Id.ToString(),["version"]=V(actual.Version)});
  actual=await Db.AfMantenimientos.AsNoTracking().SingleAsync(o=>o.Id==orden.Id);
  await Post("/ActivoFijo/Mantenimientos/Reprogramar",new(){["id"]=orden.Id.ToString(),["version"]=V(actual.Version),["fecha"]=hoy.AddDays(3).ToString("yyyy-MM-dd"),["tecnico"]="Segundo técnico",["motivo"]="Falta de acceso al equipo"});
  Check(await Db.AfMantenimientos.AnyAsync(o=>o.Id==orden.Id&&o.Estado==EstadoMantenimientoAf.Programado&&o.Inicio==null)&&await Db.AfEquipos.AnyAsync(e=>e.Id==E1&&e.Estado==EstadoEquipo.FueraServicio),"Posponer intervención iniciada conserva equipo fuera de servicio");
  var administrador=await Db.Roles.SingleAsync(r=>r.nombre=="Administrador");var usuarioB=await Db.Usuarios.SingleAsync(u=>u.idCliente==UsrB);usuarioB.idRol=administrador.idRol;await Db.SaveChangesAsync();Db.ChangeTracker.Clear();
  await Redirect(await Post("/Cuenta/Login",new(){["usuario"]=Usuario+"B",["pass"]="123"},B,"/Cuenta/Login"),"Inicio de sesión administrador de prueba");
  actual=await Db.AfMantenimientos.AsNoTracking().SingleAsync(o=>o.Id==orden.Id);
  var eliminar=await Post("/ActivoFijo/Mantenimientos/Eliminar",new(){["id"]=orden.Id.ToString(),["version"]=V(actual.Version),["motivo"]="Orden duplicada por programación"},B);
  await Redirect(eliminar,"Administrador elimina mantenimiento");
  Check(!await Db.AfMantenimientos.AnyAsync(o=>o.Id==orden.Id)&&await Db.AfMantenimientos.IgnoreQueryFilters().AnyAsync(o=>o.Id==orden.Id&&o.Eliminado),"Eliminación retira orden activa y conserva original");
  Check(await Db.AfMovimientos.AnyAsync(m=>m.OrdenId==orden.Id&&m.UsuarioId==UsrB&&m.Motivo.Contains("Eliminación")),"Eliminación conserva autor y motivo en hoja de vida");
  var cerrada=new AfMantenimiento{EquipoId=E2,Descripcion=Prefix+" Cierre conservado",Tipo=TipoMantenimientoAf.Correctivo,Programada=hoy,Inicio=hoy,Cierre=hoy,Estado=EstadoMantenimientoAf.Finalizado,Tecnico="Técnico de cierre",Trabajo="Intervención completa",Costo=120,RegistradoPorId=Usr};
  Db.AfMantenimientos.Add(cerrada);await Db.SaveChangesAsync();
  await Redirect(await Post("/ActivoFijo/Mantenimientos/Eliminar",new(){["id"]=cerrada.Id.ToString(),["version"]=V(cerrada.Version),["motivo"]="Corrección administrativa"},B),"Administrador retira una orden finalizada");
  Check(await Db.AfMantenimientos.IgnoreQueryFilters().AnyAsync(o=>o.Id==cerrada.Id&&o.Eliminado&&o.Estado==EstadoMantenimientoAf.Finalizado&&o.Cierre==hoy&&o.Costo==120&&o.Trabajo=="Intervención completa"),"Eliminar una orden finalizada conserva cierre, trabajo y costo originales");
  await Redirect(await Post("/ActivoFijo/BackupsNas/GuardarOrigen",new(){["Nombre"]=Prefix+" Servidor",["Activo"]="true"}),"Configurar origen para control de respaldo");
  var fuente=await Db.AfOrigenesBackup.AsNoTracking().SingleAsync(o=>o.Nombre==Prefix+" Servidor");
  var copia=new Dictionary<string,string>{["OrigenId"]=fuente.Id.ToString(),["Nas"]="NAS central",["Ruta"]="/copias/"+Prefix+".bak",["FechaCopia"]=hoy.ToString("yyyy-MM-dd"),["Tipo"]="Completa",["TamanoGb"]="12",["Realizada"]="true",["ExisteCopia"]="true",["EnNas"]="true"};
  await Redirect(await Post("/ActivoFijo/BackupsNas/Registrar",copia),"Registrar copia NAS con rol Sistemas");
  var backup=await Db.AfBackupsNas.AsNoTracking().SingleAsync(b=>b.Origen==Prefix+" Servidor");
  Check(backup.FechaCopia==hoy&&backup.UsuarioId==Usr&&backup.Disponible,"Copia conserva fecha, ubicación, responsable y disponibilidad");
  Check((await Get("/ActivoFijo/BackupsNas/Detalle/"+backup.Id)).Contains(Prefix+".bak"),"Consulta NAS encuentra ruta y origen");
  Check(!(await Get("/ActivoFijo/BackupsNas?historial=true&q="+Prefix+"&desde="+hoy.AddDays(1).ToString("yyyy-MM-dd"))).Contains(Prefix+" Servidor"+"</strong>"),"Consulta NAS filtra por fecha de copia");
  copia["Id"]=backup.Id.ToString();copia["versionEntrada"]=V(backup.Version);copia["ExisteCopia"]="false";copia["EnNas"]="false";copia["EliminadaNas"]="true";copia["Observaciones"]="Retirada según retención";
  await Redirect(await Post("/ActivoFijo/BackupsNas/Editar",copia),"Editar disponibilidad de copia NAS");
  await Post("/ActivoFijo/BackupsNas/Editar",copia);
  Check(await Db.Auditoria.CountAsync(a=>a.Entidad=="AfBackupNas"&&a.Registro==backup.Id.ToString())==2,"NAS audita alta y edición; versión vencida no duplica cambios");
  copia.Remove("Id");copia.Remove("versionEntrada");copia["Origen"]=Prefix+" Futura";copia["FechaCopia"]=hoy.AddDays(1).ToString("yyyy-MM-dd");
  await Post("/ActivoFijo/BackupsNas/Registrar",copia);
  Check(!await Db.AfBackupsNas.AnyAsync(b=>b.OrigenId==fuente.Id&&b.FechaCopia>hoy),"SP rechaza registrar copias futuras");
  Db.AfCategorias.AddRange(Enumerable.Range(0,35).Select(i=>new AfCategoria{Nombre=Prefix+" Catálogo "+i.ToString("D2")}));await Db.SaveChangesAsync();Db.ChangeTracker.Clear();
  var catalogo=await Get("/ActivoFijo/Catalogos?q="+Uri.EscapeDataString(Prefix+" Catálogo")+"&tamano=10");
  Check(catalogo.Contains("Catálogo 00")&&!catalogo.Contains("Catálogo 15")&&catalogo.Contains("Página 1 de 3"),"Catálogo pagina en servidor y solo carga quince registros");
  var segunda=await Get("/ActivoFijo/Catalogos?q="+Uri.EscapeDataString(Prefix+" Catálogo")+"&tamano=10&pagina=2");
  Check(segunda.Contains("Catálogo 15")&&!segunda.Contains("Catálogo 00"),"Segunda página mantiene búsqueda y división del catálogo");
  var proveedores=await Get("/ActivoFijo/Catalogos?seccion=proveedores");
  Check(proveedores.Contains("Agregar proveedor")&&!proveedores.Contains("Agregar categoría")&&!proveedores.Contains("Agregar ubicación"),"Catálogo presenta un solo grupo a la vez");
  var ubicaciones=await Get("/ActivoFijo/Catalogos?seccion=ubicaciones&q="+Prefix);
  Check(ubicaciones.Contains(Prefix+"U1")&&ubicaciones.Contains("Agregar ubicación")&&!ubicaciones.Contains("Agregar proveedor"),"Ubicaciones conserva dependencia y formulario propio");
 }
}
