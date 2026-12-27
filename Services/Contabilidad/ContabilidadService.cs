using System.Data;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Sigav.Data;

namespace Sigav.Services.Contabilidad;

public class ReglaContabilidadException(string mensaje,int estado=400):Exception(mensaje){public int Estado{get;}=estado;}
public class ContabilidadService(SigavContabilidadContext db,IHttpContextAccessor http)
{
 private static readonly HashSet<string> Permitidos=["usp_Cn_Consultar","usp_Cn_Reporte","usp_Cn_Maestro","usp_Cn_GuardarDocumento","usp_Cn_ProcesarDocumento","usp_Cn_Tesoreria","usp_Cn_Causar","usp_Cn_Periodo","usp_Cn_Diferido","usp_Cn_Conciliar","usp_Cn_RecibirHechos","usp_Cn_ProcesarHechos","usp_Cn_TraerHechos","usp_Cn_CentrosOrigen","usp_Cn_CentroOrigen","usp_Cn_ValidarIntegracion"];
 public int UsuarioId=>int.TryParse(http.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier),out var id)?id:0;
 public static SqlParameter P(string name,SqlDbType type,object? value,int size=0)=>new(name,type,size){Value=value is DateOnly d?d.ToDateTime(TimeOnly.MinValue):value??DBNull.Value};
 public static byte[]? Version(string? value){if(string.IsNullOrEmpty(value))return null;try{var bytes=Convert.FromBase64String(value);if(bytes.Length==8)return bytes;}catch(FormatException){}throw new ReglaContabilidadException("La versión del registro es inválida. Recarga la página.");}
 public async Task<DataSet> Ejecutar(string sp,params SqlParameter[] parametros)
 {
  if(!Permitidos.Contains(sp))throw new InvalidOperationException("Proceso de Contabilidad no permitido.");
  await using var cn=new SqlConnection(db.Database.GetConnectionString());await cn.OpenAsync();
  await using var cmd=new SqlCommand("dbo."+sp,cn){CommandType=CommandType.StoredProcedure,CommandTimeout=120};
  cmd.Parameters.Add(P("@UsuarioId",SqlDbType.Int,UsuarioId));cmd.Parameters.AddRange(parametros);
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
  catch(SqlException ex)when(ex.Number is >=51300 and <=51399){throw new ReglaContabilidadException(ex.Message,ex.Number==51301?403:ex.Number==51304?409:400);}
  catch(SqlException ex)when(ex.Number is 2601 or 2627){throw new ReglaContabilidadException("Ese código, número o envío ya está registrado. Consulta el listado antes de repetirlo.");}
  catch(SqlException ex)when(ex.Number is 547){throw new ReglaContabilidadException("Un dato seleccionado no es válido o está en uso por otro registro.");}
  catch(SqlException ex)when(ex.Number is 245 or 8114 or 8115 or >=13600 and <=13620){throw new ReglaContabilidadException("Los datos contienen un formato o valor inválido. Revisa los importes, las fechas y las listas enviadas.");}
 }
 // Nombre e identificación legal para los documentos impresos: salen del tercero configurado como empresa.
 public async Task<(string Nombre,string Nit)> Empresa()
 {
  await using var cn=new SqlConnection(db.Database.GetConnectionString());await cn.OpenAsync();
  await using var cmd=new SqlCommand("SELECT Nombre,Identificacion+ISNULL(N'-'+CONVERT(nvarchar(2),DigitoVerificacion),N'') FROM dbo.CnTercero WHERE Identificacion=dbo.fn_Cn_Parametro(N'EmpresaNit')",cn);
  await using var rd=await cmd.ExecuteReaderAsync();return await rd.ReadAsync()?(rd.GetString(0),rd.GetString(1)):("Empresa sin configurar","");
 }
 private static int Id(DataSet ds)=>Convert.ToInt32(ds.Tables[0].Rows[0]["Id"]);
 public Task<DataSet> Consultar(string vista,string? tipo=null,int? id=null,string? q=null,string? estado=null,int? cuentaId=null,int? terceroId=null,DateOnly? desde=null,DateOnly? hasta=null,int pagina=1,bool exportar=false)=>ValidarExportacion(Ejecutar("usp_Cn_Consultar",P("@Vista",SqlDbType.NVarChar,vista,30),P("@Tipo",SqlDbType.NVarChar,Vacio(tipo),30),P("@Id",SqlDbType.Int,id),P("@Q",SqlDbType.NVarChar,Vacio(q),150),P("@Estado",SqlDbType.NVarChar,Vacio(estado),20),P("@CuentaId",SqlDbType.Int,cuentaId),P("@TerceroId",SqlDbType.Int,terceroId),P("@Desde",SqlDbType.Date,desde),P("@Hasta",SqlDbType.Date,hasta),P("@Pagina",SqlDbType.Int,pagina),P("@Exportar",SqlDbType.Bit,exportar)),exportar);
 public Task<DataSet> Reporte(string reporte,int desde,int hasta,int? cuentaId=null,int? terceroId=null,int? centroId=null,int nivel=4,string? tipo=null,string? q=null,int pagina=1,bool exportar=false)=>ValidarExportacion(Ejecutar("usp_Cn_Reporte",P("@Reporte",SqlDbType.NVarChar,reporte,20),P("@Desde",SqlDbType.Int,desde),P("@Hasta",SqlDbType.Int,hasta),P("@CuentaId",SqlDbType.Int,cuentaId),P("@TerceroId",SqlDbType.Int,terceroId),P("@CentroId",SqlDbType.Int,centroId),P("@Nivel",SqlDbType.Int,nivel),P("@Tipo",SqlDbType.NVarChar,Vacio(tipo),20),P("@Q",SqlDbType.NVarChar,Vacio(q),100),P("@Pagina",SqlDbType.Int,pagina),P("@Exportar",SqlDbType.Bit,exportar)),exportar);
 public async Task<int> Maestro(string tipo,int id,string? version,object datos)=>Id(await Ejecutar("usp_Cn_Maestro",P("@Tipo",SqlDbType.NVarChar,tipo,20),P("@Id",SqlDbType.Int,id),P("@Version",SqlDbType.Binary,Version(version),8),P("@Datos",SqlDbType.NVarChar,JsonSerializer.Serialize(datos),-1)));
 public async Task<int> Documento(int id,string? version,Guid solicitud,object datos,string lineas)=>Id(await Ejecutar("usp_Cn_GuardarDocumento",P("@Id",SqlDbType.Int,id),P("@Version",SqlDbType.Binary,Version(version),8),P("@Solicitud",SqlDbType.UniqueIdentifier,solicitud),P("@Datos",SqlDbType.NVarChar,JsonSerializer.Serialize(datos),-1),P("@Lineas",SqlDbType.NVarChar,lineas,-1)));
 public async Task<int> Procesar(int id,string? version,string accion,DateOnly? fecha,string? motivo)=>Id(await Ejecutar("usp_Cn_ProcesarDocumento",P("@Id",SqlDbType.Int,id),P("@Version",SqlDbType.Binary,Version(version),8),P("@Accion",SqlDbType.NVarChar,accion,20),P("@Fecha",SqlDbType.Date,fecha),P("@Motivo",SqlDbType.NVarChar,Vacio(motivo),500)));
 public async Task<int> Tesoreria(Guid solicitud,object datos,string cruces,string otros)=>Id(await Ejecutar("usp_Cn_Tesoreria",P("@Solicitud",SqlDbType.UniqueIdentifier,solicitud),P("@Datos",SqlDbType.NVarChar,JsonSerializer.Serialize(datos),-1),P("@Cruces",SqlDbType.NVarChar,cruces,-1),P("@Otros",SqlDbType.NVarChar,otros,-1)));
 public async Task<int> Causar(Guid solicitud,object datos,string items)=>Id(await Ejecutar("usp_Cn_Causar",P("@Solicitud",SqlDbType.UniqueIdentifier,solicitud),P("@Datos",SqlDbType.NVarChar,JsonSerializer.Serialize(datos),-1),P("@Items",SqlDbType.NVarChar,items,-1)));
 public Task<DataSet> Periodo(string accion,int periodo,string? version,string? motivo)=>Ejecutar("usp_Cn_Periodo",P("@Accion",SqlDbType.NVarChar,accion,20),P("@Periodo",SqlDbType.Int,periodo),P("@Version",SqlDbType.Binary,Version(version),8),P("@Motivo",SqlDbType.NVarChar,Vacio(motivo),500));
 public async Task<int> Diferido(string accion,int id,string? version,object datos)=>Id(await Ejecutar("usp_Cn_Diferido",P("@Accion",SqlDbType.NVarChar,accion,20),P("@Id",SqlDbType.Int,id),P("@Version",SqlDbType.Binary,Version(version),8),P("@Datos",SqlDbType.NVarChar,JsonSerializer.Serialize(datos),-1)));
 public Task<DataSet> Conciliar(string accion,int id,string? version,string datos)=>Ejecutar("usp_Cn_Conciliar",P("@Accion",SqlDbType.NVarChar,accion,20),P("@Id",SqlDbType.Int,id),P("@Version",SqlDbType.Binary,Version(version),8),P("@Datos",SqlDbType.NVarChar,datos,-1));
 public Task<DataSet> RecibirHechos(string paquete)=>Ejecutar("usp_Cn_RecibirHechos",P("@Paquete",SqlDbType.NVarChar,paquete,-1));
 public Task<DataSet> ProcesarHechos(string accion,int id,string? origen,string? motivo)=>Ejecutar("usp_Cn_ProcesarHechos",P("@Id",SqlDbType.Int,id),P("@Origen",SqlDbType.NVarChar,Vacio(origen),20),P("@Accion",SqlDbType.NVarChar,accion,20),P("@Motivo",SqlDbType.NVarChar,Vacio(motivo),500));
 public Task<DataSet> TraerHechos(string origen)=>Ejecutar("usp_Cn_TraerHechos",P("@Origen",SqlDbType.NVarChar,origen,20));
 public Task<DataSet> CentrosOrigen(string? origen,string? q,int pagina)=>Ejecutar("usp_Cn_CentrosOrigen",P("@Origen",SqlDbType.NVarChar,Vacio(origen),20),P("@Q",SqlDbType.NVarChar,Vacio(q),150),P("@Pagina",SqlDbType.Int,pagina));
 public Task<DataSet> CentroOrigen(string origen,string clave,int? centroId,string? version)=>Ejecutar("usp_Cn_CentroOrigen",P("@Origen",SqlDbType.NVarChar,origen,20),P("@Clave",SqlDbType.NVarChar,clave,60),P("@CentroId",SqlDbType.Int,centroId),P("@Version",SqlDbType.Binary,Version(version),8));
 public Task<DataSet> ValidarIntegracion(string? origen,string? q,string? estado,DateOnly? desde,DateOnly? hasta,int pagina,bool exportar=false)=>ValidarExportacion(Ejecutar("usp_Cn_ValidarIntegracion",P("@Origen",SqlDbType.NVarChar,Vacio(origen),20),P("@Q",SqlDbType.NVarChar,Vacio(q),150),P("@Estado",SqlDbType.NVarChar,Vacio(estado),30),P("@Desde",SqlDbType.Date,desde),P("@Hasta",SqlDbType.Date,hasta),P("@Pagina",SqlDbType.Int,pagina),P("@Exportar",SqlDbType.Bit,exportar)),exportar);
 private static string? Vacio(string? v)=>string.IsNullOrWhiteSpace(v)?null:v.Trim();
 private static async Task<DataSet> ValidarExportacion(Task<DataSet> consulta,bool exportar)
 {
  var ds=await consulta;
  if(exportar&&ds.Tables.Count>1&&ds.Tables[1].Columns.Contains("Total")&&ds.Tables[1].Rows.Count>0&&Convert.ToInt64(ds.Tables[1].Rows[0]["Total"])>ds.Tables[0].Rows.Count)
   throw new ReglaContabilidadException("La consulta supera el límite de exportación. Reduce el rango de fechas o aplica más filtros; no se generó un archivo parcial.");
  return ds;
 }
}
