using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

namespace Sigav.Data;
public static class InicializadorInventario
{
 public static async Task Preparar(SigavInventarioContext db,SigavSeguridadContext seguridad,string root)
 {
  var config=new SqlConnectionStringBuilder(db.Database.GetConnectionString());
  var central=new SqlConnectionStringBuilder(seguridad.Database.GetConnectionString());
  if(!config.InitialCatalog.Equals("SigavInventario",StringComparison.OrdinalIgnoreCase)||!new[]{"lpc:DESKTOP-1PSCFFQ","DESKTOP-1PSCFFQ"}.Contains(config.DataSource,StringComparer.OrdinalIgnoreCase))throw new InvalidOperationException("Inventario solo se instala en su conexión local independiente / SigavInventario.");
  if(!central.InitialCatalog.Equals("SigavSeguridad",StringComparison.OrdinalIgnoreCase)||!central.DataSource.Replace("lpc:","",StringComparison.OrdinalIgnoreCase).Equals(config.DataSource.Replace("lpc:","",StringComparison.OrdinalIgnoreCase),StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("La seguridad y organización institucional deben pertenecer a la misma instancia local de trabajo.");
  var master=new SqlConnectionStringBuilder(config.ConnectionString){InitialCatalog="master"};
  await using(var servidor=new SqlConnection(master.ConnectionString))
  {
   await servidor.OpenAsync();
   await using(var check=servidor.CreateCommand()){check.CommandText="SELECT CONVERT(nvarchar(128),SERVERPROPERTY('MachineName'));";if(!string.Equals(Convert.ToString(await check.ExecuteScalarAsync()),"DESKTOP-1PSCFFQ",StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("La instancia no es el destino local autorizado.");}
   await using var crear=servidor.CreateCommand();crear.CommandText="IF DB_ID(N'SigavInventario') IS NULL CREATE DATABASE [SigavInventario];";crear.CommandTimeout=120;await crear.ExecuteNonQueryAsync();
  }
  await using var cn=new SqlConnection(config.ConnectionString);await cn.OpenAsync();
  await using(var check=cn.CreateCommand()){check.CommandText="SELECT CONVERT(nvarchar(128),SERVERPROPERTY('MachineName'));";if(!string.Equals(Convert.ToString(await check.ExecuteScalarAsync()),"DESKTOP-1PSCFFQ",StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("La instancia no es el destino local autorizado.");}
  await using var tx=(SqlTransaction)await cn.BeginTransactionAsync();
  foreach(var file in new[]{"Inventario.sql","InventarioErrores.sql","InventarioPlanificacion.sql","InventarioMaestrosCarga.sql","InventarioConsultas.sql","InventarioConteos.sql","InventarioSeguimiento.sql","InventarioAbastecimiento.sql","InventarioExistenciasImportadas.sql","InventarioProyeccion.sql","InventarioCompras.sql","InventarioAnalitica.sql"})
  foreach(var batch in Regex.Split(await File.ReadAllTextAsync(Path.Combine(root,"Database",file)),@"^\s*GO\s*$",RegexOptions.IgnoreCase|RegexOptions.Multiline).Where(x=>!string.IsNullOrWhiteSpace(x)))
  {await using var cmd=new SqlCommand(batch,cn,tx){CommandTimeout=120};await cmd.ExecuteNonQueryAsync();}
  await tx.CommitAsync();
  await using var nav=new SqlConnection(central.ConnectionString);await nav.OpenAsync();await using var navTx=(SqlTransaction)await nav.BeginTransactionAsync();
  await using(var cmd=new SqlCommand(await File.ReadAllTextAsync(Path.Combine(root,"Database","InventarioNavegacion.sql")),nav,navTx){CommandTimeout=120})await cmd.ExecuteNonQueryAsync();
  await navTx.CommitAsync();
 }
 public static async Task PrepararExistencias(SigavInventarioContext db,string root)
 {
  var config=new SqlConnectionStringBuilder(db.Database.GetConnectionString());
  if(!config.InitialCatalog.Equals("SigavInventario",StringComparison.OrdinalIgnoreCase)||!new[]{"lpc:DESKTOP-1PSCFFQ","DESKTOP-1PSCFFQ"}.Contains(config.DataSource,StringComparer.OrdinalIgnoreCase))throw new InvalidOperationException("La preparación requiere la base local SigavInventario.");
  await using var tx=await db.Database.BeginTransactionAsync();
  foreach(var batch in Regex.Split(await File.ReadAllTextAsync(Path.Combine(root,"Database","InventarioExistenciasImportadas.sql")),@"^\s*GO\s*$",RegexOptions.Multiline|RegexOptions.IgnoreCase).Where(x=>!string.IsNullOrWhiteSpace(x)))await db.Database.ExecuteSqlRawAsync(batch);
  await tx.CommitAsync();
 }
}
