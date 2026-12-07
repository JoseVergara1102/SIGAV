using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
namespace Sigav.Services.TalentoHumano;
public class ImportacionAusenciasService(SigavSeguridadContext db,TalentoHumanoService th,ExcelThService excel)
{
 private static bool Fecha(string s,out DateTimeOffset fecha){var ok=DateTime.TryParseExact(s,new[]{"yyyy-MM-dd HH:mm","yyyy-MM-ddTHH:mm","yyyy-MM-dd","dd/MM/yyyy HH:mm","dd/MM/yyyy"},CultureInfo.InvariantCulture,DateTimeStyles.None,out var d);fecha=ok?RelojTh.Local(d):default;return ok&&d.Year>=1900&&d.Year<=2100;}
 private static bool Numero(string s,out decimal valor)=>decimal.TryParse(s,NumberStyles.AllowDecimalPoint|NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture,out valor)||decimal.TryParse(s,NumberStyles.AllowDecimalPoint|NumberStyles.AllowLeadingSign,CultureInfo.GetCultureInfo("es-CO"),out valor);
 public async Task<ImportacionVista> Previsualizar(IFormFile archivo)
 {
  if(!Path.GetExtension(archivo.FileName).Equals(".xlsx",StringComparison.OrdinalIgnoreCase))throw new ReglaThException("Usa un archivo .xlsx, sin macros.");
  var bytes=await ArchivoThService.LeerLimitado(archivo,5*1024*1024);var hash=Convert.ToHexString(SHA256.HashData(bytes));
  if(await db.ThImportaciones.AnyAsync(i=>i.Sha256==hash&&i.Confirmada))throw new ReglaThException("Este archivo ya fue importado.");
  var source=excel.Leer(bytes);var filas=new List<FilaAusencia>();
  foreach(var row in source)
  {
   var d=row.Valores;var f=new FilaAusencia{Fila=row.Fila,TipoIdentificacion=d["TIPOIDENTIFICACION"].Trim().ToUpperInvariant(),NumeroIdentificacion=d["NUMEROIDENTIFICACION"].Trim(),Motivo=d["MOTIVO"].Trim().ToUpperInvariant(),Observacion=d["OBSERVACION"]};
   if(!Fecha(d["INICIO"],out var inicio)||!Fecha(d["FIN"],out _))f.Errores.Add("Fechas inválidas; usa yyyy-MM-dd HH:mm.");Fecha(d["FIN"],out var fin);f.Inicio=inicio;f.Fin=fin;
   if(!Numero(d["HORAS"],out var horas))f.Errores.Add("Horas inválidas.");f.Horas=horas;
   filas.Add(f);
  }
  await Validar(filas);
  var name=Path.GetFileName(archivo.FileName.Replace('\\','/'));if(name.Length>180)name=name[..180];
  var lote=new ThImportacion{UsuarioId=th.UsuarioId,Sha256=hash,NombreArchivo=name,Fecha=RelojTh.Ahora,Filas=filas.Count,DatosJson=JsonSerializer.Serialize(filas)};
  db.ThImportaciones.Add(lote);await db.SaveChangesAsync();return new(){Lote=lote,Filas=filas};
 }
 private async Task Validar(List<FilaAusencia> filas)
 {
  var empleados=await db.ThEmpleados.AsNoTracking().Include(e=>e.TipoIdentificacion).Where(e=>e.Activo).ToListAsync();var motivos=await db.ThMotivos.AsNoTracking().Where(m=>m.Activo).ToListAsync();
  foreach(var f in filas)
  {
   var e=empleados.SingleOrDefault(e=>e.TipoIdentificacion.codigo.Equals(f.TipoIdentificacion,StringComparison.OrdinalIgnoreCase)&&e.NumeroIdentificacion.Equals(f.NumeroIdentificacion,StringComparison.OrdinalIgnoreCase));
   if(e==null)f.Errores.Add("No existe un colaborador activo con esa identificación.");else{f.EmpleadoId=e.Id;f.Empleado=e.NombreCompleto;}
   var motivo=motivos.SingleOrDefault(m=>m.Codigo.Equals(f.Motivo,StringComparison.OrdinalIgnoreCase));if(motivo==null)f.Errores.Add("El código del motivo no existe o está inactivo.");else f.MotivoId=motivo.Id;
   if(f.Inicio.Year<1900||f.Fin<=f.Inicio||f.Fin.Year>2100||f.Horas<=0||f.Horas>10000||decimal.Round(f.Horas,2)!=f.Horas||f.Horas>(decimal)(f.Fin-f.Inicio).TotalHours)f.Errores.Add("Revisa intervalo y horas: positivas, hasta dos decimales y sin superar la duración.");
   if(f.Observacion?.Length>500)f.Errores.Add("La observación admite hasta 500 caracteres.");
  }
  var validas=filas.Where(f=>f.Errores.Count==0).ToList();if(validas.Count==0)return;
  var ids=validas.Select(f=>f.EmpleadoId).Distinct().ToList();var min=validas.Min(f=>f.Inicio);var max=validas.Max(f=>f.Fin);
  var actuales=await db.ThAusencias.AsNoTracking().Where(a=>ids.Contains(a.EmpleadoId)&&a.Estado!=EstadoNovedad.Anulada&&a.Inicio<max&&a.Fin>min).Select(a=>new{a.EmpleadoId,a.Inicio,a.Fin}).ToListAsync();
  foreach(var f in validas)if(actuales.Any(a=>a.EmpleadoId==f.EmpleadoId&&a.Inicio<f.Fin&&a.Fin>f.Inicio))f.Errores.Add("Se superpone con una novedad registrada.");
  foreach(var group in validas.GroupBy(f=>f.EmpleadoId))
  {
   FilaAusencia? anterior=null;foreach(var f in group.OrderBy(f=>f.Inicio)){if(anterior!=null&&anterior.Fin>f.Inicio){f.Errores.Add("Se superpone con otra fila del archivo.");anterior.Errores.Add("Se superpone con otra fila del archivo.");}if(anterior==null||f.Fin>anterior.Fin)anterior=f;}
  }
 }
 public async Task<ImportacionVista> Obtener(Guid id)
 {
  var lote=await db.ThImportaciones.AsNoTracking().SingleOrDefaultAsync(i=>i.Id==id&&i.UsuarioId==th.UsuarioId&&i.Tipo=="Ausencias")??throw new ReglaThException("No se encontró tu importación.");
  return new(){Lote=lote,Filas=JsonSerializer.Deserialize<List<FilaAusencia>>(lote.DatosJson)??[]};
 }
 public async Task Confirmar(Guid id)
 {
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
  var lote=await db.ThImportaciones.SingleOrDefaultAsync(i=>i.Id==id&&i.UsuarioId==th.UsuarioId&&i.Tipo=="Ausencias")??throw new ReglaThException("No se encontró tu importación.");
  if(lote.Confirmada||lote.Fecha<RelojTh.Ahora.AddMinutes(-15))throw new ReglaThException("La vista previa expiró o ya fue confirmada. Carga el archivo nuevamente.");
  if(await db.ThImportaciones.AnyAsync(i=>i.Confirmada&&i.Sha256==lote.Sha256))throw new ReglaThException("Este archivo ya fue importado.");
  var filas=JsonSerializer.Deserialize<List<FilaAusencia>>(lote.DatosJson)??[];if(filas.Count==0||filas.Count>1000||filas.Any(f=>f.Errores.Count>0))throw new ReglaThException("Corrige los errores de la vista previa y vuelve a cargar el archivo.");
  await Validar(filas);if(filas.Any(f=>f.Errores.Count>0))throw new ReglaThException("Los datos cambiaron desde la vista previa. Carga nuevamente el archivo para revisar los conflictos.");
  db.ThAusencias.AddRange(filas.Select(f=>new ThAusencia{EmpleadoId=f.EmpleadoId,MotivoId=f.MotivoId,Inicio=f.Inicio,Fin=f.Fin,Horas=f.Horas,Observacion=f.Observacion,ImportacionId=lote.Id,RegistradoPorId=th.UsuarioId,Estado=EstadoNovedad.Pendiente}));
  lote.Confirmada=true;await db.SaveChangesAsync();await tx.CommitAsync();
 }
}
