using Microsoft.EntityFrameworkCore;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Data;
using Sigav.Services.TalentoHumano;
using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Text.Json;
namespace Sigav.Services.ActivoFijo;
public partial class ActivoFijoService(SigavSeguridadContext db,NavegacionService nav,ContextoAf contexto)
{
 public string EspecialidadNombre=>contexto.Nombre;
 public int UsuarioId=>nav.UsuarioId;
 public static DateOnly Hoy=>RelojTh.Hoy;public static DateTimeOffset Ahora=>RelojTh.Ahora;
 public static void Validar(object x)
 {
  var errores=new List<ValidationResult>();if(!Validator.TryValidateObject(x,new ValidationContext(x),errores,true))throw new ReglaThException("Revisa los campos obligatorios, formatos y longitudes: "+string.Join(", ",errores.SelectMany(e=>e.MemberNames).Distinct())+".");
  foreach(var p in x.GetType().GetProperties())if(p.PropertyType.IsEnum&&p.GetValue(x) is object valor&&!Enum.IsDefined(p.PropertyType,valor))throw new ReglaThException("Selecciona valores válidos para los catálogos.");
 }
 public void Version(object entidad,string? version)
 {
  byte[] bytes;try{bytes=Convert.FromBase64String(version??"");}catch(FormatException){throw new ReglaThException("Recarga el formulario antes de guardar.");}
  if(bytes.Length!=8)throw new ReglaThException("Recarga el formulario antes de guardar.");db.Entry(entidad).Property("Version").OriginalValue=bytes;
 }
 public IQueryable<AfEquipo> Equipos()=>db.AfEquipos.Include(e=>e.Categoria).Include(e=>e.Ubicacion).ThenInclude(u=>u.Dependencia).ThenInclude(d=>d.Sede).Include(e=>e.Responsable).Include(e=>e.Proveedor);
 public async Task<AfEquipo> Equipo(int id,bool vigente=true)=>await Equipos().SingleOrDefaultAsync(e=>e.Id==id&&(!vigente||e.Activo&&e.Estado!=EstadoEquipo.Baja))??throw new ReglaThException("El equipo no existe o está dado de baja.");
 public async Task<AfUbicacion> Ubicacion(int id)=>await db.AfUbicaciones.Include(u=>u.Dependencia).ThenInclude(d=>d.Sede).SingleOrDefaultAsync(u=>u.Id==id&&u.Activa&&u.Dependencia.Activa&&u.Dependencia.Sede.Activa)??throw new ReglaThException("Selecciona una ubicación y dependencia activas.");
 private async Task<Sigav.Areas.TalentoHumano.Models.ThEmpleado?> Responsable(int? id)=>id==null?null:await db.ThEmpleados.SingleOrDefaultAsync(e=>e.Id==id&&e.Activo)??throw new ReglaThException("Selecciona un colaborador activo como responsable.");
 /// <summary>Opciones activas del catálogo; conserva la del equipo aunque se haya desactivado.</summary>
 public Task<List<string>> GruposResponsables(string? actual=null)=>db.AfGruposResponsables.AsNoTracking().Where(g=>g.Especialidad==contexto.Especialidad&&(g.Activo||g.Nombre==actual)).OrderBy(g=>g.Nombre).Select(g=>g.Nombre).ToListAsync();
 private async Task<string?> Generico(string? grupo,int? responsableId)
 {
  grupo=N(grupo);if(grupo==null)return null;
  if(responsableId!=null)throw new ReglaThException("Elige un colaborador o un grupo como responsable, no ambos.");
  return await db.AfGruposResponsables.Where(g=>g.Nombre==grupo&&g.Activo&&g.Especialidad==contexto.Especialidad).Select(g=>g.Nombre).SingleOrDefaultAsync()??throw new ReglaThException("Selecciona un grupo responsable de la lista.");
 }
 private static string? N(string? valor)=>string.IsNullOrWhiteSpace(valor)?null:valor.Trim();
 private static string FotoEstado(AfEquipo e)=>JsonSerializer.Serialize(new{MonitorMarca=e.MonitorMarca,MonitorModelo=e.MonitorModelo,MonitorSerie=e.MonitorSerie,MonitorTamano=e.MonitorTamano,MonitorResolucion=e.MonitorResolucion,MonitorConexion=e.MonitorConexion,MonitorObservaciones=e.MonitorObservaciones,LicenciaWindows=e.LicenciaWindows,AntivirusInstalado=e.AntivirusInstalado,ManejaTeclado=e.ManejaTeclado,ManejaMouse=e.ManejaMouse,Codigo=e.Codigo,Nombre=e.Nombre,Marca=e.Marca,Modelo=e.Modelo,Serie=e.Serie,Estado=e.Estado.ToString(),Ubicacion=e.Ubicacion.Descripcion,Responsable=e.ResponsableNombre??"Sin responsable",ResponsableId=e.ResponsableId,UbicacionId=e.UbicacionId});
 private AfMovimiento Movimiento(AfEquipo e,TipoMovimientoAf tipo,string motivo,string antes)
 {
  e.Actualizado=Ahora;var m=new AfMovimiento{Equipo=e,Tipo=tipo,Motivo=motivo,Antes=antes,Despues=FotoEstado(e),UsuarioId=UsuarioId,Fecha=Ahora};db.AfMovimientos.Add(m);return m;
 }
 public static EquipoEntrada Entrada(AfEquipo e)=>new(){Id=e.Id,MonitorMarca=e.MonitorMarca,MonitorModelo=e.MonitorModelo,MonitorSerie=e.MonitorSerie,MonitorTamano=e.MonitorTamano,MonitorResolucion=e.MonitorResolucion,MonitorConexion=e.MonitorConexion,MonitorObservaciones=e.MonitorObservaciones,LicenciaWindows=e.LicenciaWindows,AntivirusInstalado=e.AntivirusInstalado,ManejaTeclado=e.ManejaTeclado,ManejaMouse=e.ManejaMouse,Version=Convert.ToBase64String(e.Version),Nombre=e.Nombre,CodigoAnterior=e.CodigoAnterior,CategoriaId=e.CategoriaId,Marca=e.Marca,Modelo=e.Modelo,Serie=e.Serie,Hostname=e.Hostname,Dominio=e.Dominio,Ip=e.Ip,Mac=e.Mac,SistemaOperativo=e.SistemaOperativo,Procesador=e.Procesador,RamGb=e.RamGb,AlmacenamientoGb=e.AlmacenamientoGb,TipoAlmacenamiento=e.TipoAlmacenamiento,VersionBios=e.VersionBios,Virtual=e.Virtual,Condicion=e.Condicion,Criticidad=e.Criticidad,Propiedad=e.Propiedad,UbicacionId=e.UbicacionId,ResponsableId=e.ResponsableId,ResponsableGenerico=e.ResponsableGenerico,ProveedorId=e.ProveedorId,FechaCompra=e.FechaCompra,PuestaServicio=e.PuestaServicio,GarantiaHasta=e.GarantiaHasta,Costo=e.Costo,ValorResidual=e.ValorResidual,VidaUtilMeses=e.VidaUtilMeses,Factura=e.Factura,ContratoCompra=e.ContratoCompra,Observaciones=e.Observaciones,UsoPrevisto=e.UsoPrevisto,RegistroSanitario=e.RegistroSanitario,RiesgoDispositivo=e.RiesgoDispositivo,SoporteVital=e.SoporteVital,RequiereCalibracion=e.RequiereCalibracion,FuenteEnergia=e.FuenteEnergia,Potencia=e.Potencia,Capacidad=e.Capacidad,RangoMedicion=e.RangoMedicion,LocalizacionTecnica=e.LocalizacionTecnica,RequisitosInstalacion=e.RequisitosInstalacion,ManualReferencia=e.ManualReferencia,FechaFabricacion=e.FechaFabricacion};
 public static void Datos(AfEquipo e,EquipoEntrada x)
 {
  e.MonitorMarca=e.Especialidad==EspecialidadAf.Sistemas?N(x.MonitorMarca):null;e.MonitorModelo=e.Especialidad==EspecialidadAf.Sistemas?N(x.MonitorModelo):null;e.MonitorSerie=e.Especialidad==EspecialidadAf.Sistemas?N(x.MonitorSerie):null;e.MonitorTamano=e.Especialidad==EspecialidadAf.Sistemas?N(x.MonitorTamano):null;e.MonitorResolucion=e.Especialidad==EspecialidadAf.Sistemas?N(x.MonitorResolucion):null;e.MonitorConexion=e.Especialidad==EspecialidadAf.Sistemas?N(x.MonitorConexion):null;e.MonitorObservaciones=e.Especialidad==EspecialidadAf.Sistemas?N(x.MonitorObservaciones):null;e.LicenciaWindows=e.Especialidad==EspecialidadAf.Sistemas?x.LicenciaWindows:null;e.AntivirusInstalado=e.Especialidad==EspecialidadAf.Sistemas?x.AntivirusInstalado:null;e.ManejaTeclado=e.Especialidad==EspecialidadAf.Sistemas&&x.ManejaTeclado;e.ManejaMouse=e.Especialidad==EspecialidadAf.Sistemas&&x.ManejaMouse;e.Nombre=x.Nombre.Trim();e.CodigoAnterior=N(x.CodigoAnterior);e.CategoriaId=x.CategoriaId;e.Marca=x.Marca.Trim();e.Modelo=x.Modelo.Trim();e.Serie=N(x.Serie)?.ToUpperInvariant();e.Hostname=N(x.Hostname);e.Dominio=N(x.Dominio);e.Ip=N(x.Ip);e.Mac=N(x.Mac)?.ToUpperInvariant();e.SistemaOperativo=N(x.SistemaOperativo);e.Procesador=N(x.Procesador);e.RamGb=x.RamGb;e.AlmacenamientoGb=x.AlmacenamientoGb;e.TipoAlmacenamiento=N(x.TipoAlmacenamiento);e.VersionBios=N(x.VersionBios);e.Virtual=x.Virtual;e.Condicion=x.Condicion;e.Criticidad=x.Criticidad;e.Propiedad=x.Propiedad;e.ProveedorId=x.ProveedorId;e.FechaCompra=x.FechaCompra;e.PuestaServicio=x.PuestaServicio;e.GarantiaHasta=x.GarantiaHasta;e.Costo=x.Costo;e.ValorResidual=x.ValorResidual;e.VidaUtilMeses=x.VidaUtilMeses;e.Factura=N(x.Factura);e.ContratoCompra=N(x.ContratoCompra);e.Observaciones=N(x.Observaciones);e.UsoPrevisto=N(x.UsoPrevisto);e.RegistroSanitario=N(x.RegistroSanitario);e.RiesgoDispositivo=x.RiesgoDispositivo;e.SoporteVital=x.SoporteVital;if(e.SoporteVital)e.Criticidad=CriticidadEquipo.Alta;e.RequiereCalibracion=x.RequiereCalibracion;e.FuenteEnergia=N(x.FuenteEnergia);e.Potencia=N(x.Potencia);e.Capacidad=N(x.Capacidad);e.RangoMedicion=N(x.RangoMedicion);e.LocalizacionTecnica=N(x.LocalizacionTecnica);e.RequisitosInstalacion=N(x.RequisitosInstalacion);e.ManualReferencia=N(x.ManualReferencia);e.FechaFabricacion=x.FechaFabricacion;
 }
 public static void ValidarDatos(EquipoEntrada x)
 {
  Validar(x);if(x.FechaFabricacion.HasValue&&(x.FechaFabricacion.Value.Year<1900||x.FechaFabricacion>Hoy))throw new ReglaThException("Revisa la fecha de fabricación.");if(x.ValorResidual>x.Costo||decimal.Round(x.Costo,2)!=x.Costo||decimal.Round(x.ValorResidual,2)!=x.ValorResidual)throw new ReglaThException("El valor residual no puede superar el costo. Usa como máximo dos decimales.");
  if(!string.IsNullOrWhiteSpace(x.Ip)&&!IPAddress.TryParse(x.Ip.Trim(),out _))throw new ReglaThException("La dirección IP no tiene un formato válido.");
  if(!string.IsNullOrWhiteSpace(x.Mac)&&!System.Text.RegularExpressions.Regex.IsMatch(x.Mac.Trim(),@"^(?:[0-9a-fA-F]{2}[:-]){5}[0-9a-fA-F]{2}$"))throw new ReglaThException("La MAC debe tener seis pares hexadecimales separados por : o -.");
  foreach(var f in new[]{x.FechaCompra,x.PuestaServicio,x.GarantiaHasta})if(f.HasValue&&(f.Value.Year<1900||f.Value.Year>2100))throw new ReglaThException("Revisa las fechas del equipo.");
  if(x.FechaCompra>Hoy||x.PuestaServicio>Hoy||x.PuestaServicio<x.FechaCompra||x.GarantiaHasta<x.FechaCompra)throw new ReglaThException("Compra y puesta en servicio no pueden ser futuras; revisa también el orden de las fechas y la garantía.");
 }
 public async Task<int> GuardarEquipo(EquipoEntrada x,bool editar)
 {
  ValidarDatos(x);await using var tx=db.Database.CurrentTransaction==null?await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable):null;
  if(!await db.AfCategorias.AnyAsync(c=>c.Id==x.CategoriaId&&c.Activa)||x.ProveedorId.HasValue&&!await db.AfProveedores.AnyAsync(p=>p.Id==x.ProveedorId&&p.Activo))throw new ReglaThException("Selecciona una categoría y un proveedor activos.");
  var serie=N(x.Serie)?.ToUpperInvariant();if(serie!=null&&await db.AfEquipos.AnyAsync(e=>e.Id!=(editar?x.Id:0)&&e.Serie==serie))throw new ReglaThException("La serie ya está registrada en otro equipo, incluso si fue dado de baja.");
  var e=editar?await Equipo(x.Id):new AfEquipo{Especialidad=contexto.Especialidad,Codigo=contexto.Prefijo+"-"+Guid.NewGuid().ToString("N")[..12].ToUpperInvariant(),FechaRegistro=Ahora};
  if(editar)Version(e,x.Version);
  var antes=editar?FotoEstado(e):"{}";Datos(e,x);
  if(!editar){e.Ubicacion=await Ubicacion(x.UbicacionId);e.ResponsableGenerico=await Generico(x.ResponsableGenerico,x.ResponsableId);e.Responsable=await Responsable(x.ResponsableId);e.Estado=e.RequiereCalibracion&&contexto.Especialidad!=EspecialidadAf.Sistemas?EstadoEquipo.FueraServicio:!e.TieneResponsable?EstadoEquipo.Disponible:EstadoEquipo.Asignado;db.AfEquipos.Add(e);}
  if(editar&&e.Especialidad!=EspecialidadAf.Sistemas)e.Estado=await RetornoSeguro(e,e.Estado);
  var cambiaResponsable=editar&&x.CambiaResponsable&&(x.ResponsableId!=e.ResponsableId||N(x.ResponsableGenerico)!=e.ResponsableGenerico);
  if(!cambiaResponsable||db.Entry(e).Properties.Any(p=>p.IsModified))Movimiento(e,editar?TipoMovimientoAf.Actualizacion:TipoMovimientoAf.Alta,editar?"Actualización de ficha técnica y administrativa":"Alta de equipo en inventario",antes);
  if(cambiaResponsable)await CambiarResponsable(e,x);
  await db.SaveChangesAsync();if(tx!=null)await tx.CommitAsync();return e.Id;
 }
 // El responsable se cambia desde la ficha y conserva su propio movimiento, acta y aceptación.
 private async Task CambiarResponsable(AfEquipo e,EquipoEntrada x)
 {
  await SinSalidaExterna(e.Id);
  if(e.Estado==EstadoEquipo.EnMantenimiento)throw new ReglaThException("Finaliza o cancela el mantenimiento en curso antes de cambiar el responsable.");
  var antes=FotoEstado(e);var anterior=e.ResponsableNombre??"Sin responsable";
  e.ResponsableGenerico=await Generico(x.ResponsableGenerico,x.ResponsableId);e.Responsable=await Responsable(x.ResponsableId);e.ResponsableId=e.Responsable?.Id;
  if(e.Estado!=EstadoEquipo.FueraServicio)e.Estado=await RetornoSeguro(e,e.TieneResponsable?EstadoEquipo.Asignado:EstadoEquipo.Disponible);
  var tipo=e.TieneResponsable?TipoMovimientoAf.Asignacion:TipoMovimientoAf.Devolucion;
  await SolicitarAceptacion(e,Movimiento(e,tipo,$"Cambio de responsable en la ficha: {anterior} → {e.ResponsableNombre??"Sin responsable"}",antes));
 }
 private async Task SolicitarAceptacion(AfEquipo e,AfMovimiento movimiento)
 {
  if(!contexto.EsSistemas)return;
  using var foto=JsonDocument.Parse(movimiento.Tipo==TipoMovimientoAf.Devolucion?movimiento.Antes:movimiento.Despues);
  var responsableId=foto.RootElement.TryGetProperty("ResponsableId",out var p)&&p.ValueKind==JsonValueKind.Number&&p.TryGetInt32(out var responsable)?(int?)responsable:null;
  var destinatario=await db.ThEmpleados.Where(c=>c.Id==responsableId&&c.Activo&&c.UsuarioId!=null&&c.Usuario!.estado).Select(c=>c.UsuarioId).SingleOrDefaultAsync();
  if(destinatario.HasValue)db.Set<AfAceptacionMovimiento>().Add(new(){Movimiento=movimiento,UsuarioDestinatarioId=destinatario.Value,Creada=Ahora,DetalleJson=JsonSerializer.Serialize(new{e.Codigo,e.Nombre,e.Serie,Teclado=e.ManejaTeclado,Mouse=e.ManejaMouse,Monitor=e.MonitorSerie,Tipo=movimiento.Tipo.ToString(),movimiento.Antes,movimiento.Despues})});
 }
 public async Task Mover(MovimientoEntrada x)
 {
  Validar(x);await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);var e=await Equipo(x.EquipoId);Version(e,x.Version);await SinSalidaExterna(e.Id);var antes=FotoEstado(e);
  if(e.Estado==EstadoEquipo.EnMantenimiento)throw new ReglaThException("Finaliza o cancela el mantenimiento en curso antes de mover el equipo.");
  switch(x.Tipo)
  {
   case TipoMovimientoAf.Asignacion or TipoMovimientoAf.Devolucion:throw new ReglaThException("El responsable se cambia al editar la ficha del equipo.");
   case TipoMovimientoAf.Traslado:if(x.UbicacionId==null||x.UbicacionId==e.UbicacionId)throw new ReglaThException("Selecciona una ubicación de destino diferente.");e.Ubicacion=await Ubicacion(x.UbicacionId.Value);e.UbicacionId=e.Ubicacion.Id;break;
   case TipoMovimientoAf.Disponibilidad:if(x.Disponibilidad==EstadoEquipo.Disponible)await ValidarLiberacion(e);if(x.Disponibilidad is not EstadoEquipo.Disponible and not EstadoEquipo.FueraServicio)throw new ReglaThException("Selecciona disponible o fuera de servicio.");e.Estado=x.Disponibilidad==EstadoEquipo.Disponible&&e.TieneResponsable?EstadoEquipo.Asignado:x.Disponibilidad.Value;break;
   default:throw new ReglaThException("Usa el flujo correspondiente para registrar este movimiento.");
  }
  var movimiento=Movimiento(e,x.Tipo,x.Motivo.Trim(),antes);
  if(x.Tipo==TipoMovimientoAf.Traslado)await SolicitarAceptacion(e,movimiento);
  await db.SaveChangesAsync();await tx.CommitAsync();
 }
 public static ValorEquipoAf? Valor(AfEquipo e,DateOnly corte)
 {
  var inicio=e.PuestaServicio??e.FechaCompra;if(inicio==null)return null;
  var meses=Math.Max(0,(corte.Year-inicio.Value.Year)*12+corte.Month-inicio.Value.Month-(corte.Day<inicio.Value.Day?1:0));meses=Math.Min(meses,e.VidaUtilMeses);
  var depreciacion=decimal.Round((e.Costo-e.ValorResidual)*meses/e.VidaUtilMeses,2);return new(depreciacion,e.Costo-depreciacion,meses);
 }
}
