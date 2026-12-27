using System.Net;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Areas.Tickets.Models;
using Sigav.Models.Navegacion;
using Sigav.Services.ActivoFijo;

public partial class EscenarioAf
{
 public async Task ControlSistemas()
 {
  await Preparar();await Equipos();
  var coordinador=await Db.Roles.SingleAsync(r=>r.nombre=="Coordinador de Sistemas");var auxiliar=await Db.Roles.SingleAsync(r=>r.nombre=="Auxiliar de Sistemas");var temporal=await Db.Roles.SingleAsync(r=>r.nombre==Prefix);
  var permisos=await Db.Permisos.AsNoTracking().Where(p=>p.RolId==coordinador.idRol).ToListAsync();
  Db.Permisos.AddRange(permisos.Select(p=>new PermisoRol{RolId=temporal.idRol,ModuloId=p.ModuloId,Consultar=p.Consultar,Crear=p.Crear,Editar=p.Editar,Eliminar=p.Eliminar,Aprobar=p.Aprobar,Anular=p.Anular,Exportar=p.Exportar,Imprimir=p.Imprimir}));
  var usuarioA=await Db.Usuarios.SingleAsync(u=>u.idCliente==Usr);usuarioA.idRol=temporal.idRol;var usuarioB=await Db.Usuarios.SingleAsync(u=>u.idCliente==UsrB);usuarioB.idRol=auxiliar.idRol;
  var tipo=await Db.TiposIdentificacion.FirstAsync(t=>t.estado);
  var empleado=new ThEmpleado{UsuarioId=UsrB,TipoIdentificacionId=tipo.idTipoIdentificacion,NumeroIdentificacion=Prefix+"B",Nombres=Prefix,Apellidos="Auxiliar",FechaIngreso=ActivoFijoService.Hoy,FechaRegistro=ActivoFijoService.Ahora,Activo=true};Db.ThEmpleados.Add(empleado);await Db.SaveChangesAsync();
  int ticketId=0;
  async Task LoginB()=>await Redirect(await Post("/Cuenta/Login",new(){["usuario"]=Usuario+"B",["pass"]="123"},B,"/Cuenta/Login"),"Sesión de prueba B actualizada");
  async Task<AfMantenimiento> LeerOrden(int id){Db.ChangeTracker.Clear();return await Db.AfMantenimientos.AsNoTracking().SingleAsync(o=>o.Id==id);}
  try{
   await Redirect(await Post("/Cuenta/Login",new(){["usuario"]=Usuario,["pass"]="123"},A,"/Cuenta/Login"),"Sesión coordinador temporal");await LoginB();
   Check((await Get("/ActivoFijo/ControlSistemas")).Contains("Control y seguimiento de Sistemas"),"Panel de control accesible al coordinador");
   Check((await B.GetAsync("/ActivoFijo/ControlSistemas")).IsSuccessStatusCode,"Panel del auxiliar accesible sin gestión de software");
   await Redirect(await Post("/ActivoFijo/Mantenimientos/Registrar",new(){["EquipoId"]=E1.ToString(),["Tipo"]="Preventivo",["Programada"]=ActivoFijoService.Hoy.ToString("yyyy-MM-dd"),["Descripcion"]=Prefix+" Revisión robusta",["modalidad"]="Interno",["tecnicoColaboradorId"]=empleado.Id.ToString()}),"Coordinador programa orden con auxiliar");
   var o=await Db.AfMantenimientos.AsNoTracking().SingleAsync(o=>o.Descripcion==Prefix+" Revisión robusta");
   await Redirect(await Post("/ActivoFijo/Mantenimientos/RecibirOrden",new(){["id"]=o.Id.ToString(),["version"]=V(o.Version)},B),"Auxiliar recibe intervención");o=await LeerOrden(o.Id);
   await Redirect(await Post("/ActivoFijo/Mantenimientos/Iniciar",new(){["id"]=o.Id.ToString(),["version"]=V(o.Version)},B),"Auxiliar inicia intervención");o=await LeerOrden(o.Id);
   var grupo=new Dictionary<string,string>{["OrdenId"]=o.Id.ToString(),["VersionOrden"]=V(o.Version)};var puntos=await Db.AfComprobaciones.AsNoTracking().Where(p=>p.OrdenId==o.Id).OrderBy(p=>p.Id).ToListAsync();
   for(var i=0;i<puntos.Count;i++){grupo[$"Filas[{i}].Id"]=puntos[i].Id.ToString();grupo[$"Filas[{i}].Version"]=V(puntos[i].Version);grupo[$"Filas[{i}].Resultado"]="Cumple";grupo[$"Filas[{i}].Observacion"]="Prueba funcional satisfactoria";}
   await Redirect(await Post("/ActivoFijo/Mantenimientos/GuardarComprobaciones",grupo,B),"Comprobaciones completas");
   Dictionary<string,string> Cierre(AfMantenimiento orden)=>new(){["Id"]=orden.Id.ToString(),["Version"]=V(orden.Version),["Diagnostico"]="Suciedad en ventilación",["Trabajo"]="Limpieza y revisión",["Pruebas"]="Prueba funcional",["Costo"]="120",["Operativo"]="true",["Repuestos"]="No aplica"};
   o=await LeerOrden(o.Id);await Post("/ActivoFijo/Mantenimientos/FinalizarAsignada",Cierre(o),B);Check((await LeerOrden(o.Id)).Estado==EstadoMantenimientoAf.EnCurso,"Auxiliar no entrega sin evidencia posterior o informe");
   var html=await B.GetStringAsync("/ActivoFijo/ControlSistemas/Orden/"+o.Id);
   using(var form=new MultipartFormDataContent()){
    form.Add(new StringContent(Input(html,"__RequestVerificationToken")),"__RequestVerificationToken");form.Add(new StringContent(o.Id.ToString()),"id");form.Add(new StringContent(V((await LeerOrden(o.Id)).Version)),"version");form.Add(new StringContent("Informe"),"fase");form.Add(new ByteArrayContent(Encoding.ASCII.GetBytes("%PDF-1.4\nInforme técnico de prueba\n%%EOF")),"archivo","informe.pdf");
    await Redirect(await B.PostAsync("/ActivoFijo/ControlSistemas/Evidencia",form),"Auxiliar adjunta informe privado a la orden");
   }
   var evidencia=await Db.Set<AfEvidenciaOrden>().Include(e=>e.Adjunto).SingleAsync(e=>e.OrdenId==o.Id);Check(evidencia.Adjunto.EquipoId==E1,"Evidencia vinculada a orden y equipo correctos");
   Check((await B.GetAsync($"/ActivoFijo/ControlSistemas/Archivo?ordenId={o.Id}&id={evidencia.Id}")).IsSuccessStatusCode,"Descarga privada verifica integridad de evidencia");
   o=await LeerOrden(o.Id);await Redirect(await Post("/ActivoFijo/Mantenimientos/FinalizarAsignada",Cierre(o),B),"Auxiliar entrega intervención con evidencia");
   var revision=await Db.Set<AfRevisionOrden>().AsNoTracking().SingleAsync(r=>r.OrdenId==o.Id);Check(revision.Estado=="Pendiente"&&revision.InformeJson.Contains(evidencia.Adjunto.Sha256),"Entrega pendiente conserva informe y huellas de evidencias");
   Dictionary<string,string> Decision(AfRevisionOrden revision,bool aprobar)=>new(){["id"]=revision.Id.ToString(),["version"]=V(revision.Version),["aprobar"]=aprobar.ToString(),["observacion"]=aprobar?"Trabajo conforme":"Ampliar resultado de pruebas",["ordenId"]=o.Id.ToString()};
   var prohibido=await Post("/ActivoFijo/ControlSistemas/Revisar",Decision(revision,true),B);Check(prohibido.StatusCode==HttpStatusCode.Forbidden||prohibido.StatusCode==HttpStatusCode.Redirect&&prohibido.Headers.Location!.ToString().Contains("AccesoDenegado"),"Auxiliar no aprueba su propio trabajo por POST directo");
   await Redirect(await Post("/ActivoFijo/ControlSistemas/Revisar",Decision(revision,false)),"Coordinador devuelve entrega con observaciones");
   o=await LeerOrden(o.Id);var corregido=Cierre(o);corregido["correccion"]="Se anexan resultados detallados";corregido["Pruebas"]="Prueba funcional y temperatura verificadas";
   await Redirect(await Post("/ActivoFijo/ControlSistemas/Reentregar",corregido,B),"Auxiliar corrige informe devuelto");
   var revisiones=await Db.Set<AfRevisionOrden>().AsNoTracking().Where(r=>r.OrdenId==o.Id).OrderBy(r=>r.Id).ToListAsync();Check(revisiones.Count==2&&revisiones[0].Estado=="Devuelta"&&revisiones[1].Estado=="Pendiente","Reentrega conserva las dos versiones del informe");
   await Redirect(await Post("/ActivoFijo/ControlSistemas/Revisar",Decision(revisiones[1],true)),"Coordinador aprueba entrega corregida");
   await Post("/ActivoFijo/Documentos/Anular",new(){["id"]=evidencia.AdjuntoId.ToString(),["version"]=V(evidencia.Adjunto.Version)});Check(await Db.AfAdjuntos.AsNoTracking().AnyAsync(a=>a.Id==evidencia.AdjuntoId&&!a.Anulado),"Evidencia aprobada queda protegida frente a anulación");
   Check((await Get("/ActivoFijo/ControlSistemas")).Contains("Aprobada"),"Panel muestra resultado de la revisión");
   var equipo=await Eq(E2);await Redirect(await Post("/ActivoFijo/Movimientos/Registrar",new(){["EquipoId"]=E2.ToString(),["Version"]=V(equipo.Version),["Tipo"]="Asignacion",["ResponsableId"]=empleado.Id.ToString(),["Motivo"]="Entrega al auxiliar"}),"Asigna equipo y solicita aceptación al custodio");
   var aceptacion=await Db.Set<AfAceptacionMovimiento>().AsNoTracking().SingleAsync(a=>a.Movimiento.EquipoId==E2);Check(aceptacion.UsuarioDestinatarioId==UsrB,"Solicitud de aceptación queda en la cuenta destinataria");
   Check((await A.GetAsync("/ActivoFijo/ControlSistemas/Aceptacion/"+aceptacion.Id)).StatusCode!=HttpStatusCode.OK,"Otra cuenta no abre la aceptación del custodio");
   await Redirect(await Post("/ActivoFijo/ControlSistemas/ResponderAceptacion",new(){["id"]=aceptacion.Id.ToString(),["version"]=V(aceptacion.Version),["aceptar"]="true",["observacion"]="Equipo y accesorios recibidos en buen estado"},B),"Custodio confirma recepción con observaciones");
   Check(await Db.Set<AfAceptacionMovimiento>().AnyAsync(a=>a.Id==aceptacion.Id&&a.Estado=="Aceptada"&&a.RespondidoPorId==UsrB),"Aceptación conserva cuenta y decisión");
   var acta=await Get("/ActivoFijo/Movimientos/Acta/"+aceptacion.MovimientoId);Check(acta.Contains("Confirmación autenticada del custodio: Aceptada")&&acta.Contains("Equipo y accesorios recibidos en buen estado"),"Acta impresa incluye confirmación autenticada y condiciones recibidas");
   var cierreAnio=await Post("/ActivoFijo/ControlSistemas/CerrarAnio",new(){["equipoId"]=E2.ToString(),["anio"]=(ActivoFijoService.Hoy.Year-1).ToString(),["observacion"]="Revisión anual aprobada"});await Redirect(cierreAnio,"Coordinador conserva cierre anual");
   var cierre=await Db.Set<AfCierreAnual>().AsNoTracking().SingleAsync(c=>c.EquipoId==E2);Check(ControlSistemasService.Hash(cierre.Html)==cierre.Sha256,"Cierre anual conserva huella verificable");
   var nombre=(await Eq(E2)).Nombre;await Db.AfEquipos.Where(e=>e.Id==E2).ExecuteUpdateAsync(s=>s.SetProperty(e=>e.Nombre,Prefix+" NOMBRE_POSTERIOR"));var copia=await Get("/ActivoFijo/ControlSistemas/Cierre/"+cierre.Id);Check(copia.Contains(nombre)&&!copia.Contains("NOMBRE_POSTERIOR"),"Copia aprobada conserva datos anteriores a cambios posteriores");
   await Post("/ActivoFijo/ControlSistemas/CerrarAnio",new(){["equipoId"]=E2.ToString(),["anio"]=cierre.Anio.ToString(),["observacion"]="Intento de reemplazo"});Check(await Db.Set<AfCierreAnual>().CountAsync(c=>c.EquipoId==E2)==1,"Cierre anual no se reemplaza ni duplica");
   await Redirect(await Post("/ActivoFijo/ControlSistemas/Software",new(){["EquipoId"]=E2.ToString(),["VersionSistema"]="Sistema versión comprobada",["Antivirus"]="Antivirus versión comprobada",["FechaFirmas"]=ActivoFijoService.Hoy.ToString("yyyy-MM-dd"),["AntivirusActualizado"]="true",["ParchesPendientes"]="true",["Aplicaciones"]="Aplicación institucional v1",["Observacion"]="Programar instalación de parches"}),"Coordinador registra software y firmas verificadas");
   Check(await Db.Set<AfVerificacionSoftware>().AnyAsync(v=>v.EquipoId==E2&&v.UsuarioId==Usr&&v.ParchesPendientes),"Verificación conserva versiones, pendientes y responsable");
   var perfilAux=await B.GetStringAsync("/ActivoFijo/ControlSistemas");Check(!perfilAux.Contains("Registrar verificación"),"Auxiliar no ve gestión reservada de software");
   await Redirect(await Post("/ActivoFijo/ControlSistemas/Proponer",new(){["equipoId"]=E2.ToString(),["anio"]=ActivoFijoService.Hoy.Year.ToString(),["reemplazo"]="Equipo de reemplazo",["prioridad"]="Alta",["presupuesto"]="4500000",["justificacion"]="Vida útil y costo de reparación"}),"Registra propuesta de renovación con presupuesto");
   var propuesta=await Db.Set<AfPropuestaRenovacion>().AsNoTracking().SingleAsync(p=>p.EquipoId==E2);
   var decidir=new Dictionary<string,string>{["id"]=propuesta.Id.ToString(),["version"]=V(propuesta.Version),["aprobar"]="true",["observacion"]="Presupuesto revisado"};await Post("/ActivoFijo/ControlSistemas/DecidirRenovacion",decidir);Check(await Db.Set<AfPropuestaRenovacion>().AsNoTracking().AnyAsync(p=>p.Id==propuesta.Id&&p.Estado=="Pendiente"),"Proponente no aprueba su propio presupuesto");
   var categoria=await Db.TkCategorias.AsNoTracking().Include(c=>c.Area).FirstAsync(c=>c.Activa&&c.Area.Activa&&c.Area.Codigo=="SIS");var prioridad=await Db.TkPrioridades.FirstAsync(p=>p.Activa);var moduloTicket=await Db.Modulos.SingleAsync(m=>m.Codigo=="tk.mis");
   var permisoTicket=await Db.Permisos.SingleOrDefaultAsync(p=>p.RolId==temporal.idRol&&p.ModuloId==moduloTicket.Id);
   if(permisoTicket==null)Db.Permisos.Add(new(){RolId=temporal.idRol,ModuloId=moduloTicket.Id,Consultar=true,Crear=true,Editar=true});
   else{permisoTicket.Consultar=true;permisoTicket.Crear=true;permisoTicket.Editar=true;}
   Db.TkRolesAreas.Add(new(){RolId=temporal.idRol,AreaId=categoria.AreaId,Perfil=PerfilesTicket.Administrador,PuedeCrear=true,PuedeAsignar=true,VerInternos=true});
   var tk=new TkTicket{Titulo=Prefix+" Ticket de equipo",Descripcion="Falla de equipo",SolicitanteId=Usr,AreaId=categoria.AreaId,CategoriaId=categoria.Id,PrioridadId=prioridad.Id,VenceRespuesta=DateTimeOffset.UtcNow.AddDays(1),VenceResolucion=DateTimeOffset.UtcNow.AddDays(2)};Db.TkTickets.Add(tk);await Db.SaveChangesAsync();ticketId=tk.Id;
   await Redirect(await Post("/ActivoFijo/ControlSistemas/Vincular",new(){["ticketId"]=ticketId.ToString(),["equipoId"]=E2.ToString()}),"Ticket autorizado se vincula al activo");
   var vinculo=await Db.Set<AfVinculoTicket>().AsNoTracking().SingleAsync(v=>v.TicketId==ticketId);
   await Redirect(await Post("/ActivoFijo/ControlSistemas/OrdenTicket",new(){["id"]=vinculo.Id.ToString(),["ticketId"]=ticketId.ToString(),["version"]=V(vinculo.Version),["colaboradorId"]=empleado.Id.ToString(),["fecha"]=ActivoFijoService.Hoy.ToString("yyyy-MM-dd"),["descripcion"]="Atender la falla del ticket"}),"Crea orden correctiva desde el ticket");
   vinculo=await Db.Set<AfVinculoTicket>().AsNoTracking().Include(v=>v.Orden).SingleAsync(v=>v.TicketId==ticketId);Check(vinculo.OrdenId.HasValue&&vinculo.Orden!.EquipoId==E2&&vinculo.Orden.UsuarioTecnicoId==UsrB,"Ticket, equipo y orden mantienen la misma relación y responsable");
   var detalleTicket=await Get("/Tickets/Casos/Detalle/"+ticketId);Check(detalleTicket.Contains("/ActivoFijo/Equipos/Detalle/"+E2)&&detalleTicket.Contains("/ActivoFijo/Mantenimientos/Detalle/"+vinculo.OrdenId),"Ticket muestra acceso a su equipo y orden");
   Check((await B.GetAsync("/ActivoFijo/ControlSistemas/Ticket?ticketId="+ticketId)).IsSuccessStatusCode,"El auxiliar responsable consulta el ticket de su orden");
   var otraCategoria=await Db.TkCategorias.AsNoTracking().FirstAsync(c=>c.Activa&&c.Area.Activa&&c.Area.Codigo=="TH");var ajeno=new TkTicket{Titulo=Prefix+" Ticket ajeno",Descripcion="Caso de otra área",SolicitanteId=Usr,AreaId=otraCategoria.AreaId,CategoriaId=otraCategoria.Id,PrioridadId=prioridad.Id,VenceRespuesta=DateTimeOffset.UtcNow.AddDays(1),VenceResolucion=DateTimeOffset.UtcNow.AddDays(2)};Db.TkTickets.Add(ajeno);await Db.SaveChangesAsync();
   Check((await B.GetAsync("/ActivoFijo/ControlSistemas/Ticket?ticketId="+ajeno.Id)).StatusCode==HttpStatusCode.NotFound,"Acceso a Activo Fijo no permite abrir tickets ajenos");
   var scan=await A.GetAsync("/ActivoFijo/ControlSistemas/Escanear?codigo="+Uri.EscapeDataString((await Eq(E2)).Codigo));Check(scan.StatusCode==HttpStatusCode.Redirect&&scan.Headers.Location!.ToString().Contains("Detalle"),"Código de etiqueta abre la hoja de vida autorizada");
   Check((await Get("/ActivoFijo/ControlSistemas/Escanear")).Contains("Usar cámara"),"Lectura móvil ofrece cámara e ingreso manual");
   Db.ChangeTracker.Clear();usuarioB=await Db.Usuarios.SingleAsync(u=>u.idCliente==UsrB);usuarioB.idRol=coordinador.idRol;await Db.SaveChangesAsync();await LoginB();
   await Redirect(await Post("/ActivoFijo/ControlSistemas/DecidirRenovacion",decidir,B),"Otra cuenta autorizada aprueba propuesta de renovación");Check(await Db.Set<AfPropuestaRenovacion>().AnyAsync(p=>p.Id==propuesta.Id&&p.Estado=="Aprobada"&&p.AprobadorId==UsrB),"Plan de renovación conserva decisión y aprobador");
  }finally{
   Db.ChangeTracker.Clear();await LimpiarTicketsPrueba();
   await Db.TkRolesAreas.Where(r=>r.RolId==temporal.idRol).ExecuteDeleteAsync();await Db.Permisos.Where(p=>p.RolId==temporal.idRol).ExecuteDeleteAsync();
  }
 }
}
