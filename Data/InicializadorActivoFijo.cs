using Microsoft.EntityFrameworkCore;
using System.Text;
using System.Text.RegularExpressions;
namespace Sigav.Data;
public static class InicializadorActivoFijo
{
 public static async Task GenerarEsquemaAsync(SigavSeguridadContext db,string root)
 {
  var sql=new StringBuilder("-- Esquema aditivo de Activo Fijo / Sistemas. Generado desde el modelo EF.\nSET XACT_ABORT ON;\n");
  foreach(var batch in Regex.Split(db.Database.GenerateCreateScript(),@"^\s*GO\s*$",RegexOptions.Multiline))
  {
   var tabla=Regex.Match(batch,@"CREATE TABLE \[(Af\w+)\]");
   if(tabla.Success){sql.AppendLine($"IF OBJECT_ID(N'dbo.{tabla.Groups[1].Value}',N'U') IS NULL BEGIN\n{batch.Trim()}\nEND;");continue;}
   var indice=Regex.Match(batch,@"CREATE (?:UNIQUE )?INDEX \[([^\]]+)\] ON \[(Af\w+)\]");
   if(indice.Success)sql.AppendLine($"IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.{indice.Groups[2].Value}') AND name=N'{indice.Groups[1].Value}') BEGIN\n{batch.Trim()}\nEND;");
  }
  await File.WriteAllTextAsync(Path.Combine(root,"Database","ActualizarSistemas.sql"),sql.ToString());
 }
 public static async Task ActualizarAsync(SigavSeguridadContext db,string root)
 {
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
  foreach(var archivo in new[]{"ActualizarEspecialidadesActivos.sql","ActualizarAdministracionActivos.sql","ActualizarSistemas.sql","ActualizarSistemasTrazabilidad.sql","SemillaSistemas.sql","SemillaEspecialidadesActivos.sql","SepararCatalogosActivos.sql"})await db.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(Path.Combine(root,"Database",archivo)));
  await db.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(Path.Combine(root,"Database","ActualizarGestionInformacion.sql")));
  foreach(var archivo in new[]{"ActualizarSistemasProcesos.sql","ActualizarControlDiarioBackups.sql","ActualizarPerifericosEquipos.sql","ActualizarAntivirusEquipos.sql","ActualizarMonitorEquipos.sql","ActualizarLicenciaWindows.sql","ActualizarResponsableGenerico.sql","ActualizarBajasAccesorios.sql","ActualizarMantenimientoAsignado.sql","ActualizarNotificacionesLectura.sql","AgregarDocumentacionSistemas.sql","ProcedimientosActivoFijo.sql"})await db.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(Path.Combine(root,"Database",archivo)));
  await db.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(Path.Combine(root,"Database","SubdividirRolesSistemas.sql")));
  await InicializadorControlSistemas.Actualizar(db,root,true);
  await tx.CommitAsync();
 }
}
