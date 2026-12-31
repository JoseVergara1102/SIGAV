using System.Data;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.Inventario.Models;
using Sigav.Data;

namespace Sigav.Services.Inventario;

public class ReglaInventarioException(string mensaje):Exception(mensaje);
public partial class InventarioService(SigavInventarioContext db,IHttpContextAccessor http)
{
 public int UsuarioId=>int.TryParse(http.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier),out var id)?id:0;
 public static SqlParameter P(string name,SqlDbType type,object? value,int size=0)=>new(name,type,size){Value=value is DateOnly date?date.ToDateTime(TimeOnly.MinValue):value??DBNull.Value};
 public static byte[]? Version(string? value){try{return string.IsNullOrEmpty(value)?null:Convert.FromBase64String(value);}catch(FormatException){throw new ReglaInventarioException("La versión del registro es inválida. Recarga la página.");}}
 public async Task<DataSet> Ejecutar(string sp,params SqlParameter[] parametros)
 {
  if(sp is not ("usp_Iv_Consultar" or "usp_Iv_Maestro" or "usp_Iv_Orden" or "usp_Iv_GuardarDocumento" or "usp_Iv_ProcesarDocumento" or "usp_Iv_Conteo" or "usp_Iv_Planificacion" or "usp_Iv_NivelBodega" or "usp_Iv_Periodo" or "usp_Iv_Seguimiento" or "usp_Iv_RangoAmbiental" or "usp_Iv_LecturaAmbiental" or "usp_Iv_AbastecimientoConsultar" or "usp_Iv_Analitica" or "usp_Iv_ConsignacionGuardar" or "usp_Iv_ConsignacionProcesar" or "usp_Iv_ClonarOrden" or "usp_Iv_PresupuestoGuardar" or "usp_Iv_EvaluacionProveedor" or "usp_Iv_ResolverArticulos" or "usp_Iv_ExistenciasImportadas" or "usp_Iv_Proyeccion" or "usp_Iv_HistoricoConsultar" or "usp_Iv_ClonarOrdenHistorica" or "usp_Iv_NotaConsultar" or "usp_Iv_NotaGuardar" or "usp_Iv_NotaProcesar" or "usp_Iv_NotaAplicar" or "usp_Iv_PresupuestoPreparar" or "usp_Iv_Errores"))throw new InvalidOperationException("Proceso de inventario no permitido.");
  await using var cn=new SqlConnection(db.Database.GetConnectionString());await cn.OpenAsync();await using var cmd=new SqlCommand("dbo."+sp,cn){CommandType=CommandType.StoredProcedure,CommandTimeout=120};cmd.Parameters.Add(P("@UsuarioId",SqlDbType.Int,UsuarioId));cmd.Parameters.AddRange(parametros);
  try
  {
   await using var rd=await cmd.ExecuteReaderAsync();var ds=new DataSet();do{if(rd.FieldCount==0)continue;var table=new DataTable();for(int i=0;i<rd.FieldCount;i++)table.Columns.Add(rd.GetName(i),rd.GetFieldType(i));while(await rd.ReadAsync()){var values=new object[rd.FieldCount];rd.GetValues(values);table.Rows.Add(values);}ds.Tables.Add(table);}while(await rd.NextResultAsync());return ds;
  }
  catch(SqlException ex)
  {
   await RegistrarError(sp,ex,parametros);
   if(ex.Number is >=51200 and <=51299)throw new ReglaInventarioException(ex.Message);
   if(ex.Number is 2601 or 2627)throw new ReglaInventarioException("Este código, identificación o envío ya fue registrado. Consulta el listado antes de repetirlo.");
   throw;
  }
 }
 public Task<DataSet> Consultar(string vista,string? tipo=null,int? id=null,string? q=null,string? estado=null,int? bodegaId=null,int? articuloId=null,DateOnly? desde=null,DateOnly? hasta=null,int pagina=1,bool exportar=false)=>Ejecutar("usp_Iv_Consultar",P("@Vista",SqlDbType.NVarChar,vista,30),P("@Tipo",SqlDbType.NVarChar,tipo,20),P("@Id",SqlDbType.Int,id),P("@Q",SqlDbType.NVarChar,q,150),P("@Estado",SqlDbType.NVarChar,estado,20),P("@BodegaId",SqlDbType.Int,bodegaId),P("@ArticuloId",SqlDbType.Int,articuloId),P("@Desde",SqlDbType.Date,desde),P("@Hasta",SqlDbType.Date,hasta),P("@Pagina",SqlDbType.Int,pagina),P("@Exportar",SqlDbType.Bit,exportar));
 public async Task<int> Maestro(MaestroIv x)=>Id(await Ejecutar("usp_Iv_Maestro",P("@Tipo",SqlDbType.NVarChar,x.Tipo,20),P("@Id",SqlDbType.Int,x.Id),P("@Version",SqlDbType.Binary,Version(x.Version),8),P("@Datos",SqlDbType.NVarChar,JsonSerializer.Serialize(new{x.Codigo,x.Nombre,x.Activo,x.UnidadId,x.CategoriaId,x.Lote,x.Vencimiento,x.Minimo,x.Maximo,x.CodigoBarras,x.Cum,x.Invima,x.Descripcion,x.SedeId,x.DependenciaId,x.Identificacion,x.Correo,x.Telefono,x.Direccion,x.Fabricante,x.Presentacion,x.Concentracion,x.PrincipioActivo,x.CodigoAtc,x.Refrigerado,x.VigenciaRegistro,x.CodigoReferencia,x.TipoArticulo,x.Clasificacion,x.FormaFarmaceutica,x.Regulado,x.Antibiotico,x.RegistroVerificado,x.TipoIdentificacion,x.FechaRegistroSanitario}),-1)));
 public async Task<int> Orden(OrdenIv x,string accion="Guardar")=>Id(await Ejecutar("usp_Iv_Orden",P("@Tipo",SqlDbType.NVarChar,x.Tipo,20),P("@Accion",SqlDbType.NVarChar,accion,20),P("@Id",SqlDbType.Int,x.Id),P("@Version",SqlDbType.Binary,Version(x.Version),8),P("@Solicitud",SqlDbType.UniqueIdentifier,x.Solicitud),P("@Datos",SqlDbType.NVarChar,JsonSerializer.Serialize(new{x.BodegaId,x.ProveedorId,x.DependenciaId,x.Fecha,x.Observacion}),-1),P("@Items",SqlDbType.NVarChar,JsonSerializer.Serialize(x.Items),-1)));
 public async Task<int> Documento(DocumentoIv x)=>Id(await Ejecutar("usp_Iv_GuardarDocumento",P("@Id",SqlDbType.Int,x.Id),P("@Version",SqlDbType.Binary,Version(x.Version),8),P("@Solicitud",SqlDbType.UniqueIdentifier,x.Solicitud),P("@Datos",SqlDbType.NVarChar,JsonSerializer.Serialize(new{x.Tipo,x.BodegaId,x.DestinoId,x.ProveedorId,x.OrdenId,x.ReferenciaId,x.Fecha,x.Referencia,x.Observacion}),-1),P("@Items",SqlDbType.NVarChar,JsonSerializer.Serialize(x.Items),-1)));
 public Task<DataSet> Procesar(int id,string? version,string accion,string? motivo)=>Ejecutar("usp_Iv_ProcesarDocumento",P("@Id",SqlDbType.Int,id),P("@Version",SqlDbType.Binary,Version(version),8),P("@Accion",SqlDbType.NVarChar,accion,20),P("@Motivo",SqlDbType.NVarChar,motivo,500));
 public async Task<int> Conteo(string accion,int id=0,string? version=null,int? bodegaId=null,string? observacion=null,List<ContadoIv>? items=null,Guid? solicitud=null)=>Id(await Ejecutar("usp_Iv_Conteo",P("@Accion",SqlDbType.NVarChar,accion,20),P("@Id",SqlDbType.Int,id),P("@Version",SqlDbType.Binary,Version(version),8),P("@BodegaId",SqlDbType.Int,bodegaId),P("@Observacion",SqlDbType.NVarChar,observacion,500),P("@Items",SqlDbType.NVarChar,items==null?null:JsonSerializer.Serialize(items),-1),P("@Solicitud",SqlDbType.UniqueIdentifier,solicitud)));
 private static int Id(DataSet ds)=>Convert.ToInt32(ds.Tables[0].Rows[0]["Id"]);
 public Task<DataSet> Planificacion(string vista,string? q=null,int? bodegaId=null,int? id=null,int? anio=null,int pagina=1)=>Ejecutar("usp_Iv_Planificacion",P("@Vista",SqlDbType.NVarChar,vista,20),P("@Q",SqlDbType.NVarChar,q,150),P("@BodegaId",SqlDbType.Int,bodegaId),P("@Id",SqlDbType.Int,id),P("@Anio",SqlDbType.Int,anio),P("@Pagina",SqlDbType.Int,pagina));
 public async Task<int> Nivel(NivelIv x)=>Id(await Ejecutar("usp_Iv_NivelBodega",P("@Id",SqlDbType.Int,x.Id),P("@BodegaId",SqlDbType.Int,x.BodegaId),P("@ArticuloId",SqlDbType.Int,x.ArticuloId),P("@Minimo",SqlDbType.Decimal,x.Minimo),P("@Maximo",SqlDbType.Decimal,x.Maximo),P("@Activo",SqlDbType.Bit,x.Activo),P("@Version",SqlDbType.Binary,Version(x.Version),8)));
 public Task<DataSet> Periodo(DateOnly periodo,bool cerrar,string? motivo,string? version)=>Ejecutar("usp_Iv_Periodo",P("@Periodo",SqlDbType.Date,periodo),P("@Cerrar",SqlDbType.Bit,cerrar),P("@Motivo",SqlDbType.NVarChar,motivo,500),P("@Version",SqlDbType.Binary,Version(version),8));
}
