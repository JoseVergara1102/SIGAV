using System.Data;
using Sigav.Areas.Inventario.Models;

namespace Sigav.Services.Inventario;

public partial class InventarioService
{
 public Task<DataSet> Seguimiento(string vista,int? id=null,string? q=null,string? tipo=null,string? estado=null,int? bodegaId=null,int? articuloId=null,DateOnly? desde=null,DateOnly? hasta=null,int pagina=1)=>Ejecutar("usp_Iv_Seguimiento",P("@Vista",SqlDbType.NVarChar,vista,30),P("@Id",SqlDbType.Int,id),P("@Q",SqlDbType.NVarChar,q,150),P("@Tipo",SqlDbType.NVarChar,tipo,20),P("@Estado",SqlDbType.NVarChar,estado,20),P("@BodegaId",SqlDbType.Int,bodegaId),P("@ArticuloId",SqlDbType.Int,articuloId),P("@Desde",SqlDbType.Date,desde),P("@Hasta",SqlDbType.Date,hasta),P("@Pagina",SqlDbType.Int,Math.Max(1,pagina)));
 public async Task<int> Rango(RangoAmbientalIv x)=>Id(await Ejecutar("usp_Iv_RangoAmbiental",P("@Id",SqlDbType.Int,x.Id),P("@BodegaId",SqlDbType.Int,x.BodegaId),P("@Punto",SqlDbType.NVarChar,x.Punto,80),P("@TemperaturaMin",SqlDbType.Decimal,x.TemperaturaMin),P("@TemperaturaMax",SqlDbType.Decimal,x.TemperaturaMax),P("@HumedadMin",SqlDbType.Decimal,x.HumedadMin),P("@HumedadMax",SqlDbType.Decimal,x.HumedadMax),P("@Activo",SqlDbType.Bit,x.Activo),P("@Version",SqlDbType.Binary,Version(x.Version),8)));
 public async Task<int> Lectura(LecturaAmbientalIv x)=>Id(await Ejecutar("usp_Iv_LecturaAmbiental",P("@RangoId",SqlDbType.Int,x.RangoId),P("@Fecha",SqlDbType.DateTimeOffset,x.Fecha.HasValue?new DateTimeOffset(DateTime.SpecifyKind(x.Fecha.Value,DateTimeKind.Unspecified),TimeSpan.FromHours(-5)):null),P("@Temperatura",SqlDbType.Decimal,x.Temperatura),P("@Humedad",SqlDbType.Decimal,x.Humedad),P("@Equipo",SqlDbType.NVarChar,x.Equipo,80),P("@Observacion",SqlDbType.NVarChar,x.Observacion,500),P("@Solicitud",SqlDbType.UniqueIdentifier,x.Solicitud)));
 public Task<DataSet> GestionAmbiental(string accion,GestionAmbientalIv x)=>Ejecutar("usp_Iv_LecturaAmbiental",P("@Accion",SqlDbType.NVarChar,accion,20),P("@Id",SqlDbType.Int,x.Id),P("@Version",SqlDbType.Binary,Version(x.Version),8),P("@Gestion",SqlDbType.NVarChar,x.Gestion,500));
}
