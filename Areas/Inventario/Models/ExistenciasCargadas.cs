using System.Data;
using Microsoft.AspNetCore.Routing;

namespace Sigav.Areas.Inventario.Models;
public class FiltroExistenciasIv
{
 public int? UnidadId{get;set;}public int? ArticuloId{get;set;}public int? BodegaId{get;set;}public int? UbicacionId{get;set;}public int? GrupoId{get;set;}public int? FabricanteId{get;set;}
 public string? Q{get;set;}public string? Lote{get;set;}public DateOnly? Vence{get;set;}public DateOnly? Desde{get;set;}public DateOnly? Corte{get;set;}public string? Estado{get;set;}public string Orden{get;set;}="articulo";public int Pagina{get;set;}=1;
 public RouteValueDictionary Ruta(int? pagina=null)=>new(new{origen="cargado",unidadId=UnidadId,articuloId=ArticuloId,bodegaId=BodegaId,ubicacionId=UbicacionId,grupoId=GrupoId,fabricanteId=FabricanteId,q=Q,lote=Lote,vence=Vence?.ToString("yyyy-MM-dd"),desde=Desde?.ToString("yyyy-MM-dd"),corte=Corte?.ToString("yyyy-MM-dd"),estado=Estado,orden=Orden,pagina=pagina??Pagina});
}
public class ExistenciasCargadasIv
{
 public FiltroExistenciasIv Filtro{get;set;}=new();public DataSet Datos{get;set;}=new();public DataSet Opciones{get;set;}=new();public string? Error{get;set;}
 public bool TieneCarga=>Opciones.Tables.Count>0&&Opciones.Tables[0].Rows.Count>0;
 public DataRow? Carga=>TieneCarga?Opciones.Tables[0].Rows[0]:null;
 public DataRow? Resumen=>Datos.Tables.Count>0&&Datos.Tables[0].Rows.Count>0?Datos.Tables[0].Rows[0]:null;
 public IEnumerable<DataRow> Filas=>Datos.Tables.Count>0?Datos.Tables[0].Rows.Cast<DataRow>().Where(r=>r["Numero"]!=DBNull.Value):[];
 public IEnumerable<DataRow> Composicion=>Datos.Tables.Count>1?Datos.Tables[1].Rows.Cast<DataRow>():[];
 public int Total=>Resumen?.I("Total")??0;public int Paginas=>Math.Max(1,(Total+19)/20);
 public IEnumerable<DataRow> Catalogo(int indice)=>Opciones.Tables.Count>indice?Opciones.Tables[indice].Rows.Cast<DataRow>():[];
}
