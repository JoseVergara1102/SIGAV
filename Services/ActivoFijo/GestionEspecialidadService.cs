using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Areas.Tickets.Models;
using Sigav.Data;
using Sigav.Services.TalentoHumano;
using Sigav.Services.Tickets;
namespace Sigav.Services.ActivoFijo;
/// <summary>Consolida la operación y los indicadores de Mantenimiento y Biomédica. Cada dato respeta el permiso de su módulo.</summary>
public class GestionEspecialidadService(SigavSeguridadContext db,NavegacionService nav,TicketsService tickets,ContextoAf contexto)
{
 private const int DiasVencimiento=30;
 private Task<bool> Puede(string modulo)=>nav.PuedeAsync(contexto.Codigo+"."+modulo);
 // Último control vigente de cada tipo por activo; los anteriores ya fueron reemplazados.
 private IQueryable<AfControlTecnico> ControlesVigentes()=>db.AfControles.AsNoTracking().Where(c=>!c.Anulado&&c.Equipo.Activo&&c.Equipo.Estado!=EstadoEquipo.Baja&&!db.AfControles.Any(n=>n.EquipoId==c.EquipoId&&n.Tipo==c.Tipo&&!n.Anulado&&(n.Fecha>c.Fecha||n.Fecha==c.Fecha&&n.Id>c.Id)));
 public async Task<OperacionEspecialidad> Operacion()
 {
  var hoy=ActivoFijoService.Hoy;var limite=hoy.AddDays(DiasVencimiento);var ahora=DateTimeOffset.UtcNow;var codigo=contexto.Prefijo;var usuario=nav.UsuarioId;
  var m=new OperacionEspecialidad{Hoy=hoy,TicketsVisibles=await nav.PuedeAsync("tk.bandeja"),OrdenesVisibles=await Puede("mantenimientos")};
  if(m.TicketsVisibles)
  {
   m.AreaId=await db.TkAreas.Where(a=>a.Codigo==codigo).Select(a=>(int?)a.Id).SingleOrDefaultAsync();
   var casos=(await tickets.Consulta(bandeja:true)).Where(t=>t.Area.Codigo==codigo&&t.Estado!=EstadosTicket.Cerrado&&t.Estado!=EstadosTicket.Cancelado);
   var a=await casos.GroupBy(t=>1).Select(g=>new{PorAsignar=g.Count(t=>t.Estado!=EstadosTicket.Resuelto&&t.AsignadoId==null),PorRecibir=g.Count(t=>t.Estado!=EstadosTicket.Resuelto&&t.AsignadoId!=null&&t.Recibido==null),EnAtencion=g.Count(t=>t.Estado!=EstadosTicket.Resuelto&&t.AsignadoId!=null&&t.Recibido!=null),PorConfirmar=g.Count(t=>t.Estado==EstadosTicket.Resuelto),Vencidos=g.Count(t=>t.Estado!=EstadosTicket.Resuelto&&t.VenceResolucion<ahora)}).SingleOrDefaultAsync();
   if(a!=null){m.PorAsignar=a.PorAsignar;m.PorRecibir=a.PorRecibir;m.EnAtencion=a.EnAtencion;m.PorConfirmar=a.PorConfirmar;m.Vencidos=a.Vencidos;}
   m.SinActivo=await casos.CountAsync(t=>t.Estado!=EstadosTicket.Resuelto&&!db.Set<AfVinculoTicket>().Any(v=>v.TicketId==t.Id));
  }
  var vencimientos=new List<VencimientoAf>();
  if(m.OrdenesVisibles)
  {
   var abiertas=db.AfMantenimientos.AsNoTracking().Where(o=>o.Estado==EstadoMantenimientoAf.Programado||o.Estado==EstadoMantenimientoAf.EnCurso);
   var a=await abiertas.GroupBy(o=>1).Select(g=>new{SinResponsable=g.Count(o=>o.UsuarioTecnicoId==null&&o.ProveedorId==null),SinRecibir=g.Count(o=>o.UsuarioTecnicoId!=null&&o.RecepcionTecnico==null),Hoy=g.Count(o=>o.Programada==hoy),Atrasadas=g.Count(o=>o.Programada<hoy),EnCurso=g.Count(o=>o.Estado==EstadoMantenimientoAf.EnCurso),Mias=g.Count(o=>o.UsuarioTecnicoId==usuario)}).SingleOrDefaultAsync();
   if(a!=null){m.SinResponsable=a.SinResponsable;m.OrdenesSinRecibir=a.SinRecibir;m.OrdenesHoy=a.Hoy;m.OrdenesAtrasadas=a.Atrasadas;m.OrdenesEnCurso=a.EnCurso;m.MisOrdenes=a.Mias;}
   vencimientos.AddRange((await db.AfPlanes.AsNoTracking().Where(p=>p.Activo&&p.Equipo.Activo&&p.Equipo.Estado!=EstadoEquipo.Baja&&p.ProximaFecha<=limite&&!db.AfMantenimientos.Any(o=>o.PlanId==p.Id&&(o.Estado==EstadoMantenimientoAf.Programado||o.Estado==EstadoMantenimientoAf.EnCurso))).Select(p=>new{p.ProximaFecha,p.Nombre,p.EquipoId,Equipo=p.Equipo.Codigo+" · "+p.Equipo.Nombre}).ToListAsync()).Select(p=>new VencimientoAf(p.ProximaFecha,"Preventivo sin orden",p.Equipo,p.Nombre,"Equipos","Detalle",p.EquipoId)));
  }
  if(await Puede("controles"))vencimientos.AddRange((await ControlesVigentes().Where(c=>c.ProximaFecha<=limite).Select(c=>new{Fecha=c.ProximaFecha!.Value,c.Tipo,c.EquipoId,Equipo=c.Equipo.Codigo+" · "+c.Equipo.Nombre}).ToListAsync()).Select(c=>new VencimientoAf(c.Fecha,TextosAf.Control(c.Tipo),c.Equipo,"Próximo control del activo","Equipos","Detalle",c.EquipoId)));
  if(await Puede("contratos"))vencimientos.AddRange((await db.AfContratosServicio.AsNoTracking().Where(c=>c.Activo&&c.Fin<=limite).Select(c=>new{c.Id,c.Fin,c.Nombre,Proveedor=c.Proveedor.Nombre}).ToListAsync()).Select(c=>new VencimientoAf(c.Fin,"Contrato de servicio",c.Nombre,c.Proveedor,"Contratos","Detalle",c.Id)));
  if(await Puede("inventario"))vencimientos.AddRange((await db.AfEquipos.AsNoTracking().Where(e=>e.Activo&&e.Estado!=EstadoEquipo.Baja&&e.GarantiaHasta>=hoy&&e.GarantiaHasta<=limite).Select(e=>new{e.Id,Fecha=e.GarantiaHasta!.Value,Equipo=e.Codigo+" · "+e.Nombre}).ToListAsync()).Select(e=>new VencimientoAf(e.Fecha,"Garantía",e.Equipo,"Fin de la garantía registrada","Equipos","Detalle",e.Id)));
  if(contexto.EsBiomedica&&await Puede("tecnovigilancia"))vencimientos.AddRange((await db.AfEventos.AsNoTracking().Where(e=>e.Estado!=EstadoEventoAf.Cerrado&&e.FechaLimite<=limite).Select(e=>new{e.Id,Fecha=e.FechaLimite!.Value,e.Codigo,e.Tipo,Equipo=e.Equipo.Nombre}).ToListAsync()).Select(e=>new VencimientoAf(e.Fecha,"Tecnovigilancia",e.Codigo+" · "+e.Equipo,TextosAf.Evento(e.Tipo),"Eventos","Detalle",e.Id)));
  m.TotalVencimientos=vencimientos.Count;m.Vencimientos=vencimientos.OrderBy(v=>v.Fecha).ThenBy(v=>v.Titulo).Take(8).ToList();
  await Preparar(m);return m;
 }
 // Puesta en marcha del área; se oculta cuando todos los pasos están completos.
 private async Task Preparar(OperacionEspecialidad m)
 {
  if(await Puede("catalogos"))m.Inicio.Add(new("Ubicaciones","Servicios y espacios donde están los activos.",await db.AfUbicaciones.AnyAsync(u=>u.Activa),"Catalogos","ubicaciones"));
  if(await Puede("inventario"))m.Inicio.Add(new(contexto.EsBiomedica?"Equipos biomédicos":"Instalaciones y equipos","Regístralos uno a uno, impórtalos desde Excel o créalos al atender un ticket.",await db.AfEquipos.AnyAsync(e=>e.Activo),"Equipos"));
  if(m.OrdenesVisibles)m.Inicio.Add(new("Planes preventivos","Frecuencia y actividades para generar las órdenes.",await db.AfPlanes.AnyAsync(p=>p.Activo),"Mantenimientos"));
  if(await Puede("catalogos"))m.Inicio.Add(new("Proveedores","Necesarios para atención externa y contratos.",await db.AfProveedores.AnyAsync(p=>p.Activo),"Catalogos","proveedores"));
 }
 public static (DateOnly Desde,DateOnly Hasta) Periodo(DateOnly? desde,DateOnly? hasta)
 {
  var hoy=ActivoFijoService.Hoy;var h=hasta??hoy;var d=desde??new DateOnly(h.Year,h.Month,1).AddMonths(-5);
  if(d.Year<2000||h>hoy||d>h||h.DayNumber-d.DayNumber>731)throw new ReglaThException("Selecciona un período de hasta dos años que termine a más tardar hoy.");
  return(d,h);
 }
 public async Task<IndicadoresEspecialidad> Indicadores(DateOnly? desde,DateOnly? hasta)
 {
  if(!await Puede("mantenimientos")||!await Puede("inventario"))throw new ReglaThException("Tu rol no tiene acceso a las órdenes y al inventario que originan estos indicadores.");
  var(d,h)=Periodo(desde,hasta);var hoy=ActivoFijoService.Hoy;var m=new IndicadoresEspecialidad{Desde=d,Hasta=h,Corte=hoy};
  var ordenes=await db.AfMantenimientos.AsNoTracking().Where(o=>o.Programada>=d&&o.Programada<=h||o.Cierre>=d&&o.Cierre<=h||o.Estado==EstadoMantenimientoAf.Programado||o.Estado==EstadoMantenimientoAf.EnCurso)
   .Select(o=>new{o.EquipoId,Codigo=o.Equipo.Codigo,Equipo=o.Equipo.Nombre,o.Tipo,o.Estado,o.Programada,o.Inicio,o.Cierre,o.Costo,o.Tecnico,o.UsuarioTecnicoId,o.Realizado}).ToListAsync();
  // Un preventivo no realizado por su responsable es exigible; uno cancelado por la coordinación no lo es.
  var exigibles=ordenes.Where(o=>o.Tipo==TipoMantenimientoAf.Preventivo&&o.Programada>=d&&o.Programada<=h&&(o.Estado!=EstadoMantenimientoAf.Cancelado||o.Realizado==false)).ToList();
  m.PreventivosExigibles=exigibles.Count;m.PreventivosCumplidos=exigibles.Count(o=>o.Estado==EstadoMantenimientoAf.Finalizado);m.PreventivosATiempo=exigibles.Count(o=>o.Estado==EstadoMantenimientoAf.Finalizado&&o.Cierre<=o.Programada);
  var cierres=ordenes.Where(o=>o.Estado==EstadoMantenimientoAf.Finalizado&&o.Cierre>=d&&o.Cierre<=h).ToList();var correctivos=cierres.Where(o=>o.Tipo==TipoMantenimientoAf.Correctivo).ToList();
  m.Finalizadas=cierres.Count;m.Correctivas=correctivos.Count;m.Preventivas=cierres.Count-correctivos.Count;m.NoRealizadas=ordenes.Count(o=>o.Realizado==false&&o.Cierre>=d&&o.Cierre<=h);
  var pendientes=ordenes.Where(o=>o.Estado is EstadoMantenimientoAf.Programado or EstadoMantenimientoAf.EnCurso).ToList();m.Pendientes=pendientes.Count;m.Atrasadas=pendientes.Count(o=>o.Programada<hoy);
  static decimal? Dias(IEnumerable<(DateOnly? Inicio,DateOnly? Cierre)> filas){var v=filas.Where(f=>f.Inicio.HasValue&&f.Cierre.HasValue).Select(f=>f.Cierre!.Value.DayNumber-f.Inicio!.Value.DayNumber).ToList();return v.Count==0?null:decimal.Round((decimal)v.Average(),1);}
  m.DiasReparacion=Dias(correctivos.Select(o=>(o.Inicio,o.Cierre)));m.CostoCorrectivo=correctivos.Sum(o=>o.Costo);m.CostoPreventivo=cierres.Sum(o=>o.Costo)-m.CostoCorrectivo;
  var cultura=CultureInfo.GetCultureInfo("es-CO");
  for(var mes=new DateOnly(d.Year,d.Month,1);mes<=h;mes=mes.AddMonths(1)){var fin=mes.AddMonths(1);var grupo=cierres.Where(o=>o.Cierre>=mes&&o.Cierre<fin).ToList();m.Meses.Add(new(mes.ToString("MMM yyyy",cultura),grupo.Count(o=>o.Tipo==TipoMantenimientoAf.Preventivo),grupo.Count(o=>o.Tipo==TipoMantenimientoAf.Correctivo),grupo.Sum(o=>o.Costo)));}
  m.Tecnicos=cierres.Concat(pendientes).GroupBy(o=>o.UsuarioTecnicoId?.ToString()??o.Tecnico).Select(g=>{var f=g.Where(o=>o.Estado==EstadoMantenimientoAf.Finalizado).ToList();return new TecnicoGestionAf(g.First().Tecnico,f.Count,f.Count(o=>o.Tipo==TipoMantenimientoAf.Preventivo),f.Count(o=>o.Tipo==TipoMantenimientoAf.Correctivo),Dias(f.Select(o=>(o.Inicio,o.Cierre))),g.Count()-f.Count);}).OrderByDescending(t=>t.Finalizadas).ThenBy(t=>t.Nombre).ToList();
  m.Reincidentes=correctivos.GroupBy(o=>o.EquipoId).Where(g=>g.Count()>1).Select(g=>new ActivoReincidenteAf(g.Key,g.First().Codigo,g.First().Equipo,g.Count(),g.Sum(o=>o.Costo))).OrderByDescending(a=>a.Correctivos).ThenByDescending(a=>a.Costo).Take(10).ToList();
  var equipos=db.AfEquipos.AsNoTracking().Where(e=>e.Activo&&e.Estado!=EstadoEquipo.Baja);
  m.Equipos=await equipos.CountAsync();m.Operativos=await equipos.CountAsync(e=>e.Estado==EstadoEquipo.Disponible||e.Estado==EstadoEquipo.Asignado);m.ConPlan=await equipos.CountAsync(e=>db.AfPlanes.Any(p=>p.EquipoId==e.Id&&p.Activo));
  if(m.ControlesVisibles=await Puede("controles"))
  {
   var a=await db.AfControles.AsNoTracking().Where(c=>!c.Anulado&&c.Fecha>=d&&c.Fecha<=h).GroupBy(c=>1).Select(g=>new{Total=g.Count(),Conformes=g.Count(c=>c.Resultado==ResultadoControlAf.Conforme),No=g.Count(c=>c.Resultado==ResultadoControlAf.NoConforme)}).SingleOrDefaultAsync();
   if(a!=null){m.Controles=a.Total;m.Conformes=a.Conformes;m.NoConformes=a.No;}
   m.RequierenCalibracion=await equipos.CountAsync(e=>e.RequiereCalibracion);var calibrados=ControlesVigentes().Where(c=>c.Tipo==TipoControlAf.Calibracion&&c.Resultado==ResultadoControlAf.Conforme&&c.ProximaFecha>=hoy);
   m.CalibracionVigente=await equipos.CountAsync(e=>e.RequiereCalibracion&&calibrados.Any(c=>c.EquipoId==e.Id));
  }
  if(m.EventosVisibles=contexto.EsBiomedica&&await Puede("tecnovigilancia"))
  {
   var inicioPeriodo=RelojTh.Inicio(d);var finPeriodo=RelojTh.Inicio(h.AddDays(1));
   m.EventosRegistrados=await db.AfEventos.CountAsync(e=>e.Fecha>=d&&e.Fecha<=h);m.EventosCerrados=await db.AfEventos.CountAsync(e=>e.Cierre>=inicioPeriodo&&e.Cierre<finPeriodo);m.EventosAbiertos=await db.AfEventos.CountAsync(e=>e.Estado!=EstadoEventoAf.Cerrado);
  }
  if(m.TicketsVisibles=await nav.PuedeAsync("tk.bandeja"))
  {
   var codigo=contexto.Prefijo;var inicio=RelojTh.Inicio(d);var fin=RelojTh.Inicio(h.AddDays(1));var casos=(await tickets.Consulta(bandeja:true)).Where(t=>t.Area.Codigo==codigo);
   m.Solicitudes=await casos.CountAsync(t=>t.Creado>=inicio&&t.Creado<fin);
   m.SolicitudesAbiertas=await casos.CountAsync(t=>t.Estado!=EstadosTicket.Resuelto&&t.Estado!=EstadosTicket.Cerrado&&t.Estado!=EstadosTicket.Cancelado);
   var resueltas=await casos.Where(t=>t.Resuelto>=inicio&&t.Resuelto<fin&&(t.Estado==EstadosTicket.Resuelto||t.Estado==EstadosTicket.Cerrado)).Select(t=>new{t.Creado,Resuelto=t.Resuelto!.Value,t.VenceResolucion}).ToListAsync();
   m.Resueltas=resueltas.Count;m.ResueltasATiempo=resueltas.Count(t=>t.Resuelto<=t.VenceResolucion);m.HorasSolucion=resueltas.Count==0?null:decimal.Round((decimal)resueltas.Average(t=>(t.Resuelto-t.Creado).TotalHours),1);
  }
  return m;
 }
 public static (List<string> Columnas,List<List<string>> Filas) Tabla(IndicadoresEspecialidad m)
 {
  static string P(decimal? v)=>v.HasValue?v.Value.ToString("0.0",CultureInfo.InvariantCulture)+" %":"Sin datos";static string C(decimal v)=>v.ToString("#,0",CultureInfo.GetCultureInfo("es-CO"))+" COP";
  var f=new List<List<string>>
  {
   new(){"Preventivo","Cumplimiento del cronograma",P(m.Cumplimiento),$"{m.PreventivosCumplidos} finalizados de {m.PreventivosExigibles} exigibles"},
   new(){"Preventivo","Finalizados en la fecha programada o antes",P(m.Oportunidad),$"{m.PreventivosATiempo} de {m.PreventivosExigibles}"},
   new(){"Órdenes","Finalizadas en el período",m.Finalizadas.ToString(),$"{m.Preventivas} preventivas · {m.Correctivas} correctivas"},
   new(){"Órdenes","Duración media del correctivo",m.DiasReparacion.HasValue?m.DiasReparacion.Value.ToString("0.0",CultureInfo.InvariantCulture)+" días":"Sin datos","Entre inicio y cierre de la orden"},
   new(){"Órdenes","No realizadas",m.NoRealizadas.ToString(),"Reportadas por el técnico responsable"},
   new(){"Órdenes","Pendientes a la fecha de consulta",m.Pendientes.ToString(),$"{m.Atrasadas} con fecha anterior a hoy"},
   new(){"Costos","Preventivo",C(m.CostoPreventivo),"Órdenes finalizadas en el período"},new(){"Costos","Correctivo",C(m.CostoCorrectivo),"Órdenes finalizadas en el período"},new(){"Costos","Total",C(m.Costo),""},
   new(){"Activos","Disponibilidad registrada",P(m.Disponibilidad),$"{m.Operativos} operativos de {m.Equipos} vigentes, a la fecha de consulta"},
   new(){"Activos","Cobertura de planes preventivos",P(m.CoberturaPlan),$"{m.ConPlan} de {m.Equipos} vigentes"}
  };
  if(m.ControlesVisibles){f.Add(["Controles técnicos","Realizados",m.Controles.ToString(),$"{m.Conformes} conformes · {m.NoConformes} no conformes"]);f.Add(["Controles técnicos","Calibración vigente",P(m.CoberturaCalibracion),$"{m.CalibracionVigente} de {m.RequierenCalibracion} activos que la requieren"]);}
  if(m.EventosVisibles)f.Add(["Tecnovigilancia","Eventos registrados",m.EventosRegistrados.ToString(),$"{m.EventosCerrados} cerrados en el período · {m.EventosAbiertos} abiertos a la fecha"]);
  if(m.TicketsVisibles){f.Add(["Mesa de servicios","Solicitudes recibidas",m.Solicitudes.ToString(),$"{m.SolicitudesAbiertas} abiertas a la fecha"]);f.Add(["Mesa de servicios","Resueltas dentro del plazo",P(m.CumplimientoSolicitudes),$"{m.ResueltasATiempo} de {m.Resueltas} resueltas"]);f.Add(["Mesa de servicios","Tiempo medio de solución",m.HorasSolucion.HasValue?m.HorasSolucion.Value.ToString("0.0",CultureInfo.InvariantCulture)+" h":"Sin datos","Desde la radicación, en horas continuas"]);}
  f.AddRange(m.Meses.Select(x=>new List<string>{"Mes",x.Nombre,(x.Preventivos+x.Correctivos)+" finalizadas",$"{x.Preventivos} preventivas · {x.Correctivos} correctivas · {C(x.Costo)}"}));
  f.AddRange(m.Tecnicos.Select(x=>new List<string>{"Responsable",x.Nombre,x.Finalizadas+" finalizadas",$"{x.Preventivas} preventivas · {x.Correctivas} correctivas · {x.Pendientes} pendientes"}));
  f.AddRange(m.Reincidentes.Select(x=>new List<string>{"Activo reincidente",x.Codigo+" · "+x.Nombre,x.Correctivos+" correctivos",C(x.Costo)}));
  return(["Grupo","Indicador","Resultado","Detalle"],f);
 }
}
