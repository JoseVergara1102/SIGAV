using Microsoft.Data.SqlClient;
/// <summary>Cambia «Puede eliminar el rol Administrador» durante una prueba y restaura el valor que tenía.</summary>
public sealed class ParametroEliminacion:IAsyncDisposable
{
 private readonly string conexion;private string original="N",tabla="SigavSeguridad.dbo.SistemaParametros";
 private ParametroEliminacion(string conexion)=>this.conexion=conexion;
 public static async Task<ParametroEliminacion> Permitir(string conexion)
 {
  var p=new ParametroEliminacion(conexion);await using var cn=new SqlConnection(conexion);await cn.OpenAsync();
  // Una copia de ensayo tiene la tabla en su propia base; Inventario y Contabilidad la consultan en SigavSeguridad.
  await using(var cmd=new SqlCommand("SELECT OBJECT_ID(N'dbo.SistemaParametros',N'U')",cn))if(await cmd.ExecuteScalarAsync() is int)p.tabla="dbo.SistemaParametros";
  await using(var cmd=new SqlCommand($"SELECT AdministradorElimina FROM {p.tabla} WHERE Id=1",cn))p.original=(string)(await cmd.ExecuteScalarAsync())!;
  await p.Cambiar("S");return p;
 }
 public async Task Cambiar(string valor)
 {
  await using var cn=new SqlConnection(conexion);await cn.OpenAsync();await using var cmd=new SqlCommand($"UPDATE {tabla} SET AdministradorElimina=@v WHERE Id=1",cn);cmd.Parameters.AddWithValue("@v",valor);await cmd.ExecuteNonQueryAsync();
 }
 public async ValueTask DisposeAsync()=>await Cambiar(original);
}
