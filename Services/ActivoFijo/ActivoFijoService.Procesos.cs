using Microsoft.EntityFrameworkCore;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Services.TalentoHumano;
using Sigav.Services.Tickets;
namespace Sigav.Services.ActivoFijo;
public partial class ActivoFijoService
{
 public async Task<int> Programar(AfMantenimiento x)
 {
  if(contexto.EsSistemas&&x.UsuarioTecnicoId==null&&x.ProveedorId==null&&await nav.EsAuxiliarSistemasAsync())
  {
   var propio=await TecnicoPropioAuxiliar();x.UsuarioTecnicoId=UsuarioId;x.Tecnico=propio!.NombreCompleto.Length<=150?propio.NombreCompleto:propio.NombreCompleto[..150];
  }
  if(!contexto.EsSistemas&&x.UsuarioTecnicoId.HasValue){if(x.ProveedorId.HasValue)throw new ReglaThException("Asigna la orden a una cuenta interna o a un proveedor, no a ambos.");x.Tecnico=await CuentaTecnica(x.UsuarioTecnicoId.Value);}
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);Validar(x);var equipoProgramado=await Equipo(x.EquipoId);if(x.Programada.Year<1900||x.Programada.Year>2100)throw new ReglaThException("Selecciona una fecha programada válida.");
  if(x.ProveedorId.HasValue&&!await db.AfProveedores.AnyAsync(p=>p.Id==x.ProveedorId&&p.Activo))throw new ReglaThException("Selecciona un proveedor activo.");
  if(contexto.EsSistemas&&x.UsuarioTecnicoId.HasValue&&(x.ProveedorId.HasValue||!await TecnicosEspecialidad.Sistemas(db).AnyAsync(e=>e.UsuarioId==x.UsuarioTecnicoId)))throw new ReglaThException("Selecciona un colaborador activo con cuenta de Sistemas.");
  if(contexto.EsSistemas&&x.UsuarioTecnicoId.HasValue&&x.UsuarioTecnicoId!=UsuarioId&&!await nav.PuedeAsync("af.sistemas.delegacion",Sigav.Models.Navegacion.AccionPermiso.Crear))throw new ReglaThException("Solo el coordinador puede delegar tareas a otra cuenta. Selecciona tu propia cuenta para programar una orden interna.");
  var existente=await db.AfMantenimientos.Where(o=>o.EquipoId==x.EquipoId&&o.Tipo==x.Tipo&&o.Programada==x.Programada&&o.Descripcion==x.Descripcion.Trim()&&o.Tecnico==x.Tecnico.Trim()&&o.UsuarioTecnicoId==x.UsuarioTecnicoId&&o.ProveedorId==x.ProveedorId&&o.RegistradoPorId==UsuarioId&&(o.Estado==EstadoMantenimientoAf.Programado||o.Estado==EstadoMantenimientoAf.EnCurso)).Select(o=>(int?)o.Id).FirstOrDefaultAsync();
  if(existente.HasValue){await tx.CommitAsync();return existente.Value;}
  var orden=new AfMantenimiento{UsuarioTecnicoId=x.UsuarioTecnicoId,EquipoId=x.EquipoId,Tipo=x.Tipo,Programada=x.Programada,Descripcion=x.Descripcion.Trim(),Tecnico=x.Tecnico.Trim(),ProveedorId=x.ProveedorId,RegistradoPorId=UsuarioId,Comprobaciones=ListaComprobacion()};db.AfMantenimientos.Add(orden);await db.SaveChangesAsync();Movimiento(equipoProgramado,TipoMovimientoAf.Mantenimiento,$"Programación de MT-{orden.Id:D6} para {orden.Tecnico}",FotoEstado(equipoProgramado)).OrdenId=orden.Id;await db.SaveChangesAsync();await tx.CommitAsync();return orden.Id;
 }
 public async Task IniciarOrden(int id,string version)
 {
  await using var tx=db.Database.CurrentTransaction==null?await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable):null;
  await ControlDependenciasTicket.Bloquear(db);
  var o=await db.AfMantenimientos.SingleOrDefaultAsync(o=>o.Id==id&&o.Estado==EstadoMantenimientoAf.Programado)??throw new ReglaThException("La orden ya fue iniciada o no está programada.");Version(o,version);await ValidarResponsableOrden(o);
  var e=await Equipo(o.EquipoId);await SinSalidaExterna(e.Id);if(e.Estado==EstadoEquipo.EnMantenimiento||await db.AfMantenimientos.AnyAsync(m=>m.EquipoId==e.Id&&m.Estado==EstadoMantenimientoAf.EnCurso))throw new ReglaThException("El equipo ya tiene un mantenimiento en curso.");
  var antes=FotoEstado(e);if(o.UsuarioTecnicoId==UsuarioId&&o.RecepcionTecnico==null){o.RecepcionTecnico=Ahora;Movimiento(e,TipoMovimientoAf.Mantenimiento,$"Recepción de orden MT-{o.Id:D6} confirmada al iniciar la intervención.",antes).OrdenId=o.Id;await SincronizacionGestion.DesdeOrden(db,o,e.Especialidad,UsuarioId,"recibir");}o.EstadoPrevio=e.Estado;o.Inicio=Hoy;o.Estado=EstadoMantenimientoAf.EnCurso;e.Estado=EstadoEquipo.EnMantenimiento;Movimiento(e,TipoMovimientoAf.Mantenimiento,$"Inicio de orden MT-{o.Id:D6}",antes).OrdenId=o.Id;await SincronizacionGestion.DesdeOrden(db,o,e.Especialidad,UsuarioId,"iniciar");await db.SaveChangesAsync();if(tx!=null)await tx.CommitAsync();
 }
 public async Task CerrarOrden(OrdenCierre x)
 {
  Validar(x);if(decimal.Round(x.Costo,2)!=x.Costo)throw new ReglaThException("Usa máximo dos decimales para el costo.");await using var tx=db.Database.CurrentTransaction==null?await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable):null;
  await ControlDependenciasTicket.Bloquear(db);
  var o=await db.AfMantenimientos.Include(o=>o.Plan).Include(o=>o.Comprobaciones).SingleOrDefaultAsync(o=>o.Id==x.Id&&o.Estado==EstadoMantenimientoAf.EnCurso)??throw new ReglaThException("Solo puedes finalizar una orden en curso.");Version(o,x.Version);await ValidarResponsableOrden(o);var e=await Equipo(o.EquipoId);await SinSalidaExterna(e.Id);var antes=FotoEstado(e);
  if(x.Comprobaciones!=null)AplicarComprobacionesCierre(o,x.Comprobaciones);
  if(o.Comprobaciones.Any(p=>p.Resultado==ResultadoComprobacionAf.Pendiente))throw new ReglaThException("Completa todas las comprobaciones antes de cerrar la orden.");
  if(contexto.EsSistemas&&await nav.EsAuxiliarSistemasAsync()&&!await db.Set<AfEvidenciaOrden>().AnyAsync(v=>v.OrdenId==o.Id&&!v.Adjunto.Anulado&&(v.Fase=="Despues"||v.Fase=="Informe")))throw new ReglaThException("Adjunta evidencia de Después o Informe antes de entregar el mantenimiento.");
  if(x.Operativo&&o.Comprobaciones.Any(p=>p.Resultado==ResultadoComprobacionAf.NoCumple))throw new ReglaThException("Existen comprobaciones no conformes. Corrígelas o finaliza con el equipo fuera de servicio.");
  if(x.Operativo)await ValidarLiberacion(e);
  var consumo=await db.AfMovimientosRepuesto.Where(m=>m.OrdenId==o.Id&&m.Tipo==TipoMovimientoRepuestoAf.Salida).SumAsync(m=>(decimal?)(m.Cantidad*m.CostoUnitario))??0;if(x.Costo<decimal.Round(consumo,2))throw new ReglaThException("El costo total de la orden no puede ser menor que los repuestos consumidos del almacén.");
  o.Diagnostico=x.Diagnostico.Trim();o.Trabajo=x.Trabajo.Trim();o.Repuestos=x.Repuestos;o.Pruebas=x.Pruebas.Trim();o.Costo=x.Costo;o.Cierre=Hoy;o.Realizado=true;o.ResultadoPorId=UsuarioId;o.Estado=EstadoMantenimientoAf.Finalizado;
  e.Estado=x.Operativo?(e.TieneResponsable?EstadoEquipo.Asignado:EstadoEquipo.Disponible):EstadoEquipo.FueraServicio;
  if(o.Plan is {Activo:true} plan)plan.ProximaFecha=Hoy.AddMonths(plan.FrecuenciaMeses);
  Movimiento(e,TipoMovimientoAf.Mantenimiento,$"Cierre de orden MT-{o.Id:D6}. "+(x.Operativo?"Pruebas satisfactorias; equipo operativo.":"Equipo fuera de servicio."),antes).OrdenId=o.Id;
  if(contexto.EsSistemas)await ControlSistemasService.RegistrarEntrega(db,o,UsuarioId);
  if(x.Operativo)
  {
   var incidencias=await db.AfIncidencias.Where(i=>i.OrdenId==o.Id&&i.EquipoId==o.EquipoId&&(i.Estado==EstadoIncidenciaAf.Abierta||i.Estado==EstadoIncidenciaAf.EnAtencion)).ToListAsync();
   foreach(var incidencia in incidencias){incidencia.Estado=EstadoIncidenciaAf.Resuelta;incidencia.Resuelta=Ahora;incidencia.Tecnico=o.Tecnico;if(string.IsNullOrWhiteSpace(incidencia.Solucion))incidencia.Solucion=$"Resuelta mediante la orden MT-{o.Id:D6}. El diagnóstico, trabajo realizado, repuestos y pruebas se consultan en esa orden.";}
  }
  await SincronizacionGestion.DesdeOrden(db,o,e.Especialidad,UsuarioId,"finalizar",x.Operativo);
  await db.SaveChangesAsync();if(tx!=null)await tx.CommitAsync();
 }
 public async Task CancelarOrden(int id,string version,string? motivoNoRealizado=null,bool porResponsable=false)
 {
  await using var tx=db.Database.CurrentTransaction==null?await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable):null;
  await ControlDependenciasTicket.Bloquear(db);
  var o=await db.AfMantenimientos.SingleOrDefaultAsync(o=>o.Id==id&&o.Estado!=EstadoMantenimientoAf.Finalizado&&o.Estado!=EstadoMantenimientoAf.Cancelado)??throw new ReglaThException("Esta orden no admite cancelación.");Version(o,version);
  if(porResponsable){await ValidarResponsableOrden(o);if(o.UsuarioTecnicoId!=UsuarioId)throw new ReglaThException("Solo el técnico asignado registra este resultado.");if(string.IsNullOrWhiteSpace(motivoNoRealizado)||motivoNoRealizado.Length>2000)throw new ReglaThException("Explica por qué no se realizó el mantenimiento (hasta 2000 caracteres).");o.Realizado=false;o.MotivoNoRealizado=motivoNoRealizado.Trim();o.ResultadoPorId=UsuarioId;o.Cierre=Hoy;var equipo=await Equipo(o.EquipoId);Movimiento(equipo,TipoMovimientoAf.Mantenimiento,$"Orden MT-{o.Id:D6} no realizada: "+o.MotivoNoRealizado,FotoEstado(equipo));}
  if(await db.AfMovimientosRepuesto.AnyAsync(m=>m.OrdenId==o.Id&&m.Tipo==TipoMovimientoRepuestoAf.Salida))throw new ReglaThException("La orden tiene repuestos aplicados; documenta el cierre técnico en lugar de cancelarla.");
  if(o.Estado==EstadoMantenimientoAf.EnCurso){var e=await Equipo(o.EquipoId);await SinSalidaExterna(e.Id);var antes=FotoEstado(e);e.Estado=await RetornoSeguro(e,o.EstadoPrevio);Movimiento(e,TipoMovimientoAf.Mantenimiento,$"Cancelación de orden MT-{o.Id:D6}",antes);}o.Estado=EstadoMantenimientoAf.Cancelado;await SincronizacionGestion.DesdeOrden(db,o,(await Equipo(o.EquipoId)).Especialidad,UsuarioId,"cancelar");await db.SaveChangesAsync();if(tx!=null)await tx.CommitAsync();
 }
 public async Task GuardarPlan(AfPlanMantenimiento x)
 {
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);Validar(x);await Equipo(x.EquipoId);if(x.FrecuenciaMeses is <1 or >60||x.ProximaFecha.Year<1900||x.ProximaFecha.Year>2100)throw new ReglaThException("La frecuencia debe estar entre 1 y 60 meses y la próxima fecha debe ser válida.");
  if(await db.AfPlanes.AnyAsync(p=>p.EquipoId==x.EquipoId&&p.Nombre==x.Nombre.Trim()))throw new ReglaThException("Ese plan ya existe para el equipo.");
  _=ListaComprobacion(x.Actividades);db.AfPlanes.Add(new(){EquipoId=x.EquipoId,Nombre=x.Nombre.Trim(),FrecuenciaMeses=x.FrecuenciaMeses,ProximaFecha=x.ProximaFecha,Actividades=x.Actividades});await db.SaveChangesAsync();await tx.CommitAsync();
 }
 public async Task<int> GenerarOrdenes(string? tecnico,int? equipoId=null,int? usuarioTecnicoId=null,ResponsableMantenimientoAf? elegido=null)
 {
  if(elegido!=null){tecnico=elegido.Nombre;usuarioTecnicoId=elegido.UsuarioId;}else if(contexto.EsSistemas)usuarioTecnicoId=null;else if(usuarioTecnicoId.HasValue)tecnico=await CuentaTecnica(usuarioTecnicoId.Value);
  var propio=elegido==null?await TecnicoPropioAuxiliar():null;if(propio!=null)tecnico=propio.NombreCompleto.Length<=150?propio.NombreCompleto:propio.NombreCompleto[..150];
  if(string.IsNullOrWhiteSpace(tecnico)||tecnico.Length>150)throw new ReglaThException("Indica el técnico o equipo de trabajo responsable.");
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);var dias=await db.ParametrosSistema.Select(p=>p.HorizontePreventivosDias).SingleAsync();var limite=Hoy.AddDays(dias);
  var planes=await db.AfPlanes.Include(p=>p.Equipo).Where(p=>p.Activo&&p.ProximaFecha<=limite&&p.Equipo.Activo&&p.Equipo.Estado!=EstadoEquipo.Baja&&(equipoId==null||p.EquipoId==equipoId)).ToListAsync();
  var generadas=0;foreach(var p in planes)if(!await db.AfMantenimientos.AnyAsync(o=>o.PlanId==p.Id&&o.Estado!=EstadoMantenimientoAf.Cancelado&&(o.Programada==p.ProximaFecha||o.Estado==EstadoMantenimientoAf.Programado||o.Estado==EstadoMantenimientoAf.EnCurso))){generadas++;db.AfMantenimientos.Add(new(){ProveedorId=elegido?.ProveedorId,EquipoId=p.EquipoId,PlanId=p.Id,Tipo=TipoMantenimientoAf.Preventivo,Programada=p.ProximaFecha,Descripcion=(p.Nombre+". "+p.Actividades)[..Math.Min((p.Nombre+". "+p.Actividades).Length,2000)],Tecnico=tecnico.Trim(),UsuarioTecnicoId=propio?.UsuarioId??usuarioTecnicoId,RegistradoPorId=UsuarioId,Comprobaciones=ListaComprobacion(p.Actividades)});}
  await db.SaveChangesAsync();await tx.CommitAsync();return generadas;
 }
 public async Task<int> RegistrarIncidencia(AfIncidencia x)
 {
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);x.Codigo="INC-"+Guid.NewGuid().ToString("N")[..12].ToUpperInvariant();Validar(x);await Equipo(x.EquipoId);var i=new AfIncidencia{Codigo=x.Codigo,EquipoId=x.EquipoId,Tipo=x.Tipo,Prioridad=x.Prioridad,Reportante=x.Reportante.Trim(),Descripcion=x.Descripcion.Trim(),Fecha=Ahora,UsuarioId=UsuarioId};db.AfIncidencias.Add(i);await db.SaveChangesAsync();await tx.CommitAsync();return i.Id;
 }
 public async Task AtenderIncidencia(int id,string version,string tecnico,string? solucion,bool resolver,bool cerrar)
 {
  if(string.IsNullOrWhiteSpace(tecnico)||tecnico.Length>150||solucion?.Length>3000)throw new ReglaThException("Completa el técnico y una solución dentro de los límites indicados.");
  var i=await db.AfIncidencias.SingleOrDefaultAsync(i=>i.Id==id&&i.Estado!=EstadoIncidenciaAf.Cerrada)??throw new ReglaThException("Incidencia no disponible para gestión.");Version(i,version);
  if(cerrar&&i.Estado!=EstadoIncidenciaAf.Resuelta)throw new ReglaThException("Resuelve la incidencia antes de cerrarla.");
  if((resolver||cerrar)&&string.IsNullOrWhiteSpace(solucion))throw new ReglaThException("Registra la solución y las pruebas realizadas.");
  i.Tecnico=tecnico.Trim();i.Solucion=solucion;i.Estado=cerrar?EstadoIncidenciaAf.Cerrada:resolver?EstadoIncidenciaAf.Resuelta:EstadoIncidenciaAf.EnAtencion;if(resolver)i.Resuelta=Ahora;await db.SaveChangesAsync();
 }
 public async Task<int> OrdenDesdeIncidencia(int id,string tecnico)
 {
  var propio=await TecnicoPropioAuxiliar();if(propio!=null)tecnico=propio.NombreCompleto.Length<=150?propio.NombreCompleto:propio.NombreCompleto[..150];
  if(string.IsNullOrWhiteSpace(tecnico)||tecnico.Length>150)throw new ReglaThException("Indica el técnico responsable.");
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);var i=await db.AfIncidencias.SingleOrDefaultAsync(i=>i.Id==id&&i.Estado!=EstadoIncidenciaAf.Cerrada)??throw new ReglaThException("Incidencia no disponible.");
  if(i.OrdenId.HasValue)return i.OrdenId.Value;await Equipo(i.EquipoId);
  var o=new AfMantenimiento{EquipoId=i.EquipoId,Tipo=TipoMantenimientoAf.Correctivo,Programada=Hoy,Descripcion=i.Codigo+": "+i.Descripcion[..Math.Min(i.Descripcion.Length,1900)],Tecnico=tecnico.Trim(),UsuarioTecnicoId=propio?.UsuarioId,RegistradoPorId=UsuarioId,Comprobaciones=ListaComprobacion()};db.AfMantenimientos.Add(o);i.Orden=o;i.Tecnico=tecnico;i.Estado=EstadoIncidenciaAf.EnAtencion;await db.SaveChangesAsync();await tx.CommitAsync();return o.Id;
 }
 public async Task GuardarLicencia(AfLicencia x,bool editar=false,string? version=null)
 {
  Validar(x);if(x.Cupos<0||x.Cupos>100000||x.Tipo!=TipoLicenciaAf.Libre&&x.Cupos==0||x.Inicio.Year<1900||x.Inicio.Year>2100||x.Vence<x.Inicio||x.Tipo==TipoLicenciaAf.Suscripcion&&x.Vence==null)throw new ReglaThException("Revisa los cupos y las fechas. Una suscripción requiere fecha de vencimiento; cupos 0 solo se admite para software libre.");
  if(x.ProveedorId.HasValue&&!await db.AfProveedores.AnyAsync(p=>p.Id==x.ProveedorId&&p.Activo))throw new ReglaThException("Selecciona un proveedor activo.");
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
  var l=editar?await db.AfLicencias.SingleOrDefaultAsync(l=>l.Id==x.Id)??throw new ReglaThException("Licencia no encontrada."):new AfLicencia();
  if(editar){Version(l,version);if(x.Cupos>0&&await db.AfInstalaciones.CountAsync(i=>i.LicenciaId==l.Id&&!i.Retirada)>x.Cupos)throw new ReglaThException("Los cupos no pueden ser inferiores a las instalaciones vigentes.");}
  l.Producto=x.Producto.Trim();l.VersionProducto=x.VersionProducto;l.Fabricante=x.Fabricante;l.Referencia=x.Referencia.Trim();l.Tipo=x.Tipo;l.Cupos=x.Cupos;l.Inicio=x.Inicio;l.Vence=x.Vence;l.ProveedorId=x.ProveedorId;l.Observaciones=x.Observaciones;
  if(!editar)db.AfLicencias.Add(l);await db.SaveChangesAsync();await tx.CommitAsync();
 }
 public Task Instalar(int licenciaId,int equipoId,string? version)=>Instalar(licenciaId,[equipoId],version);
 /// <summary>Asigna la licencia a varios equipos: todos o ninguno, sin pasar de los cupos.</summary>
 public async Task Instalar(int licenciaId,int[] equipos,string? version)
 {
  equipos=equipos.Distinct().ToArray();if(equipos.Length==0)throw new ReglaThException("Selecciona al menos un equipo.");
  if(version?.Length>100)throw new ReglaThException("La versión admite hasta 100 caracteres.");
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);var l=await db.AfLicencias.SingleOrDefaultAsync(l=>l.Id==licenciaId&&l.Activa&&l.Inicio<=Hoy&&(l.Vence==null||l.Vence>=Hoy))??throw new ReglaThException("Selecciona una licencia vigente y activa.");
  if(l.Cupos>0)
  {
   var libres=l.Cupos-await db.AfInstalaciones.IgnoreQueryFilters().CountAsync(i=>i.LicenciaId==licenciaId&&!i.Retirada);
   if(libres<=0)throw new ReglaThException("La licencia no tiene cupos disponibles.");
   if(equipos.Length>libres)throw new ReglaThException($"Seleccionaste {equipos.Length} equipos y solo quedan {libres} cupos.");
  }
  foreach(var id in equipos)
  {
   var e=await Equipo(id);
   if(await db.AfInstalaciones.AnyAsync(i=>i.EquipoId==id&&i.LicenciaId==licenciaId&&!i.Retirada))throw new ReglaThException($"La licencia ya está instalada en el equipo {e.Codigo}.");
   db.AfInstalaciones.Add(new(){EquipoId=id,LicenciaId=licenciaId,Fecha=Hoy,VersionInstalada=N(version)});
  }
  await db.SaveChangesAsync();await tx.CommitAsync();
 }
 /// <summary>Extiende la vigencia y deja constancia en las observaciones; las instalaciones no cambian.</summary>
 public async Task RenovarLicencia(int id,string? version,DateOnly? vence,string? nota)
 {
  var l=await db.AfLicencias.SingleOrDefaultAsync(l=>l.Id==id)??throw new ReglaThException("Licencia no encontrada.");Version(l,version);
  if(l.Vence==null)throw new ReglaThException("Esta licencia no tiene vencimiento.");
  if(vence==null||vence<Hoy||vence<=l.Vence||vence.Value.Year>2100)throw new ReglaThException("La nueva fecha debe ser posterior al vencimiento actual y no puede haber pasado.");
  var constancia=$"Renovada el {Hoy:dd/MM/yyyy}: vence {vence:dd/MM/yyyy}, antes {l.Vence:dd/MM/yyyy}."+(N(nota) is {} n?" "+n:"");
  var texto=N(l.Observaciones) is {} previo?previo+"\n"+constancia:constancia;if(texto.Length>2000)throw new ReglaThException("Las observaciones superan 2000 caracteres. Usa Editar para resumirlas antes de renovar.");
  l.Vence=vence;l.Observaciones=texto;await db.SaveChangesAsync();
 }
 public async Task<int> AbrirInventario(AfInventario x)
 {
  Validar(x);if(x.Fecha>Hoy||x.Fecha.Year<1900)throw new ReglaThException("La fecha del inventario debe ser válida y no futura.");
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);if(x.UbicacionId.HasValue)await Ubicacion(x.UbicacionId.Value);
  var equipos=await db.AfEquipos.Include(e=>e.Responsable).Where(e=>e.Activo&&e.Estado!=EstadoEquipo.Baja&&(x.UbicacionId==null||e.UbicacionId==x.UbicacionId)).ToListAsync();if(equipos.Count==0)throw new ReglaThException("No hay equipos vigentes en el alcance seleccionado.");if(equipos.Count>10000)throw new ReglaThException("Divide el inventario por ubicación para contar hasta 10000 equipos por jornada.");
  var inventario=new AfInventario{Nombre=x.Nombre.Trim(),Fecha=x.Fecha,UbicacionId=x.UbicacionId,Observaciones=x.Observaciones,UsuarioId=UsuarioId};db.AfInventarios.Add(inventario);
  db.AfConteos.AddRange(equipos.Select(e=>new AfConteo{Inventario=inventario,EquipoId=e.Id,UbicacionEsperadaId=e.UbicacionId,CustodioEsperado=e.ResponsableNombre}));await db.SaveChangesAsync();await tx.CommitAsync();return inventario.Id;
 }
 public async Task Contar(int id,string version,ResultadoConteoAf resultado,int? ubicacionId,CondicionEquipo? condicion,string? observacion)
 {
  if(!Enum.IsDefined(resultado)||resultado==ResultadoConteoAf.Pendiente||observacion?.Length>1000||condicion.HasValue&&!Enum.IsDefined(condicion.Value))throw new ReglaThException("Registra un resultado y una observación válida.");
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);var c=await db.AfConteos.Include(c=>c.Inventario).SingleOrDefaultAsync(c=>c.Id==id&&c.Inventario.Estado==EstadoConteoAf.Abierto)??throw new ReglaThException("El inventario ya está cerrado o anulado.");Version(c,version);
  if(resultado==ResultadoConteoAf.Encontrado){if(!ubicacionId.HasValue||!condicion.HasValue)throw new ReglaThException("Indica dónde se encontró el equipo y su condición.");await Ubicacion(ubicacionId.Value);}
  if(resultado==ResultadoConteoAf.NoEncontrado&&string.IsNullOrWhiteSpace(observacion))throw new ReglaThException("Explica el resultado no encontrado.");
  c.Resultado=resultado;c.UbicacionEncontradaId=resultado==ResultadoConteoAf.Encontrado?ubicacionId:null;c.Condicion=resultado==ResultadoConteoAf.Encontrado?condicion:null;c.Observacion=observacion;c.Verificado=Ahora;c.UsuarioId=UsuarioId;await db.SaveChangesAsync();await tx.CommitAsync();
 }
 public async Task CerrarInventario(int id,string version,bool anular=false)
 {
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);var i=await db.AfInventarios.SingleOrDefaultAsync(i=>i.Id==id&&i.Estado==EstadoConteoAf.Abierto)??throw new ReglaThException("Inventario no disponible.");Version(i,version);
  if(!anular&&await db.AfConteos.AnyAsync(c=>c.InventarioId==id&&c.Resultado==ResultadoConteoAf.Pendiente))throw new ReglaThException("Verifica todos los equipos antes de cerrar el inventario.");
  i.Estado=anular?EstadoConteoAf.Anulado:EstadoConteoAf.Cerrado;i.Cierre=Ahora;await db.SaveChangesAsync();await tx.CommitAsync();
 }
 public async Task SolicitarBaja(AfBaja x)
 {
  Validar(x);if(x.ValorRecuperacion<0||decimal.Round(x.ValorRecuperacion,2)!=x.ValorRecuperacion)throw new ReglaThException("Registra un valor de recuperación no negativo con máximo dos decimales.");
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
  if(x.EquipoId==0)x.EquipoId=null;
  var equipo=x.EquipoId.HasValue?await Equipo(x.EquipoId.Value):null;
  if(x.Elemento==ElementoBajaAf.Equipo&&equipo==null)throw new ReglaThException("Selecciona el equipo para dar de baja un equipo completo.");
  if(x.Elemento!=ElementoBajaAf.Equipo&&(equipo?.Especialidad??contexto.Especialidad)!=EspecialidadAf.Sistemas)throw new ReglaThException("La baja de accesorios está disponible en Sistemas.");
  if(equipo==null&&(string.IsNullOrWhiteSpace(x.DetalleElemento)||x.ComponenteId.HasValue))throw new ReglaThException("Describe el accesorio independiente: tipo, marca, modelo, serie si tiene y ubicación. No selecciones un componente de otro equipo.");
  if(x.Elemento!=ElementoBajaAf.Componente)x.ComponenteId=null;
  var detalle=equipo==null?x.DetalleElemento!.Trim():x.Elemento==ElementoBajaAf.Equipo?null:await DetalleAccesorio(equipo,x);
  if(equipo!=null&&await db.AfBajas.AnyAsync(b=>b.EquipoId==x.EquipoId&&b.Estado==EstadoBajaAf.Pendiente&&(b.Elemento==ElementoBajaAf.Equipo||x.Elemento==ElementoBajaAf.Equipo||b.Elemento==x.Elemento&&b.ComponenteId==x.ComponenteId)))throw new ReglaThException("El equipo o accesorio ya tiene una solicitud de baja pendiente. Resuélvela antes de continuar.");
  db.AfBajas.Add(new(){Especialidad=equipo?.Especialidad??contexto.Especialidad,EquipoId=x.EquipoId,Elemento=x.Elemento,ComponenteId=x.ComponenteId,DetalleElemento=detalle,Motivo=x.Motivo.Trim(),ConceptoTecnico=x.ConceptoTecnico.Trim(),Disposicion=x.Disposicion.Trim(),SaneamientoDatos=x.SaneamientoDatos,ValorRecuperacion=x.ValorRecuperacion,SolicitanteId=UsuarioId,Fecha=Ahora});await db.SaveChangesAsync();await tx.CommitAsync();
 }
 public async Task ResolverBaja(int id,string version,bool aprobar,string observacion)
 {
  if(string.IsNullOrWhiteSpace(observacion)||observacion.Length>1000)throw new ReglaThException("Registra el concepto de aprobación o rechazo (hasta 1000 caracteres).");
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);var b=await db.AfBajas.SingleOrDefaultAsync(b=>b.Id==id&&b.Estado==EstadoBajaAf.Pendiente)??throw new ReglaThException("La solicitud ya fue resuelta.");Version(b,version);
  if(aprobar&&b.Elemento!=ElementoBajaAf.Equipo)
  {
   if(b.EquipoId.HasValue)await AprobarBajaAccesorio(b);
  }
  else if(aprobar)
  {
   var e=await Equipo(b.EquipoId??0);await SinSalidaExterna(e.Id);if(await db.AfMantenimientos.AnyAsync(o=>o.EquipoId==e.Id&&(o.Estado==EstadoMantenimientoAf.EnCurso||o.Estado==EstadoMantenimientoAf.Programado)))throw new ReglaThException("Finaliza o cancela las órdenes de mantenimiento pendientes antes de aprobar la baja.");
   if(await db.AfIncidencias.AnyAsync(i=>i.EquipoId==e.Id&&i.Estado!=EstadoIncidenciaAf.Cerrada))throw new ReglaThException("Cierra las incidencias del equipo antes de aprobar la baja.");
   if(string.IsNullOrWhiteSpace(b.SaneamientoDatos))throw new ReglaThException("Registra el tratamiento de la información y los medios de almacenamiento antes de aprobar la baja.");
   if(await db.AfEventos.AnyAsync(v=>v.EquipoId==e.Id&&v.Estado!=EstadoEventoAf.Cerrado))throw new ReglaThException("Resuelve los eventos de seguridad pendientes antes de aprobar la baja.");
   var antes=FotoEstado(e);e.Estado=EstadoEquipo.Baja;e.Responsable=null;e.ResponsableId=null;e.ResponsableGenerico=null;
   foreach(var instalacion in await db.AfInstalaciones.Where(i=>i.EquipoId==e.Id&&!i.Retirada).ToListAsync()){instalacion.Retirada=true;instalacion.FechaRetiro=Hoy;}
   foreach(var plan in await db.AfPlanes.Where(p=>p.EquipoId==e.Id&&p.Activo).ToListAsync())plan.Activo=false;
   Movimiento(e,TipoMovimientoAf.Baja,$"Baja BJ-{b.Id:D6}: {b.Motivo}",antes);
  }
  b.Estado=aprobar?EstadoBajaAf.Aprobada:EstadoBajaAf.Rechazada;b.AprobadorId=UsuarioId;b.Resolucion=Ahora;b.Observacion=observacion.Trim();await db.SaveChangesAsync();await tx.CommitAsync();
 }
}
