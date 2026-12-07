using Microsoft.EntityFrameworkCore;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Services.ActivoFijo;
public partial class EscenarioAf
{
 public async Task NotificacionesMantenimiento()
 {
  await Preparar();await Equipos();
  var rol=await Db.Roles.SingleAsync(r=>r.nombre=="Sistemas");var usuario=await Db.Usuarios.SingleAsync(u=>u.idCliente==UsrB);usuario.idRol=rol.idRol;await Db.SaveChangesAsync();
  await Redirect(await Post("/Cuenta/Login",new(){["usuario"]=Usuario+"B",["pass"]="123"},B,"/Cuenta/Login"),"Técnico inicia sesión con rol Sistemas");
  var tipo=await Db.TiposIdentificacion.FirstAsync(t=>t.estado);
  var tecnico=new ThEmpleado{UsuarioId=UsrB,TipoIdentificacionId=tipo.idTipoIdentificacion,NumeroIdentificacion="N"+Tag,Nombres=Prefix,Apellidos="Responsable",FechaIngreso=ActivoFijoService.Hoy,FechaRegistro=ActivoFijoService.Ahora};
  Db.ThEmpleados.Add(tecnico);await Db.SaveChangesAsync();
  try{
   async Task<AfMantenimiento> Leer(int id){Db.ChangeTracker.Clear();return await Db.AfMantenimientos.AsNoTracking().SingleAsync(o=>o.Id==id);}
   Dictionary<string,string> Alta(string nombre,int equipo)=>new(){["EquipoId"]=equipo.ToString(),["Tipo"]="Preventivo",["Programada"]=ActivoFijoService.Hoy.ToString("yyyy-MM-dd"),["Descripcion"]=Prefix+nombre,["modalidad"]="Interno",["tecnicoColaboradorId"]=tecnico.Id.ToString()};
   await Redirect(await Post("/ActivoFijo/Mantenimientos/Registrar",Alta(" Asignada",E1)),"Coordinador asigna orden a otra cuenta");
   var orden=await Db.AfMantenimientos.AsNoTracking().SingleAsync(o=>o.Descripcion==Prefix+" Asignada");
   Check(orden.UsuarioTecnicoId==UsrB&&orden.RecepcionTecnico==null,"Orden vinculada a usuario sin recepción automática");
   var bandeja=System.Net.WebUtility.HtmlDecode(await B.GetStringAsync("/ActivoFijo/Equipos"));
   Check(bandeja.Contains("Orden MT-"+orden.Id.ToString("D6"))&&bandeja.Contains("Nueva asignación pendiente de recibir"),"Notificación personal contiene enlace y estado");
   var otra=await Get("/ActivoFijo/Equipos");Check(!otra.Contains("Orden MT-"+orden.Id.ToString("D6")),"Otra cuenta no recibe la notificación ajena");
   Check(!bandeja.Contains("Una plataforma para todos los procesos"),"Notificaciones no muestran el aviso de ejemplo");
   var clave=System.Text.RegularExpressions.Regex.Match(bandeja,"name=\"clave\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
   Check(clave.Length==64,"Notificación presenta identificador de lectura");
   var ajena=await Post("/Notificaciones/MarcarLeida",new(){["clave"]=clave,["returnUrl"]="/ActivoFijo/Equipos"});
   Check(ajena.StatusCode==System.Net.HttpStatusCode.BadRequest,"No permite marcar notificación de otro usuario");
   await Redirect(await Post("/Notificaciones/MarcarLeida",new(){["clave"]=clave,["returnUrl"]="/ActivoFijo/Equipos"},B),"Técnico marca notificación como leída");
   var sinAviso=System.Net.WebUtility.HtmlDecode(await B.GetStringAsync("/ActivoFijo/Equipos"));
   Check(!sinAviso.Contains("Orden MT-"+orden.Id.ToString("D6")),"Lectura persistida retira la notificación del desplegable");
   Check((await Leer(orden.Id)).Estado==EstadoMantenimientoAf.Programado&&(await Leer(orden.Id)).RecepcionTecnico==null,"Leer notificación no inicia ni confirma recepción de la orden");
   await Redirect(await Post("/Notificaciones/MarcarLeida",new(){["clave"]=clave,["returnUrl"]="/ActivoFijo/Equipos"},B),"Marcar leída de nuevo es idempotente");
   B.DefaultRequestHeaders.Add("X-Requested-With","XMLHttpRequest");
   try{var ajax=await Post("/Notificaciones/MarcarLeida",new(){["clave"]=clave,["returnUrl"]="/ActivoFijo/Equipos"},B);var parcial=await ajax.Content.ReadAsStringAsync();Check(ajax.IsSuccessStatusCode&&parcial.Contains("data-pending-total")&&!parcial.Contains("<html"),"Lectura dinámica actualiza solo el desplegable");}finally{B.DefaultRequestHeaders.Remove("X-Requested-With");}
   await B.GetStringAsync("/ActivoFijo/Mantenimientos/Detalle/"+orden.Id);
   Check((await Leer(orden.Id)).Estado==EstadoMantenimientoAf.Programado&&(await Leer(orden.Id)).RecepcionTecnico==null,"Abrir orden no confirma ni inicia");
   await Post("/ActivoFijo/Mantenimientos/Iniciar",new(){["id"]=orden.Id.ToString(),["version"]=V(orden.Version)});
   Check((await Leer(orden.Id)).Estado==EstadoMantenimientoAf.Programado,"Otro usuario con mismo rol no puede iniciar orden asignada");
   await Redirect(await Post("/ActivoFijo/Mantenimientos/RecibirOrden",new(){["id"]=orden.Id.ToString(),["version"]=V((await Leer(orden.Id)).Version)},B),"Técnico confirma recepción");
   Check((await Leer(orden.Id)).RecepcionTecnico!=null,"Recepción persistida");
   await Redirect(await Post("/ActivoFijo/Mantenimientos/Iniciar",new(){["id"]=orden.Id.ToString(),["version"]=V((await Leer(orden.Id)).Version)},B),"Responsable inicia intervención");
   await Redirect(await Post("/ActivoFijo/Mantenimientos/GuardarAvance",new(){["Id"]=orden.Id.ToString(),["Version"]=V((await Leer(orden.Id)).Version),["Diagnostico"]="Disco con falla",["Trabajo"]="Se revisaron conexiones",["Repuestos"]="SSD 256 GB, una unidad",["Costo"]="125"},B),"Guarda avance sin cerrar");
   var avance=await Leer(orden.Id);Check(avance.Trabajo=="Se revisaron conexiones"&&avance.Estado==EstadoMantenimientoAf.EnCurso&&avance.Realizado==null,"Avance conserva trabajo y no marca realización");
   Dictionary<string,string> Cierre()=>new(){["Id"]=orden.Id.ToString(),["Version"]=V(Leer(orden.Id).GetAwaiter().GetResult().Version),["Diagnostico"]="Disco con falla",["Trabajo"]="Cambio de SSD y reinstalación",["Repuestos"]="SSD 256 GB, una unidad, serial nuevo de prueba",["Pruebas"]="Pruebas ejecutadas; requiere revisión adicional",["Costo"]="125",["Operativo"]="false"};
   await Post("/ActivoFijo/Mantenimientos/FinalizarAsignada",Cierre(),B);
   Check((await Leer(orden.Id)).Estado==EstadoMantenimientoAf.EnCurso,"Cierre exige completar comprobaciones");
   async Task<Dictionary<string,string>> Grupo(){
    var datos=new Dictionary<string,string>{["OrdenId"]=orden.Id.ToString(),["VersionOrden"]=V((await Leer(orden.Id)).Version)};
    var filas=await Db.AfComprobaciones.AsNoTracking().Where(p=>p.OrdenId==orden.Id).OrderBy(p=>p.Id).ToListAsync();
    for(var i=0;i<filas.Count;i++){datos[$"Filas[{i}].Id"]=filas[i].Id.ToString();datos[$"Filas[{i}].Version"]=V(filas[i].Version);datos[$"Filas[{i}].Resultado"]="Cumple";datos[$"Filas[{i}].Observacion"]="Verificación conjunta";}
    return datos;
   }
   var individuales=await Grupo();individuales["actividadId"]=individuales["Filas[0].Id"];
   for(var j=1;j<4;j++)individuales[$"Filas[{j}].Resultado"]="";
   await Redirect(await Post("/ActivoFijo/Mantenimientos/GuardarComprobaciones",individuales,B),"Guarda individual sin completar las otras actividades");
   Check(await Db.AfComprobaciones.CountAsync(p=>p.OrdenId==orden.Id&&p.Resultado!=ResultadoComprobacionAf.Pendiente)==1,"Guardado individual modifica una sola actividad");
   var invalido=await Grupo();invalido["Filas[3].Resultado"]="NoCumple";invalido["Filas[3].Observacion"]="";
   await Post("/ActivoFijo/Mantenimientos/GuardarComprobaciones",invalido,B);
   Check(await Db.AfComprobaciones.CountAsync(p=>p.OrdenId==orden.Id&&p.Resultado!=ResultadoComprobacionAf.Pendiente)==1,"Guardado conjunto inválido no produce cambios parciales");
   var conjunto=await Grupo();
   await Post("/ActivoFijo/Mantenimientos/GuardarComprobaciones",conjunto);
   Check(await Db.AfComprobaciones.CountAsync(p=>p.OrdenId==orden.Id&&p.Resultado!=ResultadoComprobacionAf.Pendiente)==1,"Guardado conjunto protege la cuenta responsable");
   await Redirect(await Post("/ActivoFijo/Mantenimientos/GuardarComprobaciones",conjunto,B),"Responsable guarda las cuatro comprobaciones juntas");
   Check(await Db.AfComprobaciones.CountAsync(p=>p.OrdenId==orden.Id&&p.Resultado==ResultadoComprobacionAf.Cumple&&p.Observacion=="Verificación conjunta")==4,"Todas las actividades conservan resultado y observación");
   conjunto["Filas[0].Observacion"]="Intento con versión anterior";
   await Post("/ActivoFijo/Mantenimientos/GuardarComprobaciones",conjunto,B);
   Check(!await Db.AfComprobaciones.AnyAsync(p=>p.OrdenId==orden.Id&&p.Observacion=="Intento con versión anterior"),"Guardado conjunto rechaza versiones antiguas sin sobrescribir");
   await Post("/ActivoFijo/Mantenimientos/Cerrar",Cierre());
   Check((await Leer(orden.Id)).Estado==EstadoMantenimientoAf.EnCurso,"Otro usuario no puede cerrar aunque tenga permiso de aprobar");
   await Redirect(await Post("/ActivoFijo/Mantenimientos/FinalizarAsignada",Cierre(),B),"Responsable confirma mantenimiento realizado");
   var cerrada=await Leer(orden.Id);Check(cerrada.Estado==EstadoMantenimientoAf.Finalizado&&cerrada.Realizado==true&&cerrada.ResultadoPorId==UsrB&&cerrada.Repuestos!.Contains("SSD"),"Cierre conserva resultado, autor, trabajo y repuestos");
   bandeja=System.Net.WebUtility.HtmlDecode(await B.GetStringAsync("/ActivoFijo/Equipos"));Check(!bandeja.Contains("Orden MT-"+orden.Id.ToString("D6")),"Orden finalizada sale de notificaciones pendientes");
   await Redirect(await Post("/ActivoFijo/Mantenimientos/Registrar",Alta(" No realizada",E2)),"Asigna segunda orden");
   var segunda=await Db.AfMantenimientos.AsNoTracking().SingleAsync(o=>o.Descripcion==Prefix+" No realizada");
   await Post("/ActivoFijo/Mantenimientos/NoRealizado",new(){["id"]=segunda.Id.ToString(),["version"]=V(segunda.Version),["motivo"]=""},B);
   Check((await Leer(segunda.Id)).Estado==EstadoMantenimientoAf.Programado,"No realizado exige motivo");
   await Redirect(await Post("/ActivoFijo/Mantenimientos/NoRealizado",new(){["id"]=segunda.Id.ToString(),["version"]=V((await Leer(segunda.Id)).Version),["motivo"]="Equipo no disponible por atención del servicio"},B),"Responsable informa no realizado");
   var noRealizada=await Leer(segunda.Id);Check(noRealizada.Estado==EstadoMantenimientoAf.Cancelado&&noRealizada.Realizado==false&&noRealizada.ResultadoPorId==UsrB&&noRealizada.MotivoNoRealizado!=null,"No realizado conserva decisión sin contar como finalizado");
   var historia=await Db.AfMovimientos.AsNoTracking().AnyAsync(m=>m.EquipoId==E2&&m.Motivo.Contains("no realizada"));Check(historia,"No realizado deja historial del equipo");
  }finally{Db.ChangeTracker.Clear();await Db.ThEmpleados.Where(e=>e.Id==tecnico.Id).ExecuteDeleteAsync();}
 }
}