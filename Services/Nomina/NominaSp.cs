using System.Data;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Sigav.Data;

namespace Sigav.Services.Nomina;

// Transporte de procedimientos: la lógica y las transacciones se ejecutan en SQL Server.
public class NominaSp(SigavNominaContext db,IHttpContextAccessor http)
{
    public int UsuarioId=>int.TryParse(http.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier),out var id)?id:0;
    public static SqlParameter P(string nombre,SqlDbType tipo,object? valor,int tamano=0)=>new(nombre,tipo,tamano){Value=valor??DBNull.Value};
    public async Task<DataSet> Ejecutar(string procedimiento,params SqlParameter[] parametros)
    {
        if(!procedimiento.StartsWith("usp_Nm_",StringComparison.Ordinal))throw new InvalidOperationException("Procedimiento de Nómina inválido.");
        await using var conexion=new SqlConnection(db.Database.GetConnectionString());await conexion.OpenAsync();
        await using var comando=new SqlCommand("dbo."+procedimiento,conexion){CommandType=CommandType.StoredProcedure,CommandTimeout=120};
        comando.Parameters.Add(P("@UsuarioId",SqlDbType.Int,UsuarioId));comando.Parameters.AddRange(parametros);
        try
        {
            await using var lector=await comando.ExecuteReaderAsync();var resultado=new DataSet();var numero=0;
            do
            {
                if(lector.FieldCount==0)continue;
                var tabla=new DataTable("Resultado"+(numero++));for(var i=0;i<lector.FieldCount;i++)tabla.Columns.Add(lector.GetName(i),lector.GetFieldType(i));
                while(await lector.ReadAsync()){var valores=new object[lector.FieldCount];lector.GetValues(valores);tabla.Rows.Add(valores);}resultado.Tables.Add(tabla);
            }while(await lector.NextResultAsync());
            return resultado;
        }
        catch(SqlException ex)when(ex.Number is >=51000 and <=51999){throw new ReglaNominaException(ex.Message);}
    }
    public static string Json(object objeto)=>JsonSerializer.Serialize(objeto);
}
