using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Data;
using Sigav.Services;
using Sigav.Services.Tickets;
using Sigav.Services.Calidad;
using Sigav.Services.ActivoFijo;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Areas.TalentoHumano.Models;
namespace Sigav.ViewComponents;
public record TarjetaGestion(string Titulo,string Valor,string Detalle,string Area,string Controlador,string Accion="Index",bool Riesgo=false,int Cantidad=0);
public class ResumenGestionVista
{
 public List<TarjetaGestion> Tarjetas{get;set;}=[];public string? Error{get;set;}public DateTimeOffset Corte{get;set;}
}
public class ResumenGestionViewComponent(SigavSeguridadContext db,NavegacionService nav,TicketsService tickets,ConsultaCalidad calidad,ContextoAf contexto,ILogger<ResumenGestionViewComponent> logger):ViewComponent
{
 public async Task<IViewComponentResult> InvokeAsync(string ambito="general")
 {
  var m=new ResumenGestionVista{Corte=DateTimeOffset.UtcNow};var hoy=Sigav.Services.TalentoHumano.RelojTh.Hoy;var hasta=hoy.AddDays(30);var ahora=m.Corte;
  void Agregar(string titulo,int n,string detalle,string area,string controlador,bool riesgo=false,string accion="Index")=>m.Tarjetas.Add(new(titulo,n.ToString("N0"),detalle,area,controlador,accion,riesgo&&n>0,n));
  try{
   if(ambito is "general" or "tickets"&&(await nav.PuedeAsync("tk.bandeja")||await nav.PuedeAsync("tk.mis"))){var q=await tickets.Consulta();var abiertos=q.Where(t=>t.Estado!="Resuelto"&&t.Estado!="Cerrado"&&t.Estado!="Cancelado");var bandeja=await nav.PuedeAsync("tk.bandeja");Agregar("Tickets con plazo vencido",await abiertos.CountAsync(t=>t.VenceResolucion<ahora),"Abiertos de todo el historial visible; requieren seguimiento.","Tickets",bandeja?"Bandeja":"Casos",true);if(ambito=="tickets")Agregar("Abiertos sin primera respuesta",await abiertos.CountAsync(t=>t.PrimeraRespuesta==null),"Casos nuevos o pendientes de una respuesta registrada.","Tickets",bandeja?"Bandeja":"Casos");}
   if(ambito is "general" or "personas"){
    if(await nav.PuedeAsync("th.contratos")){Agregar("Contratos activos con fecha vencida",await db.ThContratos.CountAsync(c=>c.Estado==EstadoContrato.Activo&&c.Fin<hoy),"Revisar renovación o finalización del vínculo registrado.","TalentoHumano","Contratos",true);Agregar("Contratos por vencer en 30 días",await db.ThContratos.CountAsync(c=>c.Estado==EstadoContrato.Activo&&c.Fin>=hoy&&c.Fin<=hasta),"Anticipa decisiones de continuidad y documentación.","TalentoHumano","Contratos");}
    if(await nav.PuedeAsync("th.empleados"))Agregar("Colaboradores activos sin cuenta",await db.ThEmpleados.CountAsync(e=>e.Activo&&e.UsuarioId==null),"Pendientes de vinculación o generación de acceso al portal.","TalentoHumano","Empleados");
    if(await nav.PuedeAsync("th.documentos"))Agregar("Documentos pendientes de validación",await db.ThDocumentos.CountAsync(d=>d.Estado==EstadoDocumento.Pendiente),"Soportes que esperan revisión; no implica que estén aprobados.","TalentoHumano","Documentos");
   }
   if(ambito is "general" or "calidad"){
    var permisos=await nav.PuedeAsync("cal.dashboard");if(permisos){var q=await calidad.Autorizados();var abiertos=q.Where(r=>r.Estado!="Cerrado"&&r.Estado!="Anulado");Agregar("Gestiones de calidad vencidas",await abiertos.CountAsync(r=>r.Vencimiento<Sigav.Services.Calidad.RelojCalidad.Hoy),"Registros abiertos de los procesos autorizados para tu rol.","Calidad","Panel",true);if(ambito=="calidad"){Agregar("Compromisos vencidos sin completar",await db.CalCompromisos.CountAsync(c=>!c.Completado&&c.Vencimiento<Sigav.Services.Calidad.RelojCalidad.Hoy&&abiertos.Any(r=>r.Id==c.RegistroId)),"Acciones pendientes dentro de gestiones abiertas.","Calidad","Panel",true);Agregar("Gestiones sin responsable",await abiertos.CountAsync(r=>r.Responsable==null||r.Responsable==""),"Revisar y asignar seguimiento a los registros abiertos.","Calidad","Panel",true);}}
   }
   if(ambito is "general" or "activos" or "especialidad"){
    var especialidades=ambito=="especialidad"?new[]{contexto.Especialidad}:Enum.GetValues<EspecialidadAf>();
    foreach(var e in especialidades){var codigo="af."+(e==EspecialidadAf.Biomedica?"biomedica":e.ToString().ToLowerInvariant());var nombre=e==EspecialidadAf.Biomedica?"Biomédica":e.ToString();var sufijo=e==EspecialidadAf.Sistemas?"":e.ToString();
     if(await nav.PuedeAsync(codigo+".inventario"))Agregar(nombre+" · críticos no operativos",await db.AfEquipos.CountAsync(a=>a.Especialidad==e&&a.Activo&&a.Criticidad==CriticidadEquipo.Alta&&(a.Estado==EstadoEquipo.FueraServicio||a.Estado==EstadoEquipo.EnMantenimiento)),"Criticidad alta, fuera de servicio o en mantenimiento.","ActivoFijo","Equipos"+sufijo,true);
     if(await nav.PuedeAsync(codigo+".mantenimientos")){
      Agregar(nombre+" · órdenes pendientes de fecha anterior",await db.AfMantenimientos.CountAsync(o=>o.Equipo.Especialidad==e&&o.Programada<hoy&&(o.Estado==EstadoMantenimientoAf.Programado||o.Estado==EstadoMantenimientoAf.EnCurso)),"Fecha programada anterior a hoy y sin finalizar, incluidas las iniciadas.","ActivoFijo","Mantenimientos"+sufijo,true,"Agenda");
      if(ambito!="general")Agregar(nombre+" · preventivos vencidos sin orden",await db.AfPlanes.CountAsync(p=>p.Equipo.Especialidad==e&&p.Activo&&p.Equipo.Activo&&p.Equipo.Estado!=EstadoEquipo.Baja&&p.ProximaFecha<hoy&&!db.AfMantenimientos.Any(o=>o.PlanId==p.Id&&(o.Estado==EstadoMantenimientoAf.Programado||o.Estado==EstadoMantenimientoAf.EnCurso))),"Planes que requieren generar y asignar una intervención.","ActivoFijo","Mantenimientos"+sufijo,true);
     }
    }
   }
   if(ambito is "general" or "informacion"&&await nav.PuedeAsync("af.sistemas.gestion")){
    var q=db.AfGestionesInformacion;Agregar("Procedimientos de Sistemas fuera de plazo",await q.CountAsync(g=>g.Limite<hoy&&(g.Estado==EstadoGi.Programado||g.Estado==EstadoGi.EnCurso)),"Compromisos abiertos de los ocho procedimientos del área.","ActivoFijo","GestionInformacion",true,"Registros");
    if(ambito=="informacion"){var mes=new DateOnly(hoy.Year,hoy.Month,1);var datos=await q.Where(g=>g.Proceso==ProcesoGi.Respaldos&&g.Estado==EstadoGi.Finalizado&&g.Ejecutada>=mes&&g.Ejecutada<=hoy).Select(g=>g.DatosJson).ToListAsync();var fallas=datos.Count(j=>System.Text.Json.JsonSerializer.Deserialize<Dictionary<string,string>>(j)?.GetValueOrDefault("resultadoCopia") is "Fallida" or "Parcial");Agregar("Respaldos fallidos o parciales del mes",fallas,"Por fecha real de ejecución; revisar causa y recuperación.","ActivoFijo","GestionInformacion",true,"Registros");}
   }
   if(ambito is "general" or "configuracion"){
    if(await nav.PuedeAsync("cfg.usuarios")){Agregar("Usuarios con cambio de contraseña pendiente",await db.Usuarios.CountAsync(u=>u.estado&&u.DebeCambiarClave),"Cuentas habilitadas que aún no completan el cambio inicial.","Configuracion","Usuarios");if(await nav.PuedeAsync("th.empleados"))Agregar("Cuentas activas de colaboradores inactivos",await db.Usuarios.CountAsync(u=>u.estado&&db.ThEmpleados.Any(e=>e.UsuarioId==u.idCliente&&!e.Activo)),"Revisar el retiro de accesos con Talento Humano; no se inhabilitan automáticamente.","Configuracion","Usuarios",true);}
    if(ambito=="configuracion"&&await nav.PuedeAsync("cfg.tickets"))Agregar("Áreas con acuerdos de servicio incompletos",await db.TkAreas.CountAsync(a=>a.Activa&&db.TkPrioridades.Any(p=>p.Activa&&!db.TkSlas.Any(s=>s.AreaId==a.Id&&s.PrioridadId==p.Id))),"Falta un acuerdo para una o más prioridades activas.","Configuracion","MesaServicio",true);
   }
  }catch(Exception ex)when(ErroresDatos.EsError(ex)){logger.LogError(ex,"No se pudieron consultar prioridades del panel {Ambito}.",ambito);m.Tarjetas.Clear();m.Error="No fue posible consultar las prioridades. Recarga para obtener datos actualizados.";}
  if(ambito=="general")m.Tarjetas=m.Tarjetas.OrderByDescending(t=>t.Riesgo).ThenByDescending(t=>t.Cantidad).Take(8).ToList();return View(m);
 }
}

