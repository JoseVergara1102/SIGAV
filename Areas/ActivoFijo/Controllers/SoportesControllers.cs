using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Data;
using Sigav.Security;
using Sigav.Models.Navegacion;
using Sigav.Services;
using Sigav.Services.ActivoFijo;
using Sigav.Services.TalentoHumano;
namespace Sigav.Areas.ActivoFijo.Controllers;
[Modulo("af.sistemas.catalogos")]
public class CatalogosController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,ILogger<CatalogosController> log):AfController(db,nav,af,r,log)
{
 private async Task Dependencias(){ViewBag.Dependencias=new SelectList(await Db.Dependencias.AsNoTracking().Where(d=>d.Activa&&d.Sede.Activa).Select(d=>new{d.Id,Nombre=d.Sede.Nombre+" · "+d.Nombre}).ToListAsync(),"Id","Nombre");}
 [HttpGet,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Editar(string tipo,int id)
 {
  CatalogoEntrada? x=null;
  if(tipo=="Categoria"){var c=await Db.AfCategorias.AsNoTracking().SingleOrDefaultAsync(c=>c.Id==id);if(c!=null)x=new(){Id=c.Id,Tipo=tipo,Nombre=c.Nombre,Version=Convert.ToBase64String(c.Version)};}
  if(tipo=="Proveedor"){var p=await Db.AfProveedores.AsNoTracking().SingleOrDefaultAsync(p=>p.Id==id);if(p!=null)x=new(){Id=p.Id,Tipo=tipo,Nombre=p.Nombre,Nit=p.Nit,Contacto=p.Contacto,Telefono=p.Telefono,Email=p.Email,Direccion=p.Direccion,Version=Convert.ToBase64String(p.Version)};}
  if(tipo=="Ubicacion"){var u=await Db.AfUbicaciones.AsNoTracking().SingleOrDefaultAsync(u=>u.Id==id);if(u!=null)x=new(){Id=u.Id,Tipo=tipo,Nombre=u.Nombre,DependenciaId=u.DependenciaId,Version=Convert.ToBase64String(u.Version)};}
  if(tipo=="Grupo"){var g=await Db.AfGruposResponsables.AsNoTracking().SingleOrDefaultAsync(g=>g.Id==id);if(g!=null)x=new(){Id=g.Id,Tipo=tipo,Nombre=g.Nombre,Version=Convert.ToBase64String(g.Version)};}
  if(x==null)return NotFound();await Dependencias();return View(x);
 }
 [HttpPost,Permiso(AccionPermiso.Editar)]public async Task<IActionResult> Editar(CatalogoEntrada x)
 {
  if(ModelState.IsValid)try
  {
   switch(x.Tipo)
   {
    case "Categoria":var c=await Db.AfCategorias.SingleOrDefaultAsync(c=>c.Id==x.Id)??throw new ReglaThException("Categoría no encontrada.");Af.Version(c,x.Version);c.Nombre=x.Nombre.Trim();break;
    case "Proveedor":var p=await Db.AfProveedores.SingleOrDefaultAsync(p=>p.Id==x.Id)??throw new ReglaThException("Proveedor no encontrado.");Af.Version(p,x.Version);p.Nombre=x.Nombre.Trim();p.Nit=string.IsNullOrWhiteSpace(x.Nit)?null:x.Nit.Trim();p.Contacto=x.Contacto;p.Telefono=x.Telefono;p.Email=x.Email;p.Direccion=x.Direccion;break;
    case "Ubicacion":var u=await Db.AfUbicaciones.SingleOrDefaultAsync(u=>u.Id==x.Id)??throw new ReglaThException("Ubicación no encontrada.");Af.Version(u,x.Version);if(x.DependenciaId!=u.DependenciaId)throw new ReglaThException("Para cambiar de dependencia crea una ubicación y registra el traslado de los activos. Puedes corregir el nombre de esta ubicación.");u.Nombre=x.Nombre.Trim();break;
    case "Grupo":var g=await Db.AfGruposResponsables.SingleOrDefaultAsync(g=>g.Id==x.Id)??throw new ReglaThException("Grupo no encontrado.");Af.Version(g,x.Version);var nombre=await NombreGrupo(x.Nombre,g.Id);foreach(var e in await Db.AfEquipos.Where(e=>e.ResponsableGenerico==g.Nombre).ToListAsync())e.ResponsableGenerico=nombre;g.Nombre=nombre;break;
    default:throw new ReglaThException("Tipo de catálogo inválido.");
   }
   await Db.SaveChangesAsync();TempData["Mensaje"]="Catálogo actualizado.";return RedirectToAction(nameof(Index),new{seccion=Seccion(x.Tipo)});
  }catch(Exception ex)when(Controlado(ex)){Error(ex);}await Dependencias();return View(x);
 }
 [HttpGet]public async Task<IActionResult> Index(string seccion="categorias",string? q=null,string? estado=null,int pagina=1,int tamano=15)
 {
  seccion=seccion is "proveedores" or "ubicaciones" or "grupos"?seccion:"categorias";q=string.IsNullOrWhiteSpace(q)?null:q.Trim();estado=estado is "activo" or "inactivo"?estado:null;
  tamano=15;pagina=Math.Clamp(pagina,1,100000);
  var categorias=Db.AfCategorias.AsNoTracking().Where(c=>(q==null||c.Nombre.Contains(q))&&(estado==null||c.Activa==(estado=="activo")));
  var proveedores=Db.AfProveedores.AsNoTracking().Where(p=>(q==null||p.Nombre.Contains(q)||p.Nit!=null&&p.Nit.Contains(q)||p.Contacto!=null&&p.Contacto.Contains(q))&&(estado==null||p.Activo==(estado=="activo")));
  var ubicaciones=Db.AfUbicaciones.AsNoTracking().Include(u=>u.Dependencia).ThenInclude(d=>d.Sede).Where(u=>(q==null||u.Nombre.Contains(q)||u.Dependencia.Nombre.Contains(q)||u.Dependencia.Sede.Nombre.Contains(q))&&(estado==null||u.Activa==(estado=="activo")));
  var grupos=Db.AfGruposResponsables.AsNoTracking().Where(g=>(q==null||g.Nombre.Contains(q))&&(estado==null||g.Activo==(estado=="activo")));ViewBag.CantidadGrupos=await Db.AfGruposResponsables.CountAsync();
  ViewBag.CantidadCategorias=await Db.AfCategorias.CountAsync();ViewBag.CantidadProveedores=await Db.AfProveedores.CountAsync();ViewBag.CantidadUbicaciones=await Db.AfUbicaciones.CountAsync();
  var total=seccion=="proveedores"?await proveedores.CountAsync():seccion=="ubicaciones"?await ubicaciones.CountAsync():seccion=="grupos"?await grupos.CountAsync():await categorias.CountAsync();pagina=Math.Min(pagina,Math.Max(1,(total+tamano-1)/tamano));
  ViewBag.Seccion=seccion;ViewBag.Q=q;ViewBag.Estado=estado;ViewBag.Total=total;ViewBag.Pagina=pagina;ViewBag.Tamano=tamano;
  ViewBag.Proveedores=seccion=="proveedores"?await proveedores.OrderBy(p=>p.Nombre).ThenBy(p=>p.Id).Skip((pagina-1)*tamano).Take(tamano).ToListAsync():new List<AfProveedor>();
  ViewBag.Ubicaciones=seccion=="ubicaciones"?await ubicaciones.OrderBy(u=>u.Nombre).ThenBy(u=>u.Id).Skip((pagina-1)*tamano).Take(tamano).ToListAsync():new List<AfUbicacion>();
  if(seccion=="grupos"){var pag=await grupos.OrderBy(g=>g.Nombre).Skip((pagina-1)*tamano).Take(tamano).ToListAsync();var nombres=pag.Select(g=>g.Nombre).ToArray();ViewBag.Grupos=pag;ViewBag.EquiposGrupo=await Db.AfEquipos.Where(e=>e.ResponsableGenerico!=null&&nombres.Contains(e.ResponsableGenerico)).GroupBy(e=>e.ResponsableGenerico!).Select(g=>new{g.Key,Total=g.Count()}).ToDictionaryAsync(g=>g.Key,g=>g.Total);}
  if(seccion=="ubicaciones")await Dependencias();
  return View(seccion=="categorias"?await categorias.OrderBy(c=>c.Nombre).ThenBy(c=>c.Id).Skip((pagina-1)*tamano).Take(tamano).ToListAsync():new List<AfCategoria>());
 }
 [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Categoria([Bind("Nombre")]AfCategoria x)=>Ejecutar(async()=>{ActivoFijoService.Validar(x);Db.AfCategorias.Add(new(){Nombre=x.Nombre.Trim()});await Db.SaveChangesAsync();},"Categoría registrada.");
 [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Proveedor([Bind("Nit,Nombre,Contacto,Telefono,Email,Direccion")]AfProveedor x)=>Ejecutar(async()=>{ActivoFijoService.Validar(x);Db.AfProveedores.Add(new(){Nit=string.IsNullOrWhiteSpace(x.Nit)?null:x.Nit.Trim(),Nombre=x.Nombre.Trim(),Contacto=x.Contacto,Telefono=x.Telefono,Email=x.Email,Direccion=x.Direccion});await Db.SaveChangesAsync();},"Proveedor registrado.",valores:new{seccion="proveedores"});
 [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Ubicacion([Bind("DependenciaId,Nombre")]AfUbicacion x)=>Ejecutar(async()=>{ActivoFijoService.Validar(x);if(!await Db.Dependencias.AnyAsync(d=>d.Id==x.DependenciaId&&d.Activa&&d.Sede.Activa))throw new ReglaThException("Selecciona una dependencia activa.");Db.AfUbicaciones.Add(new(){DependenciaId=x.DependenciaId,Nombre=x.Nombre.Trim()});await Db.SaveChangesAsync();},"Ubicación registrada.",valores:new{seccion="ubicaciones"});
 private static string Seccion(string tipo)=>tipo switch{"Proveedor"=>"proveedores","Ubicacion"=>"ubicaciones","Grupo"=>"grupos",_=>"categorias"};
 // Estos nombres solo identifican la custodia del equipo: no crean colaboradores, usuarios ni registros de nómina.
 private async Task<string> NombreGrupo(string? nombre,int id=0)
 {
  nombre=string.Join(' ',(nombre??"").Split(' ',StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();
  if(nombre.Length is 0 or >80)throw new ReglaThException("Escribe un nombre de hasta 80 caracteres.");
  if(await Db.AfGruposResponsables.AnyAsync(g=>g.Id!=id&&g.Nombre==nombre))throw new ReglaThException("Ya existe un grupo con ese nombre. Si está inactivo, actívalo.");return nombre;
 }
 [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult> Grupo(string nombre)=>Ejecutar(async()=>{Db.AfGruposResponsables.Add(new(){Nombre=await NombreGrupo(nombre)});await Db.SaveChangesAsync();},"Grupo registrado. Ya aparece al asignar responsable.",valores:new{seccion="grupos"});
 [HttpPost,Elimina,Permiso(AccionPermiso.Editar)]public Task<IActionResult> EliminarGrupo(int id,string version)=>Ejecutar(async()=>{var g=await Db.AfGruposResponsables.SingleOrDefaultAsync(g=>g.Id==id)??throw new ReglaThException("Grupo no encontrado.");Af.Version(g,version);if(await Db.AfEquipos.AnyAsync(e=>e.ResponsableGenerico==g.Nombre))throw new ReglaThException("El grupo tiene equipos a cargo. Desactívalo para que no se ofrezca en nuevas asignaciones.");Db.AfGruposResponsables.Remove(g);await Db.SaveChangesAsync();},"Grupo eliminado.",valores:new{seccion="grupos"});
 // Mantenimiento y Biomédica parten de los servicios ya registrados por Sistemas; no se duplican los existentes.
 [HttpPost,Permiso(AccionPermiso.Crear)]public Task<IActionResult> CopiarUbicaciones(int dependenciaId)=>Ejecutar(async()=>
 {
  var especialidad=HttpContext.RequestServices.GetRequiredService<ContextoAf>().Especialidad;if(especialidad==EspecialidadAf.Sistemas)throw new ReglaThException("Las ubicaciones de Sistemas son el origen de esta copia.");
  if(!await Db.Dependencias.AnyAsync(d=>d.Id==dependenciaId&&d.Activa&&d.Sede.Activa))throw new ReglaThException("Selecciona una dependencia activa.");
  var origen=await Db.AfUbicaciones.IgnoreQueryFilters().AsNoTracking().Where(u=>u.Especialidad==EspecialidadAf.Sistemas&&u.Activa).Select(u=>u.Nombre).Distinct().ToListAsync();
  var propias=(await Db.AfUbicaciones.Select(u=>u.Nombre).ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase);
  var nuevas=origen.Where(propias.Add).ToList();if(nuevas.Count==0)throw new ReglaThException("Todas las ubicaciones de Sistemas ya existen en esta área.");
  foreach(var nombre in nuevas)Db.AfUbicaciones.Add(new(){DependenciaId=dependenciaId,Nombre=nombre});await Db.SaveChangesAsync();
 },"Ubicaciones copiadas. Puedes editarlas o desactivarlas sin afectar a Sistemas.",valores:new{seccion="ubicaciones"});
 [HttpPost,Permiso(AccionPermiso.Editar)]public Task<IActionResult> Estado(string tipo,int id,string version,bool activo)=>Ejecutar(async()=>{switch(tipo){case "Categoria":var c=await Db.AfCategorias.SingleOrDefaultAsync(c=>c.Id==id)??throw new ReglaThException("Categoría no encontrada.");Af.Version(c,version);c.Activa=activo;break;case "Proveedor":var p=await Db.AfProveedores.SingleOrDefaultAsync(p=>p.Id==id)??throw new ReglaThException("Proveedor no encontrado.");Af.Version(p,version);p.Activo=activo;break;case "Ubicacion":var u=await Db.AfUbicaciones.SingleOrDefaultAsync(u=>u.Id==id)??throw new ReglaThException("Ubicación no encontrada.");Af.Version(u,version);u.Activa=activo;break;case "Grupo":var g=await Db.AfGruposResponsables.SingleOrDefaultAsync(g=>g.Id==id)??throw new ReglaThException("Grupo no encontrado.");Af.Version(g,version);g.Activo=activo;break;default:throw new ReglaThException("Catálogo no válido.");}await Db.SaveChangesAsync();},"Estado del catálogo actualizado.",valores:new{seccion=Seccion(tipo)});
}
[Modulo("af.sistemas.documentos")]
public class DocumentosController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,ArchivoActivoService archivos,ILogger<DocumentosController> log):AfController(db,nav,af,r,log)
{
 [HttpGet]public async Task<IActionResult> Index(int? equipoId){ViewBag.EquipoId=equipoId;return View(await Db.AfAdjuntos.AsNoTracking().Include(a=>a.Equipo).Where(a=>equipoId==null||a.EquipoId==equipoId).OrderByDescending(a=>a.Id).Take(500).ToListAsync());}
 [HttpPost,Permiso(AccionPermiso.Crear),RequestSizeLimit(11*1024*1024)]public async Task<IActionResult> Cargar(int equipoId,CategoriaAdjuntoAf categoria,IFormFile? archivo)
 {
  AfAdjunto? a=null;try{await Af.Equipo(equipoId);if(archivo==null)throw new ReglaThException("Selecciona un documento.");a=await archivos.Guardar(archivo,equipoId,categoria,Nav.UsuarioId);Db.AfAdjuntos.Add(a);await Db.SaveChangesAsync();TempData["Mensaje"]="Soporte guardado en el archivo privado del equipo.";}catch(Exception ex)when(Controlado(ex)){if(a!=null)archivos.Descartar(a);Error(ex);TempData["Error"]=ViewData["Error"];}return RedirectToAction(nameof(Index),new{equipoId});
 }
 [HttpGet]public async Task<IActionResult> Visualizar(int id)
 {
  var a=await Db.AfAdjuntos.AsNoTracking().SingleOrDefaultAsync(a=>a.Id==id&&!a.Anulado&&(a.TipoContenido=="image/png"||a.TipoContenido=="image/jpeg"));
  if(a==null)return NotFound();
  Response.Headers["X-Content-Type-Options"]="nosniff";
  return PhysicalFile(archivos.Ruta(a),a.TipoContenido);
 }
 [HttpGet]public async Task<IActionResult> Descargar(int id){var a=await Db.AfAdjuntos.AsNoTracking().SingleOrDefaultAsync(a=>a.Id==id&&!a.Anulado);if(a==null)return NotFound();Response.Headers["X-Content-Type-Options"]="nosniff";return PhysicalFile(archivos.Ruta(a),a.TipoContenido,a.Nombre);}
 [HttpPost,Permiso(AccionPermiso.Anular)]public Task<IActionResult> Anular(int id,string version)=>Ejecutar(async()=>{var a=await Db.AfAdjuntos.SingleOrDefaultAsync(a=>a.Id==id&&!a.Anulado)??throw new ReglaThException("Documento no encontrado.");if(await Db.Set<AfEvidenciaOrden>().AnyAsync(v=>v.AdjuntoId==a.Id&&Db.Set<AfRevisionOrden>().Any(r=>r.OrdenId==v.OrdenId&&(r.Estado=="Pendiente"||r.Estado=="Aprobada"))))throw new ReglaThException("La evidencia pertenece a una entrega en revisión o aprobada. Se conserva sin anular.");Af.Version(a,version);a.Anulado=true;await Db.SaveChangesAsync();},"Documento anulado; se conserva la trazabilidad.");
}
[Modulo("af.sistemas.reportes")]
public class ReportesController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,ILogger<ReportesController> log):AfController(db,nav,af,r,log)
{
 [HttpGet]public async Task<IActionResult> Costos(DateOnly? corte,int? ubicacionId,int? categoriaId,int? responsableId){await Opciones();return View(await HttpContext.RequestServices.GetRequiredService<CostosActivosService>().Consultar(corte,ubicacionId,categoriaId,responsableId));}
 [HttpGet]public async Task<IActionResult> Renovacion(string? q,int? ubicacionId,int pagina=1){await Opciones();return View(await HttpContext.RequestServices.GetRequiredService<RevisionTecnologicaService>().Consultar(q,ubicacionId,pagina));}
 private GestionEspecialidadService Gestiones=>HttpContext.RequestServices.GetRequiredService<GestionEspecialidadService>();
 private bool EsEspecialidad=>!HttpContext.RequestServices.GetRequiredService<ContextoAf>().EsSistemas;
 [HttpGet]public async Task<IActionResult> Gestion(DateOnly? desde,DateOnly? hasta)
 {
  if(!EsEspecialidad)return NotFound();
  try{return View(await Gestiones.Indicadores(desde,hasta));}catch(ReglaThException ex)when(desde.HasValue||hasta.HasValue){TempData["Error"]=ex.Message;return RedirectToAction(nameof(Gestion));}
 }
 private async Task<Sigav.Areas.TalentoHumano.Models.ReporteInstitucional> InformeGestion(DateOnly? desde,DateOnly? hasta)
 {
  var m=await Gestiones.Indicadores(desde,hasta);var r=await Reporte("Indicadores de gestión · "+HttpContext.RequestServices.GetRequiredService<ContextoAf>().Nombre,$"Período {m.Desde:dd/MM/yyyy} a {m.Hasta:dd/MM/yyyy} · Consulta {m.Corte:dd/MM/yyyy}");
  (r.Columnas,r.Filas)=GestionEspecialidadService.Tabla(m);r.Nota="Calculado con las órdenes, controles y solicitudes registrados en el sistema. Los estados abiertos, la disponibilidad y las coberturas corresponden a la fecha de consulta.";return r;
 }
 [HttpGet,Permiso(AccionPermiso.Imprimir)]public async Task<IActionResult> ImprimirGestion(DateOnly? desde,DateOnly? hasta)=>EsEspecialidad?base.Imprimir(await InformeGestion(desde,hasta)):NotFound();
 [HttpGet,Permiso(AccionPermiso.Exportar)]public async Task<IActionResult> ExcelGestion(DateOnly? desde,DateOnly? hasta)=>EsEspecialidad?await Excel(await InformeGestion(desde,hasta),"Indicadores-gestion"):NotFound();
 [HttpGet]public async Task<IActionResult> Index(){await Opciones();return View();}
 private async Task<Sigav.Areas.TalentoHumano.Models.ReporteInstitucional> Datos(string tipo,int? ubicacionId,DateOnly? corte,int? categoriaId=null,int? responsableId=null)
 {
  var codigos=new Dictionary<string,string>{{"Costos","af.sistemas.inventario"},{"Ubicaciones","af.sistemas.inventario"},{"Responsables","af.sistemas.inventario"},{"Antivirus","af.sistemas.inventario"},{"Monitores","af.sistemas.inventario"},{"Cantidades","af.sistemas.inventario"},{"Inventario","af.sistemas.inventario"},{"Garantias","af.sistemas.inventario"},{"Depreciacion","af.sistemas.inventario"},{"Mantenimientos","af.sistemas.mantenimientos"},{"Incidencias","af.sistemas.incidencias"},{"Licencias","af.sistemas.licencias"},{"Bajas","af.sistemas.bajas"}};
  if(!codigos.TryGetValue(tipo,out var codigo)||!await Nav.PuedeAsync(codigo))throw new ReglaThException("Tu rol no tiene acceso al origen de este reporte.");
  var fecha=corte??ActivoFijoService.Hoy;if(fecha.Year<1900||fecha.Year>2100)throw new ReglaThException("Fecha de corte inválida.");var reporte=await Reporte(Af.EspecialidadNombre+" · "+tipo,$"Consulta: {fecha:dd/MM/yyyy}");
  var inventario=Af.Equipos().AsNoTracking().Where(e=>(ubicacionId==null||e.UbicacionId==ubicacionId)&&(categoriaId==null||e.CategoriaId==categoriaId)&&(responsableId==null||e.ResponsableId==responsableId));
  var vigentes=inventario.Where(e=>e.Activo&&e.Estado!=EstadoEquipo.Baja);
  if(tipo=="Costos")
  {
   var costos=await HttpContext.RequestServices.GetRequiredService<CostosActivosService>().Consultar(corte,ubicacionId,categoriaId,responsableId);
   reporte.Titulo=Af.EspecialidadNombre+" · Costos documentados por activo";
   reporte.Columnas=["Código","Activo","Categoría","Ubicación actual","Responsable","Adquisición COP","Mantenimiento COP","Órdenes finalizadas","Costo parcial COP","Mantenimiento / adquisición %"];
   foreach(var f in costos.Filas)reporte.Filas.Add([f.Codigo,f.Nombre,f.Categoria,f.Ubicacion,f.Responsable,f.Adquisicion.ToString("0.00"),f.Mantenimiento.ToString("0.00"),f.Ordenes.ToString(),f.Total.ToString("0.00"),f.Relacion?.ToString("0.00")??"Sin costo base"]);
   reporte.Filas.Add(["TOTAL","","","","",costos.Adquisicion.ToString("0.00"),costos.Mantenimiento.ToString("0.00"),costos.Filas.Sum(f=>f.Ordenes).ToString(),costos.Total.ToString("0.00"),""]);
   reporte.Nota=CostosActivos.Alcance;reporte.Parrafos.Add(costos.SinCosto+" activos sin costo de adquisición registrado.");
  }
  else if(tipo is "Ubicaciones" or "Responsables")
  {
   reporte.Columnas=[tipo=="Ubicaciones"?"Ubicación":"Responsable","Cantidad de equipos"];
   var grupos=tipo=="Ubicaciones"
    ?await vigentes.GroupBy(e=>e.Ubicacion.Dependencia.Sede.Nombre+" · "+e.Ubicacion.Dependencia.Nombre+" · "+e.Ubicacion.Nombre).Select(g=>new{Nombre=g.Key,Total=g.Count()}).ToListAsync()
    :await vigentes.GroupBy(e=>e.ResponsableId==null?e.ResponsableGenerico??"Sin responsable":e.Responsable!.Nombres+" "+e.Responsable.Apellidos+" (ID "+e.ResponsableId+")").Select(g=>new{Nombre=g.Key,Total=g.Count()}).ToListAsync();
   reporte.Filas=grupos.OrderByDescending(g=>g.Total).ThenBy(g=>g.Nombre).Select(g=>new List<string>{g.Nombre,g.Total.ToString()}).ToList();
   reporte.Filas.Add(["TOTAL DE EQUIPOS",grupos.Sum(g=>g.Total).ToString()]);
   reporte.Nota="Equipos activos y no dados de baja. Se aplican los filtros de ubicación, categoría y responsable.";
  }
  else if(tipo is "Antivirus" or "Monitores")
  {
   var q=vigentes;
   if(tipo=="Antivirus")q=q.Where(e=>e.Categoria.Nombre=="Computador de escritorio"||e.Categoria.Nombre=="Portátil"||e.Categoria.Nombre=="Servidor"||e.Categoria.Nombre=="Equipo virtual");
   else q=q.Where(e=>e.MonitorMarca!=null||e.MonitorModelo!=null||e.MonitorSerie!=null||e.MonitorTamano!=null||e.MonitorResolucion!=null||e.MonitorConexion!=null||e.MonitorObservaciones!=null);
   if(await q.CountAsync()>10000)throw new ReglaThException("Aplica filtros para reportar hasta 10000 equipos.");
   var filas=await q.OrderBy(e=>e.Codigo).ToListAsync();
   reporte.Columnas=["Código","Equipo","Categoría","Ubicación","Responsable"];
   reporte.Columnas.AddRange(tipo=="Antivirus"?new[]{"Antivirus instalado","Sistema operativo"}:new[]{"Marca monitor","Modelo monitor","Serial monitor","Pulgadas","Resolución","Conexión","Observaciones"});
   foreach(var e in filas){var fila=new List<string>{e.Codigo,e.Nombre,e.Categoria.Nombre,e.Ubicacion.Descripcion,e.ResponsableNombre??"Sin responsable"};fila.AddRange(tipo=="Antivirus"?new[]{e.AntivirusInstalado==null?"Sin verificar":e.AntivirusInstalado==true?"Sí":"No",e.SistemaOperativo??""}:new[]{e.MonitorMarca??"",e.MonitorModelo??"",e.MonitorSerie??"",e.MonitorTamano??"",e.MonitorResolucion??"",e.MonitorConexion??"",e.MonitorObservaciones??""});reporte.Filas.Add(fila);}
   reporte.Parrafos.Add("Total de registros: "+filas.Count);
   reporte.Nota=tipo=="Antivirus"?"Solo computadores de escritorio, portátiles, servidores y equipos virtuales vigentes. La instalación registrada no acredita actualización ni vigencia.":"Monitores asociados a equipos vigentes; una unidad por equipo con datos de monitor. No se suma a equipos con registro propio.";
  }
  else if(tipo=="Cantidades")
  {
   var q=vigentes;
   var grupos=await q.GroupBy(e=>e.Categoria.Nombre).Select(g=>new{Categoria=g.Key,Cantidad=g.Count()}).OrderBy(g=>g.Categoria).ToListAsync();
   reporte.Titulo=Af.EspecialidadNombre+" · Cantidad de equipos por categoría";
   reporte.Columnas=["Concepto","Tipo de registro","Cantidad"];
   foreach(var grupo in grupos)reporte.Filas.Add([grupo.Categoria,"Equipo registrado",grupo.Cantidad.ToString()]);
   reporte.Filas.Add(["TOTAL DE EQUIPOS","Equipo registrado",grupos.Sum(g=>g.Cantidad).ToString()]);
   if(Af.EspecialidadNombre=="Sistemas")
   {
    reporte.Filas.Add(["Monitores asociados","Periférico asociado",(await q.CountAsync(e=>e.MonitorMarca!=null||e.MonitorModelo!=null||e.MonitorSerie!=null||e.MonitorTamano!=null||e.MonitorResolucion!=null||e.MonitorConexion!=null||e.MonitorObservaciones!=null)).ToString()]);
    reporte.Filas.Add(["Teclados asociados","Periférico asociado",(await q.CountAsync(e=>e.ManejaTeclado)).ToString()]);
    reporte.Filas.Add(["Mouse asociados","Periférico asociado",(await q.CountAsync(e=>e.ManejaMouse)).ToString()]);
   }
   reporte.Nota="Inventario actual: solo equipos activos y no dados de baja, según la ubicación seleccionada. Cada equipo se cuenta una vez en su categoría. Los periféricos asociados se cuentan por separado (una unidad por equipo marcado) y no se suman al total de equipos; pueden tener también un registro propio en el inventario.";
  }
  else if(tipo is "Inventario" or "Garantias" or "Depreciacion")
  {
   var q=inventario;if(tipo=="Garantias")q=q.Where(e=>e.Estado!=EstadoEquipo.Baja&&e.GarantiaHasta!=null&&e.GarantiaHasta<=fecha.AddDays(30));if(await q.CountAsync()>10000)throw new ReglaThException("Filtra por ubicación para reportar hasta 10000 equipos.");var equipos=await q.OrderBy(e=>e.Codigo).ToListAsync();
   if(tipo=="Depreciacion"){reporte.Columnas=["Código","Equipo","Costo COP","Residual COP","Vida meses","Meses transcurridos","Depreciación COP","Valor libro COP"];foreach(var e in equipos){var v=ActivoFijoService.Valor(e,fecha);reporte.Filas.Add([e.Codigo,e.Nombre,e.Costo.ToString("0.00"),e.ValorResidual.ToString("0.00"),e.VidaUtilMeses.ToString(),v?.Meses.ToString()??"Sin inicio",v?.Depreciacion.ToString("0.00")??"",v?.ValorLibro.ToString("0.00")??""]);}reporte.Nota="Referencia lineal por meses completos desde puesta en servicio o compra, limitada a la vida útil y al residual registrados. No realiza asientos contables ni sustituye la política contable institucional.";}
   else{reporte.Columnas=["Código","Equipo","Categoría","Marca / modelo","Serie","Ubicación","Responsable","Estado","Garantía hasta"];reporte.Filas=equipos.Select(e=>new List<string>{e.Codigo,e.Nombre,e.Categoria.Nombre,e.Marca+" "+e.Modelo,e.Serie??"",e.Ubicacion.Descripcion,e.ResponsableNombre??"",e.Estado.ToString(),e.GarantiaHasta?.ToString("dd/MM/yyyy")??""}).ToList();if(tipo=="Inventario"&&Af.EspecialidadNombre=="Sistemas"){reporte.Columnas.AddRange(["Antivirus instalado","Maneja teclado","Maneja mouse","Licencia Windows"]);for(var j=0;j<equipos.Count;j++){reporte.Filas[j].Add(equipos[j].AntivirusInstalado==null?"Sin verificar":equipos[j].AntivirusInstalado==true?"Sí":"No");reporte.Filas[j].Add(equipos[j].ManejaTeclado?"Sí":"No");reporte.Filas[j].Add(equipos[j].ManejaMouse?"Sí":"No");reporte.Filas[j].Add(equipos[j].LicenciaWindows==null?"Sin verificar / no aplica":equipos[j].LicenciaWindows==true?"Sí":"No");}var equiposVigentes=equipos.Where(e=>e.Activo&&e.Estado!=EstadoEquipo.Baja).ToList();reporte.Parrafos.Add($"Periféricos asociados a equipos vigentes: {equiposVigentes.Count(e=>e.ManejaTeclado)} teclados y {equiposVigentes.Count(e=>e.ManejaMouse)} mouse. Una unidad por equipo marcado.");}}
  }
  else if(tipo=="Mantenimientos"){reporte.Columnas=["Orden","Equipo","Tipo","Programada","Estado","Técnico","Costo COP","Resultado del responsable","Motivo no realizado","Recepción de la orden"];reporte.Filas=(await Db.AfMantenimientos.AsNoTracking().Include(o=>o.Equipo).Where(o=>ubicacionId==null||o.Equipo.UbicacionId==ubicacionId).OrderByDescending(o=>o.Programada).Take(10000).ToListAsync()).Select(o=>new List<string>{"MT-"+o.Id.ToString("D6"),o.Equipo.Codigo,o.Tipo.ToString(),o.Programada.ToString("dd/MM/yyyy"),o.Estado.ToString(),o.Tecnico,o.Costo.ToString("0.00"),o.Realizado==true?"Realizado":o.Realizado==false?"No realizado":"Sin declaración",o.MotivoNoRealizado??"",o.RecepcionTecnico.HasValue?RelojTh.Fecha(o.RecepcionTecnico.Value):""}).ToList();}
  else if(tipo=="Incidencias"){reporte.Columnas=["Incidencia","Equipo","Fecha","Tipo","Prioridad","Estado","Técnico","Solución"];reporte.Filas=(await Db.AfIncidencias.AsNoTracking().Include(i=>i.Equipo).Where(i=>ubicacionId==null||i.Equipo.UbicacionId==ubicacionId).OrderByDescending(i=>i.Id).Take(10000).ToListAsync()).Select(i=>new List<string>{i.Codigo,i.Equipo.Codigo,RelojTh.Fecha(i.Fecha),i.Tipo.ToString(),i.Prioridad.ToString(),i.Estado.ToString(),i.Tecnico??"",i.Solucion??""}).ToList();}
  else if(tipo=="Licencias"){reporte.Columnas=["Producto","Referencia","Tipo","Cupos","Instalaciones vigentes","Vencimiento","Activa"];var uso=await Db.AfInstalaciones.Where(i=>!i.Retirada).GroupBy(i=>i.LicenciaId).Select(g=>new{Id=g.Key,Total=g.Count()}).ToDictionaryAsync(g=>g.Id,g=>g.Total);reporte.Filas=(await Db.AfLicencias.AsNoTracking().OrderBy(l=>l.Producto).Take(10000).ToListAsync()).Select(l=>new List<string>{l.Producto,l.Referencia,l.Tipo.ToString(),l.Cupos==0?"Libre sin límite":l.Cupos.ToString(),uso.GetValueOrDefault(l.Id).ToString(),l.Vence?.ToString("dd/MM/yyyy")??"Sin vencimiento",l.Activa?"Sí":"No"}).ToList();}
  else{reporte.Columnas=["Baja","Equipo","Elemento","Identificación del accesorio","Fecha","Estado","Motivo","Disposición","Recuperación COP"];reporte.Filas=(await Db.AfBajas.AsNoTracking().Include(b=>b.Equipo).Where(b=>ubicacionId==null||b.Equipo!=null&&b.Equipo.UbicacionId==ubicacionId).OrderByDescending(b=>b.Id).Take(10000).ToListAsync()).Select(b=>new List<string>{"BJ-"+b.Id.ToString("D6"),b.Equipo?.Codigo??"Accesorio independiente",b.ElementoNombre,b.DetalleElemento??"",RelojTh.Fecha(b.Fecha),b.Estado.ToString(),b.Motivo,b.Disposicion,b.ValorRecuperacion.ToString("0.00")}).ToList();}
  return reporte;
 }
 [HttpGet,Permiso(AccionPermiso.Imprimir)]public async Task<IActionResult> Imprimir(string tipo,int? ubicacionId,DateOnly? corte,int? categoriaId=null,int? responsableId=null)=>Imprimir(await Datos(tipo,ubicacionId,corte,categoriaId,responsableId));
 [HttpGet,Permiso(AccionPermiso.Exportar)]public async Task<IActionResult> Exportar(string tipo,int? ubicacionId,DateOnly? corte,int? categoriaId=null,int? responsableId=null)=>await Excel(await Datos(tipo,ubicacionId,corte,categoriaId,responsableId),Af.EspecialidadNombre+"-"+tipo);
}
[Modulo("af.sistemas.etiquetas")]
public class EtiquetasController(SigavSeguridadContext db,NavegacionService nav,ActivoFijoService af,TalentoHumanoService r,ILogger<EtiquetasController> log):AfController(db,nav,af,r,log)
{
 [HttpGet]public async Task<IActionResult> Index(){await Opciones();return View();}
 [HttpGet,Permiso(AccionPermiso.Imprimir)]public async Task<IActionResult> Imprimir(int? equipoId,int? ubicacionId){var q=Af.Equipos().AsNoTracking().Where(e=>e.Estado!=EstadoEquipo.Baja&&(equipoId==null||e.Id==equipoId)&&(ubicacionId==null||e.UbicacionId==ubicacionId));if(await q.CountAsync()>200)throw new ReglaThException("Filtra por equipo o ubicación para imprimir hasta 200 etiquetas por lote.");var r=await Reporte("Etiquetas de identificación de "+Af.EspecialidadNombre);return View(new EtiquetasAf{Institucion=r.Institucion,Titulo=r.Titulo,Fecha=r.Fecha,Usuario=r.Usuario,Equipos=await q.OrderBy(e=>e.Codigo).ToListAsync()});}
}
