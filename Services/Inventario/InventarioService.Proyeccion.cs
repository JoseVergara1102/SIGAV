using System.Data;
using Sigav.Areas.Inventario.Models;
namespace Sigav.Services.Inventario;
public partial class InventarioService
{
 public Task<DataSet> OpcionesProyeccion()=>Ejecutar("usp_Iv_Proyeccion",P("@Vista",SqlDbType.NVarChar,"Opciones",20));
 public Task<DataSet> Proyeccion(string vista,FiltroProyeccionIv f,bool exportar=false)
 {
  if(f.Q?.Length>150||f.Nivel?.Length>20||f.Estado?.Length>20||f.BodegaId<=0||f.GrupoId<=0)throw new ReglaInventarioException("Revisa los filtros de planeación.");
  return Ejecutar("usp_Iv_Proyeccion",P("@Vista",SqlDbType.NVarChar,vista,20),P("@Nivel",SqlDbType.NVarChar,f.Nivel,20),P("@Corte",SqlDbType.Date,f.Corte),P("@Meses",SqlDbType.Int,f.Meses),P("@DiasPedido",SqlDbType.Int,f.DiasPedido),P("@EntregaDefecto",SqlDbType.Int,f.EntregaDefecto),P("@DiasSin",SqlDbType.Int,f.DiasSin),P("@Traslados",SqlDbType.Bit,f.Traslados),P("@BodegaId",SqlDbType.Int,f.BodegaId),P("@GrupoId",SqlDbType.Int,f.GrupoId),P("@Q",SqlDbType.NVarChar,f.Q,150),P("@Estado",SqlDbType.NVarChar,f.Estado,20),P("@Pagina",SqlDbType.Int,Math.Max(1,f.Pagina)),P("@Exportar",SqlDbType.Bit,exportar));
 }
}
