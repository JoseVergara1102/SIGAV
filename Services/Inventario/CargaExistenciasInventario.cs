using System.Data;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Sigav.Data;

namespace Sigav.Services.Inventario;

// Recibe un archivo local. No contiene conexiones ni consultas al sistema de origen.
public static class CargaExistenciasInventario
{
 public static async Task<string> Ejecutar(SigavInventarioContext db,int usuarioId,string archivo,bool aplicar)
 {
  var destino=new SqlConnectionStringBuilder(db.Database.GetConnectionString());
  if(!destino.InitialCatalog.Equals("SigavInventario",StringComparison.OrdinalIgnoreCase)||!new[]{"lpc:DESKTOP-1PSCFFQ","DESKTOP-1PSCFFQ","(localdb)\\SigavEnsayo"}.Contains(destino.DataSource,StringComparer.OrdinalIgnoreCase))throw new InvalidOperationException("La carga requiere la base local SigavInventario.");
  var info=new FileInfo(archivo);if(!info.Exists||info.Length>100_000_000)throw new InvalidOperationException("El archivo no existe o supera 100 MB.");
  var bytes=await File.ReadAllBytesAsync(info.FullName);using var documento=JsonDocument.Parse(bytes);
  var root=documento.RootElement;
  if(root.GetProperty("Formato").GetInt32()!=2||root.GetProperty("Origen").GetString()!="EXISTENCIAS_OPERATIVAS")throw new InvalidOperationException("El formato de la carga es inválido: se requiere el formato 2, con movimientos.");
  foreach(var tabla in new[]{"Unidades","Articulos","Bodegas","Ubicaciones","Existencias","Posiciones","Movimientos"})
  {
   var filas=root.GetProperty(tabla);
   if(filas.ValueKind!=JsonValueKind.Array||filas.GetArrayLength()>1_000_000||filas.GetArrayLength()!=root.GetProperty("Recuento").GetProperty(tabla).GetInt32())throw new InvalidOperationException("El paquete está incompleto: "+tabla);
  }
  if(root.GetProperty("Unidades").GetArrayLength()==0||root.GetProperty("Articulos").GetArrayLength()==0||root.GetProperty("Bodegas").GetArrayLength()==0)throw new InvalidOperationException("Faltan los maestros de la carga.");
  await using var cn=new SqlConnection(destino.ConnectionString);await cn.OpenAsync();
  await using var cmd=new SqlCommand("dbo.usp_Iv_ImportarExistencias",cn){CommandType=CommandType.StoredProcedure,CommandTimeout=300};
  cmd.Parameters.Add(InventarioService.P("@UsuarioId",SqlDbType.Int,usuarioId));cmd.Parameters.Add(InventarioService.P("@Paquete",SqlDbType.NVarChar,System.Text.Encoding.UTF8.GetString(bytes),-1));
  cmd.Parameters.Add(InventarioService.P("@Huella",SqlDbType.Char,Convert.ToHexString(SHA256.HashData(bytes)),64));cmd.Parameters.Add(InventarioService.P("@Aplicar",SqlDbType.Bit,aplicar));
  await using var rd=await cmd.ExecuteReaderAsync();if(!await rd.ReadAsync())throw new InvalidOperationException("La carga no devolvió su control.");
  return JsonSerializer.Serialize(new{Lote=rd.GetInt32(0),Filas=rd.GetInt32(1),Cantidad=rd.GetDecimal(2),Posiciones=rd.GetInt32(3),Reutilizado=rd.GetBoolean(4),Aplicado=aplicar});
 }
}
