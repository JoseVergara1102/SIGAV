using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Models.Navegacion;
using Sigav.Security;
using Sigav.Services.ActivoFijo;
using Sigav.Services.TalentoHumano;
namespace Sigav.Areas.ActivoFijo.Controllers;
// Calendario, listado, planes preventivos y programación de varios equipos.
public partial class MantenimientosController
{
 private const int PorPagina=15;
 private static readonly string[] Vistas=["mes","semana","lista"];
 private static bool ResponsableValido(string? r)=>string.IsNullOrEmpty(r)||r is "mias" or "sin"||r.Length>1&&r[0] is 'u' or 'p'&&int.TryParse(r.AsSpan(1),out _);
 private bool FiltroValido(FiltroMantenimientos f)=>ModelState.IsValid&&(f.Tipo==null||Enum.IsDefined(f.Tipo.Value))&&(f.Estado==null||Enum.IsDefined(f.Estado.Value))&&ResponsableValido(f.Responsable);
 private IQueryable<AfMantenimiento> Consulta(FiltroMantenimientos f)
 {
  var q=Db.AfMantenimientos.AsNoTracking().Where(o=>(f.EquipoId==null||o.EquipoId==f.EquipoId)&&(f.UbicacionId==null||o.Equipo.UbicacionId==f.UbicacionId)&&(f.Tipo==null||o.Tipo==f.Tipo)&&(f.Estado==null||o.Estado==f.Estado));
  if(f.Responsable=="mias")q=q.Where(o=>o.UsuarioTecnicoId==Nav.UsuarioId||o.UsuarioTecnicoId==null&&o.RegistradoPorId==Nav.UsuarioId);
  else if(f.Responsable=="sin")q=q.Where(o=>o.UsuarioTecnicoId==null&&o.ProveedorId==null);
  else if(f.Responsable?.Length>1){var id=int.Parse(f.Responsable[1..]);q=f.Responsable[0]=='u'?q.Where(o=>o.UsuarioTecnicoId==id):q.Where(o=>o.ProveedorId==id);}
  if(!string.IsNullOrWhiteSpace(f.Q))
  {
   var texto=f.Q.Trim();var numero=int.TryParse(texto.StartsWith("MT-",StringComparison.OrdinalIgnoreCase)?texto[3..]:texto,out var n)?n:0;
   q=q.Where(o=>o.Id==numero||o.Equipo.Nombre.Contains(texto)||o.Equipo.Codigo.Contains(texto)||o.Equipo.Serie!.Contains(texto)||o.Tecnico.Contains(texto)||o.Descripcion.Contains(texto)||o.Equipo.Ubicacion.Nombre.Contains(texto));
  }
  return q;
 }
 private static IQueryable<AfMantenimiento> Abiertas(IQueryable<AfMantenimiento> q)=>q.Where(o=>o.Estado==EstadoMantenimientoAf.Programado||o.Estado==EstadoMantenimientoAf.EnCurso);
 private static Task<List<SeguimientoTecnicoAf>> Carga(IQueryable<AfMantenimiento> q)=>Abiertas(q).GroupBy(o=>new{o.UsuarioTecnicoId,o.Tecnico}).Select(g=>new SeguimientoTecnicoAf{UsuarioId=g.Key.UsuarioTecnicoId,Nombre=g.Key.Tecnico,Pendientes=g.Count(),SinRecibir=g.Count(o=>o.UsuarioTecnicoId!=null&&o.RecepcionTecnico==null),EnCurso=g.Count(o=>o.Estado==EstadoMantenimientoAf.EnCurso),Vencidas=g.Count(o=>o.Programada<ActivoFijoService.Hoy)}).OrderByDescending(t=>t.Vencidas).ThenByDescending(t=>t.Pendientes).ThenBy(t=>t.Nombre).ToListAsync();
 /// <summary>Responsables para filtrar: los que se pueden asignar hoy y los que ya tienen órdenes.</summary>
 private async Task<List<ResponsableMantenimientoAf>> ResponsablesFiltro()
 {
  var lista=await Af.ResponsablesProgramacion();
  var conOrdenes=await Db.AfMantenimientos.AsNoTracking().Where(o=>o.UsuarioTecnicoId!=null||o.ProveedorId!=null).Select(o=>new{o.UsuarioTecnicoId,o.ProveedorId,Proveedor=o.Proveedor!.Nombre,o.Tecnico}).Distinct().ToListAsync();
  return lista.Concat(conOrdenes.Select(o=>o.UsuarioTecnicoId!=null?new ResponsableMantenimientoAf("u"+o.UsuarioTecnicoId,o.Tecnico,o.UsuarioTecnicoId,null):new("p"+o.ProveedorId,o.Proveedor??o.Tecnico,null,o.ProveedorId))).DistinctBy(r=>r.Valor).OrderBy(r=>r.ProveedorId!=null).ThenBy(r=>r.Nombre).ToList();
 }
 private static DateOnly Lunes(DateOnly d)=>d.AddDays(-(((int)d.DayOfWeek+6)%7));
 [HttpGet]public async Task<IActionResult> Agenda([FromQuery]FiltroMantenimientos filtro,int? anio,int? mes,DateOnly? dia,string vista="mes")
 {
  if(!FiltroValido(filtro)||!Vistas.Contains(vista))return BadRequest();
  var hoy=ActivoFijoService.Hoy;var a=anio??dia?.Year??hoy.Year;var mm=mes??dia?.Month??hoy.Month;
  if(a is <2000 or >2099||mm is <1 or >12)throw new ReglaThException("Selecciona un mes entre los años 2000 y 2099.");
  // El día elegido manda en la semana; al cambiar año o mes en los filtros se conserva solo si pertenece a ese mes.
  var ancla=dia is{} d&&d.Year==a&&d.Month==mm?d:a==hoy.Year&&mm==hoy.Month?hoy:new DateOnly(a,mm,1);
  var inicioMes=new DateOnly(a,mm,1);var periodoInicio=vista=="semana"?Lunes(ancla):inicioMes;var periodoFin=vista=="semana"?periodoInicio.AddDays(7):inicioMes.AddMonths(1);
  var inicio=vista=="mes"?Lunes(inicioMes):periodoInicio;var fin=vista=="mes"?Lunes(periodoFin.AddDays(-1)).AddDays(7):periodoFin;
  var alcance=Consulta(filtro);var ordenes=alcance.Where(o=>o.Programada>=inicio&&o.Programada<fin);var periodo=alcance.Where(o=>o.Programada>=periodoInicio&&o.Programada<periodoFin);
  var vencidas=Abiertas(alcance).Where(o=>o.Programada<hoy);
  var texto=filtro.Q?.Trim();
  // Planes y controles no tienen responsable ni estado de orden: se ocultan cuando el filtro solo aplica a órdenes.
  var soloOrdenes=filtro.Estado.HasValue||!string.IsNullOrEmpty(filtro.Responsable)||filtro.Tipo==TipoMantenimientoAf.Correctivo;
  var planes=Db.AfPlanes.AsNoTracking().Include(p=>p.Equipo).Where(p=>!soloOrdenes&&p.Activo&&p.Equipo.Activo&&p.Equipo.Estado!=EstadoEquipo.Baja&&p.ProximaFecha>=inicio&&p.ProximaFecha<fin&&(filtro.EquipoId==null||p.EquipoId==filtro.EquipoId)&&(filtro.UbicacionId==null||p.Equipo.UbicacionId==filtro.UbicacionId)&&(string.IsNullOrEmpty(texto)||p.Nombre.Contains(texto)||p.Equipo.Nombre.Contains(texto)||p.Equipo.Codigo.Contains(texto))&&!Db.AfMantenimientos.Any(o=>o.PlanId==p.Id&&(o.Estado==EstadoMantenimientoAf.Programado||o.Estado==EstadoMantenimientoAf.EnCurso)));
  var verControles=!soloOrdenes&&filtro.Tipo==null&&await Nav.PuedeAsync("af.sistemas.controles");
  var controles=Db.AfControles.AsNoTracking().Include(c=>c.Equipo).Where(c=>verControles&&!c.Anulado&&c.ProximaFecha>=inicio&&c.ProximaFecha<fin&&c.Equipo.Estado!=EstadoEquipo.Baja&&(filtro.EquipoId==null||c.EquipoId==filtro.EquipoId)&&(filtro.UbicacionId==null||c.Equipo.UbicacionId==filtro.UbicacionId)&&(string.IsNullOrEmpty(texto)||c.Equipo.Nombre.Contains(texto)||c.Equipo.Codigo.Contains(texto))&&!Db.AfControles.Any(n=>n.EquipoId==c.EquipoId&&n.Tipo==c.Tipo&&!n.Anulado&&(n.Fecha>c.Fecha||n.Fecha==c.Fecha&&n.Id>c.Id)));
  await Opciones();
  return View(new AgendaSistemas{
   Filtro=filtro,Vista=vista,Dia=ancla,Mes=inicioMes,Inicio=inicio,Fin=fin,PeriodoInicio=periodoInicio,PeriodoFin=periodoFin,EquipoId=filtro.EquipoId,UbicacionId=filtro.UbicacionId,
   EstadosMes=await periodo.GroupBy(o=>o.Estado).Select(g=>new{Estado=g.Key,Total=g.Count()}).ToDictionaryAsync(g=>g.Estado,g=>g.Total),Carga=await Carga(periodo),Responsables=await ResponsablesFiltro(),
   TotalVencidas=await vencidas.CountAsync(),Vencidas=await vencidas.Include(o=>o.Equipo).ThenInclude(e=>e.Ubicacion).OrderBy(o=>o.Programada).ThenBy(o=>o.Id).Take(20).ToListAsync(),
   TotalOrdenes=await ordenes.CountAsync(),Ordenes=await ordenes.Include(o=>o.Equipo).ThenInclude(e=>e.Ubicacion).OrderBy(o=>o.Programada).ThenBy(o=>o.Id).Take(1000).ToListAsync(),
   TotalPlanes=await planes.CountAsync(),Planes=await planes.OrderBy(p=>p.ProximaFecha).ThenBy(p=>p.Id).Take(1000).ToListAsync(),
   TotalControles=await controles.CountAsync(),Controles=await controles.OrderBy(c=>c.ProximaFecha).Take(1000).ToListAsync()});
 }
 [HttpGet]public async Task<IActionResult> Index([FromQuery]FiltroMantenimientos filtro,bool? misOrdenes=null,int? tecnicoId=null,string? seguimiento=null,DateOnly? desde=null,DateOnly? hasta=null,string? orden=null,int pagina=1)
 {
  if(!FiltroValido(filtro)||!SeguimientoValido(seguimiento)||orden is not (null or "" or "recientes"))return BadRequest();
  var supervisor=await Af.CoordinaMantenimientos();
  var propias=misOrdenes??(Af.EspecialidadNombre=="Sistemas"?await Nav.EsAuxiliarSistemasAsync():!supervisor);
  if(!supervisor)tecnicoId=null;
  var alcance=Alcance(filtro,propias,null,desde,hasta);
  if(supervisor){ViewBag.CargaTecnicos=await Carga(alcance);ViewBag.Responsables=new SelectList((await ResponsablesFiltro()).Where(r=>r.UsuarioId!=null),"UsuarioId","Nombre",tecnicoId);}
  if(tecnicoId.HasValue)alcance=alcance.Where(o=>o.UsuarioTecnicoId==tecnicoId);
  ViewBag.Pendientes=await Abiertas(alcance).CountAsync();ViewBag.EnCurso=await alcance.CountAsync(o=>o.Estado==EstadoMantenimientoAf.EnCurso);
  ViewBag.SinRecibir=await Seguir(alcance,"sinrecibir").CountAsync();ViewBag.Vencidas=await Seguir(alcance,"vencidas").CountAsync();ViewBag.Semana=await Seguir(alcance,"semana").CountAsync();
  var consulta=Seguir(filtro.Estado.HasValue?alcance.Where(o=>o.Estado==filtro.Estado):alcance,seguimiento);
  var total=await consulta.CountAsync();var paginas=Math.Max(1,(int)Math.Ceiling(total/(double)PorPagina));pagina=Math.Clamp(pagina,1,paginas);
  var ruta=filtro.Ruta();ruta["misOrdenes"]=propias?"true":"false";
  foreach(var (clave,valor) in new[]{("tecnicoId",tecnicoId?.ToString()),("seguimiento",seguimiento),("desde",desde?.ToString("yyyy-MM-dd")),("hasta",hasta?.ToString("yyyy-MM-dd")),("orden",orden)})if(!string.IsNullOrEmpty(valor))ruta[clave]=valor;
  ViewBag.Ruta=ruta;ViewBag.Filtro=filtro;ViewBag.Desde=desde;ViewBag.Hasta=hasta;ViewBag.Orden=orden;
  ViewBag.Total=total;ViewBag.Pagina=pagina;ViewBag.Paginas=paginas;ViewBag.MisOrdenes=propias;ViewBag.Supervisor=supervisor;ViewBag.TecnicoId=tecnicoId;ViewBag.Seguimiento=seguimiento;ViewBag.Estado=filtro.Estado;ViewBag.EquipoId=filtro.EquipoId;
  var planes=await Db.AfPlanes.AsNoTracking().Include(p=>p.Equipo).Where(p=>filtro.EquipoId==null||p.EquipoId==filtro.EquipoId).OrderByDescending(p=>p.Activo).ThenBy(p=>p.ProximaFecha).Take(500).ToListAsync();ViewBag.Planes=planes;
  var pendientes=await Abiertas(Db.AfMantenimientos.AsNoTracking()).Where(o=>o.PlanId!=null).Select(o=>new{o.PlanId,o.Id}).ToListAsync();ViewBag.PlanesConOrden=pendientes.GroupBy(o=>o.PlanId!.Value).ToDictionary(g=>g.Key,g=>g.Min(o=>o.Id));
  var horizonte=await Db.ParametrosSistema.Select(p=>p.HorizontePreventivosDias).SingleAsync();ViewBag.Horizonte=horizonte;
  ViewBag.ResponsablesAsignar=await Af.ResponsablesProgramacion();ViewBag.PlanesPorGenerar=planes.Count(p=>p.Activo&&p.Equipo.Activo&&p.Equipo.Estado!=EstadoEquipo.Baja&&p.ProximaFecha<=ActivoFijoService.Hoy.AddDays(horizonte)&&!((Dictionary<int,int>)ViewBag.PlanesConOrden).ContainsKey(p.Id));
  await Opciones();
  return View(await Ordenar(consulta,orden).Include(o=>o.Equipo).ThenInclude(e=>e.Ubicacion).Skip((pagina-1)*PorPagina).Take(PorPagina).ToListAsync());
 }
 private static bool SeguimientoValido(string? s)=>s is null or "" or "vencidas" or "sinrecibir" or "semana";
 // El estado se aplica aparte: los indicadores del encabezado cuentan todos los estados.
 private IQueryable<AfMantenimiento> Alcance(FiltroMantenimientos f,bool propias,int? tecnicoId,DateOnly? desde,DateOnly? hasta)=>Consulta(new(){Q=f.Q,EquipoId=f.EquipoId,UbicacionId=f.UbicacionId,Tipo=f.Tipo,Responsable=f.Responsable}).Where(o=>(!propias||o.UsuarioTecnicoId==Nav.UsuarioId||o.UsuarioTecnicoId==null&&o.RegistradoPorId==Nav.UsuarioId)&&(tecnicoId==null||o.UsuarioTecnicoId==tecnicoId)&&(desde==null||o.Programada>=desde)&&(hasta==null||o.Programada<=hasta));
 private static IQueryable<AfMantenimiento> Seguir(IQueryable<AfMantenimiento> q,string? seguimiento)
 {
  var hoy=ActivoFijoService.Hoy;var limite=hoy.AddDays(7);
  return seguimiento switch{"vencidas"=>Abiertas(q).Where(o=>o.Programada<hoy),"sinrecibir"=>Abiertas(q).Where(o=>o.UsuarioTecnicoId!=null&&o.RecepcionTecnico==null),"semana"=>Abiertas(q).Where(o=>o.Programada>=hoy&&o.Programada<=limite),_=>q};
 }
 // Primero lo pendiente, de la fecha más antigua a la más lejana; después lo cerrado, de lo más reciente a lo más antiguo.
 private static IQueryable<AfMantenimiento> Ordenar(IQueryable<AfMantenimiento> q,string? orden)=>orden=="recientes"?q.OrderByDescending(o=>o.Id)
  :q.OrderBy(o=>o.Estado==EstadoMantenimientoAf.Programado||o.Estado==EstadoMantenimientoAf.EnCurso?0:1).ThenBy(o=>o.Estado==EstadoMantenimientoAf.Programado||o.Estado==EstadoMantenimientoAf.EnCurso?o.Programada:DateOnly.MaxValue).ThenByDescending(o=>o.Programada).ThenByDescending(o=>o.Id);
 private async Task<ReporteInstitucional?> ReporteCronograma(FiltroMantenimientos filtro,bool misOrdenes,int? tecnicoId,string? seguimiento,DateOnly? desde,DateOnly? hasta)
 {
  if(!FiltroValido(filtro)||!SeguimientoValido(seguimiento))return null;
  if(!await Af.CoordinaMantenimientos())tecnicoId=null;
  var q=Seguir(Alcance(filtro,misOrdenes,tecnicoId,desde,hasta),seguimiento);if(filtro.Estado.HasValue)q=q.Where(o=>o.Estado==filtro.Estado);
  var total=await q.CountAsync();var filas=await q.Include(o=>o.Equipo).ThenInclude(e=>e.Ubicacion).OrderBy(o=>o.Programada).ThenBy(o=>o.Id).Take(5000).ToListAsync();
  var r=await Reporte("Cronograma de mantenimientos",desde.HasValue||hasta.HasValue?$"{(desde.HasValue?"Desde "+desde.Value.ToString("dd/MM/yyyy"):"")} {(hasta.HasValue?"hasta "+hasta.Value.ToString("dd/MM/yyyy"):"")}".Trim():"Todas las fechas");
  r.Columnas=["Orden","Fecha","Equipo","Ubicación","Tipo","Responsable","Estado","Cierre"];
  r.Filas=filas.Select(o=>new List<string>{$"MT-{o.Id:D6}",o.Programada.ToString("dd/MM/yyyy"),o.Equipo.Codigo+" · "+o.Equipo.Nombre,o.Equipo.Ubicacion.Nombre,o.Tipo.ToString(),o.Tecnico,TextosAf.Orden(o.Estado),o.Cierre?.ToString("dd/MM/yyyy")??""}).ToList();
  r.Nota=total>filas.Count?$"Se incluyen las primeras {filas.Count} de {total} órdenes. Reduce el periodo para obtener el resto.":$"{total} órdenes según los filtros aplicados.";return r;
 }
 [HttpGet,Permiso(AccionPermiso.Imprimir)]public async Task<IActionResult> ImprimirCronograma([FromQuery]FiltroMantenimientos filtro,bool misOrdenes=false,int? tecnicoId=null,string? seguimiento=null,DateOnly? desde=null,DateOnly? hasta=null)=>await ReporteCronograma(filtro,misOrdenes,tecnicoId,seguimiento,desde,hasta) is{} r?Imprimir(r):BadRequest();
 [HttpGet,Permiso(AccionPermiso.Exportar)]public async Task<IActionResult> Exportar([FromQuery]FiltroMantenimientos filtro,bool misOrdenes=false,int? tecnicoId=null,string? seguimiento=null,DateOnly? desde=null,DateOnly? hasta=null)=>await ReporteCronograma(filtro,misOrdenes,tecnicoId,seguimiento,desde,hasta) is{} r?await Excel(r,"Cronograma-mantenimientos"):BadRequest();
 [HttpPost,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Reprogramar(int id,string version,DateOnly fecha,string motivo,string? tecnico,string? regresar=null)
 {
  var r=await Ejecutar(()=>Af.GestionarProgramacion(id,version,fecha,motivo,tecnico),$"MT-{id:D6} reprogramada para el {fecha:dd/MM/yyyy}; motivo y asignación conservados en la hoja de vida.",nameof(Detalle),new{id});
  return Url.IsLocalUrl(regresar)?LocalRedirect(regresar!):r;
 }
 private async Task Pendientes(int? equipoId)
 {
  if(equipoId>0)ViewBag.OrdenesEquipo=await Abiertas(Db.AfMantenimientos.AsNoTracking()).Where(o=>o.EquipoId==equipoId).OrderBy(o=>o.Programada).Take(5).ToListAsync();
 }
 // Planes preventivos
 [HttpGet]public async Task<IActionResult> PlanPreventivo(int id)
 {
  var plan=await Db.AfPlanes.AsNoTracking().Include(p=>p.Equipo).ThenInclude(e=>e.Ubicacion).SingleOrDefaultAsync(p=>p.Id==id);if(plan==null)return NotFound();
  var ordenes=await Db.AfMantenimientos.AsNoTracking().Where(o=>o.PlanId==id).OrderByDescending(o=>o.Programada).ThenByDescending(o=>o.Id).Take(50).ToListAsync();
  return View(new PlanMantenimientoVista{Plan=plan,Ordenes=ordenes,Pendiente=ordenes.FirstOrDefault(o=>o.Estado is EstadoMantenimientoAf.Programado or EstadoMantenimientoAf.EnCurso),Responsables=await Af.ResponsablesProgramacion()});
 }
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> EditarPlan(int id,string version,[Bind("Nombre,FrecuenciaMeses,ProximaFecha,Actividades")]AfPlanMantenimiento x)=>Ejecutar(()=>Af.EditarPlan(id,version,x),"Plan preventivo actualizado. Las órdenes ya creadas conservan sus actividades.",nameof(PlanPreventivo),new{id});
 [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> OrdenPlan(int id,DateOnly fecha,string? responsable)
 {
  try{var orden=await Af.OrdenDesdePlan(id,fecha,responsable);TempData["Mensaje"]="Orden creada a partir del plan preventivo.";return RedirectToAction(nameof(Detalle),new{id=orden});}
  catch(Exception ex)when(Controlado(ex)){Error(ex);TempData["Error"]=ViewData["Error"];return RedirectToAction(nameof(PlanPreventivo),new{id});}
 }
 [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Generar(string? tecnico,int? equipoId,int? usuarioTecnicoId=null,string? responsable=null,bool elegido=false)
 {
  try
  {
   var total=await Af.GenerarOrdenes(tecnico,equipoId,usuarioTecnicoId,elegido?await Af.ResolverResponsable(responsable):null);
   TempData["Mensaje"]=total==0?"No había planes por generar dentro del horizonte configurado.":$"{total} {(total==1?"orden preventiva generada":"órdenes preventivas generadas")}, sin duplicar las pendientes.";
  }
  catch(Exception ex)when(Controlado(ex)){Error(ex);TempData["Error"]=ViewData["Error"];}
  return RedirectToAction(nameof(Index));
 }
 // Programación de varios equipos
 private async Task<ProgramacionMasivaVista> VistaMasiva(ProgramacionMasivaEntrada x)
 {
  var q=Db.AfEquipos.AsNoTracking().Where(e=>e.Activo&&e.Estado!=EstadoEquipo.Baja);
  return new(){Entrada=x,TotalEquipos=await q.CountAsync(),Responsables=await Af.ResponsablesProgramacion(),
   Equipos=await q.OrderBy(e=>e.Ubicacion.Nombre).ThenBy(e=>e.Nombre).ThenBy(e=>e.Id).Take(2000).Select(e=>new EquipoProgramableAf{Id=e.Id,Codigo=e.Codigo,Nombre=e.Nombre,Categoria=e.Categoria.Nombre,Ubicacion=e.Ubicacion.Nombre,
    Ultimo=Db.AfMantenimientos.Where(o=>o.EquipoId==e.Id&&o.Tipo==TipoMantenimientoAf.Preventivo&&o.Estado==EstadoMantenimientoAf.Finalizado).Max(o=>o.Cierre),
    Pendiente=Db.AfMantenimientos.Where(o=>o.EquipoId==e.Id&&o.Tipo==TipoMantenimientoAf.Preventivo&&(o.Estado==EstadoMantenimientoAf.Programado||o.Estado==EstadoMantenimientoAf.EnCurso)).Min(o=>(DateOnly?)o.Programada),
    ConPlan=Db.AfPlanes.Any(p=>p.EquipoId==e.Id&&p.Activo)}).ToListAsync()};
 }
 [HttpGet,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Masiva(DateOnly? fecha)=>View(await VistaMasiva(new(){Fecha=fecha>=ActivoFijoService.Hoy?fecha:ActivoFijoService.Hoy,Descripcion="Mantenimiento preventivo",NombrePlan="Mantenimiento preventivo"}));
 [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Masiva(ProgramacionMasivaEntrada x,bool confirmar=false)
 {
  DistribucionMasivaAf? distribucion=null;
  if(ModelState.IsValid)try
  {
   if(confirmar)
   {
    var r=await Af.ProgramarMasivo(x);TempData["Mensaje"]=$"{r.Filas.Count} mantenimientos programados entre el {r.Filas[0].Fecha:dd/MM/yyyy} y el {r.Filas[^1].Fecha:dd/MM/yyyy}."+(r.Omitidos.Count>0?$" Se omitieron {r.Omitidos.Count} equipos que ya tenían un preventivo pendiente.":"");
    return RedirectToAction(nameof(Agenda),new{dia=r.Filas[0].Fecha.ToString("yyyy-MM-dd")});
   }
   distribucion=await Af.DistribuirMasivo(x);
  }
  catch(Exception ex)when(Controlado(ex)){Error(ex);Db.ChangeTracker.Clear();}
  var vista=await VistaMasiva(x);vista.Distribucion=distribucion;return View(vista);
 }
}
