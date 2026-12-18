using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
namespace Sigav.Data;
public static class InicializadorTalentoIntegral
{
 public static readonly Type[] Tipos=[typeof(ThPerfilColaborador),typeof(ThTrayectoriaColaborador),typeof(ThRequisitoPersonal),typeof(ThVerificacionPersonal),typeof(ThGestionIntegral),typeof(ThSeguimientoIntegral),typeof(ThEvidenciaIntegral)];
 public static string Generar(SigavSeguridadContext db)
 {
  var nombres=Tipos.Select(t=>t.Name).ToHashSet();var sql=new StringBuilder("-- Talento Humano integral: ampliación aditiva, sin cambiar tablas existentes.\nSET XACT_ABORT ON;\n");
  foreach(var batch in Regex.Split(db.Database.GenerateCreateScript(),@"^\s*GO\s*$",RegexOptions.Multiline))
  {
   var tabla=Regex.Match(batch,@"CREATE TABLE (?:\[dbo\]\.)?\[([^\]]+)\]");
   if(tabla.Success&&nombres.Contains(tabla.Groups[1].Value)){sql.AppendLine($"IF OBJECT_ID(N'dbo.{tabla.Groups[1].Value}',N'U') IS NULL BEGIN\n{batch.Trim()}\nEND;");continue;}
   var indice=Regex.Match(batch,@"CREATE (?:UNIQUE )?INDEX \[([^\]]+)\] ON (?:\[dbo\]\.)?\[([^\]]+)\]");
   if(indice.Success&&nombres.Contains(indice.Groups[2].Value))sql.AppendLine($"IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'{indice.Groups[1].Value}' AND object_id=OBJECT_ID(N'dbo.{indice.Groups[2].Value}')) BEGIN\n{batch.Trim()}\nEND;");
  }
  return sql.Append(ProcedimientosSistema.Generar(db.Model,Tipos)).ToString();
 }
 public static async Task Actualizar(SigavSeguridadContext db,string root)
 {
  await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
  await db.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(Path.Combine(root,"Database","ActualizarTalentoIntegral.sql")));
  await db.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(Path.Combine(root,"Database","TalentoIntegral-Navegacion.sql")));
  await db.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(Path.Combine(root,"Database","AgregarDocumentacionTH.sql")));
  await tx.CommitAsync();
 }
}
