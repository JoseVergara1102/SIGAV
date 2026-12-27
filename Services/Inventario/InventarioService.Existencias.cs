using System.Data;
using Sigav.Areas.Inventario.Models;
namespace Sigav.Services.Inventario;
public partial class InventarioService
{
 public Task<DataSet> OpcionesExistencias()=>Ejecutar("usp_Iv_ExistenciasImportadas",P("@Vista",SqlDbType.NVarChar,"Opciones",20));
 public Task<DataSet> ExistenciasCargadas(FiltroExistenciasIv f,bool exportar=false)
 {
  if(f.Q?.Length>150||f.Lote?.Length>50||f.Orden is not("articulo" or "codigo" or "bodega" or "vencimiento" or "cantidad")||f.Estado is not(null or "" or "vence" or "vencido")||new[]{f.UnidadId,f.ArticuloId,f.BodegaId,f.UbicacionId,f.GrupoId,f.FabricanteId}.Any(id=>id<=0))throw new ReglaInventarioException("Revisa los filtros de existencias.");
  return Ejecutar("usp_Iv_ExistenciasImportadas",P("@Vista",SqlDbType.NVarChar,"Existencias",20),P("@UnidadId",SqlDbType.Int,f.UnidadId),P("@ArticuloId",SqlDbType.Int,f.ArticuloId),P("@BodegaId",SqlDbType.Int,f.BodegaId),P("@UbicacionId",SqlDbType.Int,f.UbicacionId),P("@GrupoId",SqlDbType.Int,f.GrupoId),P("@FabricanteId",SqlDbType.Int,f.FabricanteId),P("@Q",SqlDbType.NVarChar,f.Q,150),P("@Lote",SqlDbType.NVarChar,f.Lote,50),P("@Vence",SqlDbType.Date,f.Vence),P("@Corte",SqlDbType.Date,f.Corte),P("@Estado",SqlDbType.NVarChar,f.Estado,20),P("@Orden",SqlDbType.NVarChar,f.Orden,20),P("@Pagina",SqlDbType.Int,Math.Max(1,f.Pagina)),P("@Exportar",SqlDbType.Bit,exportar),P("@Desde",SqlDbType.Date,f.Desde));
 }
 public Task<DataSet> KardexCargado(int posicionId,DateOnly? desde,DateOnly? corte)=>Ejecutar("usp_Iv_ExistenciasImportadas",P("@Vista",SqlDbType.NVarChar,"Kardex",20),P("@PosicionId",SqlDbType.Int,posicionId),P("@Desde",SqlDbType.Date,desde),P("@Corte",SqlDbType.Date,corte));
}
