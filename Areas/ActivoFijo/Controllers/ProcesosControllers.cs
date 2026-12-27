using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Data;
using Sigav.Security;
using Sigav.Models.Navegacion;
using Sigav.Services;
using Sigav.Services.ActivoFijo;
using Sigav.Services.TalentoHumano;
namespace Sigav.Areas.ActivoFijo.Controllers;
[Modulo("af.sistemas.movimientos")]
public class MovimientosController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,ILogger<MovimientosController> log):AfController(db,nav,af,r,log)
{
 [HttpGet]public async Task<IActionResult> Index(int? equipoId,int pagina=1){ViewBag.EquipoId=equipoId;ViewBag.Pagina=Math.Clamp(pagina,1,100000);var q=Db.AfMovimientos.AsNoTracking().Include(m=>m.Equipo).Include(m=>m.Usuario).Where(m=>equipoId==null||m.EquipoId==equipoId);ViewBag.Total=await q.CountAsync();return View(await q.OrderByDescending(m=>m.Id).Skip(((int)ViewBag.Pagina-1)*15).Take(15).ToListAsync());}
 [HttpGet,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Registrar(int equipoId){var e=await Af.Equipo(equipoId);ViewBag.Equipo=e;await Opciones();return View(new MovimientoEntrada{EquipoId=e.Id,Version=Convert.ToBase64String(e.Version)});}
 [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Registrar(MovimientoEntrada x){if(ModelState.IsValid)try{await Af.Mover(x);TempData["Mensaje"]="Movimiento registrado con acta e historial.";return RedirectToAction(nameof(Index),new{equipoId=x.EquipoId});}catch(Exception ex)when(Controlado(ex)){Error(ex);}ViewBag.Equipo=await Af.Equipo(x.EquipoId);await Opciones();return View(x);}
 [HttpGet,Permiso(AccionPermiso.Imprimir)]public async Task<IActionResult> Acta(int id){var m=await Db.AfMovimientos.AsNoTracking().Include(m=>m.Equipo).Include(m=>m.Usuario).SingleOrDefaultAsync(m=>m.Id==id);if(m==null)return NotFound();var r=await Reporte("Acta de movimiento de activo",$"ACT-{m.Id:D6} · {m.Tipo} · {m.Equipo.Codigo}");r.Parrafos=[$"Equipo: {m.Equipo.Nombre}. Marca/modelo: {m.Equipo.Marca} {m.Equipo.Modelo}. Serie: {m.Equipo.Serie??"Sin serie"}.",$"Fecha: {RelojTh.Fecha(m.Fecha)}. Registrado por: {m.Usuario.nombre??m.Usuario.usuario}.","Motivo: "+m.Motivo];r.Columnas=["Momento","Estado","Ubicación","Responsable"];foreach(var par in new[]{("Antes",m.Antes),("Después",m.Despues)}){using var json=System.Text.Json.JsonDocument.Parse(par.Item2);string D(string p)=>json.RootElement.TryGetProperty(p,out var v)?v.ToString():"";r.Filas.Add([par.Item1,D("Estado"),D("Ubicacion"),D("Responsable")]);}var aceptacion=await Db.Set<AfAceptacionMovimiento>().AsNoTracking().SingleOrDefaultAsync(a=>a.MovimientoId==id);if(aceptacion!=null){var receptor=await Db.Usuarios.Where(u=>u.idCliente==aceptacion.UsuarioDestinatarioId).Select(u=>u.nombre??u.usuario).SingleAsync();r.Parrafos.Add($"Confirmación autenticada del custodio: {aceptacion.Estado}. Destinatario: {receptor}. Fecha: "+(aceptacion.Respondida.HasValue?RelojTh.Fecha(aceptacion.Respondida.Value):"Pendiente")+". Observaciones: "+aceptacion.Observacion);}else r.Parrafos.Add("Sin confirmación electrónica vinculada a esta acta.");r.Parrafos.Add("Entrega: ____________________    Recibe: ____________________");return Imprimir(r);}
}
[Modulo("af.sistemas.mantenimientos")]
public class MantenimientosController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,ILogger<MantenimientosController> log):AfController(db,nav,af,r,log)
{
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Reprogramar(int id,string version,DateOnly fecha,string motivo,string? tecnico)=>Ejecutar(()=>Af.GestionarProgramacion(id,version,fecha,motivo,tecnico),"Orden reprogramada; motivo y asignación conservados en la hoja de vida.",nameof(Detalle),new{id});
 [HttpPost,Permiso(AccionPermiso.Eliminar)]public Task<IActionResult> Eliminar(int id,string version,string motivo)=>Ejecutar(()=>Af.GestionarProgramacion(id,version,null,motivo,eliminar:true),"Mantenimiento eliminado de la programación. Historial conservado en la hoja de vida.");
 [HttpPost,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Comprobar(int id,string version,ResultadoComprobacionAf resultado,string? observacion){var ordenId=await Db.AfComprobaciones.Where(p=>p.Id==id).Select(p=>(int?)p.OrdenId).SingleOrDefaultAsync();if(ordenId==null)return NotFound();return await Ejecutar(()=>Af.VerificarActividad(id,version,resultado,observacion),"Comprobación técnica guardada.",nameof(Detalle),new{id=ordenId});}
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> GuardarComprobaciones(GrupoComprobacionesEntrada x,int? actividadId)=>Ejecutar(async()=>{if(!ModelState.IsValid)throw new ReglaThException("Revisa los resultados enviados.");await Af.GuardarComprobaciones(x,actividadId);},actividadId.HasValue?"Comprobación guardada.":"Todas las comprobaciones se guardaron correctamente.",nameof(Detalle),new{id=x.OrdenId});
 [HttpGet]public async Task<IActionResult> Agenda(int? anio,int? mes,int? equipoId,int? ubicacionId)
 {
  var hoy=ActivoFijoService.Hoy;var a=anio??hoy.Year;var mm=mes??hoy.Month;if(a is <2000 or >2099||mm is <1 or >12)throw new ReglaThException("Selecciona un mes entre los años 2000 y 2099.");
  var inicioMes=new DateOnly(a,mm,1);var inicio=inicioMes.AddDays(-((int)inicioMes.DayOfWeek+6)%7);var fin=inicio.AddDays(42);
  var alcance=Db.AfMantenimientos.AsNoTracking().Where(o=>(equipoId==null||o.EquipoId==equipoId)&&(ubicacionId==null||o.Equipo.UbicacionId==ubicacionId));
  var estadosMes=await alcance.Where(o=>o.Programada>=inicioMes&&o.Programada<inicioMes.AddMonths(1)).GroupBy(o=>o.Estado).Select(g=>new{Estado=g.Key,Total=g.Count()}).ToDictionaryAsync(g=>g.Estado,g=>g.Total);
  var vencidas=alcance.Where(o=>o.Programada<hoy&&(o.Estado==EstadoMantenimientoAf.Programado||o.Estado==EstadoMantenimientoAf.EnCurso));
  var ordenes=Db.AfMantenimientos.AsNoTracking().Include(o=>o.Equipo).Where(o=>o.Programada>=inicio&&o.Programada<fin&&(equipoId==null||o.EquipoId==equipoId)&&(ubicacionId==null||o.Equipo.UbicacionId==ubicacionId));
  var planes=Db.AfPlanes.AsNoTracking().Include(p=>p.Equipo).Where(p=>p.Activo&&p.Equipo.Estado!=EstadoEquipo.Baja&&p.ProximaFecha>=inicio&&p.ProximaFecha<fin&&(equipoId==null||p.EquipoId==equipoId)&&(ubicacionId==null||p.Equipo.UbicacionId==ubicacionId)&&!Db.AfMantenimientos.Any(o=>o.PlanId==p.Id&&(o.Estado==EstadoMantenimientoAf.Programado||o.Estado==EstadoMantenimientoAf.EnCurso)));
  var controles=Db.AfControles.AsNoTracking().Include(c=>c.Equipo).Where(c=>!c.Anulado&&c.ProximaFecha>=inicio&&c.ProximaFecha<fin&&c.Equipo.Estado!=EstadoEquipo.Baja&&(equipoId==null||c.EquipoId==equipoId)&&(ubicacionId==null||c.Equipo.UbicacionId==ubicacionId)&&!Db.AfControles.Any(n=>n.EquipoId==c.EquipoId&&n.Tipo==c.Tipo&&!n.Anulado&&(n.Fecha>c.Fecha||n.Fecha==c.Fecha&&n.Id>c.Id)));var verControles=await Nav.PuedeAsync("af.sistemas.controles");await Opciones();return View(new AgendaSistemas{EstadosMes=estadosMes,TotalVencidas=await vencidas.CountAsync(),Vencidas=await vencidas.Include(o=>o.Equipo).OrderBy(o=>o.Programada).ThenBy(o=>o.Id).Take(20).ToListAsync(),Controles=verControles?await controles.OrderBy(c=>c.ProximaFecha).Take(1000).ToListAsync():[],TotalControles=verControles?await controles.CountAsync():0,Mes=inicioMes,Inicio=inicio,Fin=fin,EquipoId=equipoId,UbicacionId=ubicacionId,TotalOrdenes=await ordenes.CountAsync(),TotalPlanes=await planes.CountAsync(),Ordenes=await ordenes.OrderBy(o=>o.Programada).ThenBy(o=>o.Id).Take(1000).ToListAsync(),Planes=await planes.OrderBy(p=>p.ProximaFecha).ThenBy(p=>p.Id).Take(1000).ToListAsync()});
 }
 [HttpGet]public async Task<IActionResult> Index(EstadoMantenimientoAf? estado,int? equipoId,bool? misOrdenes=null,int? tecnicoId=null,string? seguimiento=null,int pagina=1)
 {
  if(!ModelState.IsValid||estado.HasValue&&!Enum.IsDefined(estado.Value)||seguimiento is not (null or "" or "vencidas" or "sinrecibir"))return BadRequest();
  var sistemas=Af.EspecialidadNombre=="Sistemas";
  var supervisor=sistemas?await Nav.PuedeAsync("af.sistemas.delegacion",AccionPermiso.Crear):await Coordina();
  var propias=misOrdenes??(sistemas?await Nav.EsAuxiliarSistemasAsync():!supervisor);
  if(!supervisor)tecnicoId=null;
  var consulta=Db.AfMantenimientos.AsNoTracking().Where(o=>(equipoId==null||o.EquipoId==equipoId)&&(!propias||o.UsuarioTecnicoId==Nav.UsuarioId||o.UsuarioTecnicoId==null&&o.RegistradoPorId==Nav.UsuarioId));
  if(supervisor)
  {
   ViewBag.CargaTecnicos=await consulta.Where(o=>o.Estado==EstadoMantenimientoAf.Programado||o.Estado==EstadoMantenimientoAf.EnCurso).GroupBy(o=>new{o.UsuarioTecnicoId,o.Tecnico}).Select(g=>new SeguimientoTecnicoAf{UsuarioId=g.Key.UsuarioTecnicoId,Nombre=g.Key.Tecnico,Pendientes=g.Count(),SinRecibir=g.Count(o=>o.UsuarioTecnicoId!=null&&o.RecepcionTecnico==null),EnCurso=g.Count(o=>o.Estado==EstadoMantenimientoAf.EnCurso),Vencidas=g.Count(o=>o.Programada<ActivoFijoService.Hoy)}).OrderByDescending(t=>t.Vencidas).ThenBy(t=>t.Nombre).ToListAsync();
   if(!sistemas)ViewBag.Responsables=await CuentasTecnicas(tecnicoId);else ViewBag.Responsables=new Microsoft.AspNetCore.Mvc.Rendering.SelectList(await TecnicosSistemas().Select(e=>new{Id=e.UsuarioId,Nombre=e.Nombres+" "+e.Apellidos}).OrderBy(e=>e.Nombre).ToListAsync(),"Id","Nombre",tecnicoId);
  }
  if(!sistemas)ViewBag.CuentasGenerar=await CuentasTecnicas(supervisor?null:Nav.UsuarioId,!supervisor);
  if(tecnicoId.HasValue)consulta=consulta.Where(o=>o.UsuarioTecnicoId==tecnicoId);
  ViewBag.Pendientes=await consulta.CountAsync(o=>o.Estado==EstadoMantenimientoAf.Programado||o.Estado==EstadoMantenimientoAf.EnCurso);
  ViewBag.SinRecibir=await consulta.CountAsync(o=>o.UsuarioTecnicoId!=null&&o.RecepcionTecnico==null&&(o.Estado==EstadoMantenimientoAf.Programado||o.Estado==EstadoMantenimientoAf.EnCurso));
  ViewBag.Vencidas=await consulta.CountAsync(o=>o.Programada<ActivoFijoService.Hoy&&(o.Estado==EstadoMantenimientoAf.Programado||o.Estado==EstadoMantenimientoAf.EnCurso));
  if(estado.HasValue)consulta=consulta.Where(o=>o.Estado==estado);
  if(seguimiento=="vencidas")consulta=consulta.Where(o=>o.Programada<ActivoFijoService.Hoy&&(o.Estado==EstadoMantenimientoAf.Programado||o.Estado==EstadoMantenimientoAf.EnCurso));
  if(seguimiento=="sinrecibir")consulta=consulta.Where(o=>o.UsuarioTecnicoId!=null&&o.RecepcionTecnico==null&&(o.Estado==EstadoMantenimientoAf.Programado||o.Estado==EstadoMantenimientoAf.EnCurso));
  var total=await consulta.CountAsync();var paginas=Math.Max(1,(int)Math.Ceiling(total/15d));pagina=Math.Clamp(pagina,1,paginas);
  ViewBag.Total=total;ViewBag.Pagina=pagina;ViewBag.Paginas=paginas;ViewBag.MisOrdenes=propias;ViewBag.Supervisor=supervisor;ViewBag.TecnicoId=tecnicoId;ViewBag.Seguimiento=seguimiento;ViewBag.Estado=estado;ViewBag.EquipoId=equipoId;
  ViewBag.Planes=await Db.AfPlanes.AsNoTracking().Include(p=>p.Equipo).Where(p=>equipoId==null||p.EquipoId==equipoId).OrderBy(p=>p.ProximaFecha).Take(300).ToListAsync();
  return View(await consulta.Include(o=>o.Equipo).OrderByDescending(o=>o.Programada).ThenByDescending(o=>o.Id).Skip((pagina-1)*15).Take(15).ToListAsync());
 }
 private IQueryable<Sigav.Areas.TalentoHumano.Models.ThEmpleado> TecnicosSistemas()=>Db.ThEmpleados.AsNoTracking().Where(e=>e.Activo&&e.UsuarioId!=null&&e.Usuario!.estado&&e.Usuario.Rol.estado&&(e.Usuario.Rol.nombre=="Sistemas"||e.Usuario.Rol.nombre=="Auxiliar de Sistemas"));
 // Mantenimiento y Biomédica: coordina quien aprueba órdenes; atiende quien puede editarlas.
 private EspecialidadAf Especialidad=>HttpContext.RequestServices.GetRequiredService<ContextoAf>().Especialidad;
 private Task<bool> Coordina()=>Nav.PuedeAsync("af.sistemas.mantenimientos",AccionPermiso.Aprobar);
 private async Task<Microsoft.AspNetCore.Mvc.Rendering.SelectList> CuentasTecnicas(int? seleccionada=null,bool soloPropia=false)=>new((await TecnicosEspecialidad.Consultar(Db,Especialidad,Nav.UsuarioId)).Where(t=>!soloPropia||t.UsuarioId==Nav.UsuarioId),"UsuarioId","Nombre",seleccionada);
 [HttpPost,Permiso(AccionPermiso.Aprobar)]public Task<IActionResult> Asignar(int id,string version,int usuarioTecnicoId,string motivo)=>Ejecutar(()=>Af.AsignarOrdenEspecialidad(id,version,usuarioTecnicoId,motivo),"Orden asignada. El responsable recibirá la notificación y debe confirmar su recepción.",nameof(Detalle),new{id});
 private async Task OpcionesTecnicos(){if(Especialidad!=EspecialidadAf.Sistemas){ViewBag.CuentasTecnicas=await CuentasTecnicas(ViewBag.UsuarioTecnicoId as int?,!await Coordina());return;}var q=TecnicosSistemas();if(!await Nav.PuedeAsync("af.sistemas.delegacion",AccionPermiso.Crear))q=q.Where(e=>e.UsuarioId==Nav.UsuarioId);ViewBag.TecnicosSistemas=new Microsoft.AspNetCore.Mvc.Rendering.SelectList(await q.OrderBy(e=>e.Nombres).ThenBy(e=>e.Apellidos).Select(e=>new{e.Id,Nombre=e.Nombres+" "+e.Apellidos}).ToListAsync(),"Id","Nombre",ViewBag.TecnicoColaboradorId);}
 [HttpPost,Modulo("af.sistemas.delegacion"),Permiso(AccionPermiso.Crear)]public Task<IActionResult> Delegar(int id,string version,int tecnicoColaboradorId,string motivo)=>Ejecutar(()=>Af.DelegarOrden(id,version,tecnicoColaboradorId,motivo),"Tarea delegada al auxiliar. La asignación queda registrada en la hoja de vida.",nameof(Detalle),new{id});
 [HttpGet,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Registrar(int? equipoId,DateOnly? fecha){await Opciones();await OpcionesTecnicos();return View(new AfMantenimiento{EquipoId=equipoId??0,Programada=fecha is {Year:>=2000 and <=2099}?fecha.Value:ActivoFijoService.Hoy});}
 [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Registrar([Bind("EquipoId,Tipo,Programada,Descripcion,Tecnico,ProveedorId")]AfMantenimiento x,string? modalidad,int? tecnicoColaboradorId,int? usuarioTecnicoId=null)
 {
  if(Af.EspecialidadNombre!="Sistemas"&&modalidad is "Cuenta" or "Externo")
  {
   ViewBag.Modalidad=modalidad;ViewBag.UsuarioTecnicoId=usuarioTecnicoId;ModelState.Remove(nameof(x.Tecnico));
   if(modalidad=="Cuenta"){x.ProveedorId=null;ModelState.Remove(nameof(x.ProveedorId));x.UsuarioTecnicoId=usuarioTecnicoId;if(usuarioTecnicoId==null)ModelState.AddModelError("usuarioTecnicoId","Selecciona la persona responsable.");}
   else if(await Db.AfProveedores.AsNoTracking().SingleOrDefaultAsync(p=>p.Id==x.ProveedorId&&p.Activo) is{} externo)x.Tecnico=externo.Nombre;else ModelState.AddModelError(nameof(x.ProveedorId),"Selecciona un proveedor activo.");
  }
  if(Af.EspecialidadNombre=="Sistemas")
  {
   ViewBag.Modalidad=modalidad;ViewBag.TecnicoColaboradorId=tecnicoColaboradorId;
   ModelState.Remove(nameof(x.Tecnico));
   if(modalidad=="Interno"){
    var tecnico=await TecnicosSistemas().SingleOrDefaultAsync(e=>e.Id==tecnicoColaboradorId);
    if(tecnico==null)ModelState.AddModelError("tecnicoColaboradorId","Selecciona un auxiliar activo con cuenta activa de Sistemas.");
    else {x.Tecnico=tecnico.NombreCompleto.Length<=150?tecnico.NombreCompleto:tecnico.NombreCompleto[..150];x.UsuarioTecnicoId=tecnico.UsuarioId;}
    x.ProveedorId=null;ModelState.Remove(nameof(x.ProveedorId));
   }else if(modalidad=="Externo"){
    var proveedor=await Db.AfProveedores.AsNoTracking().SingleOrDefaultAsync(p=>p.Id==x.ProveedorId&&p.Activo);
    if(proveedor==null)ModelState.AddModelError(nameof(x.ProveedorId),"Selecciona un proveedor activo.");
    else x.Tecnico=proveedor.Nombre;
   }else ModelState.AddModelError("modalidad","Selecciona atención interna o externa.");
  }
  if(ModelState.IsValid)try{var id=await Af.Programar(x);return RedirectToAction(nameof(Detalle),new{id});}catch(Exception ex)when(Controlado(ex)){Error(ex);}
  await Opciones();await OpcionesTecnicos();return View(x);
 }
 [HttpGet]public async Task<IActionResult> Detalle(int id){var o=await Db.AfMantenimientos.AsNoTracking().Include(o=>o.Equipo).Include(o=>o.Proveedor).Include(o=>o.Comprobaciones).ThenInclude(p=>p.Usuario).SingleOrDefaultAsync(o=>o.Id==id);if(o==null)return NotFound();if(Af.EspecialidadNombre=="Sistemas"?await Nav.PuedeAsync("af.sistemas.delegacion",AccionPermiso.Crear):await Coordina()){await OpcionesTecnicos();ViewBag.PuedeAsignar=true;}ViewBag.RevisionActual=await Db.Set<AfRevisionOrden>().AsNoTracking().Where(r=>r.OrdenId==id).OrderByDescending(r=>r.Id).FirstOrDefaultAsync();ViewBag.HistorialOrden=await Db.AfMovimientos.AsNoTracking().Include(m=>m.Usuario).Where(m=>m.OrdenId==id).OrderByDescending(m=>m.Id).ToListAsync();ViewBag.Consumos=await Nav.PuedeAsync("af.sistemas.repuestos")?await Db.AfMovimientosRepuesto.AsNoTracking().Include(m=>m.Repuesto).Where(m=>m.OrdenId==id&&m.Tipo==TipoMovimientoRepuestoAf.Salida).ToListAsync():new List<AfMovimientoRepuesto>();return View(o);}
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> RecibirOrden(int id,string version)=>Ejecutar(()=>Af.RecibirOrdenTecnico(id,version),"Recepción confirmada. La orden queda disponible para atenderla.",nameof(Detalle),new{id});
 [HttpPost,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> GuardarAvance(OrdenAvance x)
 {
  try{if(!ModelState.IsValid)throw new ReglaThException("Revisa los campos indicados. Conservamos la información que escribiste.");await Af.GuardarAvanceOrden(x);TempData["Mensaje"]="Avance técnico y comprobaciones guardados. Puedes continuar después sin volver a llenarlos.";return RedirectToAction(nameof(Detalle),new{id=x.Id});}
  catch(Exception ex)when(Controlado(ex)){Error(ex);}
  return await MostrarEntradaCierre(new OrdenCierre{Id=x.Id,Version=x.Version??"",Diagnostico=x.Diagnostico??"",Trabajo=x.Trabajo??"",Repuestos=x.Repuestos,Pruebas=x.Pruebas??"",Costo=x.Costo??0,Comprobaciones=x.Comprobaciones});
 }
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> NoRealizado(int id,string version,string motivo)=>Ejecutar(()=>Af.CancelarOrden(id,version,motivo,true),"El responsable registró que no se realizó el mantenimiento.",nameof(Detalle),new{id});
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> FinalizarAsignada(OrdenCierre x)=>GuardarCierre(x,true);
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Iniciar(int id,string version)=>Ejecutar(()=>Af.IniciarOrden(id,version),"Orden iniciada. El equipo está en mantenimiento.",nameof(Detalle),new{id});
 [HttpPost,Permiso(AccionPermiso.Aprobar)]public Task<IActionResult> Cerrar(OrdenCierre x)=>GuardarCierre(x,false);
 private async Task<IActionResult> GuardarCierre(OrdenCierre x,bool asignada)
 {
  try{
   if(asignada)await Af.ExigirAsignacionPropia(x.Id);
   if(!ModelState.IsValid)throw new ReglaThException("Revisa los campos indicados. Conservamos la información que escribiste.");
   await Af.CerrarOrden(x);TempData["Mensaje"]="Mantenimiento y comprobaciones guardados; hoja de vida e incidencia vinculada actualizadas según el resultado operativo.";
   return RedirectToAction(nameof(Detalle),new{id=x.Id});
  }catch(Exception ex)when(Controlado(ex)){Error(ex);}
  return await MostrarEntradaCierre(x);
 }
 private async Task<IActionResult> MostrarEntradaCierre(OrdenCierre x)
 {
  Db.ChangeTracker.Clear();ViewData["EntradaCierre"]=x;
  var resultado=await Detalle(x.Id);if(resultado is ViewResult vista)vista.ViewName=nameof(Detalle);return resultado;
 }
 [HttpPost,Permiso(AccionPermiso.Anular)]public Task<IActionResult> Cancelar(int id,string version)=>Ejecutar(()=>Af.CancelarOrden(id,version),"Orden cancelada.",nameof(Detalle),new{id});
 [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Plan([Bind("EquipoId,Nombre,FrecuenciaMeses,ProximaFecha,Actividades")]AfPlanMantenimiento x)=>Ejecutar(async()=>{if(!ModelState.IsValid)throw new ReglaThException("Completa los datos del plan.");await Af.GuardarPlan(x);},"Plan preventivo registrado.");
 [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Generar(string? tecnico,int? equipoId,int? usuarioTecnicoId=null)=>Ejecutar(()=>Af.GenerarOrdenes(tecnico,equipoId,usuarioTecnicoId),"Órdenes preventivas del horizonte configurado generadas sin duplicar las pendientes.");
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> EstadoPlan(int id,string version,bool activo)=>Ejecutar(async()=>{var p=await Db.AfPlanes.SingleOrDefaultAsync(p=>p.Id==id)??throw new ReglaThException("Plan no encontrado.");Af.Version(p,version);await Af.Equipo(p.EquipoId);p.Activo=activo;await Db.SaveChangesAsync();},"Estado del plan actualizado.");
 [HttpGet,Permiso(AccionPermiso.Imprimir)]public async Task<IActionResult> Reporte(int id){var o=await Db.AfMantenimientos.AsNoTracking().Include(o=>o.Equipo).Include(o=>o.Comprobaciones).ThenInclude(p=>p.Usuario).SingleOrDefaultAsync(o=>o.Id==id);if(o==null)return NotFound();var r=await Reporte("Informe de mantenimiento",$"MT-{o.Id:D6} · {o.Equipo.Codigo} · {o.Estado}");r.Parrafos=[$"Equipo: {o.Equipo.Nombre} · {o.Equipo.Marca} {o.Equipo.Modelo} · Serie {o.Equipo.Serie}",$"Tipo: {o.Tipo}. Técnico: {o.Tecnico}. Programación: {o.Programada:dd/MM/yyyy}. Inicio: {o.Inicio:dd/MM/yyyy}. Cierre: {o.Cierre:dd/MM/yyyy}.","Solicitud: "+o.Descripcion,"Diagnóstico: "+o.Diagnostico,"Trabajo realizado: "+o.Trabajo,"Repuestos: "+o.Repuestos,"Pruebas: "+o.Pruebas,$"Costo registrado: {o.Costo:N2} COP."];r.Parrafos.Add("Resultado declarado: "+(o.Realizado==true?"Mantenimiento realizado":o.Realizado==false?"Mantenimiento no realizado":"Sin declaración"));if(o.MotivoNoRealizado!=null)r.Parrafos.Add("Motivo no realizado: "+o.MotivoNoRealizado);if(o.RecepcionTecnico.HasValue)r.Parrafos.Add("Recepción de la orden: "+RelojTh.Fecha(o.RecepcionTecnico.Value));r.Columnas=["Actividad","Resultado","Observación","Usuario","Fecha"];r.Filas=o.Comprobaciones.OrderBy(p=>p.Id).Select(p=>new List<string>{p.Actividad,p.Resultado.ToString(),p.Observacion??"",p.Usuario?.nombre??p.Usuario?.usuario??"",p.Fecha.HasValue?RelojTh.Fecha(p.Fecha.Value):""}).ToList();return View("Informe",r);}
}
[Modulo("af.sistemas.incidencias")]
public class IncidenciasController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,ILogger<IncidenciasController> log):AfController(db,nav,af,r,log)
{
 [HttpGet]public async Task<IActionResult> Index(EstadoIncidenciaAf? estado){ViewBag.Estado=estado;return View(await Db.AfIncidencias.AsNoTracking().Include(i=>i.Equipo).Where(i=>estado==null||i.Estado==estado).OrderByDescending(i=>i.Id).Take(500).ToListAsync());}
 [HttpGet,Permiso(AccionPermiso.Crear)]public IActionResult Registrar(int? equipoId)=>View(new AfIncidencia{EquipoId=equipoId??0,Prioridad=CriticidadEquipo.Media});
 [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Registrar([Bind("EquipoId,Tipo,Prioridad,Reportante,Descripcion")]AfIncidencia x){ModelState.Remove(nameof(x.Codigo));if(ModelState.IsValid)try{var id=await Af.RegistrarIncidencia(x);return RedirectToAction(nameof(Detalle),new{id});}catch(Exception ex)when(Controlado(ex)){Error(ex);}return View(x);}
 [HttpGet]public async Task<IActionResult> Detalle(int id){var i=await Db.AfIncidencias.AsNoTracking().Include(i=>i.Equipo).SingleOrDefaultAsync(i=>i.Id==id);if(i==null)return NotFound();return View(i);}
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Atender(int id,string version,string tecnico,string? solucion,bool resolver)=>Ejecutar(()=>Af.AtenderIncidencia(id,version,tecnico,solucion,resolver,false),"Incidencia actualizada.",nameof(Detalle),new{id});
 [HttpPost,Permiso(AccionPermiso.Aprobar)]public Task<IActionResult> Cerrar(int id,string version,string tecnico,string solucion)=>Ejecutar(()=>Af.AtenderIncidencia(id,version,tecnico,solucion,false,true),"Incidencia cerrada.",nameof(Detalle),new{id});
 [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Orden(int id,string tecnico){if(!await Nav.PuedeAsync("af.sistemas.mantenimientos",AccionPermiso.Crear))return Forbid();return await Ejecutar(async()=>{await Af.OrdenDesdeIncidencia(id,tecnico);},"Orden correctiva vinculada.",nameof(Detalle),new{id});}
}
[Modulo("af.sistemas.licencias")]
public class LicenciasController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,ILogger<LicenciasController> log):AfController(db,nav,af,r,log)
{
 [HttpGet]public async Task<IActionResult> Index(){ViewBag.Uso=await Db.AfInstalaciones.Where(i=>!i.Retirada).GroupBy(i=>i.LicenciaId).Select(g=>new{Id=g.Key,Total=g.Count()}).ToDictionaryAsync(g=>g.Id,g=>g.Total);return View(await Db.AfLicencias.AsNoTracking().OrderBy(l=>l.Producto).Take(500).ToListAsync());}
 [HttpGet,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Registrar(){await Opciones();return View(new AfLicencia{Inicio=ActivoFijoService.Hoy,Cupos=1});}
 [HttpGet,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Editar(int id){var l=await Db.AfLicencias.AsNoTracking().SingleOrDefaultAsync(l=>l.Id==id);if(l==null)return NotFound();await Opciones();return View("Registrar",l);}
 [HttpPost,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Editar([Bind("Id,Producto,VersionProducto,Fabricante,Referencia,Tipo,Cupos,Inicio,Vence,ProveedorId,Observaciones")]AfLicencia x,string versionEntrada){if(ModelState.IsValid)try{await Af.GuardarLicencia(x,true,versionEntrada);TempData["Mensaje"]="Datos de licencia actualizados.";return RedirectToAction(nameof(Detalle),new{id=x.Id});}catch(Exception ex)when(Controlado(ex)){Error(ex);}await Opciones();return View("Registrar",x);}
 [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Registrar([Bind("Producto,VersionProducto,Fabricante,Referencia,Tipo,Cupos,Inicio,Vence,ProveedorId,Observaciones")]AfLicencia x){if(ModelState.IsValid)try{await Af.GuardarLicencia(x);TempData["Mensaje"]="Licencia registrada.";return RedirectToAction(nameof(Index));}catch(Exception ex)when(Controlado(ex)){Error(ex);}await Opciones();return View(x);}
 [HttpGet]public async Task<IActionResult> Detalle(int id){var l=await Db.AfLicencias.AsNoTracking().SingleOrDefaultAsync(l=>l.Id==id);if(l==null)return NotFound();return View(new LicenciaDetalleAf{Licencia=l,Instalaciones=await Db.AfInstalaciones.AsNoTracking().Include(i=>i.Equipo).Where(i=>i.LicenciaId==id).OrderByDescending(i=>i.Id).ToListAsync()});}
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Instalar(int licenciaId,int equipoId,string? versionInstalada)=>Ejecutar(()=>Af.Instalar(licenciaId,equipoId,versionInstalada),"Instalación registrada.",nameof(Detalle),new{id=licenciaId});
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Retirar(int id,string version)=>Ejecutar(async()=>{var i=await Db.AfInstalaciones.SingleOrDefaultAsync(i=>i.Id==id&&!i.Retirada)??throw new ReglaThException("Instalación no encontrada.");Af.Version(i,version);i.Retirada=true;i.FechaRetiro=ActivoFijoService.Hoy;await Db.SaveChangesAsync();},"Instalación retirada; cupo liberado.");
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Estado(int id,string version,bool activa)=>Ejecutar(async()=>{var l=await Db.AfLicencias.SingleOrDefaultAsync(l=>l.Id==id)??throw new ReglaThException("Licencia no encontrada.");Af.Version(l,version);l.Activa=activa;await Db.SaveChangesAsync();},"Estado actualizado.");
}
[Modulo("af.sistemas.conteos")]
public class InventariosController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,ILogger<InventariosController> log):AfController(db,nav,af,r,log)
{
 [HttpGet]public async Task<IActionResult> Index(){await Opciones();return View(await Db.AfInventarios.AsNoTracking().Include(i=>i.Ubicacion).OrderByDescending(i=>i.Id).Take(300).ToListAsync());}
 [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Abrir([Bind("Nombre,Fecha,UbicacionId,Observaciones")]AfInventario x){try{if(!ModelState.IsValid)throw new ReglaThException("Completa los datos de la jornada de inventario.");var id=await Af.AbrirInventario(x);return RedirectToAction(nameof(Detalle),new{id});}catch(Exception ex)when(Controlado(ex)){Error(ex);TempData["Error"]=ViewData["Error"];return RedirectToAction(nameof(Index));}}
 [HttpGet]public async Task<IActionResult> Detalle(int id,string? q,int pagina=1)
 {
  var i=await Db.AfInventarios.AsNoTracking().Include(i=>i.Ubicacion).SingleOrDefaultAsync(i=>i.Id==id);if(i==null)return NotFound();await Opciones();pagina=Math.Clamp(pagina,1,100000);var todos=Db.AfConteos.AsNoTracking().Where(c=>c.InventarioId==id);var consulta=todos.Include(c=>c.Equipo).Include(c=>c.UbicacionEsperada).Where(c=>q==null||c.Equipo.Codigo.Contains(q)||c.Equipo.Serie!=null&&c.Equipo.Serie.Contains(q)||c.Equipo.Nombre.Contains(q));
  return View(new DetalleInventarioAf{Inventario=i,Q=q,Pagina=pagina,Total=await todos.CountAsync(),Pendientes=await todos.CountAsync(c=>c.Resultado==ResultadoConteoAf.Pendiente),Diferencias=await todos.CountAsync(c=>c.Resultado==ResultadoConteoAf.NoEncontrado||c.Resultado==ResultadoConteoAf.Encontrado&&c.UbicacionEncontradaId!=c.UbicacionEsperadaId),Filas=await consulta.OrderBy(c=>c.Equipo.Codigo).Skip((pagina-1)*15).Take(15).ToListAsync()});
 }
 [HttpPost,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Contar(int id,string version,ResultadoConteoAf resultado,int? ubicacionId,CondicionEquipo? condicion,string? observacion){var inventario=await Db.AfConteos.Where(c=>c.Id==id).Select(c=>(int?)c.InventarioId).SingleOrDefaultAsync();if(inventario==null)return NotFound();return await Ejecutar(()=>Af.Contar(id,version,resultado,ubicacionId,condicion,observacion),"Conteo registrado.",nameof(Detalle),new{id=inventario});}
 [HttpPost,Permiso(AccionPermiso.Aprobar)]public Task<IActionResult> Cerrar(int id,string version)=>Ejecutar(()=>Af.CerrarInventario(id,version),"Inventario cerrado. Las diferencias conservan su seguimiento.",nameof(Detalle),new{id});
 [HttpPost,Permiso(AccionPermiso.Anular)]public Task<IActionResult> Anular(int id,string version)=>Ejecutar(()=>Af.CerrarInventario(id,version,true),"Inventario anulado.");
 [HttpGet,Permiso(AccionPermiso.Imprimir)]public async Task<IActionResult> Reporte(int id){var i=await Db.AfInventarios.AsNoTracking().SingleOrDefaultAsync(i=>i.Id==id);if(i==null)return NotFound();var r=await Reporte("Resultado de inventario físico",$"INV-{i.Id:D6} · {i.Nombre} · {i.Estado}");r.Columnas=["Código","Equipo","Ubicación esperada","Encontrado en","Resultado","Observación"];r.Filas=(await Db.AfConteos.AsNoTracking().Include(c=>c.Equipo).Include(c=>c.UbicacionEsperada).Include(c=>c.UbicacionEncontrada).Where(c=>c.InventarioId==id).Take(10000).ToListAsync()).Select(c=>new List<string>{c.Equipo.Codigo,c.Equipo.Nombre,c.UbicacionEsperada.Nombre,c.UbicacionEncontrada?.Nombre??"",c.Resultado.ToString(),c.Observacion??""}).ToList();r.Nota="El conteo no cambia la custodia o ubicación del activo. Regulariza las diferencias mediante movimientos autorizados.";return Imprimir(r);}
}
[Modulo("af.sistemas.bajas")]
public class BajasController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,ILogger<BajasController> log):AfController(db,nav,af,r,log)
{
 [HttpGet]public async Task<IActionResult> Index()=>View(await Db.AfBajas.AsNoTracking().Include(b=>b.Equipo).Include(b=>b.Solicitante).Include(b=>b.Aprobador).OrderByDescending(b=>b.Id).Take(500).ToListAsync());
 [HttpGet,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Registrar(int? equipoId,bool accesorio=false){await Accesorios();return View(new AfBaja{EquipoId=equipoId,Elemento=accesorio?ElementoBajaAf.Teclado:ElementoBajaAf.Equipo});}
 private async Task Accesorios(){ViewBag.Accesorios=new Microsoft.AspNetCore.Mvc.Rendering.SelectList(await Db.AfComponentes.AsNoTracking().Where(c=>!c.Retirado&&c.Equipo.Activo&&c.Equipo.Estado!=EstadoEquipo.Baja).OrderBy(c=>c.Equipo.Codigo).ThenBy(c=>c.Tipo).Select(c=>new{c.Id,Nombre=c.Equipo.Codigo+" · "+c.Tipo+" · "+c.Descripcion+" · "+(c.Serie??"Sin serie")}).ToListAsync(),"Id","Nombre");}
 [HttpPost,Permiso(AccionPermiso.Crear)]public async Task<IActionResult> Registrar([Bind("EquipoId,Elemento,ComponenteId,DetalleElemento,Motivo,ConceptoTecnico,Disposicion,SaneamientoDatos,ValorRecuperacion")]AfBaja x){if(ModelState.IsValid)try{await Af.SolicitarBaja(x);TempData["Mensaje"]="Solicitud de baja registrada para aprobación.";return RedirectToAction(nameof(Index));}catch(Exception ex)when(Controlado(ex)){Error(ex);}await Accesorios();return View(x);}
 [HttpPost,Permiso(AccionPermiso.Aprobar)]public Task<IActionResult> Resolver(int id,string version,bool aprobar,string observacion)=>Ejecutar(()=>Af.ResolverBaja(id,version,aprobar,observacion),"Solicitud de baja resuelta.");
 [HttpGet,Permiso(AccionPermiso.Imprimir)]public async Task<IActionResult> Acta(int id){var b=await Db.AfBajas.AsNoTracking().Include(b=>b.Equipo).Include(b=>b.Solicitante).Include(b=>b.Aprobador).SingleOrDefaultAsync(b=>b.Id==id);if(b==null)return NotFound();var r=await Reporte("Acta de baja de activo",$"BJ-{b.Id:D6} · {b.Estado} · {b.Equipo?.Codigo??"Accesorio independiente"}");r.Parrafos=[$"Elemento dado de baja: {b.ElementoNombre}. Identificación: {b.DetalleElemento}",$"Equipo: {b.Equipo?.Nombre??"Sin equipo asociado"} · Serie: {b.Equipo?.Serie??"No aplica"}. Motivo: {b.Motivo}.","Concepto técnico: "+b.ConceptoTecnico,"Disposición: "+b.Disposicion,"Tratamiento de información: "+b.SaneamientoDatos,$"Valor de recuperación: {b.ValorRecuperacion:N2} COP.",$"Solicitada por {b.Solicitante.nombre??b.Solicitante.usuario} el {RelojTh.Fecha(b.Fecha)}.",$"Resolución: {b.Estado} · {b.Aprobador?.nombre??b.Aprobador?.usuario} · {b.Resolucion:dd/MM/yyyy HH:mm}.","Observación: "+b.Observacion];return Imprimir(r);}
}


