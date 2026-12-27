using Microsoft.EntityFrameworkCore;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Areas.Calidad.Models;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Areas.Tickets.Models;
using Sigav.Data;

namespace Sigav.Services.Tickets;
public static class SincronizacionGestion
{
 public static string Codigo(EspecialidadAf especialidad)=>especialidad switch{EspecialidadAf.Sistemas=>"SIS",EspecialidadAf.Mantenimiento=>"MNT",_=>"BIO"};
 public static string? Prefijo(string codigo)=>codigo switch{"SIS"=>"af.sistemas","MNT"=>"af.mantenimiento","BIO"=>"af.biomedica",_=>null};
 public static EspecialidadAf? Especialidad(string codigo)=>codigo switch{"SIS"=>EspecialidadAf.Sistemas,"MNT"=>EspecialidadAf.Mantenimiento,"BIO"=>EspecialidadAf.Biomedica,_=>null};
 private static void Anotar(SigavSeguridadContext db,TkTicket t,int actor,string texto,bool respuesta)
 {
  t.Actualizado=DateTimeOffset.UtcNow;db.TkEventos.Add(new(){Ticket=t,AutorId=actor,Detalle=texto});
  if(respuesta){db.TkMensajes.Add(new(){Ticket=t,AutorId=actor,Cuerpo=texto});t.PrimeraRespuesta??=t.Actualizado;}
 }
 private static async Task Resolver(SigavSeguridadContext db,TkTicket t,int actor,string texto)
 {
  if(await ControlDependenciasTicket.Incompletas(db,t.Id))throw new TicketException(400,"Completa las dependencias obligatorias del ticket antes de finalizar su gestión vinculada.");
  t.Estado=EstadosTicket.Resuelto;t.Resuelto=DateTimeOffset.UtcNow;Anotar(db,t,actor,texto,true);
 }
 public static async Task DesdeOrden(SigavSeguridadContext db,AfMantenimiento orden,EspecialidadAf especialidad,int actor,string accion,bool operativo=false)
 {
  await ControlDependenciasTicket.Bloquear(db);
  var vinculos=await db.Set<AfVinculoTicket>().Include(v=>v.Ticket).ThenInclude(t=>t.Area).Where(v=>v.OrdenId==orden.Id&&v.EquipoId==orden.EquipoId&&v.Equipo.Especialidad==especialidad).ToListAsync();
  foreach(var v in vinculos)
  {
   var t=v.Ticket;if(t.Area.Codigo!=Codigo(especialidad)||EstadosTicket.Final(t.Estado))continue;
   switch(accion)
   {
    case "delegar":
     var tecnico=orden.UsuarioTecnicoId;
     if(tecnico==null||!await db.Usuarios.AnyAsync(u=>u.idCliente==tecnico&&u.estado&&u.Rol.estado&&db.Permisos.Any(p=>p.RolId==u.idRol&&p.Modulo.Codigo=="tk.bandeja"&&p.Consultar&&p.Editar)&&db.TkRolesAreas.Any(a=>a.RolId==u.idRol&&a.AreaId==t.AreaId&&(a.Perfil==PerfilesTicket.Agente||a.Perfil==PerfilesTicket.Administrador)))||await db.TkAgentes.AnyAsync(a=>a.UsuarioId==tecnico&&a.AreaId==t.AreaId&&!a.Activo))throw new TicketException(400,"El responsable de la orden vinculada también debe estar autorizado y disponible para atender tickets de esta área.");
     t.AsignadoId=tecnico;t.Recibido=null;t.RecibidoPorId=null;t.Estado=EstadosTicket.Asignado;Anotar(db,t,actor,"Asignación actualizada desde la delegación de la orden técnica; pendiente de recepción del responsable.",false);break;
    case "recibir":
     if(t.Recibido==null){t.Recibido=DateTimeOffset.UtcNow;t.RecibidoPorId=actor;Anotar(db,t,actor,"Recepción confirmada desde la orden técnica vinculada. La primera respuesta se mide por separado.",false);}break;
    case "iniciar":
     t.Estado=EstadosTicket.Atencion;Anotar(db,t,actor,"El responsable inició la intervención de la orden vinculada.",true);break;
    case "finalizar":
     if(operativo&&especialidad!=EspecialidadAf.Sistemas)await Resolver(db,t,actor,"Intervención finalizada con el equipo operativo. El solicitante puede confirmar y cerrar la atención.");
     else{t.Estado=EstadosTicket.Atencion;Anotar(db,t,actor,operativo?"Intervención entregada; pendiente de revisión por la coordinación de Sistemas.":"Intervención registrada con el equipo fuera de servicio. El caso continúa pendiente.",true);}break;
    case "aprobar":
     if(operativo)await Resolver(db,t,actor,"Informe técnico aprobado y equipo operativo. El solicitante puede confirmar y cerrar la atención.");
     else Anotar(db,t,actor,"Informe técnico revisado; el equipo requiere atención adicional y el caso continúa pendiente.",true);break;
    case "devolver":t.Estado=EstadosTicket.Atencion;Anotar(db,t,actor,"La coordinación devolvió el informe técnico para corrección. El caso continúa en atención.",true);break;
    case "cancelar":Anotar(db,t,actor,"La orden vinculada fue cancelada. La solicitud de atención permanece pendiente para su revisión.",true);break;
    case "reprogramar":Anotar(db,t,actor,"La orden vinculada fue reprogramada para "+orden.Programada.ToString("dd/MM/yyyy")+". Los plazos del ticket se conservan desde su radicación.",true);break;
   }
  }
 }
 /// <summary>Anota en el ticket un control o evento registrado sobre su activo vinculado. No cambia el estado del caso.</summary>
 public static async Task RegistroTecnico(SigavSeguridadContext db,int ticketId,AfEquipo equipo,int actor,string texto)
 {
  var v=await db.Set<AfVinculoTicket>().Include(v=>v.Ticket).ThenInclude(t=>t.Area).SingleOrDefaultAsync(v=>v.TicketId==ticketId&&v.EquipoId==equipo.Id);
  if(v==null||v.Ticket.Area.Codigo!=Codigo(equipo.Especialidad)||EstadosTicket.Final(v.Ticket.Estado))throw new Sigav.Services.TalentoHumano.ReglaThException("El ticket ya no está abierto o no corresponde a este activo. Registra el control desde la hoja de vida.");
  Anotar(db,v.Ticket,actor,texto,false);
 }
 public static async Task DesdeCalidad(SigavSeguridadContext db,CalRegistro registro,int actor)
 {
  await ControlDependenciasTicket.Bloquear(db);
  var ids=await db.CalVinculos.Where(v=>v.RegistroId==registro.Id&&v.Fuente=="ticket"&&v.Sincronizar&&!v.Retirado).Select(v=>v.OrigenId).ToArrayAsync();
  var casos=await db.TkTickets.Include(t=>t.Area).Where(t=>ids.Contains(t.Id)&&t.Area.Codigo=="CAL").ToListAsync();
  foreach(var t in casos)
  {
   if(EstadosTicket.Final(t.Estado))continue;
   if(registro.Estado=="Cerrado")await Resolver(db,t,actor,"La gestión de Calidad fue finalizada y aprobada por su responsable. El solicitante puede confirmar y cerrar la atención.");
   else{t.Estado=EstadosTicket.Atencion;Anotar(db,t,actor,registro.Estado=="Anulado"?"El registro de Calidad fue anulado. La solicitud permanece pendiente de revisión.":registro.Estado=="En revisión"?"La gestión de Calidad está en revisión por su responsable.":"Calidad inició o actualizó la gestión de la solicitud.",true);}
  }
 }
 public static Task<bool> LaboralPendiente(SigavSeguridadContext db,int ticketId)=>db.TkGestionesLaborales.AnyAsync(g=>g.TicketId==ticketId&&(g.Ausencia!.Estado==EstadoNovedad.Pendiente||g.Vacacion!.Estado==EstadoNovedad.Pendiente));
 /// <summary>Lleva al ticket la decisión tomada en Talento Humano. Se ejecuta en la transacción de esa decisión.</summary>
 public static async Task DesdeLaboral(SigavSeguridadContext db,int? ausenciaId,int? vacacionId,bool aprobada,int actor)
 {
  var ids=await db.TkGestionesLaborales.Where(g=>ausenciaId!=null&&g.AusenciaId==ausenciaId||vacacionId!=null&&g.VacacionId==vacacionId).Select(g=>g.TicketId).ToArrayAsync();
  if(ids.Length==0)return;
  await ControlDependenciasTicket.Bloquear(db);
  foreach(var t in await db.TkTickets.Include(t=>t.Area).Where(t=>ids.Contains(t.Id)&&t.Area.Codigo=="TH").ToListAsync())
  {
   if(EstadosTicket.Final(t.Estado))continue;
   if(!aprobada){t.Estado=EstadosTicket.Atencion;Anotar(db,t,actor,"El registro laboral no fue autorizado o se anuló. La solicitud continúa pendiente de respuesta por Talento Humano.",true);continue;}
   try{await Resolver(db,t,actor,"Talento Humano aprobó el registro laboral de esta solicitud. El solicitante puede confirmar y cerrar la atención.");}
   catch(TicketException e){throw new Sigav.Services.TalentoHumano.ReglaThException(e.Message);}
   var s=await db.ThSolicitudes.SingleOrDefaultAsync(s=>s.TicketId==t.Id);
   if(s!=null){s.Estado="Atendida";s.Respuesta="Registro laboral aprobado por Talento Humano.";}
  }
 }
 public static async Task ComprobarProcesos(SigavSeguridadContext db,TkTicket t,string accion)
 {
  var v=await db.Set<AfVinculoTicket>().Include(v=>v.Orden).Include(v=>v.Equipo).SingleOrDefaultAsync(v=>v.TicketId==t.Id);
  var codigo=await db.TkAreas.Where(a=>a.Id==t.AreaId).Select(a=>a.Codigo).SingleAsync();
  if(v!=null&&Especialidad(codigo)!=v.Equipo.Especialidad)v=null;
  if(v?.Orden is{} orden)
  {
   if(accion is "transferir" or "cancelar")
   {if(orden.Estado is EstadoMantenimientoAf.Programado or EstadoMantenimientoAf.EnCurso)throw new TicketException(400,"Finaliza o cancela la orden vinculada antes de trasladar o cancelar el caso.");}
   else if(accion is "resolver" or "cerrar")
   {
    var revision=await db.Set<AfRevisionOrden>().Where(r=>r.OrdenId==orden.Id).OrderByDescending(r=>r.Id).Select(r=>r.Estado).FirstOrDefaultAsync();
    if(orden.Estado!=EstadoMantenimientoAf.Finalizado||v.Equipo.Estado is EstadoEquipo.FueraServicio or EstadoEquipo.EnMantenimiento or EstadoEquipo.Baja||revision is "Pendiente" or "Devuelta")throw new TicketException(400,"Completa la intervención, recupera la operación del equipo y aprueba las revisiones pendientes antes de resolver el ticket.");
   }
  }
  if((accion is "resolver" or "cerrar" or "transferir" or "cancelar")&&await LaboralPendiente(db,t.Id))throw new TicketException(400,"Aprueba o anula primero el registro laboral vinculado en Talento Humano.");
  if(accion=="transferir"&&v!=null)throw new TicketException(400,"Retira justificadamente el vínculo con el activo antes de trasladar el caso.");
  var calidad=await db.CalVinculos.Include(x=>x.Registro).Where(x=>x.Fuente=="ticket"&&x.OrigenId==t.Id&&x.Sincronizar&&!x.Retirado).ToListAsync();
  if(calidad.Any(v=>v.Registro.Estado is not "Cerrado" and not "Anulado")&&(accion is "resolver" or "cerrar" or "transferir" or "cancelar"))throw new TicketException(400,"Completa la gestión de Calidad vinculada antes de finalizar o trasladar el ticket.");
 }
}
