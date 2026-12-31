using Microsoft.EntityFrameworkCore;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Data;
using Sigav.Services.TalentoHumano;
namespace Sigav.Services.ActivoFijo;

public class PanelSistemasService(SigavSeguridadContext db,NavegacionService nav)
{
 public async Task<PanelSistemas> Consultar()
 {
  var hoy=ActivoFijoService.Hoy;var limite=hoy.AddDays((await nav.ParametrosAsync()).DiasVencimientosActivos);var desde=hoy.AddDays(-89);var inicio=RelojTh.Inicio(desde);var manana=RelojTh.Inicio(hoy.AddDays(1));
  var m=new PanelSistemas{Hoy=hoy,Desde=desde,Consultado=ActivoFijoService.Ahora,
   InventarioVisible=await nav.PuedeAsync("af.sistemas.inventario"),MantenimientoVisible=await nav.PuedeAsync("af.sistemas.mantenimientos"),
   IncidenciasVisibles=await nav.PuedeAsync("af.sistemas.incidencias"),LicenciasVisibles=await nav.PuedeAsync("af.sistemas.licencias"),
   ConteosVisibles=await nav.PuedeAsync("af.sistemas.conteos"),DocumentosVisibles=await nav.PuedeAsync("af.sistemas.documentos"),BajasVisibles=await nav.PuedeAsync("af.sistemas.bajas")};
  var equipos=db.AfEquipos.AsNoTracking().Where(e=>e.Activo&&e.Estado!=EstadoEquipo.Baja);
  if(m.InventarioVisible)
  {
   m.PorEstado=await db.AfEquipos.Where(e=>e.Activo).GroupBy(e=>e.Estado).Select(g=>new{g.Key,Total=g.Count()}).ToDictionaryAsync(g=>g.Key,g=>g.Total);
   var a=await equipos.GroupBy(e=>1).Select(g=>new{Total=g.Count(),Costo=g.Sum(e=>e.Costo),Criticos=g.Count(e=>e.Criticidad==CriticidadEquipo.Alta&&(e.Estado==EstadoEquipo.FueraServicio||e.Estado==EstadoEquipo.EnMantenimiento)),SinSerie=g.Count(e=>e.Serie==null||e.Serie==""),SinCosto=g.Count(e=>e.Costo==0),SinGarantia=g.Count(e=>e.GarantiaHasta==null),SinResponsable=g.Count(e=>e.ResponsableId==null&&e.ResponsableGenerico==null),GarantiasProximas=g.Count(e=>e.GarantiaHasta>=hoy&&e.GarantiaHasta<=limite),GarantiasVencidas=g.Count(e=>e.GarantiaHasta<hoy),Altas=g.Count(e=>e.FechaRegistro>=inicio&&e.FechaRegistro<manana)}).SingleOrDefaultAsync();
   if(a!=null){m.Total=a.Total;m.Inversion=a.Costo;m.CriticosNoOperativos=a.Criticos;m.SinSerie=a.SinSerie;m.SinCosto=a.SinCosto;m.SinGarantia=a.SinGarantia;m.SinResponsable=a.SinResponsable;m.GarantiasProximas=a.GarantiasProximas;m.GarantiasVencidas=a.GarantiasVencidas;m.Altas90Dias=a.Altas;}
   m.Teclados=await equipos.CountAsync(e=>e.ManejaTeclado);m.Mouse=await equipos.CountAsync(e=>e.ManejaMouse);
   var monitores=equipos.Where(e=>e.MonitorMarca!=null||e.MonitorModelo!=null||e.MonitorSerie!=null||e.MonitorTamano!=null||e.MonitorResolucion!=null||e.MonitorConexion!=null||e.MonitorObservaciones!=null);
   m.Monitores=await monitores.CountAsync();m.MonitoresSinSerie=await monitores.CountAsync(e=>e.MonitorSerie==null||e.MonitorSerie=="");
   var antivirus=equipos.Where(e=>e.Categoria.Nombre=="Computador de escritorio"||e.Categoria.Nombre=="Portátil"||e.Categoria.Nombre=="Servidor"||e.Categoria.Nombre=="Equipo virtual");
   m.EquiposAntivirus=await antivirus.CountAsync();m.ConAntivirus=await antivirus.CountAsync(e=>e.AntivirusInstalado==true);m.SinAntivirus=await antivirus.CountAsync(e=>e.AntivirusInstalado==false);
   m.Responsables=await equipos.Where(e=>e.ResponsableId!=null).GroupBy(e=>new{e.ResponsableId,e.Responsable!.Nombres,e.Responsable.Apellidos}).OrderByDescending(g=>g.Count()).ThenBy(g=>g.Key.Nombres).ThenBy(g=>g.Key.Apellidos).Select(g=>new DistribucionPanelAf(g.Key.Nombres+" "+g.Key.Apellidos,g.Count(),g.Key.ResponsableId!.Value)).ToListAsync();
   m.CustodiosInactivos=await equipos.CountAsync(e=>e.ResponsableId!=null&&!e.Responsable!.Activo);
   m.Categorias=await equipos.GroupBy(e=>new{e.CategoriaId,e.Categoria.Nombre}).OrderByDescending(g=>g.Count()).ThenBy(g=>g.Key.Nombre).Select(g=>new DistribucionPanelAf(g.Key.Nombre,g.Count(),g.Key.CategoriaId)).ToListAsync();
   m.Ubicaciones=await equipos.GroupBy(e=>new{e.UbicacionId,e.Ubicacion.Nombre,Sede=e.Ubicacion.Dependencia.Sede.Nombre,Dependencia=e.Ubicacion.Dependencia.Nombre}).OrderByDescending(g=>g.Count()).ThenBy(g=>g.Key.Nombre).ThenBy(g=>g.Key.UbicacionId).Select(g=>new DistribucionPanelAf(g.Key.Sede+" · "+g.Key.Dependencia+" · "+g.Key.Nombre,g.Count(),g.Key.UbicacionId)).ToListAsync();
   m.EquiposPrioritarios=await equipos.Include(e=>e.Ubicacion).ThenInclude(u=>u.Dependencia).ThenInclude(d=>d.Sede).Where(e=>e.Estado==EstadoEquipo.FueraServicio||e.Criticidad==CriticidadEquipo.Alta&&e.Estado==EstadoEquipo.EnMantenimiento).OrderBy(e=>e.Criticidad==CriticidadEquipo.Alta?0:e.Criticidad==CriticidadEquipo.Media?1:2).ThenBy(e=>e.Estado==EstadoEquipo.FueraServicio?0:1).ThenBy(e=>e.Codigo).Take(5).ToListAsync();
   m.Garantias=await equipos.Where(e=>e.GarantiaHasta>=hoy&&e.GarantiaHasta<=limite).OrderBy(e=>e.GarantiaHasta).ThenBy(e=>e.Codigo).Take(5).ToListAsync();
   if(m.CriticosNoOperativos>0)m.Alertas.Add(new("danger","Equipos críticos no operativos","Activos de criticidad alta fuera de servicio o en mantenimiento.",m.CriticosNoOperativos,"Equipos"));
   if(m.CustodiosInactivos>0)m.Alertas.Add(new("warning","Revisar responsables","Equipos cuya custodia está asociada a un colaborador inactivo.",m.CustodiosInactivos,"Equipos"));
  }
  if(m.MantenimientoVisible)
  {
   var inicioMes=new DateOnly(hoy.Year,hoy.Month,1);var finMes=inicioMes.AddMonths(1);
   var cronograma=db.AfMantenimientos.Where(o=>o.Programada>=inicioMes&&o.Programada<finMes&&o.Estado!=EstadoMantenimientoAf.Cancelado);
   m.ProgramadosMes=await cronograma.CountAsync();m.FinalizadosProgramacionMes=await cronograma.CountAsync(o=>o.Estado==EstadoMantenimientoAf.Finalizado);m.CierresMes=await db.AfMantenimientos.CountAsync(o=>o.Estado==EstadoMantenimientoAf.Finalizado&&o.Cierre>=inicioMes&&o.Cierre<=hoy);
   var ordenes=db.AfMantenimientos.AsNoTracking();
   var a=await ordenes.GroupBy(o=>1).Select(g=>new{Pendientes=g.Count(o=>o.Estado==EstadoMantenimientoAf.Programado||o.Estado==EstadoMantenimientoAf.EnCurso),Vencidas=g.Count(o=>o.Estado==EstadoMantenimientoAf.Programado&&o.Programada<hoy),EnCurso=g.Count(o=>o.Estado==EstadoMantenimientoAf.EnCurso),Cerradas=g.Count(o=>o.Estado==EstadoMantenimientoAf.Finalizado&&o.Cierre>=desde&&o.Cierre<=hoy),Costo=g.Sum(o=>o.Estado==EstadoMantenimientoAf.Finalizado&&o.Cierre>=desde&&o.Cierre<=hoy?o.Costo:0)}).SingleOrDefaultAsync();
   if(a!=null){m.OrdenesPendientes=a.Pendientes;m.OrdenesVencidas=a.Vencidas;m.OrdenesEnCurso=a.EnCurso;m.Mantenimientos90Dias=a.Cerradas;m.Costo90Dias=a.Costo;}
   var planes=db.AfPlanes.Where(p=>p.Activo&&p.Equipo.Activo&&p.Equipo.Estado!=EstadoEquipo.Baja);
   if(m.InventarioVisible)m.ConPlan=await equipos.CountAsync(e=>planes.Any(p=>p.EquipoId==e.Id));
   m.PlanesVencidosSinOrden=await planes.CountAsync(p=>p.ProximaFecha<hoy&&!db.AfMantenimientos.Any(o=>o.PlanId==p.Id&&(o.Estado==EstadoMantenimientoAf.Programado||o.Estado==EstadoMantenimientoAf.EnCurso)));
   m.Ordenes=await ordenes.Include(o=>o.Equipo).Where(o=>o.Estado==EstadoMantenimientoAf.Programado&&o.Programada<=limite).OrderBy(o=>o.Programada).ThenBy(o=>o.Id).Take(5).ToListAsync();
   if(m.OrdenesVencidas>0)m.Alertas.Add(new("danger","Mantenimientos sin iniciar","Órdenes programadas para fechas anteriores a hoy.",m.OrdenesVencidas,"Mantenimientos"));
   if(m.PlanesVencidosSinOrden>0)m.Alertas.Add(new("warning","Preventivos por programar","Planes vencidos que aún no tienen una orden programada o en curso.",m.PlanesVencidosSinOrden,"Mantenimientos"));
  }
  if(m.IncidenciasVisibles)
  {
   var casos=db.AfIncidencias.AsNoTracking().Where(i=>i.Estado==EstadoIncidenciaAf.Abierta||i.Estado==EstadoIncidenciaAf.EnAtencion);
   var a=await casos.GroupBy(i=>1).Select(g=>new{Total=g.Count(),Altas=g.Count(i=>i.Prioridad==CriticidadEquipo.Alta),SinTecnico=g.Count(i=>i.Tecnico==null||i.Tecnico=="")}).SingleOrDefaultAsync();
   if(a!=null){m.IncidenciasAbiertas=a.Total;m.IncidenciasAltas=a.Altas;m.IncidenciasSinTecnico=a.SinTecnico;}
   m.Incidencias=await casos.Include(i=>i.Equipo).OrderBy(i=>i.Prioridad==CriticidadEquipo.Alta?0:i.Prioridad==CriticidadEquipo.Media?1:2).ThenBy(i=>i.Fecha).Take(5).ToListAsync();
   if(m.IncidenciasAltas>0)m.Alertas.Add(new("danger","Soporte de prioridad alta","Incidencias abiertas o en atención que requieren seguimiento prioritario.",m.IncidenciasAltas,"Incidencias"));
  }
  if(m.LicenciasVisibles)
  {
   var licencias=db.AfLicencias.AsNoTracking().Where(l=>l.Activa&&l.Vence!=null);
   m.LicenciasVencidas=await licencias.CountAsync(l=>l.Vence<hoy);m.LicenciasProximas=await licencias.CountAsync(l=>l.Vence>=hoy&&l.Vence<=limite);
   m.InstalacionesVencidas=await db.AfInstalaciones.CountAsync(i=>!i.Retirada&&i.Equipo.Estado!=EstadoEquipo.Baja&&i.Licencia.Activa&&i.Licencia.Vence<hoy);
   m.Licencias=await licencias.Where(l=>l.Vence<=limite).OrderBy(l=>l.Vence).ThenBy(l=>l.Producto).Take(5).ToListAsync();
   if(m.LicenciasVencidas>0)m.Alertas.Add(new("danger","Licencias vencidas","Contratos activos cuya fecha de vencimiento ya pasó. Revisa renovación o retiro.",m.LicenciasVencidas,"Licencias"));
  }
  if(m.ConteosVisibles)
  {
   m.JornadasAbiertas=await db.AfInventarios.CountAsync(i=>i.Estado==EstadoConteoAf.Abierto);
   m.UltimoInventario=await db.AfInventarios.AsNoTracking().Where(i=>i.Estado==EstadoConteoAf.Cerrado).OrderByDescending(i=>i.Cierre).ThenByDescending(i=>i.Id).Select(i=>new JornadaPanelAf{Id=i.Id,Nombre=i.Nombre,Fecha=i.Fecha,Total=db.AfConteos.Count(c=>c.InventarioId==i.Id),NoEncontrados=db.AfConteos.Count(c=>c.InventarioId==i.Id&&c.Resultado==ResultadoConteoAf.NoEncontrado),OtraUbicacion=db.AfConteos.Count(c=>c.InventarioId==i.Id&&c.Resultado==ResultadoConteoAf.Encontrado&&c.UbicacionEncontradaId!=c.UbicacionEsperadaId)}).FirstOrDefaultAsync();
  }
  if(m.DocumentosVisibles&&m.InventarioVisible)m.ConSoportes=await equipos.CountAsync(e=>db.AfAdjuntos.Any(a=>a.EquipoId==e.Id&&!a.Anulado));
  if(m.BajasVisibles){m.BajasPendientes=await db.AfBajas.CountAsync(b=>b.Estado==EstadoBajaAf.Pendiente);if(m.BajasPendientes>0)m.Alertas.Add(new("warning","Bajas por resolver","Solicitudes pendientes de aprobación o rechazo.",m.BajasPendientes,"Bajas"));}
  if(await nav.PuedeAsync("af.sistemas.controles"))m.ControlesVencidos=await db.AfControles.CountAsync(c=>!c.Anulado&&c.Equipo.Estado!=EstadoEquipo.Baja&&c.ProximaFecha<hoy&&!db.AfControles.Any(n=>n.EquipoId==c.EquipoId&&n.Tipo==c.Tipo&&!n.Anulado&&(n.Fecha>c.Fecha||n.Fecha==c.Fecha&&n.Id>c.Id)));
  if(await nav.PuedeAsync("af.sistemas.tecnovigilancia"))m.EventosPendientes=await db.AfEventos.CountAsync(e=>e.Estado!=EstadoEventoAf.Cerrado);
  if(await nav.PuedeAsync("af.sistemas.repuestos"))m.RepuestosEnMinimo=await db.AfRepuestos.CountAsync(r=>r.Activo&&r.Existencia<=r.Minimo);
  if(await nav.PuedeAsync("af.sistemas.contratos"))m.ContratosVencidos=await db.AfContratosServicio.CountAsync(c=>c.Activo&&c.Fin<hoy);
  if(await nav.PuedeAsync("af.sistemas.salidas")){var fuera=await db.AfSalidas.CountAsync(s=>s.Estado==EstadoSalidaAf.Fuera);var vencidas=await db.AfSalidas.CountAsync(s=>s.Estado==EstadoSalidaAf.Fuera&&s.RetornoPrevisto<hoy);if(fuera>0)m.Alertas.Add(new("info","Equipos fuera de la clínica","Salidas a proveedores pendientes de recepción.",fuera,"Salidas"));if(vencidas>0)m.Alertas.Add(new("danger","Retornos externos vencidos","La fecha prevista de regreso ya pasó. Contacta al proveedor.",vencidas,"Salidas"));}
  m.Alertas=m.Alertas.OrderBy(a=>a.Tono=="danger"?0:1).ThenByDescending(a=>a.Cantidad).ToList();return m;
 }
}
