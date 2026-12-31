using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Sigav.Data;

namespace Sigav.Services.Inventario;

// Operación administrativa manual sobre un archivo. No abre conexiones a sistemas de origen.
public static class CargaMaestrosInventario
{
 public static async Task<string> Ejecutar(SigavInventarioContext db,int usuarioId,string archivo,bool aplicar,Guid lote)
 {
  var destino=new SqlConnectionStringBuilder(db.Database.GetConnectionString());
  if(!destino.InitialCatalog.Equals("SigavInventario",StringComparison.OrdinalIgnoreCase)||!new[]{"lpc:DESKTOP-1PSCFFQ","DESKTOP-1PSCFFQ","(localdb)\\SigavEnsayo"}.Contains(destino.DataSource,StringComparer.OrdinalIgnoreCase))throw new InvalidOperationException("La carga solo puede ejecutarse en la conexión local de Inventario.");
  var info=new FileInfo(archivo);if(!info.Exists||info.Length>50_000_000)throw new InvalidOperationException("El paquete no existe o supera el tamaño admitido.");
  var text=await File.ReadAllTextAsync(archivo);using var json=JsonDocument.Parse(text);var root=json.RootElement;
  if(root.GetProperty("Formato").GetInt32()!=1||root.GetProperty("Origen").GetString()!="CATALOGO_OPERATIVO")throw new InvalidOperationException("El formato del paquete no está permitido.");
  var total=0;foreach(var nombre in new[]{"Catalogos","Articulos","Bodegas","Proveedores","Niveles","Precios"}){var rows=root.GetProperty(nombre);if(rows.ValueKind!=JsonValueKind.Array)throw new InvalidOperationException("El paquete tiene una sección inválida.");total+=rows.GetArrayLength();}
  if(total is <1 or >100000)throw new InvalidOperationException("El paquete debe contener entre 1 y 100.000 registros.");
  // Permite bloquear textos que no deban incorporarse sin guardar esos términos en el sistema.
  var bloqueado=Environment.GetEnvironmentVariable("SIGAV_CARGA_TEXTO_BLOQUEADO");if(!string.IsNullOrWhiteSpace(bloqueado)&&text.Contains(bloqueado,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("El paquete contiene un texto excluido de la carga. Revisa los datos antes de incorporarlos.");
  var huella=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
  await using var cn=new SqlConnection(destino.ConnectionString);await cn.OpenAsync();
  await using(var check=cn.CreateCommand()){check.CommandText="SELECT CONVERT(nvarchar(128),SERVERPROPERTY('MachineName'));";if(!string.Equals(Convert.ToString(await check.ExecuteScalarAsync()),"DESKTOP-1PSCFFQ",StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("El servidor real no es el destino de trabajo autorizado.");}
  await using var cmd=new SqlCommand("dbo.usp_Iv_ImportarMaestros",cn){CommandType=System.Data.CommandType.StoredProcedure,CommandTimeout=300};
  cmd.Parameters.AddWithValue("@UsuarioId",usuarioId);cmd.Parameters.Add("@Paquete",System.Data.SqlDbType.NVarChar,-1).Value=text;cmd.Parameters.Add("@Huella",System.Data.SqlDbType.Char,64).Value=huella;cmd.Parameters.AddWithValue("@Aplicar",aplicar);cmd.Parameters.AddWithValue("@Lote",lote);
  await using var rd=await cmd.ExecuteReaderAsync();if(!await rd.ReadAsync())throw new InvalidOperationException("La carga no devolvió un resumen.");return rd.GetString(rd.GetOrdinal("Resumen"));
 }
}
