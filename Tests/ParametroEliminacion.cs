using Microsoft.Data.SqlClient;
/// <summary>Cambia «Puede eliminar el rol Administrador» durante una prueba y restaura el valor que tenía.</summary>
public sealed class ParametroEliminacion:IAsyncDisposable
{
 private readonly string conexion;private string original="N";
 private ParametroEliminacion(string conexion)=>this.conexion=conexion;
 public static async Task<ParametroEliminacion> Permitir(string conexion)
 {
  var p=new ParametroEliminacion(conexion);await using var cn=new SqlConnection(conexion);await cn.OpenAsync();
  await using(var cmd=new SqlCommand("SELECT AdministradorElimina FROM SigavSeguridad.dbo.SistemaParametros WHERE Id=1",cn))p.original=(string)(await cmd.ExecuteScalarAsync())!;
  await p.Cambiar("S");return p;
 }
 public async Task Cambiar(string valor)
 {
  await using var cn=new SqlConnection(conexion);await cn.OpenAsync();await using var cmd=new SqlCommand("UPDATE SigavSeguridad.dbo.SistemaParametros SET AdministradorElimina=@v WHERE Id=1",cn);cmd.Parameters.AddWithValue("@v",valor);await cmd.ExecuteNonQueryAsync();
 }
 public async ValueTask DisposeAsync()=>await Cambiar(original);
}
