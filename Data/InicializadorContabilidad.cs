using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

namespace Sigav.Data;
public static class InicializadorContabilidad
{
 private const string Equipo="DESKTOP-1PSCFFQ";
 private static readonly string[] Archivos=["Contabilidad.sql","ContabilidadProcesos.sql","ContabilidadCentros.sql","ContabilidadIntegracion.sql","ContabilidadValidacion.sql","ContabilidadCarga.sql","ContabilidadConsultas.sql","ContabilidadNomina.sql","ContabilidadPagos.sql","ContabilidadRadian.sql"];
 public static async Task Preparar(SigavContabilidadContext db,SigavSeguridadContext seguridad,string root)
 {
  var config=new SqlConnectionStringBuilder(db.Database.GetConnectionString());
  var central=new SqlConnectionStringBuilder(seguridad.Database.GetConnectionString());
  static string Servidor(SqlConnectionStringBuilder x)=>x.DataSource.Replace("lpc:","",StringComparison.OrdinalIgnoreCase);
  if(!config.InitialCatalog.Equals("SigavContabilidad",StringComparison.OrdinalIgnoreCase)||!Servidor(config).Equals(Equipo,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Contabilidad solo se instala en su conexión local independiente / SigavContabilidad.");
  if(!central.InitialCatalog.Equals("SigavSeguridad",StringComparison.OrdinalIgnoreCase)||!Servidor(central).Equals(Servidor(config),StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("La seguridad institucional debe pertenecer a la misma instancia local de trabajo.");
  await using(var servidor=new SqlConnection(new SqlConnectionStringBuilder(config.ConnectionString){InitialCatalog="master"}.ConnectionString))
  {
   await servidor.OpenAsync();
   await using(var check=servidor.CreateCommand()){check.CommandText="SELECT CONVERT(nvarchar(128),SERVERPROPERTY('MachineName'));";if(!string.Equals(Convert.ToString(await check.ExecuteScalarAsync()),Equipo,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("La instancia no es el destino local autorizado.");}
   await using var crear=servidor.CreateCommand();crear.CommandText="IF DB_ID(N'SigavContabilidad') IS NULL CREATE DATABASE [SigavContabilidad];";crear.CommandTimeout=120;await crear.ExecuteNonQueryAsync();
  }
  await using var cn=new SqlConnection(config.ConnectionString);await cn.OpenAsync();
  await using var tx=(SqlTransaction)await cn.BeginTransactionAsync();
  foreach(var file in Archivos)
  foreach(var batch in Regex.Split(await File.ReadAllTextAsync(Path.Combine(root,"Database",file)),@"^\s*GO\s*$",RegexOptions.IgnoreCase|RegexOptions.Multiline).Where(x=>!string.IsNullOrWhiteSpace(x)))
  {
   await using var cmd=new SqlCommand(batch,cn,tx){CommandTimeout=300};
   try{await cmd.ExecuteNonQueryAsync();}
   catch(SqlException ex){throw new InvalidOperationException($"{file}, línea {ex.LineNumber} del lote «{batch.Trim().Split('\n')[0].Trim()}»: {ex.Message}",ex);}
  }
  await tx.CommitAsync();
  await using var nav=new SqlConnection(central.ConnectionString);await nav.OpenAsync();await using var navTx=(SqlTransaction)await nav.BeginTransactionAsync();
  await using(var cmd=new SqlCommand(await File.ReadAllTextAsync(Path.Combine(root,"Database","ContabilidadNavegacion.sql")),nav,navTx){CommandTimeout=120})await cmd.ExecuteNonQueryAsync();
  await navTx.CommitAsync();
 }
}
