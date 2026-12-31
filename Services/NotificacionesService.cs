using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Services.TalentoHumano;
using Sigav.Areas.TalentoHumano.Models;
namespace Sigav.Services;
public partial class NotificacionesService(SigavSeguridadContext db,NavegacionService nav,TalentoHumanoService th,Sigav.Services.Tickets.TicketsService tickets,Sigav.Services.ActivoFijo.IndicadoresSistemasService indicadores)
{
 private static string Clave(string texto)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(texto)));
 public static string ClaveTalentoHumano(AlertaTh a)=>Clave($"th:{a.Modulo}:{a.RegistroId}:{a.EmpleadoId}:{a.Tipo}:{a.Fecha:yyyyMMdd}:{a.Estado}");
 public int UsuarioId=>nav.UsuarioId;
 public async Task<HashSet<string>> Leidas()=> (await db.Database.SqlQuery<string>($"SELECT Clave AS [Value] FROM dbo.NavNotificacionesLeidas WHERE UsuarioId={nav.UsuarioId}").ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase);
 public async Task<List<AlertaTh>> AlertasTalento(bool soloPendientes=false)
 {
  var modulos=new HashSet<string>();foreach(var modulo in new[]{"th.contratos","th.vencimientos","th.capacitaciones","th.empleados","th.habilitacion"})if(await nav.PuedeAsync(modulo))modulos.Add(modulo);
  List<AlertaTh> alertas;
  if(modulos.Count>0)alertas=(await th.Alertas()).Where(a=>modulos.Contains(a.Modulo)||a.Modulo=="th.capacitaciones"&&modulos.Contains("th.vencimientos")).Select(a=>a.Modulo=="th.capacitaciones"&&!modulos.Contains("th.capacitaciones")?a with{Destino=a.Destino.Replace("/DetalleCurso/","/Detalle/")}:a).ToList();
  else if(await nav.PuedeAsync("th.portal")){var e=await th.MiEmpleado();alertas=e==null?[]:await th.Alertas(e.Id);}
  else alertas=[];
  if(!soloPendientes)return alertas;
  var leidas=await Leidas();return alertas.Where(a=>!leidas.Contains(ClaveTalentoHumano(a))).ToList();
 }
 public async Task MarcarRegistroTalento(string modulo,int? registroId=null,int? empleadoId=null)
 {
  var alertas=await AlertasTalento();var leidas=await Leidas();
  foreach(var a in alertas.Where(a=>a.Modulo==modulo&&(!registroId.HasValue||a.RegistroId==registroId)&&(!empleadoId.HasValue||a.EmpleadoId==empleadoId)))
  {var clave=ClaveTalentoHumano(a);if(leidas.Add(clave))await db.Database.ExecuteSqlInterpolatedAsync($"EXEC dbo.usp_NavNotificacion_MarcarLeida @UsuarioId={nav.UsuarioId},@Clave={clave}");}
 }
 private async Task<List<NotificacionPendienteVista>> VotacionesAbiertas()
 {
  if(!await nav.PuedeAsync("th.votacion"))return [];
  var empleadoId=await db.ThEmpleados.AsNoTracking().Where(e=>e.UsuarioId==nav.UsuarioId&&e.Activo).Select(e=>(int?)e.Id).SingleOrDefaultAsync();
  if(empleadoId==null)return [];
  var hoy=RelojTh.Hoy;
  var elecciones=await db.ThElecciones.AsNoTracking().Where(e=>e.Estado==EstadoProceso.Abierto&&e.Inicio<=hoy&&e.Fin>=hoy&&!db.ThVotos.Any(v=>v.EleccionId==e.Id&&v.VotanteId==empleadoId)).OrderBy(e=>e.Fin).ThenByDescending(e=>e.Id).Select(e=>new{e.Id,e.Titulo,e.Inicio,e.Fin}).ToListAsync();
  return elecciones.Select(e=>new NotificacionPendienteVista(Clave($"votacion-abierta:{e.Id}"),$"Votación abierta · {e.Titulo}",$"Se abrió una votación interna. Puedes participar hasta el {e.Fin:dd/MM/yyyy}.",$"/TalentoHumano/Elecciones/Participar/{e.Id}","Votaciones internas",RelojTh.Inicio(e.Inicio))).ToList();
 }
 public async Task<List<NotificacionPendienteVista>> Pendientes()
 {
  var leidas=await Leidas();return (await Todas()).Where(a=>!leidas.Contains(a.Clave)).ToList();
 }
 private async Task<List<NotificacionPendienteVista>> Todas()
 {
  var usuario=nav.UsuarioId;
  var lista=new List<NotificacionPendienteVista>();
  lista.AddRange(await VotacionesAbiertas());
  foreach(var t in await tickets.AvisosArea())lista.Add(new(Clave($"ticket-area:{t.Id}:{Convert.ToHexString(t.Version)}"),$"{t.Codigo} · {t.Area.Nombre}",$"{t.Categoria.Nombre} · {t.Estado} · {t.Titulo}",$"/Tickets/Casos/Detalle/{t.Id}",t.Area.Nombre,t.Actualizado));
  var propios=await tickets.Consulta(propios:true);
  var respuestas=await propios.Where(t=>db.TkMensajes.Any(m=>m.TicketId==t.Id&&!m.Interno&&m.AutorId!=usuario)).Select(t=>new{t.Id,t.Titulo,t.Creado,t.Estado,Mensaje=db.TkMensajes.Where(m=>m.TicketId==t.Id&&!m.Interno&&m.AutorId!=usuario).Max(m=>m.Id),Fecha=db.TkMensajes.Where(m=>m.TicketId==t.Id&&!m.Interno&&m.AutorId!=usuario).Max(m=>(DateTimeOffset?)m.Fecha)}).OrderByDescending(t=>t.Mensaje).ThenByDescending(t=>t.Id).Take(100).ToListAsync();
  foreach(var t in respuestas)lista.Add(new(Clave($"ticket-respuesta:{t.Id}:{t.Mensaje}"),$"Respuesta a TK-{t.Creado.Year}-{t.Id:D7}",$"{t.Titulo} · {t.Estado}",$"/Tickets/Casos/Detalle/{t.Id}","Mis tickets",t.Fecha));
  var recepciones=await db.Set<AfAceptacionMovimiento>().AsNoTracking().Where(a=>a.UsuarioDestinatarioId==usuario&&a.Estado=="Pendiente").Select(a=>new{a.Id,a.Creada,a.Movimiento.Equipo.Codigo}).ToListAsync();
  foreach(var a in recepciones)lista.Add(new(Clave($"aceptacion:{a.Id}"),"Confirmar entrega · "+a.Codigo,"Revisa el equipo y confirma conformidad u observaciones.",$"/ActivoFijo/ControlSistemas/Aceptacion/{a.Id}","Activo fijo",a.Creada));
  if(await nav.PuedeAsync("af.sistemas.control")){
   var revisa=await nav.PuedeAsync("af.sistemas.revision",AccionPermiso.Aprobar);
   var entregas=await db.Set<AfRevisionOrden>().AsNoTracking().Where(r=>!db.Set<AfRevisionOrden>().Any(s=>s.OrdenId==r.OrdenId&&s.Id>r.Id)&&(revisa&&r.Estado=="Pendiente"&&r.EntregadoPorId!=usuario||r.Estado=="Devuelta"&&r.EntregadoPorId==usuario)).Select(r=>new{r.Id,r.OrdenId,r.Estado,r.Observacion,r.Entregada,r.Revisada}).ToListAsync();
   foreach(var r in entregas)lista.Add(new(Clave($"revision:{r.Id}:{r.Estado}"),$"MT-{r.OrdenId:D6} · "+(r.Estado=="Devuelta"?"Informe devuelto":"Entrega por revisar"),r.Estado=="Devuelta"?r.Observacion:"Revisa el informe y las evidencias del auxiliar.",$"/ActivoFijo/ControlSistemas/Orden/{r.OrdenId}","Mantenimiento",r.Revisada??r.Entregada));
  }
  if(await nav.PuedeAsync("af.sistemas.mantenimientos")){
   var ordenes=await db.AfMantenimientos.IgnoreQueryFilters().AsNoTracking().Where(o=>!o.Eliminado&&o.Equipo.Especialidad==EspecialidadAf.Sistemas&&o.UsuarioTecnicoId==usuario&&(o.Estado==EstadoMantenimientoAf.Programado||o.Estado==EstadoMantenimientoAf.EnCurso)).OrderBy(o=>o.Programada).Select(o=>new{o.Id,o.Programada,Equipo=o.Equipo.Nombre,o.RecepcionTecnico,AsignacionId=db.AfMovimientos.Where(m=>m.OrdenId==o.Id&&m.Motivo.StartsWith("Delegación de MT-")).Max(m=>(int?)m.Id),Desde=db.AfMovimientos.Where(m=>m.OrdenId==o.Id&&(m.Motivo.StartsWith("Delegación de MT-")||m.Motivo.StartsWith("Programación de MT-"))).Max(m=>(DateTimeOffset?)m.Fecha)}).ToListAsync();
   foreach(var o in ordenes)lista.Add(new(Clave($"mantenimiento:{o.Id}:{o.Programada:yyyyMMdd}"+(o.AsignacionId.HasValue?$":asignacion:{o.AsignacionId}":"")),$"Orden MT-{o.Id:D6} · {o.Equipo}",$"{o.Programada:dd/MM/yyyy} · "+(o.RecepcionTecnico.HasValue?"Recepción confirmada":"Nueva asignación pendiente de recibir"),$"/ActivoFijo/Mantenimientos/Detalle/{o.Id}","Mantenimiento",o.Desde));
  }
  if(await nav.PuedeAsync("th.direccion.indicadores",AccionPermiso.Aprobar)||await nav.PuedeAsync("af.sistemas.indicadores",AccionPermiso.Editar)||await nav.PuedeAsync("cal.tablero",AccionPermiso.Editar))
   foreach(var e in await indicadores.Avisos())lista.Add(e.Estado=="Presentado"
    ?new(Clave($"indicadores:{e.Id}:{e.Presentado:O}"),$"Indicadores de {e.Area} · {e.Periodo}",$"{e.PresentadoPor} envió el reporte del mes para tu revisión.",$"/TalentoHumano/DireccionProyectos?anio={e.Anio}&mes={e.Mes}&origen={e.Area}","Dirección de proyectos",e.Presentado)
    :new(Clave($"indicadores-devueltos:{e.Id}:{e.Presentado:O}"),"Indicadores devueltos · "+e.Periodo,e.Observacion??"Revisa las observaciones.",(e.Area=="Calidad"?"/Calidad/Tablero":"/ActivoFijo/Indicadores")+$"?anio={e.Anio}&mes={e.Mes}",e.Area,e.Presentado));
  lista.AddRange(await AvisosEspecialidades());
  foreach(var a in await AlertasTalento())lista.Add(new(ClaveTalentoHumano(a),a.Tipo+" · "+a.Titulo,a.Detalle+$" · {a.Fecha:dd/MM/yyyy} · "+a.Estado,a.Destino,"Talento Humano",a.Desde is {} desde?RelojTh.Inicio(desde):null));
  foreach(var a in await db.Avisos.AsNoTracking().Where(a=>a.Activo&&a.Titulo!="Una plataforma para todos los procesos").OrderByDescending(a=>a.Fecha).ToListAsync())
   lista.Add(new(Clave($"aviso:{a.Id}:{a.Fecha:O}:{a.Titulo}:{a.Contenido}"),a.Titulo,a.Contenido+" · "+a.Fecha.ToString("dd/MM/yyyy"),"","Institucional",a.Fecha));
  return lista.DistinctBy(a=>a.Clave).ToList();
 }
 // Marca la notificación y devuelve su destino. Solo reconoce notificaciones propias; null si ya no está vigente.
 public async Task<string?> Abrir(string clave)
 {
  if(clave.Length!=64||!clave.All(Uri.IsHexDigit))return null;
  var aviso=(await Todas()).FirstOrDefault(a=>a.Clave==clave);if(aviso==null)return null;
  await db.Database.ExecuteSqlInterpolatedAsync($"EXEC dbo.usp_NavNotificacion_MarcarLeida @UsuarioId={nav.UsuarioId},@Clave={clave}");
  return aviso.Destino;
 }
 public async Task<bool> MarcarLeida(string clave)
 {
  if(clave.Length!=64||!clave.All(Uri.IsHexDigit))return false;
  var pendientes=await Pendientes();
  if(!pendientes.Any(a=>a.Clave==clave)){
   return await db.Database.SqlQuery<int>($"SELECT COUNT(*) AS [Value] FROM dbo.NavNotificacionesLeidas WHERE UsuarioId={nav.UsuarioId} AND Clave={clave}").SingleAsync()>0;
  }
  await db.Database.ExecuteSqlInterpolatedAsync($"EXEC dbo.usp_NavNotificacion_MarcarLeida @UsuarioId={nav.UsuarioId},@Clave={clave}");
  return true;
 }
}
