using System.Data;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Sigav.Data;

namespace Sigav.Services.Inventario;

// Costos y tiempos de entrega de la carga de existencias vigente. Recibe un archivo local; no se conecta al origen.
public static class CargaReferenciasInventario
{
 public static async Task<string> Ejecutar(SigavInventarioContext db,int usuarioId,string archivo,bool aplicar)
 {
  var destino=new SqlConnectionStringBuilder(db.Database.GetConnectionString());
  if(!destino.InitialCatalog.Equals("SigavInventario",StringComparison.OrdinalIgnoreCase)||!new[]{"lpc:DESKTOP-1PSCFFQ","DESKTOP-1PSCFFQ","(localdb)\\SigavEnsayo"}.Contains(destino.DataSource,StringComparer.OrdinalIgnoreCase))throw new InvalidOperationException("La carga requiere la base local SigavInventario.");
  var info=new FileInfo(archivo);if(!info.Exists||info.Length>50_000_000)throw new InvalidOperationException("El archivo no existe o supera 50 MB.");
  var bytes=await File.ReadAllBytesAsync(info.FullName);
  await using var cn=new SqlConnection(destino.ConnectionString);await cn.OpenAsync();
  await using var cmd=new SqlCommand("dbo.usp_Iv_ImportarReferencias",cn){CommandType=CommandType.StoredProcedure,CommandTimeout=120};
  cmd.Parameters.Add(InventarioService.P("@UsuarioId",SqlDbType.Int,usuarioId));cmd.Parameters.Add(InventarioService.P("@Paquete",SqlDbType.NVarChar,System.Text.Encoding.UTF8.GetString(bytes),-1));
  cmd.Parameters.Add(InventarioService.P("@Huella",SqlDbType.Char,Convert.ToHexString(SHA256.HashData(bytes)),64));cmd.Parameters.Add(InventarioService.P("@Aplicar",SqlDbType.Bit,aplicar));
  await using var rd=await cmd.ExecuteReaderAsync();if(!await rd.ReadAsync())throw new InvalidOperationException("La carga no devolvió su control.");
  return JsonSerializer.Serialize(new{Lote=rd.GetInt32(0),Costos=rd.GetInt32(1),Entregas=rd.GetInt32(2),Valor=rd.GetDecimal(3),Reutilizado=rd.GetBoolean(4),Aplicado=aplicar});
 }
}
