using System.Data;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.Inventario.Models;

namespace Sigav.Services.Inventario;

// Historial de compras, notas a proveedor y registro de errores. La lógica está en los procedimientos almacenados.
public partial class InventarioService
{
 public Task<DataSet> Historico(string vista,int? id=null,string? q=null,string? estado=null,int? bodegaId=null,int? proveedorId=null,DateOnly? desde=null,DateOnly? hasta=null,int pagina=1)=>Ejecutar("usp_Iv_HistoricoConsultar",P("@Vista",SqlDbType.NVarChar,vista,30),P("@Id",SqlDbType.Int,id),P("@Q",SqlDbType.NVarChar,q,150),P("@Estado",SqlDbType.NVarChar,estado,20),P("@BodegaId",SqlDbType.Int,bodegaId),P("@ProveedorId",SqlDbType.Int,proveedorId),P("@Desde",SqlDbType.Date,desde),P("@Hasta",SqlDbType.Date,hasta),P("@Pagina",SqlDbType.Int,Math.Max(1,pagina)));
 public async Task<(int Id,int Omitidos)> ClonarOrdenHistorica(int id,int bodegaId,bool ultimoCosto,Guid solicitud){var r=(await Ejecutar("usp_Iv_ClonarOrdenHistorica",P("@Id",SqlDbType.Int,id),P("@BodegaId",SqlDbType.Int,bodegaId),P("@UltimoCosto",SqlDbType.Bit,ultimoCosto),P("@Solicitud",SqlDbType.UniqueIdentifier,solicitud))).Tables[0].Rows[0];return(r.I("Id"),r.I("Omitidos"));}
 public Task<DataSet> Notas(string vista,int? id=null,string? origen=null,string? q=null,string? tipo=null,string? estado=null,int? proveedorId=null,DateOnly? desde=null,DateOnly? hasta=null,int pagina=1)=>Ejecutar("usp_Iv_NotaConsultar",P("@Vista",SqlDbType.NVarChar,vista,20),P("@Id",SqlDbType.Int,id),P("@Origen",SqlDbType.NVarChar,origen,20),P("@Q",SqlDbType.NVarChar,q,150),P("@Tipo",SqlDbType.NVarChar,tipo,20),P("@Estado",SqlDbType.NVarChar,estado,20),P("@ProveedorId",SqlDbType.Int,proveedorId),P("@Desde",SqlDbType.Date,desde),P("@Hasta",SqlDbType.Date,hasta),P("@Pagina",SqlDbType.Int,Math.Max(1,pagina)));
 public async Task<int> GuardarNota(NotaProveedorIv x)=>Id(await Ejecutar("usp_Iv_NotaGuardar",P("@Id",SqlDbType.Int,x.Id),P("@Version",SqlDbType.Binary,Version(x.Version),8),P("@Solicitud",SqlDbType.UniqueIdentifier,x.Solicitud),P("@Datos",SqlDbType.NVarChar,JsonSerializer.Serialize(new{x.Origen,x.CompraId,x.Tipo,x.MotivoId,x.Fecha,x.EstadoFactura,x.NumeroNota,x.Observacion,x.AfectaExistencias,x.Impuestos}),-1),P("@Items",SqlDbType.NVarChar,JsonSerializer.Serialize(x.Items.Where(i=>i.Incluir).Select(i=>new{i.LineaId,i.Cantidad,i.ValorUnitario})),-1)));
 public Task<DataSet> ProcesarNota(int id,string? version,string accion,string? motivo)=>Ejecutar("usp_Iv_NotaProcesar",P("@Id",SqlDbType.Int,id),P("@Version",SqlDbType.Binary,Version(version),8),P("@Accion",SqlDbType.NVarChar,accion,20),P("@Motivo",SqlDbType.NVarChar,motivo,500));
 public Task<DataSet> UsarNota(UsoNotaIv x)=>Ejecutar("usp_Iv_NotaAplicar",P("@NotaId",SqlDbType.Int,x.NotaId),P("@Tipo",SqlDbType.NVarChar,x.Tipo,20),P("@Fecha",SqlDbType.Date,x.Fecha),P("@Referencia",SqlDbType.NVarChar,x.Referencia,100),P("@Valor",SqlDbType.Decimal,x.Valor),P("@Observacion",SqlDbType.NVarChar,x.Observacion,500),P("@Solicitud",SqlDbType.UniqueIdentifier,x.Solicitud));
 public Task<DataSet> AnularUsoNota(int notaId,int id,string? motivo)=>Ejecutar("usp_Iv_NotaAplicar",P("@NotaId",SqlDbType.Int,notaId),P("@Accion",SqlDbType.NVarChar,"Anular",20),P("@Id",SqlDbType.Int,id),P("@Observacion",SqlDbType.NVarChar,motivo,500));
 public Task<DataSet> PrepararPresupuesto(PreparacionPresupuestoIv x,bool aplicar)=>Ejecutar("usp_Iv_PresupuestoPreparar",P("@Periodo",SqlDbType.Date,x.Periodo),P("@Base",SqlDbType.NVarChar,x.Base,20),P("@Meses",SqlDbType.Int,x.Meses),P("@Ajuste",SqlDbType.Decimal,x.Ajuste),P("@Aplicar",SqlDbType.Bit,aplicar));
 public Task<DataSet> Errores(string? q=null,string? tipo=null,string? estado=null,DateOnly? desde=null,DateOnly? hasta=null,int pagina=1)=>Ejecutar("usp_Iv_Errores",P("@Q",SqlDbType.NVarChar,q,150),P("@Tipo",SqlDbType.NVarChar,tipo,20),P("@Estado",SqlDbType.NVarChar,estado,20),P("@Desde",SqlDbType.Date,desde),P("@Hasta",SqlDbType.Date,hasta),P("@Pagina",SqlDbType.Int,Math.Max(1,pagina)));
 public Task<DataSet> RevisarError(long id,string? solucion)=>Ejecutar("usp_Iv_Errores",P("@Accion",SqlDbType.NVarChar,"Revisar",20),P("@Id",SqlDbType.BigInt,id),P("@Solucion",SqlDbType.NVarChar,solucion,500));

 // Deja el error en la base con los datos enviados, para repetir el proceso desde SQL. Nunca oculta el error original.
 private async Task RegistrarError(string sp,SqlException error,SqlParameter[] parametros)
 {
  try
  {
   var datos=JsonSerializer.Serialize(parametros.Where(p=>p.Value is not (null or DBNull)).ToDictionary(p=>p.ParameterName,p=>p.Value is byte[] b?"0x"+Convert.ToHexString(b):Convert.ToString(p.Value,System.Globalization.CultureInfo.InvariantCulture)));
   var primero=error.Errors.Count>0?error.Errors[0]:null;
   await using var cn=new SqlConnection(db.Database.GetConnectionString());await cn.OpenAsync();await using var cmd=new SqlCommand("dbo.usp_Iv_RegistrarError",cn){CommandType=CommandType.StoredProcedure,CommandTimeout=15};
   cmd.Parameters.AddRange([P("@UsuarioId",SqlDbType.Int,UsuarioId),P("@Llamada",SqlDbType.NVarChar,sp,128),P("@Numero",SqlDbType.Int,error.Number),P("@Mensaje",SqlDbType.NVarChar,primero?.Message??error.Message,2048),P("@Proceso",SqlDbType.NVarChar,string.IsNullOrEmpty(error.Procedure)?sp:error.Procedure,128),P("@Linea",SqlDbType.Int,error.LineNumber),P("@Datos",SqlDbType.NVarChar,datos,-1)]);
   await cmd.ExecuteNonQueryAsync();
  }
  catch(Exception ex)when(ex is SqlException or InvalidOperationException){}
 }
}
