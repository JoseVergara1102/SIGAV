using System.Net;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Areas.Tickets.Models;
using Sigav.Models;
using Sigav.Models.Navegacion;
using Sigav.Services.ActivoFijo;
// Recorrido completo de Biomédica y Mantenimiento: ticket, activo, orden, técnico, control, aviso, cierre e indicadores.
public partial class EscenarioAf
{
 public async Task OperacionEspecialidades()
 {
  await Preparar();var carpeta=Environment.GetEnvironmentVariable("SIGAV_UI_DIR");var hoy=ActivoFijoService.Hoy;string F(DateOnly d)=>d.ToString("yyyy-MM-dd");
  async Task Guardar(HttpClient c,string ruta,string nombre){if(!string.IsNullOrEmpty(carpeta))await File.WriteAllTextAsync(Path.Combine(carpeta,nombre+".html"),await c.GetStringAsync(ruta));}
  var tipoId=await Db.TiposIdentificacion.Where(t=>t.estado).Select(t=>t.idTipoIdentificacion).FirstAsync();
  var rolTecnico=await Db.Roles.SingleAsync(r=>r.nombre==Prefix);var rolBio=await Db.Roles.SingleAsync(r=>r.nombre=="Biomédica");var rolMnt=await Db.Roles.SingleAsync(r=>r.nombre=="Mantenimiento");
  // Técnico: usa el rol institucional real. La coordinación usa el rol del área.
  var tecBio=await Db.Roles.SingleAsync(r=>r.nombre=="Técnico de Biomédica");var tecMnt=await Db.Roles.SingleAsync(r=>r.nombre=="Técnico de Mantenimiento");await Db.Usuarios.Where(u=>u.idCliente==UsrB).ExecuteUpdateAsync(s=>s.SetProperty(u=>u.idRol,tecBio.idRol));
  Check(!await Db.Permisos.AnyAsync(p=>(p.RolId==tecBio.idRol||p.RolId==tecMnt.idRol)&&p.Modulo.Codigo.StartsWith("af.")&&(p.Aprobar||p.Anular||p.Eliminar||p.Exportar)),"Los técnicos no aprueban, anulan, eliminan ni exportan");
  var areas=await Db.TkAreas.ToDictionaryAsync(a=>a.Codigo,a=>a.Id);var coordinador=new Usuario{usuario=Usuario+"M",nombre=Prefix+" Coordinación",idRol=rolBio.idRol,idTipoIdentificacion=tipoId,numeroIdentificacion=Prefix+"M",pass=BCrypt.Net.BCrypt.HashPassword("123"),estado=true,fechaRegistro=DateTimeOffset.UtcNow};Db.Usuarios.Add(coordinador);await Db.SaveChangesAsync();UsrM=coordinador.idCliente;Mant=Cliente();B.Dispose();B=Cliente();var tickets=new List<int>();
  try
  {
   foreach(var(cliente,sufijo) in new[]{(B,"B"),(Mant,"M")})await Redirect(await Post("/Cuenta/Login",new(){["usuario"]=Usuario+sufijo,["pass"]="123"},cliente,"/Cuenta/Login"),"Ingreso "+sufijo);
   async Task<HttpResponseMessage> Enviar(HttpClient c,string ruta,Dictionary<string,string> d,string origen)=>await Post(ruta,d,c,origen);
   async Task<TkTicket> T(int id){Db.ChangeTracker.Clear();return await Db.TkTickets.AsNoTracking().SingleAsync(t=>t.Id==id);}
   async Task<AfMantenimiento> O(int id){Db.ChangeTracker.Clear();return await Db.AfMantenimientos.AsNoTracking().SingleAsync(o=>o.Id==id);}
   async Task<int> Radicar(string codigo,string servicio,string titulo)
   {
    var categoria=await Db.TkCategorias.Where(c=>c.ServicioCodigo==servicio).Select(c=>c.Id).SingleAsync();
    var r=await Enviar(A,"/Tickets/Casos/Registrar",new(){["Entrada.AreaId"]=areas[codigo].ToString(),["Entrada.CategoriaId"]=categoria.ToString(),["Entrada.PrioridadId"]="0",["Entrada.Impacto"]="2",["Entrada.Urgencia"]="2",["Entrada.SituacionServicio"]="2",["Entrada.Titulo"]=Prefix+" "+titulo,["Entrada.Descripcion"]="Falla reportada en la prueba",["Entrada.LugarNovedad"]="Hospitalización, habitación 204"},"/Tickets/Casos/Registrar");
    await Redirect(r,"Radica "+titulo);var id=await Db.TkTickets.Where(t=>t.Titulo==Prefix+" "+titulo).Select(t=>t.Id).SingleAsync();tickets.Add(id);return id;
   }
   Task<HttpResponseMessage> Caso(HttpClient c,string accion,int id,Dictionary<string,string> d){return Enviar(c,"/Tickets/Casos/"+accion+"/"+id,d,"/Tickets/Casos/Detalle/"+id);}
   // Puesta en marcha
   var panel=await AreaGet(Mant,"/ActivoFijo/Biomedica");Check(panel.Contains("Puesta en marcha de Biomédica")&&panel.Contains("Solicitudes de la ticketera")&&panel.Contains("Vencimientos"),"El panel de Biomédica orienta la puesta en marcha y muestra la operación");
   await Guardar(Mant,"/ActivoFijo/Biomedica","panel-inicio");await Guardar(Mant,"/ActivoFijo/CatalogosBiomedica?seccion=ubicaciones","ubicaciones");
   var sistemas=await Get("/ActivoFijo/Sistemas");Check(!sistemas.Contains("Puesta en marcha")&&!sistemas.Contains("af-flujo"),"El panel de Sistemas no cambia");
   async Task DetalleUbicaciones(string ruta,string nombre){var pagina=await AreaGet(Mant,"/ActivoFijo/"+ruta+"?seccion=ubicaciones");Check(System.Text.RegularExpressions.Regex.IsMatch(pagina,"<option selected=\"selected\" value=\"\\d+\">[^<]*· "+nombre+"</option>")&&pagina.Contains("· "+nombre+"</td>")&&!pagina.Contains("· SISTEMAS</td>"),"Las ubicaciones de "+nombre+" muestran su propia dependencia");}
   await DetalleUbicaciones("CatalogosBiomedica","BIOMEDICA");
   var antesUb=await Db.AfUbicaciones.Where(u=>u.Especialidad==EspecialidadAf.Biomedica).Select(u=>u.Id).ToListAsync();var dep=await Db.Dependencias.Where(d=>d.Activa&&d.Sede.Activa).Select(d=>d.Id).FirstAsync();
   await Redirect(await Enviar(Mant,"/ActivoFijo/CatalogosBiomedica/CopiarUbicaciones",new(){["dependenciaId"]=dep.ToString()},"/ActivoFijo/CatalogosBiomedica?seccion=ubicaciones"),"Copia de ubicaciones");
   var copiadas=await Db.AfUbicaciones.Where(u=>u.Especialidad==EspecialidadAf.Biomedica&&!antesUb.Contains(u.Id)).ToListAsync();
   try
   {
   Check(copiadas.Count>0&&copiadas.Any(u=>u.Nombre==Prefix+"U1"),"Biomédica recibe las ubicaciones de Sistemas");
   await Enviar(Mant,"/ActivoFijo/CatalogosBiomedica/CopiarUbicaciones",new(){["dependenciaId"]=dep.ToString()},"/ActivoFijo/CatalogosBiomedica?seccion=ubicaciones");Check(await Db.AfUbicaciones.CountAsync(u=>u.Especialidad==EspecialidadAf.Biomedica)==antesUb.Count+copiadas.Count,"Repetir la copia no duplica ubicaciones");
   await Enviar(A,"/ActivoFijo/Catalogos/CopiarUbicaciones",new(){["dependenciaId"]=dep.ToString()},"/ActivoFijo/Catalogos");Check(!await Db.AfUbicaciones.Where(u=>u.Especialidad==EspecialidadAf.Sistemas).GroupBy(u=>u.Nombre).AnyAsync(g=>g.Count()>1&&g.Key.StartsWith(Prefix)),"Sistemas no copia sobre sí mismo");
   var ub=copiadas.First(u=>u.Nombre==Prefix+"U1").Id;var cat=await Db.AfCategorias.Where(c=>c.Especialidad==EspecialidadAf.Biomedica&&c.Activa).Select(c=>c.Id).FirstAsync();
   // Ticket -> activo -> control y evento -> orden
   var id=await Radicar("BIO","bio.correctivo","monitor no enciende");Check((await T(id)).Descripcion.StartsWith("Lugar de la novedad: Hospitalización, habitación 204"),"El caso conserva el lugar donde ocurre");
   var detalle=await AreaGet(Mant,"/Tickets/Casos/Detalle/"+id);Check(detalle.Contains("El equipo no está en el inventario")&&detalle.Contains(Prefix+"U1"),"El caso permite registrar el equipo faltante");await Guardar(Mant,"/Tickets/Casos/Detalle/"+id,"ticket-sin-activo");
   var categoriaSistemas=Categoria.ToString();var rechazo=await Caso(Mant,"RegistrarActivo",id,new(){["version"]=V((await T(id)).Version),["Nombre"]=Prefix+" ajeno",["CategoriaId"]=categoriaSistemas,["UbicacionId"]=ub.ToString()});Check(!await Db.AfEquipos.AnyAsync(e=>e.Nombre==Prefix+" ajeno"),"No admite categorías de otra área ("+(int)rechazo.StatusCode+")");
   await Redirect(await Caso(Mant,"RegistrarActivo",id,new(){["version"]=V((await T(id)).Version),["Nombre"]=Prefix+" monitor",["CategoriaId"]=cat.ToString(),["UbicacionId"]=ub.ToString(),["Serie"]="ser"+Tag}),"Registra el equipo desde el ticket");
   BioEquipo=await Db.Set<AfVinculoTicket>().Where(v=>v.TicketId==id).Select(v=>v.EquipoId).SingleAsync();var eq=await Eq(BioEquipo);Check(eq.Especialidad==EspecialidadAf.Biomedica&&eq.Codigo.StartsWith("BIO-")&&eq.Serie=="SER"+Tag.ToUpperInvariant()&&await Db.AfMovimientos.AnyAsync(m=>m.EquipoId==eq.Id&&m.Tipo==TipoMovimientoAf.Alta),"El equipo queda en el inventario biomédico con su alta");
   await Caso(Mant,"RegistrarActivo",id,new(){["version"]=V((await T(id)).Version),["Nombre"]=Prefix+" repetido",["CategoriaId"]=cat.ToString(),["UbicacionId"]=ub.ToString()});Check(!await Db.AfEquipos.AnyAsync(e=>e.Nombre==Prefix+" repetido"),"Un caso no registra dos activos");
   var control=await AreaGet(Mant,$"/ActivoFijo/ControlesBiomedica/Registrar?equipoId={BioEquipo}&ticketId={id}");Check(control.Contains("name=\"ticketId\"")&&control.Contains("Volver al ticket"),"El control conserva el ticket de origen");
   Dictionary<string,string> Control(string resultado,string? ticket,DateOnly fecha,DateOnly proxima)=>new(){["EquipoId"]=BioEquipo.ToString(),["Tipo"]="Verificacion",["Resultado"]=resultado,["Fecha"]=F(fecha),["ProximaFecha"]=F(proxima),["Responsable"]="Profesional prueba",["Hallazgos"]="Verificación de prueba",["ticketId"]=ticket??""};
   var rc=await Enviar(Mant,"/ActivoFijo/ControlesBiomedica/Registrar",Control("Conforme",id.ToString(),hoy.AddDays(-40),hoy.AddDays(-5)),"/ActivoFijo/ControlesBiomedica");Check(rc.Headers.Location?.ToString().Contains("/Tickets/Casos/Detalle/"+id)==true&&await Db.TkEventos.AnyAsync(e=>e.TicketId==id&&e.Detalle.Contains("Verificación, resultado conforme")),"El control queda anotado en el ticket");
   var otroCaso=await Radicar("BIO","bio.calibracion","calibración pendiente");var cuantos=await Db.AfControles.CountAsync(c=>c.EquipoId==BioEquipo);await Enviar(Mant,"/ActivoFijo/ControlesBiomedica/Registrar",Control("Conforme",otroCaso.ToString(),hoy,hoy.AddDays(20)),"/ActivoFijo/ControlesBiomedica");Check(await Db.AfControles.CountAsync(c=>c.EquipoId==BioEquipo)==cuantos,"No anota controles en un ticket de otro activo");
   await Redirect(await Enviar(Mant,"/ActivoFijo/EventosBiomedica/Registrar",new(){["EquipoId"]=BioEquipo.ToString(),["Tipo"]="Incidente",["Fecha"]=F(hoy.AddDays(-3)),["FechaLimite"]=F(hoy.AddDays(-1)),["Descripcion"]="Incidente de prueba",["MedidasInmediatas"]="Retiro del servicio",["Responsable"]="Profesional prueba",["Inmoviliza"]="false",["ticketId"]=id.ToString()},"/ActivoFijo/EventosBiomedica"),"Abre tecnovigilancia desde el ticket");
   detalle=await AreaGet(Mant,"/Tickets/Casos/Detalle/"+id);Check(detalle.Contains("· Incidente")&&detalle.Contains("Verificación ·"),"El ticket enlaza sus controles y su tecnovigilancia");await Guardar(Mant,"/Tickets/Casos/Detalle/"+id,"ticket-activo");
   Check(await Db.TkTickets.AnyAsync(t=>t.Id==id&&t.Estado!=EstadosTicket.Resuelto),"Los registros técnicos no resuelven el caso");
   await Redirect(await Caso(Mant,"CrearOrden",id,new(){["version"]=V((await T(id)).Version),["tecnicoId"]=UsrB.ToString(),["fecha"]=F(hoy),["descripcion"]="Revisar fuente de poder",["tipo"]="Correctivo"}),"Crea la orden y la asigna al técnico");
   var ordenId=await Db.Set<AfVinculoTicket>().Where(v=>v.TicketId==id).Select(v=>v.OrdenId!.Value).SingleAsync();Check(await Db.AfComprobaciones.CountAsync(c=>c.OrdenId==ordenId)==6&&await Db.AfMovimientos.AnyAsync(m=>m.OrdenId==ordenId&&m.Motivo.StartsWith("Programación de MT-")),"La orden incluye comprobaciones biomédicas e historial");
   // Aviso y ejecución por el técnico
   var bandeja=await AreaGet(B,"/ActivoFijo/Biomedica");Check(bandeja.Contains($"Orden MT-{ordenId:D6}")&&bandeja.Contains($"/ActivoFijo/MantenimientosBiomedica/Detalle/{ordenId}")||bandeja.Contains($"Orden MT-{ordenId:D6}"),"El técnico recibe el aviso de su orden");Check(!bandeja.Contains("controles técnicos vencidos"),"Los vencimientos generales se avisan solo a la coordinación");
   var perfil=await AreaGet(B,"/Cuenta/Perfil");Check(perfil.Contains("Mantenimientos a mi cargo"),"El perfil cuenta las órdenes de Biomédica");
   var coordina=await AreaGet(Mant,"/ActivoFijo/Biomedica");Check(coordina.Contains("controles técnicos vencidos: 1")&&coordina.Contains("tecnovigilancia vencidos: 1"),"La coordinación recibe los vencimientos del área");
   var vencidos=await AreaGet(Mant,"/ActivoFijo/ControlesBiomedica?vigencia=vencidos");Check(vencidos.Contains(eq.Codigo)&&!(await AreaGet(Mant,"/ActivoFijo/ControlesBiomedica?vigencia=proximos")).Contains(eq.Codigo),"Los controles se filtran por vigencia");
   var orden=await O(ordenId);var tecnico=await AreaGet(B,"/ActivoFijo/MantenimientosBiomedica/Detalle/"+ordenId);Check(!tecnico.Contains("cuentaAsignada")&&!tecnico.Contains("Cancelar orden"),"El técnico no reasigna ni cancela");
   await Enviar(B,"/ActivoFijo/MantenimientosBiomedica/Asignar",new(){["id"]=ordenId.ToString(),["version"]=V(orden.Version),["usuarioTecnicoId"]=UsrM.ToString(),["motivo"]="No autorizado"},"/ActivoFijo/MantenimientosBiomedica");Check((await O(ordenId)).UsuarioTecnicoId==UsrB,"El servidor rechaza la reasignación del técnico");
   await Redirect(await Enviar(Mant,"/ActivoFijo/MantenimientosBiomedica/Asignar",new(){["id"]=ordenId.ToString(),["version"]=V((await O(ordenId)).Version),["usuarioTecnicoId"]=UsrM.ToString(),["motivo"]="Cambio de turno"},"/ActivoFijo/MantenimientosBiomedica"),"La coordinación reasigna");Check((await O(ordenId)).UsuarioTecnicoId==UsrM&&(await T(id)).AsignadoId==UsrM,"La reasignación actualiza también el ticket");
   await Enviar(Mant,"/ActivoFijo/MantenimientosBiomedica/Asignar",new(){["id"]=ordenId.ToString(),["version"]=V((await O(ordenId)).Version),["usuarioTecnicoId"]=UsrB.ToString(),["motivo"]="Regresa al técnico"},"/ActivoFijo/MantenimientosBiomedica");
   await Enviar(Mant,"/ActivoFijo/MantenimientosBiomedica/Asignar",new(){["id"]=ordenId.ToString(),["version"]=V((await O(ordenId)).Version),["usuarioTecnicoId"]=Usr.ToString(),["motivo"]="Cuenta de Sistemas"},"/ActivoFijo/MantenimientosBiomedica");Check((await O(ordenId)).UsuarioTecnicoId==UsrB,"No asigna a cuentas de otra área");
   await Guardar(Mant,"/ActivoFijo/MantenimientosBiomedica/Detalle/"+ordenId,"orden");await Guardar(Mant,"/ActivoFijo/MantenimientosBiomedica/Registrar","orden-nueva");await Guardar(Mant,"/ActivoFijo/MantenimientosBiomedica","ordenes");
   await Redirect(await Enviar(B,"/ActivoFijo/MantenimientosBiomedica/Iniciar",new(){["id"]=ordenId.ToString(),["version"]=V((await O(ordenId)).Version)},"/ActivoFijo/MantenimientosBiomedica"),"El técnico inicia");Check((await T(id)).Estado==EstadosTicket.Atencion&&(await O(ordenId)).Estado==EstadoMantenimientoAf.EnCurso,"Iniciar la orden pone el ticket en atención");
   orden=await O(ordenId);var cierre=new Dictionary<string,string>{["Id"]=ordenId.ToString(),["Version"]=V(orden.Version),["Diagnostico"]="Fuente averiada",["Trabajo"]="Cambio de fuente",["Pruebas"]="Enciende y monitorea",["Costo"]="85000",["Operativo"]="true",["Comprobaciones.OrdenId"]=ordenId.ToString(),["Comprobaciones.VersionOrden"]=V(orden.Version)};
   var n=0;foreach(var c in await Db.AfComprobaciones.AsNoTracking().Where(c=>c.OrdenId==ordenId).OrderBy(c=>c.Id).ToListAsync()){cierre[$"Comprobaciones.Filas[{n}].Id"]=c.Id.ToString();cierre[$"Comprobaciones.Filas[{n}].Version"]=V(c.Version);cierre[$"Comprobaciones.Filas[{n}].Resultado"]="Cumple";n++;}
   await Redirect(await Enviar(B,"/ActivoFijo/MantenimientosBiomedica/FinalizarAsignada",cierre,"/ActivoFijo/MantenimientosBiomedica"),"El técnico finaliza");Check((await O(ordenId)).Estado==EstadoMantenimientoAf.Finalizado&&(await T(id)).Estado==EstadosTicket.Resuelto&&(await Eq(BioEquipo)).Estado==EstadoEquipo.Disponible,"El cierre resuelve el ticket y libera el equipo");
   // Orden directa con cuenta, y preventivos generados para una cuenta
   await Redirect(await Enviar(Mant,"/ActivoFijo/MantenimientosBiomedica/Registrar",new(){["EquipoId"]=BioEquipo.ToString(),["Tipo"]="Preventivo",["Programada"]=F(hoy),["Descripcion"]="Preventivo directo",["modalidad"]="Cuenta",["usuarioTecnicoId"]=UsrB.ToString()},"/ActivoFijo/MantenimientosBiomedica/Registrar"),"Programa con responsable");Check(await Db.AfMantenimientos.AnyAsync(o=>o.Descripcion=="Preventivo directo"&&o.EquipoId==BioEquipo&&o.UsuarioTecnicoId==UsrB),"La orden directa queda en la cuenta del técnico");
   await Enviar(B,"/ActivoFijo/MantenimientosBiomedica/Registrar",new(){["EquipoId"]=BioEquipo.ToString(),["Tipo"]="Preventivo",["Programada"]=F(hoy),["Descripcion"]="Asignación indebida",["modalidad"]="Cuenta",["usuarioTecnicoId"]=UsrM.ToString()},"/ActivoFijo/MantenimientosBiomedica/Registrar");Check(!await Db.AfMantenimientos.AnyAsync(o=>o.Descripcion=="Asignación indebida"),"El técnico no asigna órdenes a otra cuenta");
   await Enviar(Mant,"/ActivoFijo/MantenimientosBiomedica/Plan",new(){["EquipoId"]=BioEquipo.ToString(),["Nombre"]=Prefix+" plan",["FrecuenciaMeses"]="6",["ProximaFecha"]=F(hoy.AddDays(-2)),["Actividades"]="Limpieza\nPrueba de alarmas"},"/ActivoFijo/MantenimientosBiomedica");await Guardar(Mant,"/ActivoFijo/Biomedica","panel-operacion");
   await Enviar(Mant,"/ActivoFijo/MantenimientosBiomedica/Generar",new(){["equipoId"]=BioEquipo.ToString(),["usuarioTecnicoId"]=UsrB.ToString()},"/ActivoFijo/MantenimientosBiomedica");Check(await Db.AfMantenimientos.AnyAsync(o=>o.PlanId!=null&&o.EquipoId==BioEquipo&&o.UsuarioTecnicoId==UsrB),"Los preventivos se generan a nombre de una cuenta");
   var propias=await AreaGet(B,"/ActivoFijo/MantenimientosBiomedica");Check(propias.Contains("Mi seguimiento técnico")&&!propias.Contains("Carga de trabajo por responsable"),"El técnico entra a sus órdenes");Check((await AreaGet(Mant,"/ActivoFijo/MantenimientosBiomedica")).Contains("Carga de trabajo por responsable"),"La coordinación ve la carga del equipo");
   foreach(var ruta in new[]{"EquiposBiomedica","ControlesBiomedica","EventosBiomedica","RepuestosBiomedica","MovimientosBiomedica","IncidenciasBiomedica","DocumentosBiomedica"})Check((await B.GetAsync("/ActivoFijo/"+ruta)).IsSuccessStatusCode,"El técnico abre "+ruta);
   foreach(var ruta in new[]{"ReportesBiomedica/Gestion","CatalogosBiomedica","ContratosBiomedica","BajasBiomedica","Mantenimiento","MantenimientosMantenimiento","Equipos"})Check(!(await B.GetAsync("/ActivoFijo/"+ruta)).IsSuccessStatusCode,"El técnico no abre "+ruta);
   Check(!(await B.GetAsync("/Configuracion/Usuarios")).IsSuccessStatusCode,"El técnico no abre Configuración");Check((await B.GetAsync("/Tickets/Casos/Detalle/"+id)).IsSuccessStatusCode,"El técnico consulta los casos de su área");
   // Indicadores
   var ind=await AreaGet(Mant,"/ActivoFijo/ReportesBiomedica/Gestion");Check(ind.Contains("Cumplimiento preventivo")&&ind.Contains("Calibración vigente")&&ind.Contains("85.000")&&ind.Contains(Prefix+"B"),"Los indicadores reúnen órdenes, costos y responsables");await Guardar(Mant,"/ActivoFijo/ReportesBiomedica/Gestion","gestion");
   Check((await AreaGet(Mant,"/ActivoFijo/ReportesBiomedica/ImprimirGestion")).Contains("Cumplimiento del cronograma"),"Informe imprimible de gestión");var xls=await Mant.GetAsync("/ActivoFijo/ReportesBiomedica/ExcelGestion");Check(xls.IsSuccessStatusCode&&(await xls.Content.ReadAsByteArrayAsync())[0]==(byte)'P',"Excel de gestión");
   Check((await Mant.GetAsync("/ActivoFijo/ReportesBiomedica/Gestion?desde=2030-01-01&hasta=2030-02-01")).StatusCode==HttpStatusCode.Redirect,"Un período inválido vuelve al período inicial");Check((await A.GetAsync("/ActivoFijo/Reportes/Gestion")).StatusCode==HttpStatusCode.NotFound,"Sistemas conserva sus propios reportes");
   Check((await AreaGet(Mant,"/ActivoFijo/ReportesBiomedica")).Contains("Reportes de Biomédica"),"El título corresponde al área");
   // Mantenimiento: instalación sin inventario previo
   await Db.Usuarios.Where(u=>u.idCliente==UsrM).ExecuteUpdateAsync(s=>s.SetProperty(u=>u.idRol,rolMnt.idRol));Mant.Dispose();Mant=Cliente();await Redirect(await Post("/Cuenta/Login",new(){["usuario"]=Usuario+"M",["pass"]="123"},Mant,"/Cuenta/Login"),"Ingreso Mantenimiento");
   await DetalleUbicaciones("CatalogosMantenimiento","MANTENIMIENTO");
   await Db.Usuarios.Where(u=>u.idCliente==UsrB).ExecuteUpdateAsync(s=>s.SetProperty(u=>u.idRol,tecMnt.idRol));B.Dispose();B=Cliente();await Redirect(await Post("/Cuenta/Login",new(){["usuario"]=Usuario+"B",["pass"]="123"},B,"/Cuenta/Login"),"Ingreso técnico de Mantenimiento");
   Check((await AreaGet(B,"/ActivoFijo/Mantenimiento")).Contains("Órdenes de trabajo")&&!(await B.GetAsync("/ActivoFijo/Biomedica")).IsSuccessStatusCode,"El técnico de Mantenimiento entra solo a su área");
   var ubM=new AfUbicacion{Especialidad=EspecialidadAf.Mantenimiento,Nombre=Prefix+"UM",DependenciaId=dep};Db.AfUbicaciones.Add(ubM);await Db.SaveChangesAsync();var catM=await Db.AfCategorias.Where(c=>c.Especialidad==EspecialidadAf.Mantenimiento&&c.Activa).Select(c=>c.Id).FirstAsync();
   var infra=await Radicar("MNT","mnt.preventivo","lámpara dañada");await Redirect(await Caso(Mant,"RegistrarActivo",infra,new(){["version"]=V((await T(infra)).Version),["Nombre"]=Prefix+" iluminación",["CategoriaId"]=catM.ToString(),["UbicacionId"]=ubM.Id.ToString()}),"Registra la instalación desde el ticket");
   detalle=await AreaGet(Mant,"/Tickets/Casos/Detalle/"+infra);var lista=await AreaGet(Mant,"/ActivoFijo/MantenimientosMantenimiento/Registrar");Check(lista.Contains(Prefix+"B"),"La coordinación de Mantenimiento encuentra al técnico");
   await Redirect(await Caso(Mant,"CrearOrden",infra,new(){["version"]=V((await T(infra)).Version),["tecnicoId"]=UsrB.ToString(),["fecha"]=F(hoy),["descripcion"]="Cambiar lámpara",["tipo"]="Correctivo"}),"Asigna la orden al técnico de Mantenimiento");var om=await Db.Set<AfVinculoTicket>().Where(v=>v.TicketId==infra).Select(v=>v.OrdenId!.Value).SingleAsync();
   await Redirect(await Enviar(B,"/ActivoFijo/MantenimientosMantenimiento/Iniciar",new(){["id"]=om.ToString(),["version"]=V((await O(om)).Version)},"/ActivoFijo/MantenimientosMantenimiento"),"El técnico de Mantenimiento inicia");Check((await O(om)).Estado==EstadoMantenimientoAf.EnCurso&&(await T(infra)).Estado==EstadosTicket.Atencion,"La orden de Mantenimiento actualiza su ticket");
Check(detalle.Contains("Registrar inspección o ronda")&&!detalle.Contains("Abrir seguimiento de tecnovigilancia")&&System.Text.RegularExpressions.Regex.IsMatch(detalle,"value=\"Preventivo\" selected"),"Mantenimiento ofrece ronda y sugiere orden preventiva según el servicio");
   panel=await AreaGet(Mant,"/ActivoFijo/Mantenimiento");Check(panel.Contains("Solicitudes de la ticketera")&&!panel.Contains("Tecnovigilancia →"),"El panel de Mantenimiento es propio del área");await Guardar(Mant,"/ActivoFijo/Mantenimiento","panel-mantenimiento");await Guardar(A,"/Tickets/Casos/Registrar?codigoArea=MNT","radicar");
   Check((await AreaGet(Mant,"/ActivoFijo/ReportesMantenimiento/Gestion")).Contains("Órdenes atrasadas"),"Indicadores de Mantenimiento");
   }
   finally{Db.ChangeTracker.Clear();var ids=copiadas.Select(u=>u.Id).ToList();await Limpiar(tickets,ids);}
  }
  finally{Db.ChangeTracker.Clear();await Db.Permisos.Where(p=>p.RolId==rolTecnico.idRol).ExecuteDeleteAsync();await Db.TkRolesAreas.Where(p=>p.RolId==rolTecnico.idRol).ExecuteDeleteAsync();}
 }
 // Retira los casos y las ubicaciones copiadas de esta prueba; los activos se conservan para la limpieza general.
 private async Task Limpiar(List<int> tickets,List<int> ubicaciones)
 {
  await Db.Set<AfVinculoTicket>().Where(v=>tickets.Contains(v.TicketId)).ExecuteDeleteAsync();await Db.TkMensajes.Where(m=>tickets.Contains(m.TicketId)).ExecuteDeleteAsync();await Db.TkEventos.Where(m=>tickets.Contains(m.TicketId)).ExecuteDeleteAsync();await Db.TkTickets.Where(t=>tickets.Contains(t.Id)).ExecuteDeleteAsync();
  var usadas=await Db.AfEquipos.Where(e=>ubicaciones.Contains(e.UbicacionId)&&e.Nombre.StartsWith(Prefix)).Select(e=>e.UbicacionId).Distinct().ToListAsync();await Db.AfUbicaciones.Where(u=>ubicaciones.Contains(u.Id)&&!usadas.Contains(u.Id)).ExecuteDeleteAsync();
  foreach(var u in new[]{UsrB,UsrM})await Db.Database.ExecuteSqlAsync($"DELETE dbo.NavNotificacionesLeidas WHERE UsuarioId={u}");
 }
}
