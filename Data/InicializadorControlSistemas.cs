using Microsoft.EntityFrameworkCore;
using System.Text;
using System.Text.RegularExpressions;
namespace Sigav.Data;

public static class InicializadorControlSistemas
{
 public static readonly string[] Tablas=["AfRevisionOrden","AfEvidenciaOrden","AfCierreAnual","AfAceptacionMovimiento","AfVinculoTicket","AfPropuestaRenovacion","AfVerificacionSoftware","AfActividadPlanSistemas"];
 public static string Esquema(SigavSeguridadContext db)
 {
  var sql=new StringBuilder("SET XACT_ABORT ON;\n");
  foreach(var batch in Regex.Split(db.Database.GenerateCreateScript(),@"^\s*GO\s*$",RegexOptions.Multiline))
  {
   var tabla=Regex.Match(batch,@"CREATE TABLE \[(\w+)\]");
   if(tabla.Success&&Tablas.Contains(tabla.Groups[1].Value))sql.AppendLine($"IF OBJECT_ID(N'dbo.{tabla.Groups[1].Value}',N'U') IS NULL BEGIN\n{batch.Trim()}\nEND;");
   var indice=Regex.Match(batch,@"CREATE (?:UNIQUE )?INDEX \[([^\]]+)\] ON \[(\w+)\]");
   if(indice.Success&&Tablas.Contains(indice.Groups[2].Value))sql.AppendLine($"IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.{indice.Groups[2].Value}') AND name=N'{indice.Groups[1].Value}') BEGIN\n{batch.Trim()}\nEND;");
  }
  return sql.ToString();
 }
 public static async Task Actualizar(SigavSeguridadContext db,string root,bool enTransaccion=false)
 {
  await using var tx=enTransaccion?null:await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
  var esquema=Esquema(db);await File.WriteAllTextAsync(Path.Combine(root,"Database","ActualizarControlSistemas.sql"),esquema);
  await db.Database.ExecuteSqlRawAsync(esquema);
  await db.Database.ExecuteSqlRawAsync(ProcedimientosActivoFijo.Generar(db.Model));
  await db.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(Path.Combine(root,"Database","SemillaControlSistemas.sql")));
  await db.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(Path.Combine(root,"Database","SemillaPlanCoordinador.sql")));
  if(tx!=null)await tx.CommitAsync();
 }
}
