using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Sigav.Data;
using Sigav.Services.TalentoHumano;
namespace Sigav.Services;

/// <summary>Llama los procedimientos de SigavSeguridad. Las reglas y el registro de errores (SigavProcesoError) están en la base.</summary>
public class ProcesosSp(SigavSeguridadContext db,NavegacionService nav,IHttpContextAccessor http)
{
 private static readonly HashSet<string> Permitidos=["usp_Af_Indicadores","usp_Af_IndicadorEntregas","usp_Af_IndicadorMesGuardar","usp_Af_IndicadorAccion","usp_Af_IndicadorFicha","usp_Af_IndicadorPresentar","usp_ThGestionIntegral_Guardar","usp_ThGestionIntegral_Avanzar","usp_Af_FormatoDatos","usp_Af_FormatoFirmante","usp_Af_FormatoOpciones","usp_Af_FormatoOpcionGuardar","usp_Af_UbicacionesCopiar","usp_Th_LecturaTurnos","usp_Th_LecturaTurnosGuardar","usp_Th_LecturaTurnosOlvidar","usp_Cal_DocumentoLeer","usp_Cal_DocumentoAprobar","usp_Cal_DocumentoNuevaVersion","usp_Cal_DocumentoEliminar"];
 public static SqlParameter P(string nombre,SqlDbType tipo,object? valor,int largo=0)=>new(nombre,tipo,largo){Value=valor is DateOnly d?d.ToDateTime(TimeOnly.MinValue):valor??DBNull.Value};
 public static byte[]? Version(string? valor)
 {
  if(string.IsNullOrEmpty(valor))return null;
  try{var bytes=Convert.FromBase64String(valor);if(bytes.Length==8)return bytes;}catch(FormatException){}
  throw new ReglaThException("La versión del registro no es válida. Recarga la página.");
 }
 public Task<DataSet> Guardar(string sp,params SqlParameter[] parametros)=>Ejecutar(sp,[..parametros,P("@Ip",SqlDbType.NVarChar,http.HttpContext?.Connection.RemoteIpAddress?.ToString(),64)]);
 public async Task<DataSet> Ejecutar(string sp,params SqlParameter[] parametros)
 {
  if(!Permitidos.Contains(sp))throw new InvalidOperationException("Procedimiento no permitido.");
  // Dentro de una transacción abierta se usa su misma conexión: otra quedaría esperando los registros que ella retiene.
  var tx=db.Database.CurrentTransaction?.GetDbTransaction() as SqlTransaction;
  await using var propia=tx==null?new SqlConnection(db.Database.GetConnectionString()):null;if(propia!=null)await propia.OpenAsync();
  await using var cmd=new SqlCommand("dbo."+sp,propia??tx!.Connection,tx){CommandType=CommandType.StoredProcedure,CommandTimeout=60};
  cmd.Parameters.Add(P("@UsuarioId",SqlDbType.Int,nav.UsuarioId));cmd.Parameters.AddRange(parametros);
  try
  {
   await using var rd=await cmd.ExecuteReaderAsync();var ds=new DataSet();
   do
   {
    if(rd.FieldCount==0)continue;
    var t=new DataTable();for(var i=0;i<rd.FieldCount;i++)t.Columns.Add(rd.GetName(i),rd.GetFieldType(i));
    while(await rd.ReadAsync()){var v=new object[rd.FieldCount];rd.GetValues(v);t.Rows.Add(v);}
    ds.Tables.Add(t);
   }while(await rd.NextResultAsync());
   return ds;
  }
  catch(SqlException ex)when(ex.Number is >=51700 and <=51799){throw new ReglaThException(ex.Errors[0].Message);}
  catch(SqlException ex)when(ex.Number is 245 or 8114 or 8115 or 2628 or 8152){throw new ReglaThException("Hay un dato con formato o tamaño inválido. Revisa las cantidades, las fechas y los textos.");}
 }
}
