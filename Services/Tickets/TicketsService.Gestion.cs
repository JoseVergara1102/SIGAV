using Microsoft.EntityFrameworkCore;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Areas.Calidad.Models;
using Sigav.Areas.Tickets.Models;
using Sigav.Models.Navegacion;

namespace Sigav.Services.Tickets;
public partial class TicketsService
{
 private Task<string> AreaCodigo(TkTicket t)=>db.TkAreas.Where(a=>a.Id==t.AreaId).Select(a=>a.Codigo).SingleAsync();
 private async Task ConfirmarRecepcionOrden(TkTicket t)
 {
  var codigo=await AreaCodigo(t);var especialidad=SincronizacionGestion.Especialidad(codigo);if(especialidad==null)return;
  var o=await db.Set<AfVinculoTicket>().Where(v=>v.TicketId==t.Id&&v.Equipo.Especialidad==especialidad&&v.OrdenId!=null).Select(v=>v.Orden).SingleOrDefaultAsync();
  if(o==null||o.Estado is EstadoMantenimientoAf.Finalizado or EstadoMantenimientoAf.Cancelado||o.UsuarioTecnicoId==null)return;
  if(o.UsuarioTecnicoId!=UsuarioId)throw new TicketException(403,"La recepción del caso corresponde al técnico asignado a la orden vigente.");
  if(await nav.PuedeAsync(SincronizacionGestion.Prefijo(codigo)+".mantenimientos",AccionPermiso.Editar)&&o.RecepcionTecnico==null)
  {o.RecepcionTecnico=t.Recibido;db.AfMovimientos.Add(new(){EquipoId=o.EquipoId,OrdenId=o.Id,Tipo=TipoMovimientoAf.Mantenimiento,Motivo="Recepción técnica confirmada desde el ticket "+t.Codigo,Antes="{}",Despues="{}",UsuarioId=UsuarioId,Fecha=DateTimeOffset.UtcNow});}
 }
 private async Task ComprobarAsignacionOrden(TkTicket t,int? asignadoId)
 {
  var o=await db.Set<AfVinculoTicket>().Where(v=>v.TicketId==t.Id&&v.OrdenId!=null).Select(v=>v.Orden).SingleOrDefaultAsync();
  if(o!=null&&(o.Estado is EstadoMantenimientoAf.Programado or EstadoMantenimientoAf.EnCurso)&&o.UsuarioTecnicoId!=asignadoId)throw new TicketException(400,"La asignación debe coincidir con el responsable de la orden vigente. Revisa la delegación de la orden antes de reasignar el ticket.");
 }
 private async Task<List<AgenteTicketOpcion>> TecnicosGestion(TkTicket t,string prefijo)
 {
  var candidatos=await AgentesAsignables([t.AreaId]);var ids=candidatos.Select(c=>c.UsuarioId).ToArray();
  var permitidos=await db.Usuarios.Where(u=>ids.Contains(u.idCliente)&&db.Permisos.Any(p=>p.RolId==u.idRol&&p.Modulo.Codigo==prefijo+".mantenimientos"&&p.Consultar&&p.Editar)).Select(u=>u.idCliente).ToArrayAsync();
  return candidatos.Where(c=>permitidos.Contains(c.UsuarioId)).ToList();
 }
 public async Task<GestionIntegradaTicket> GestionIntegrada(int id)
 {
  var t=await Obtener(id);var codigo=await AreaCodigo(t);var prefijo=SincronizacionGestion.Prefijo(codigo);var m=new GestionIntegradaTicket{TicketId=id,Version=Convert.ToBase64String(t.Version),Prefijo=prefijo};var abierto=!EstadosTicket.Final(t.Estado);var gestiona=await Gestiona(t);
  if(prefijo!=null&&await nav.PuedeAsync(prefijo+".inventario"))
  {
   var especialidad=SincronizacionGestion.Especialidad(codigo);
   var v=await db.Set<AfVinculoTicket>().AsNoTracking().Include(v=>v.Equipo).Include(v=>v.Orden).SingleOrDefaultAsync(v=>v.TicketId==id&&v.Equipo.Especialidad==especialidad);
   var sufijo=codigo=="MNT"?"Mantenimiento":codigo=="BIO"?"Biomedica":"";
   if(v!=null)
   {
    m.EquipoId=v.EquipoId;m.ProcesoPendiente=v.Orden?.Estado is EstadoMantenimientoAf.Programado or EstadoMantenimientoAf.EnCurso;m.Referencias.Add(new(v.Equipo.Codigo+" · "+v.Equipo.Nombre,v.Equipo.Estado.ToString(),"ActivoFijo","Equipos"+sufijo,"Detalle",v.EquipoId));
    if(v.OrdenId!=null&&await nav.PuedeAsync(prefijo+".mantenimientos"))m.Referencias.Add(new("MT-"+v.OrdenId.Value.ToString("D6"),v.Orden!.Estado.ToString(),"ActivoFijo","Mantenimientos"+sufijo,"Detalle",v.OrdenId.Value));
    m.CrearOrden=abierto&&gestiona&&await nav.PuedeAsync(prefijo+".mantenimientos",AccionPermiso.Crear)&&(v.Orden==null||v.Orden.Estado is EstadoMantenimientoAf.Finalizado or EstadoMantenimientoAf.Cancelado);
    if(codigo is "MNT" or "BIO")await CompletarGestionTecnica(m,t,v.EquipoId,prefijo,sufijo,abierto&&gestiona);
    m.RetirarEquipo=abierto&&await Coordina(t)&&await nav.PuedeAsync(prefijo+".mantenimientos",AccionPermiso.Crear)&&(v.Orden==null||v.Orden.Estado is EstadoMantenimientoAf.Finalizado or EstadoMantenimientoAf.Cancelado);
    if(m.CrearOrden){m.Tecnicos=await TecnicosGestion(t,prefijo);if(!await Coordina(t)||codigo=="SIS"&&!await nav.PuedeAsync("af.sistemas.delegacion",AccionPermiso.Crear))m.Tecnicos=m.Tecnicos.Where(a=>a.UsuarioId==UsuarioId).ToList();}
   }
   else
   {
    m.Referencia=t.ReferenciaActivo;m.VincularEquipo=abierto&&gestiona&&await nav.PuedeAsync(prefijo+".mantenimientos",AccionPermiso.Crear);
    if(codigo is "MNT" or "BIO"&&m.VincularEquipo&&await nav.PuedeAsync(prefijo+".inventario",AccionPermiso.Crear))await OpcionesActivoNuevo(m,especialidad!.Value,sufijo);
   }
  }
  if(codigo=="TH")await CompletarGestionLaboral(m,t,abierto,gestiona);
  m.Derivables=await ServiciosDerivables(t);
  if(codigo=="CAL")
  {
   var v=await db.CalVinculos.AsNoTracking().Include(v=>v.Registro).SingleOrDefaultAsync(v=>v.Fuente=="ticket"&&v.OrigenId==id&&v.Sincronizar&&!v.Retirado);
   if(v!=null&&await nav.PuedeAsync("cal."+v.Registro.Tipo))m.Referencias.Add(new(v.Registro.Codigo+" · Gestión de Calidad",v.Registro.Estado,"Calidad",char.ToUpperInvariant(v.Registro.Tipo[0])+v.Registro.Tipo[1..],"Detalle",v.RegistroId));
   m.ProcesoPendiente=v!=null&&v.Registro.Estado is not "Cerrado" and not "Anulado";
   if(v==null&&abierto&&await Coordina(t))foreach(var tipo in new[]{"pqrsf","seguridad","hallazgos","mejoramiento","riesgos","documentos"})if(await nav.PuedeAsync("cal."+tipo,AccionPermiso.Crear))m.TiposCalidad.Add((tipo,CatalogoCalidad.Modulos[tipo].Nombre));
   m.CrearCalidad=m.TiposCalidad.Count>0;
  }
  return m;
 }
 private async Task<(TkTicket Ticket,string Prefijo,EspecialidadAf Especialidad)> ExigirActivo(int id)
 {
  var t=await Obtener(id,true);Abierto(t);var codigo=await AreaCodigo(t);var prefijo=SincronizacionGestion.Prefijo(codigo);
  if(prefijo==null||!await Gestiona(t)||!await nav.PuedeAsync(prefijo+".inventario")||!await nav.PuedeAsync(prefijo+".mantenimientos",AccionPermiso.Crear))throw new TicketException(403,"La operación requiere gestionar el ticket y los activos de su misma área.");
  return(t,prefijo,SincronizacionGestion.Especialidad(codigo)!.Value);
 }
 public async Task<List<object>> BuscarEquiposGestion(int id,string? buscar)
 {
  var (_,_,especialidad)=await ExigirActivo(id);buscar=buscar?.Trim();if(string.IsNullOrEmpty(buscar)||buscar.Length<2)return [];if(buscar.Length>150)throw new TicketException(400,"La búsqueda admite hasta 150 caracteres.");
  return await db.AfEquipos.AsNoTracking().Where(e=>e.Especialidad==especialidad&&e.Activo&&e.Estado!=EstadoEquipo.Baja&&(e.Codigo.Contains(buscar)||e.Nombre.Contains(buscar)||(e.Serie!=null&&e.Serie.Contains(buscar)))).OrderBy(e=>e.Nombre).Take(20).Select(e=>(object)new{id=e.Id,texto=e.Codigo+" · "+e.Nombre}).ToListAsync();
 }
 public async Task<List<object>> OrdenesEquipoGestion(int id,int equipoId)
 {
  var (_,_,especialidad)=await ExigirActivo(id);
  if(!await db.AfEquipos.AnyAsync(e=>e.Id==equipoId&&e.Especialidad==especialidad&&e.Activo))throw new TicketException(404,"Equipo no disponible en el área del ticket.");
  return await db.AfMantenimientos.AsNoTracking().Where(o=>o.EquipoId==equipoId&&(o.Estado==EstadoMantenimientoAf.Programado||o.Estado==EstadoMantenimientoAf.EnCurso)).OrderByDescending(o=>o.Id).Take(50).Select(o=>(object)new{id=o.Id,texto="MT-"+o.Id+" · "+o.Estado}).ToListAsync();
 }
 public async Task VincularEquipoGestion(int id,int equipoId,int? ordenId,byte[] version)
 {
  await using var tx=db.Database.CurrentTransaction==null?await db.Database.BeginTransactionAsync():null;await BloquearRelaciones();var(t,_,especialidad)=await ExigirActivo(id);Version(t,version);
  if(!await db.AfEquipos.AnyAsync(e=>e.Id==equipoId&&e.Especialidad==especialidad&&e.Activo&&e.Estado!=EstadoEquipo.Baja))throw new TicketException(400,"Selecciona un equipo activo de la misma área del ticket.");
  if(await db.Set<AfVinculoTicket>().AnyAsync(v=>v.TicketId==id))throw new TicketException(400,"El ticket ya tiene un equipo vinculado.");
  if(ordenId!=null)
  {
   var orden=await db.AfMantenimientos.SingleOrDefaultAsync(o=>o.Id==ordenId&&o.EquipoId==equipoId&&(o.Estado==EstadoMantenimientoAf.Programado||o.Estado==EstadoMantenimientoAf.EnCurso))??throw new TicketException(400,"Selecciona una orden vigente del mismo equipo.");
   if(orden.UsuarioTecnicoId is{} tecnico)
   {
    if(!(await TecnicosGestion(t,SincronizacionGestion.Prefijo(await AreaCodigo(t))!)).Any(a=>a.UsuarioId==tecnico))throw new TicketException(400,"El responsable de la orden debe estar autorizado y disponible para atender tickets del área.");
    if(tecnico!=UsuarioId&&!await Coordina(t))throw new TicketException(403,"Vincular una orden de otro responsable requiere coordinación del área.");
    t.AsignadoId=tecnico;t.Recibido=orden.RecepcionTecnico;t.RecibidoPorId=orden.RecepcionTecnico!=null?tecnico:null;t.Estado=orden.Estado==EstadoMantenimientoAf.EnCurso?EstadosTicket.Atencion:EstadosTicket.Asignado;
   }
  }
  db.Set<AfVinculoTicket>().Add(new(){TicketId=id,EquipoId=equipoId,OrdenId=ordenId,UsuarioId=UsuarioId,Fecha=DateTimeOffset.UtcNow});Evento(t,"Activo de la misma área vinculado a la gestión del caso.");await Guardar();if(tx!=null)await tx.CommitAsync();
 }
 public async Task CrearOrdenGestion(int id,int tecnicoId,DateOnly fecha,string descripcion,byte[] version,TipoMantenimientoAf tipo=TipoMantenimientoAf.Correctivo)
 {
  if(!Enum.IsDefined(tipo))throw new TicketException(400,"Selecciona un tipo de orden válido.");
  Texto(descripcion,2000,"el trabajo solicitado");if(fecha<Sigav.Services.ActivoFijo.ActivoFijoService.Hoy||fecha.Year>2100)throw new TicketException(400,"Selecciona una fecha vigente hasta el año 2100.");
  await using var tx=db.Database.CurrentTransaction==null?await db.Database.BeginTransactionAsync():null;await BloquearRelaciones();var(t,prefijo,especialidad)=await ExigirActivo(id);Version(t,version);
  var v=await db.Set<AfVinculoTicket>().Include(v=>v.Equipo).Include(v=>v.Orden).SingleOrDefaultAsync(v=>v.TicketId==id&&v.Equipo.Especialidad==especialidad)??throw new TicketException(400,"Vincula primero un equipo del área.");
  if(!v.Equipo.Activo||v.Equipo.Estado==EstadoEquipo.Baja)throw new TicketException(400,"El equipo ya no está disponible.");
  if(v.Orden!=null&&v.Orden.Estado is not EstadoMantenimientoAf.Finalizado and not EstadoMantenimientoAf.Cancelado)throw new TicketException(400,"El ticket ya tiene una orden vigente.");
  if(tecnicoId!=UsuarioId&&(!await Coordina(t)||especialidad==EspecialidadAf.Sistemas&&!await nav.PuedeAsync("af.sistemas.delegacion",AccionPermiso.Crear)))throw new TicketException(403,"La delegación requiere coordinación autorizada del área.");
  var tecnico=(await TecnicosGestion(t,prefijo)).SingleOrDefault(a=>a.UsuarioId==tecnicoId)??throw new TicketException(400,"Selecciona un responsable activo autorizado en tickets y mantenimiento de esta área.");
  v.Orden=new(){EquipoId=v.EquipoId,Tipo=tipo,Programada=fecha,Descripcion=descripcion.Trim(),Tecnico=tecnico.Nombre[..Math.Min(150,tecnico.Nombre.Length)],UsuarioTecnicoId=tecnicoId,RegistradoPorId=UsuarioId,Comprobaciones=[new(){Actividad=tipo==TipoMantenimientoAf.Preventivo?"Verificar el alcance solicitado en el ticket":"Verificar la falla reportada y las pruebas de la solución"},..especialidad==EspecialidadAf.Sistemas?[]:Sigav.Services.ActivoFijo.TecnicosEspecialidad.Actividades(especialidad).Select(a=>new AfComprobacion{Actividad=a})]};
  t.AsignadoId=tecnicoId;t.Recibido=null;t.RecibidoPorId=null;t.Estado=EstadosTicket.Asignado;Evento(t,(tipo==TipoMantenimientoAf.Preventivo?"Orden preventiva":"Orden correctiva")+" creada y asignación del ticket sincronizada con su responsable técnico.");await Guardar();
  db.AfMovimientos.Add(new(){EquipoId=v.EquipoId,OrdenId=v.Orden.Id,Tipo=TipoMovimientoAf.Mantenimiento,Motivo=$"Programación de MT-{v.Orden.Id:D6} para {v.Orden.Tecnico} desde el ticket {t.Codigo}",Antes="{}",Despues="{}",UsuarioId=UsuarioId,Fecha=DateTimeOffset.UtcNow});await Guardar();if(tx!=null)await tx.CommitAsync();
 }
 public async Task RetirarEquipoGestion(int id,string motivo,byte[] version)
 {
  Texto(motivo,500,"el motivo del retiro");await using var tx=db.Database.CurrentTransaction==null?await db.Database.BeginTransactionAsync():null;await BloquearRelaciones();var(t,_,_)=await ExigirActivo(id);
  if(!await Coordina(t))throw new TicketException(403,"El retiro requiere coordinación del área.");Version(t,version);
  var v=await db.Set<AfVinculoTicket>().Include(v=>v.Orden).SingleOrDefaultAsync(v=>v.TicketId==id)??throw new TicketException(404,"Vínculo no encontrado.");
  if(v.Orden!=null&&v.Orden.Estado is EstadoMantenimientoAf.Programado or EstadoMantenimientoAf.EnCurso)throw new TicketException(400,"Finaliza o cancela la orden antes de retirar el vínculo.");
  db.Set<AfVinculoTicket>().Remove(v);Evento(t,"Vínculo con el activo retirado por coordinación. Motivo: "+motivo.Trim());await Guardar();if(tx!=null)await tx.CommitAsync();
 }
 public async Task CrearGestionCalidad(int id,string tipo,byte[] version)
 {
  if(!new[]{"pqrsf","seguridad","hallazgos","mejoramiento","riesgos","documentos"}.Contains(tipo))throw new TicketException(400,"Selecciona una gestión de Calidad válida.");
  await using var tx=db.Database.CurrentTransaction==null?await db.Database.BeginTransactionAsync():null;await BloquearRelaciones();var t=await Obtener(id,true);Abierto(t);
  if(await AreaCodigo(t)!="CAL"||!await Coordina(t)||!await nav.PuedeAsync("cal."+tipo,AccionPermiso.Crear))throw new TicketException(403,"La creación requiere coordinación de Calidad y permiso del proceso elegido.");Version(t,version);
  if(await db.CalVinculos.AnyAsync(v=>v.Fuente=="ticket"&&v.OrigenId==id&&v.Sincronizar&&!v.Retirado))throw new TicketException(400,"El ticket ya tiene una gestión de Calidad vinculada.");
  var nombre=await db.Usuarios.Where(u=>u.idCliente==UsuarioId).Select(u=>u.nombre??u.usuario).SingleAsync();
  var hoy=Sigav.Services.Calidad.RelojCalidad.Hoy;var vence=t.VenceResolucion.ToOffset(TimeSpan.FromHours(-5)).Date;
  var r=new CalRegistro{Tipo=tipo,Codigo="TK-"+id.ToString("D6"),Titulo="Atención de solicitud "+t.Codigo,Proceso="Mesa de servicios · Calidad",Responsable=nombre[..Math.Min(120,nombre.Length)],Descripcion="Gestión originada en la ticketera. Consulte el ticket y sus soportes mediante el vínculo autorizado; complete aquí el análisis y las acciones del proceso.",Fecha=hoy,Vencimiento=vence<hoy?hoy:vence,CreadoPor=nombre[..Math.Min(100,nombre.Length)]};
  db.CalVinculos.Add(new(){Registro=r,Fuente="ticket",OrigenId=id,Sincronizar=true,Justificacion="Gestión operativa de la solicitud recibida por Calidad.",Usuario=UsuarioId.ToString()});db.CalSeguimientos.Add(new(){Registro=r,Usuario=UsuarioId.ToString(),Nota="Borrador creado desde la ticketera; requiere completar la ficha y seguir las revisiones del proceso.",Estado="Borrador"});
  Evento(t,"Gestión de Calidad creada en borrador. Las revisiones y aprobaciones se realizan en el módulo de Calidad.");await Guardar();if(tx!=null)await tx.CommitAsync();
 }
 public async Task<List<TkTicket>> CasosDeOrden(int ordenId)
 {
  var o=await db.AfMantenimientos.AsNoTracking().Where(o=>o.Id==ordenId).Select(o=>new{o.Equipo.Especialidad}).SingleOrDefaultAsync();
  if(o==null||!await nav.PuedeAsync(SincronizacionGestion.Prefijo(SincronizacionGestion.Codigo(o.Especialidad))+".mantenimientos"))return [];
  var codigo=SincronizacionGestion.Codigo(o.Especialidad);
  return await (await Consulta()).Where(t=>t.Area.Codigo==codigo&&db.Set<AfVinculoTicket>().Any(v=>v.TicketId==t.Id&&v.OrdenId==ordenId)).OrderBy(t=>t.Id).Take(50).ToListAsync();
 }
}
