using System.Net;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Services.ActivoFijo;

public partial class EscenarioAf
{
 public async Task RolesSistemas()
 {
  var script=await File.ReadAllTextAsync(Path.Combine(Root,"Database","SubdividirRolesSistemas.sql"));
  await Db.Database.ExecuteSqlRawAsync(script);
  var permisosAntes=await Db.Permisos.CountAsync();
  await Db.Database.ExecuteSqlRawAsync(script);
  Check(permisosAntes==await Db.Permisos.CountAsync(),"Instalación de perfiles idempotente");
  await Preparar();await Equipos();
  var coordinador=await Db.Roles.SingleAsync(r=>r.nombre=="Coordinador de Sistemas");
  var auxiliar=await Db.Roles.SingleAsync(r=>r.nombre=="Auxiliar de Sistemas");
  var cuentaA=await Db.Usuarios.SingleAsync(u=>u.idCliente==Usr);cuentaA.idRol=coordinador.idRol;
  var cuentaB=await Db.Usuarios.SingleAsync(u=>u.idCliente==UsrB);cuentaB.idRol=auxiliar.idRol;
  var tipo=await Db.TiposIdentificacion.FirstAsync(t=>t.estado);
  var empleado=new ThEmpleado{UsuarioId=UsrB,TipoIdentificacionId=tipo.idTipoIdentificacion,NumeroIdentificacion=Prefix+"B",Nombres=Prefix,Apellidos="Auxiliar",FechaIngreso=ActivoFijoService.Hoy,FechaRegistro=ActivoFijoService.Ahora,Activo=true};
  Db.ThEmpleados.Add(empleado);await Db.SaveChangesAsync();
  try
  {
   // Vuelve a autenticar para probar también la sesión con cada nuevo perfil.
   await Redirect(await Post("/Cuenta/Login",new(){["usuario"]=Usuario,["pass"]="123"},A,"/Cuenta/Login"),"Sesión coordinador");
   await Redirect(await Post("/Cuenta/Login",new(){["usuario"]=Usuario+"B",["pass"]="123"},B,"/Cuenta/Login"),"Sesión auxiliar");
   foreach(var ruta in new[]{"Equipos","Mantenimientos","Mantenimientos/Registrar","Mantenimientos/Agenda","Incidencias"})
    Check((await B.GetAsync("/ActivoFijo/"+ruta)).IsSuccessStatusCode,"Auxiliar accede a función técnica: "+ruta);
   foreach(var ruta in new[]{"Licencias","Licencias/Registrar","GestionInformacion","BackupsNas","Catalogos","Reportes","Administracion"})
   {
    var respuesta=await B.GetAsync("/ActivoFijo/"+ruta);
    Check(respuesta.StatusCode==HttpStatusCode.Forbidden||respuesta.StatusCode==HttpStatusCode.Redirect&&respuesta.Headers.Location!.ToString().Contains("AccesoDenegado"),"Auxiliar bloqueado por URL: "+ruta);
   }
   var panel=WebUtility.HtmlDecode(await B.GetStringAsync("/ActivoFijo/Sistemas"));
   Check(!panel.Contains("href=\"/ActivoFijo/Licencias")&&!panel.Contains("href=\"/ActivoFijo/GestionInformacion")&&!panel.Contains("href=\"/ActivoFijo/BackupsNas"),"Menú auxiliar oculta opciones del coordinador");
   Check((await A.GetAsync("/ActivoFijo/Licencias")).IsSuccessStatusCode&&(await A.GetAsync("/ActivoFijo/GestionInformacion")).IsSuccessStatusCode,"Coordinador accede a software y gestión");
   await Redirect(await Post("/ActivoFijo/Mantenimientos/Registrar",new(){["EquipoId"]=E2.ToString(),["Tipo"]="Preventivo",["Programada"]=ActivoFijoService.Hoy.ToString("yyyy-MM-dd"),["Descripcion"]=Prefix+" Propia auxiliar",["modalidad"]="Interno",["tecnicoColaboradorId"]=empleado.Id.ToString()},B),"Auxiliar programa su propio mantenimiento");
   Check(await Db.AfMantenimientos.AnyAsync(o=>o.Descripcion==Prefix+" Propia auxiliar"&&o.UsuarioTecnicoId==UsrB&&o.RegistradoPorId==UsrB),"Programación del auxiliar conserva su cuenta responsable");
   var plan=new AfPlanMantenimiento{EquipoId=E2,Nombre=Prefix+" Preventivo auxiliar",FrecuenciaMeses=6,ProximaFecha=ActivoFijoService.Hoy,Actividades="Verificar funcionamiento"};
   Db.AfPlanes.Add(plan);await Db.SaveChangesAsync();
   await Redirect(await Post("/ActivoFijo/Mantenimientos/Generar",new(){["equipoId"]=E2.ToString(),["tecnico"]="Otro responsable escrito"},B),"Auxiliar genera preventivos");
   Check(await Db.AfMantenimientos.AsNoTracking().AnyAsync(o=>o.PlanId==plan.Id&&o.UsuarioTecnicoId==UsrB&&o.Tecnico==empleado.NombreCompleto),"Preventivos del auxiliar quedan vinculados a su cuenta sin aceptar responsable ajeno por texto");
   var filas=Enumerable.Range(1,17).Select(n=>new AfMantenimiento{EquipoId=E2,Tipo=TipoMantenimientoAf.Preventivo,Programada=ActivoFijoService.Hoy.AddDays(-n),Descripcion=Prefix+" Paginación "+n,Tecnico=empleado.NombreCompleto,UsuarioTecnicoId=UsrB,RegistradoPorId=Usr,Estado=EstadoMantenimientoAf.Programado}).ToList();
   Db.AfMantenimientos.AddRange(filas);await Db.SaveChangesAsync();
   var primera=await Get($"/ActivoFijo/Mantenimientos?equipoId={E2}&misOrdenes=false&seguimiento=vencidas&tecnicoId={UsrB}");
   var segunda=await Get($"/ActivoFijo/Mantenimientos?equipoId={E2}&misOrdenes=false&seguimiento=vencidas&tecnicoId={UsrB}&pagina=2");
   Check(primera.Contains("17 órdenes")&&primera.Contains("Siguiente")&&primera.Contains("tecnicoId="+UsrB)&&primera.Contains("seguimiento=vencidas"),"Paginación conserva filtros y cuenta todas las órdenes");
   Check(!primera.Contains("MT-"+filas.First().Id.ToString("D6"))&&segunda.Contains("MT-"+filas.First().Id.ToString("D6")),"Lo más atrasado va primero y la segunda página recupera el resto");
   // Quien coordina también puede ser responsable de una orden.
   var jefe=new ThEmpleado{UsuarioId=Usr,TipoIdentificacionId=tipo.idTipoIdentificacion,NumeroIdentificacion=Prefix+"A",Nombres=Prefix,Apellidos="Coordinación",FechaIngreso=ActivoFijoService.Hoy,FechaRegistro=ActivoFijoService.Ahora,Activo=true};Db.ThEmpleados.Add(jefe);await Db.SaveChangesAsync();
   try
   {
    Check((await Get("/ActivoFijo/Mantenimientos/Registrar")).Contains(jefe.NombreCompleto)&&(await Get("/ActivoFijo/Mantenimientos/Masiva")).Contains("r-u"+Usr),"El coordinador aparece entre los responsables");
    Check(!WebUtility.HtmlDecode(await B.GetStringAsync("/ActivoFijo/Mantenimientos/Masiva")).Contains("r-u"+Usr+"\""),"El auxiliar no puede asignar órdenes al coordinador");
    await Redirect(await Post("/ActivoFijo/Mantenimientos/Registrar",new(){["EquipoId"]=E1.ToString(),["Tipo"]="Correctivo",["Programada"]=ActivoFijoService.Hoy.ToString("yyyy-MM-dd"),["Descripcion"]=Prefix+" Coordinador",["modalidad"]="Interno",["tecnicoColaboradorId"]=jefe.Id.ToString()}),"Coordinador se asigna una orden");
    async Task<AfMantenimiento> Suya()=>await Db.AfMantenimientos.AsNoTracking().SingleAsync(o=>o.Descripcion==Prefix+" Coordinador");var suya=await Suya();
    Check(suya.UsuarioTecnicoId==Usr&&suya.Tecnico==jefe.NombreCompleto,"La orden queda a cargo de su cuenta");
    await Post("/ActivoFijo/Mantenimientos/Delegar",new(){["id"]=suya.Id.ToString(),["version"]=V(suya.Version),["tecnicoColaboradorId"]=empleado.Id.ToString(),["motivo"]="Pasa al auxiliar"});suya=await Suya();
    await Post("/ActivoFijo/Mantenimientos/Delegar",new(){["id"]=suya.Id.ToString(),["version"]=V(suya.Version),["tecnicoColaboradorId"]=jefe.Id.ToString(),["motivo"]="La retoma coordinación"});suya=await Suya();Check(suya.UsuarioTecnicoId==Usr,"Una orden del auxiliar puede pasar al coordinador");
    await Post("/ActivoFijo/Mantenimientos/Iniciar",new(){["id"]=suya.Id.ToString(),["version"]=V(suya.Version)});suya=await Suya();Check(suya.Estado==EstadoMantenimientoAf.EnCurso&&suya.RecepcionTecnico!=null,"El coordinador recibe e inicia su orden");
    await Post("/ActivoFijo/Mantenimientos/NoRealizado",new(){["id"]=suya.Id.ToString(),["version"]=V(suya.Version),["motivo"]="Fin de la prueba"});Check((await Suya()).Estado==EstadoMantenimientoAf.Cancelado,"El coordinador registra el resultado de su orden");
   }
   finally{await Db.ThEmpleados.Where(e=>e.Id==jefe.Id).ExecuteDeleteAsync();}
   await Redirect(await Post("/ActivoFijo/Mantenimientos/Registrar",new(){["EquipoId"]=E1.ToString(),["Tipo"]="Preventivo",["Programada"]=ActivoFijoService.Hoy.ToString("yyyy-MM-dd"),["Descripcion"]=Prefix+" Delegación",["modalidad"]="Externo",["ProveedorId"]=(await Db.AfProveedores.FirstAsync(p=>p.Activo)).Id.ToString()}),"Coordinador programa tarea");
   var orden=await Db.AfMantenimientos.AsNoTracking().SingleAsync(o=>o.Descripcion==Prefix+" Delegación");
   var datos=new Dictionary<string,string>{["id"]=orden.Id.ToString(),["version"]=V(orden.Version),["tecnicoColaboradorId"]=empleado.Id.ToString(),["motivo"]="Revisar y mantener equipo"};
   var listaPropia=WebUtility.HtmlDecode(await B.GetStringAsync("/ActivoFijo/Mantenimientos"));
   Check(listaPropia.Contains("Mi seguimiento técnico")&&listaPropia.Contains("Mis órdenes asignadas"),"Auxiliar dispone de seguimiento personal por defecto");
   var supervision=await Get("/ActivoFijo/Mantenimientos?equipoId="+E2+"&misOrdenes=false");
   Check(supervision.Contains("Carga de trabajo por responsable")&&supervision.Contains("responsableFiltro")&&supervision.Contains(empleado.NombreCompleto),"Coordinador consulta carga y filtros por auxiliar");
   var ajena=WebUtility.HtmlDecode(await B.GetStringAsync("/ActivoFijo/Mantenimientos/Detalle/"+orden.Id));
   Check(!ajena.Contains("asp-action=\"Reprogramar\"")&&!ajena.Contains("action=\"/ActivoFijo/Mantenimientos/Reprogramar\"")&&!ajena.Contains("Iniciar intervención"),"Auxiliar no ve acciones sobre una orden externa ajena");
   await Redirect(await Post("/ActivoFijo/Mantenimientos/Reprogramar",new(){["id"]=orden.Id.ToString(),["version"]=V(orden.Version),["fecha"]=ActivoFijoService.Hoy.AddDays(3).ToString("yyyy-MM-dd"),["motivo"]="Intento sobre orden ajena"},B),"Intento de reprogramación ajena responde de forma controlada");
   Check(await Db.AfMantenimientos.AsNoTracking().AnyAsync(o=>o.Id==orden.Id&&o.Programada==ActivoFijoService.Hoy),"Servidor impide reprogramar orden ajena");
   await Redirect(await Post("/ActivoFijo/Mantenimientos/Iniciar",new(){["id"]=orden.Id.ToString(),["version"]=V(orden.Version)},B),"Intento de ejecución ajena responde de forma controlada");
   Check(await Db.AfMantenimientos.AsNoTracking().AnyAsync(o=>o.Id==orden.Id&&o.Estado==EstadoMantenimientoAf.Programado),"Servidor impide ejecutar orden externa ajena");
   var denegada=await Post("/ActivoFijo/Mantenimientos/Delegar",datos,B);
   Check(denegada.StatusCode==HttpStatusCode.Forbidden||denegada.StatusCode==HttpStatusCode.Redirect&&denegada.Headers.Location!.ToString().Contains("AccesoDenegado"),"Auxiliar no puede delegar por POST directo");
   Check((await Get("/ActivoFijo/Mantenimientos/Detalle/"+orden.Id)).Contains("Asignar o cambiar responsable"),"Coordinador ve formulario de delegación");
   await Redirect(await Post("/ActivoFijo/Mantenimientos/Delegar",datos),"Coordinador delega al auxiliar");
   Db.ChangeTracker.Clear();orden=await Db.AfMantenimientos.AsNoTracking().SingleAsync(o=>o.Id==orden.Id);
   Check(orden.UsuarioTecnicoId==UsrB&&orden.ProveedorId==null&&orden.RecepcionTecnico==null,"Delegación vincula cuenta y reinicia recepción");
   Check(await Db.AfMovimientos.AnyAsync(m=>m.OrdenId==orden.Id&&m.UsuarioId==Usr&&m.Motivo.Contains("Revisar y mantener equipo")),"Delegación conserva actor e instrucciones");
   var detalle=WebUtility.HtmlDecode(await B.GetStringAsync("/ActivoFijo/Mantenimientos/Detalle/"+orden.Id));
   Check(!detalle.Contains("Asignar o cambiar responsable"),"Auxiliar no ve formulario de delegación");
   await Redirect(await Post("/ActivoFijo/Mantenimientos/RecibirOrden",new(){["id"]=orden.Id.ToString(),["version"]=V(orden.Version)},B),"Auxiliar recibe tarea asignada");
   Db.ChangeTracker.Clear();orden=await Db.AfMantenimientos.AsNoTracking().SingleAsync(o=>o.Id==orden.Id);
   Check(orden.RecepcionTecnico!=null,"Recepción persistida por el auxiliar");
   var recepcion=orden.RecepcionTecnico;var movimientos=await Db.AfMovimientos.CountAsync(m=>m.OrdenId==orden.Id);
   datos["version"]=V(orden.Version);
   await Redirect(await Post("/ActivoFijo/Mantenimientos/Delegar",datos),"Asignación repetida se procesa sin duplicar");
   Db.ChangeTracker.Clear();orden=await Db.AfMantenimientos.AsNoTracking().SingleAsync(o=>o.Id==orden.Id);
   Check(orden.RecepcionTecnico==recepcion&&await Db.AfMovimientos.CountAsync(m=>m.OrdenId==orden.Id)==movimientos,"Asignación repetida conserva recepción e historial");
   var asignacion=await Db.AfMovimientos.Where(m=>m.OrdenId==orden.Id&&m.Motivo.StartsWith("Delegación de MT-")).MaxAsync(m=>m.Id);
   var clave=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes($"mantenimiento:{orden.Id}:{orden.Programada:yyyyMMdd}:asignacion:{asignacion}")));
   await Redirect(await Post("/Notificaciones/MarcarLeida",new(){["clave"]=clave,["returnUrl"]="/ActivoFijo/Mantenimientos"},B),"Auxiliar marca delegación como leída");
   // Simula el paso intermedio a proveedor para comprobar una nueva asignación al mismo auxiliar.
   await Db.AfMantenimientos.Where(o=>o.Id==orden.Id).ExecuteUpdateAsync(s=>s.SetProperty(o=>o.UsuarioTecnicoId,(int?)null).SetProperty(o=>o.RecepcionTecnico,(DateTimeOffset?)null).SetProperty(o=>o.Tecnico,"Proveedor externo"));
   Db.ChangeTracker.Clear();orden=await Db.AfMantenimientos.AsNoTracking().SingleAsync(o=>o.Id==orden.Id);datos["version"]=V(orden.Version);
   await Redirect(await Post("/ActivoFijo/Mantenimientos/Delegar",datos),"Coordinador devuelve la orden al auxiliar");
   var nuevaAsignacion=await Db.AfMovimientos.Where(m=>m.OrdenId==orden.Id&&m.Motivo.StartsWith("Delegación de MT-")).MaxAsync(m=>m.Id);
   var nuevaClave=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes($"mantenimiento:{orden.Id}:{orden.Programada:yyyyMMdd}:asignacion:{nuevaAsignacion}")));
   Check(nuevaClave!=clave,"Reasignación en la misma fecha genera un aviso diferente");
   await Redirect(await Post("/Notificaciones/MarcarLeida",new(){["clave"]=nuevaClave,["returnUrl"]="/ActivoFijo/Mantenimientos"},B),"Nuevo aviso disponible aunque el anterior estuviera leído");
   Db.ChangeTracker.Clear();orden=await Db.AfMantenimientos.AsNoTracking().SingleAsync(o=>o.Id==orden.Id);
   Check(detalle.Contains("Últimas instrucciones del coordinador")&&detalle.Contains("Revisar y mantener equipo"),"Auxiliar ve instrucciones destacadas de la tarea");
   await Redirect(await Post("/ActivoFijo/Mantenimientos/Iniciar",new(){["id"]=orden.Id.ToString(),["version"]=V(orden.Version)},B),"Auxiliar inicia mantenimiento delegado");
   Check(await Db.AfMantenimientos.AnyAsync(o=>o.Id==orden.Id&&o.Estado==EstadoMantenimientoAf.EnCurso),"Ejecución técnica iniciada por cuenta asignada");
  }
  finally{Db.ChangeTracker.Clear();await Db.ThEmpleados.Where(e=>e.Id==empleado.Id).ExecuteDeleteAsync();}
 }
}
