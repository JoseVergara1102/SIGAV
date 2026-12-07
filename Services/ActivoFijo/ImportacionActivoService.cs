using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.ActivoFijo.Models;
using Sigav.Data;
using Sigav.Services.TalentoHumano;
namespace Sigav.Services.ActivoFijo;
public class FilaImportacionAf
{
 public int Fila{get;set;}public EquipoEntrada Datos{get;set;}=new();public List<string> Errores{get;set;}=[];
}
public class PreviaImportacionAf
{
 public AfImportacion Lote{get;set;}=null!;public List<FilaImportacionAf> Filas{get;set;}=[];public bool Valida=>Filas.Count>0&&Filas.All(f=>f.Errores.Count==0)&&!Lote.Confirmada;
}
public class ImportacionActivoService(SigavSeguridadContext db,ActivoFijoService af,ExcelThService excel,TalentoHumanoService reportero,ContextoAf contexto)
{
 public static readonly string[] Columnas=["Nombre","CategoriaId","Marca","Modelo","Serie","UbicacionId","PlacaAnterior","Hostname","Dominio","Ip","Mac","SistemaOperativo","Procesador","RamGb","AlmacenamientoGb","TipoAlmacenamiento","FechaCompra","PuestaServicio","GarantiaHasta","Costo","ValorResidual","VidaUtilMeses","Factura","ProveedorId","Observaciones"];
 public static readonly string[] ColumnasEspecialidad=["UsoPrevisto","RegistroSanitario","RiesgoDispositivo","SoporteVital","RequiereCalibracion","FuenteEnergia","Potencia","Capacidad","RangoMedicion","LocalizacionTecnica","RequisitosInstalacion","ManualReferencia","FechaFabricacion"];
 private string[] Encabezados=>contexto.EsSistemas?Columnas:Columnas.Concat(ColumnasEspecialidad).ToArray();
 public async Task<byte[]> Plantilla()
 {
  var r=await reportero.Reporte("Plantilla de equipos de "+contexto.Nombre,"Completa desde la fila 9. No cambies las columnas. Máximo 1000 filas y 5 MB. Descarga las referencias para consultar los ID.");r.Columnas=Encabezados.ToList();
  // Las instrucciones están en el encabezado, fuera de las filas importables.
  r.Subtitulo+=" Obligatorios: Nombre, CategoriaId, Marca, Modelo y UbicacionId. Fechas yyyy-MM-dd. Importes sin miles y con punto decimal. VidaUtilMeses vacía = 36; demás números vacíos = 0. No uses fórmulas. Código automático y custodia posterior mediante Movimientos.";
  return await excel.Crear(r,true,true);
 }
 public async Task<byte[]> Referencias()
 {
  var r=await reportero.Reporte("Referencias para importar equipos","Copia los ID correspondientes en la plantilla de "+contexto.Nombre+". RiesgoDispositivo: SinClasificar, I, IIa, IIb, III, NoAplica. SoporteVital / RequiereCalibracion: SI o NO.");r.Columnas=["Campo","ID","Nombre","Detalle"];
  foreach(var c in await db.AfCategorias.AsNoTracking().Where(c=>c.Activa).OrderBy(c=>c.Nombre).ToListAsync())r.Filas.Add(["CategoriaId",c.Id.ToString(),c.Nombre,""]);
  foreach(var u in await db.AfUbicaciones.AsNoTracking().Include(u=>u.Dependencia).ThenInclude(d=>d.Sede).Where(u=>u.Activa&&u.Dependencia.Activa&&u.Dependencia.Sede.Activa).OrderBy(u=>u.Nombre).ToListAsync())r.Filas.Add(["UbicacionId",u.Id.ToString(),u.Nombre,u.Descripcion]);
  foreach(var p in await db.AfProveedores.AsNoTracking().Where(p=>p.Activo).OrderBy(p=>p.Nombre).ToListAsync())r.Filas.Add(["ProveedorId",p.Id.ToString(),p.Nombre,p.Nit??""]);
  return await excel.Crear(r);
 }
 public async Task<PreviaImportacionAf> Previsualizar(IFormFile archivo)
 {
  if(!Path.GetExtension(archivo.FileName).Equals(".xlsx",StringComparison.OrdinalIgnoreCase))throw new ReglaThException("Usa un archivo .xlsx sin macros.");
  var bytes=await ArchivoThService.LeerLimitado(archivo,5*1024*1024);var hash=Convert.ToHexString(SHA256.HashData(bytes));
  if(await db.AfImportaciones.AnyAsync(i=>i.Sha256==hash&&i.Confirmada))throw new ReglaThException("Este archivo ya fue importado.");
  var filas=new List<FilaImportacionAf>();
  foreach(var row in excel.Leer(bytes,Encabezados.Select(c=>c.ToUpperInvariant()).ToArray()))
  {
   var f=new FilaImportacionAf{Fila=row.Fila};filas.Add(f);string D(string c)=>row.Valores.GetValueOrDefault(c.ToUpperInvariant(),"").Trim();
   int Entero(string c,int defecto=0){if(D(c).Length==0)return defecto;if(int.TryParse(D(c),NumberStyles.None,CultureInfo.InvariantCulture,out var n))return n;f.Errores.Add(c+": usa un número entero positivo.");return 0;}
   decimal Importe(string c){if(D(c).Length==0)return 0;if(decimal.TryParse(D(c),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out var n))return n;f.Errores.Add(c+": usa punto decimal y sin separadores de miles.");return 0;}
   DateOnly? Fecha(string c){if(D(c).Length==0)return null;if(DateOnly.TryParseExact(D(c),["yyyy-MM-dd","dd/MM/yyyy"],CultureInfo.InvariantCulture,DateTimeStyles.None,out var fecha))return fecha;if(double.TryParse(D(c),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out var serial)&&serial>=2&&serial<73416)return DateOnly.FromDateTime(DateTime.FromOADate(serial));f.Errores.Add(c+": usa yyyy-MM-dd.");return null;}
   f.Datos=new(){Nombre=D("Nombre"),CategoriaId=Entero("CategoriaId"),Marca=D("Marca"),Modelo=D("Modelo"),Serie=D("Serie"),UbicacionId=Entero("UbicacionId"),CodigoAnterior=D("PlacaAnterior"),Hostname=D("Hostname"),Dominio=D("Dominio"),Ip=D("Ip"),Mac=D("Mac"),SistemaOperativo=D("SistemaOperativo"),Procesador=D("Procesador"),RamGb=Entero("RamGb"),AlmacenamientoGb=Entero("AlmacenamientoGb"),TipoAlmacenamiento=D("TipoAlmacenamiento"),FechaCompra=Fecha("FechaCompra"),PuestaServicio=Fecha("PuestaServicio"),GarantiaHasta=Fecha("GarantiaHasta"),Costo=Importe("Costo"),ValorResidual=Importe("ValorResidual"),VidaUtilMeses=Entero("VidaUtilMeses",36),Factura=D("Factura"),ProveedorId=D("ProveedorId").Length==0?null:Entero("ProveedorId"),Observaciones=D("Observaciones")};
   if(!contexto.EsSistemas){bool B(string campo){var v=RelojTh.Normalizar(D(campo));if(v.Length==0||v is "NO" or "0" or "FALSE")return false;if(v is "SI" or "1" or "TRUE")return true;f.Errores.Add(campo+": usa SI o NO.");return false;}var x=f.Datos;x.UsoPrevisto=D("UsoPrevisto");x.RegistroSanitario=D("RegistroSanitario");x.SoporteVital=B("SoporteVital");x.RequiereCalibracion=B("RequiereCalibracion");x.FuenteEnergia=D("FuenteEnergia");x.Potencia=D("Potencia");x.Capacidad=D("Capacidad");x.RangoMedicion=D("RangoMedicion");x.LocalizacionTecnica=D("LocalizacionTecnica");x.RequisitosInstalacion=D("RequisitosInstalacion");x.ManualReferencia=D("ManualReferencia");x.FechaFabricacion=Fecha("FechaFabricacion");if(D("RiesgoDispositivo").Length>0){if(Enum.TryParse<RiesgoDispositivoAf>(D("RiesgoDispositivo"),true,out var riesgo)&&Enum.IsDefined(riesgo))x.RiesgoDispositivo=riesgo;else f.Errores.Add("RiesgoDispositivo inválido.");}}
  }
  await Validar(filas);var nombre=Path.GetFileName(archivo.FileName.Replace('\\','/'));var lote=new AfImportacion{UsuarioId=af.UsuarioId,Sha256=hash,Archivo=nombre[..Math.Min(nombre.Length,180)],DatosJson=JsonSerializer.Serialize(filas),Fecha=ActivoFijoService.Ahora};db.AfImportaciones.Add(lote);await db.SaveChangesAsync();return new(){Lote=lote,Filas=filas};
 }
 private async Task Validar(List<FilaImportacionAf> filas)
 {
  var categorias=await db.AfCategorias.Where(c=>c.Activa).Select(c=>c.Id).ToListAsync();var ubicaciones=await db.AfUbicaciones.Where(u=>u.Activa&&u.Dependencia.Activa&&u.Dependencia.Sede.Activa).Select(u=>u.Id).ToListAsync();var proveedores=await db.AfProveedores.Where(p=>p.Activo).Select(p=>p.Id).ToListAsync();
  var series=filas.Select(f=>f.Datos.Serie?.Trim().ToUpperInvariant()).Where(s=>!string.IsNullOrEmpty(s)).ToList();var existentes=await db.AfEquipos.Where(e=>series.Contains(e.Serie)).Select(e=>e.Serie).ToListAsync();
  foreach(var f in filas){try{ActivoFijoService.ValidarDatos(f.Datos);}catch(ReglaThException e){f.Errores.Add(e.Message);}if(!categorias.Contains(f.Datos.CategoriaId))f.Errores.Add("Categoría inactiva o inexistente.");if(!ubicaciones.Contains(f.Datos.UbicacionId))f.Errores.Add("Ubicación inactiva o inexistente.");if(f.Datos.ProveedorId.HasValue&&!proveedores.Contains(f.Datos.ProveedorId.Value))f.Errores.Add("Proveedor inactivo o inexistente.");var s=f.Datos.Serie?.Trim().ToUpperInvariant();if(!string.IsNullOrEmpty(s)&&(existentes.Contains(s,StringComparer.OrdinalIgnoreCase)||series.Count(x=>x==s)>1))f.Errores.Add("Serie duplicada en el archivo o en el inventario.");}
 }
 public async Task<PreviaImportacionAf> Obtener(Guid id)
 {
  var lote=await db.AfImportaciones.AsNoTracking().SingleOrDefaultAsync(i=>i.Id==id&&i.UsuarioId==af.UsuarioId)??throw new ReglaThException("No se encontró tu carga de equipos.");return new(){Lote=lote,Filas=JsonSerializer.Deserialize<List<FilaImportacionAf>>(lote.DatosJson)??[]};
 }
 public async Task Confirmar(Guid id)
 {
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);var lote=await db.AfImportaciones.SingleOrDefaultAsync(i=>i.Id==id&&i.UsuarioId==af.UsuarioId)??throw new ReglaThException("No se encontró tu carga de equipos.");
  if(lote.Confirmada||lote.Fecha<ActivoFijoService.Ahora.AddMinutes(-15)||await db.AfImportaciones.AnyAsync(i=>i.Confirmada&&i.Sha256==lote.Sha256))throw new ReglaThException("La carga ya fue confirmada o la vista previa expiró. Carga nuevamente el archivo.");
  var filas=JsonSerializer.Deserialize<List<FilaImportacionAf>>(lote.DatosJson)??[];if(filas.Count is <1 or >1000||filas.Any(f=>f.Errores.Count>0))throw new ReglaThException("Corrige todos los errores antes de importar.");await Validar(filas);if(filas.Any(f=>f.Errores.Count>0))throw new ReglaThException("Los datos cambiaron. Carga el archivo otra vez para revisar los conflictos.");
  foreach(var f in filas)await af.GuardarEquipo(f.Datos,false);lote.Confirmada=true;await db.SaveChangesAsync();await tx.CommitAsync();
 }
}
