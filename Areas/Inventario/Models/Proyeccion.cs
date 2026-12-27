using System.Data;
using Microsoft.AspNetCore.Routing;

namespace Sigav.Areas.Inventario.Models;
public class FiltroProyeccionIv
{
 public string? Nivel{get;set;}public DateOnly? Corte{get;set;}public int Meses{get;set;}=3;public int DiasPedido{get;set;}=30;public int EntregaDefecto{get;set;}=10;public int DiasSin{get;set;}=90;public bool Traslados{get;set;}
 public int? BodegaId{get;set;}public int? GrupoId{get;set;}public string? Q{get;set;}public string? Estado{get;set;}public int Pagina{get;set;}=1;
 public RouteValueDictionary Ruta(int pagina=1,string? estado=null,bool cambiarEstado=false)=>new(new{nivel=Nivel,corte=Corte?.ToString("yyyy-MM-dd"),meses=Meses,diasPedido=DiasPedido,entregaDefecto=EntregaDefecto,diasSin=DiasSin,traslados=Traslados?"true":null,bodegaId=BodegaId,grupoId=GrupoId,q=Q,estado=cambiarEstado?estado:Estado,pagina});
}
public class ProyeccionIv
{
 public static readonly Dictionary<string,(string Accion,string Titulo,string Descripcion)> Vistas=new()
 {
  ["Pedido"]=("Index","Qué pedir y cuánto","Consumo promedio, tiempo de entrega, reserva de seguridad y cantidad sugerida."),
  ["Vencimientos"]=("Vencimientos","Riesgo de vencimiento","Lotes por rango de vencimiento y cantidad que no alcanzaría a consumirse a tiempo."),
  ["SinMovimiento"]=("SinMovimiento","Existencias detenidas","Artículos con existencia que llevan tiempo sin entradas ni salidas en su bodega."),
  ["Valorizacion"]=("Valorizacion","Valor del inventario","Existencias y consumo valorados con el costo promedio de cada fecha.")
 };
 public static readonly Dictionary<string,(string Nombre,string Clase)> Estados=new(){["agotado"]=("Agotado","danger"),["critico"]=("Crítico","danger"),["reordenar"]=("Reordenar","warning"),["adecuado"]=("Adecuado","success"),["exceso"]=("Exceso","warning"),["sinconsumo"]=("Sin consumo","")};
 public string Vista{get;set;}="Pedido";public FiltroProyeccionIv Filtro{get;set;}=new();public DataSet Datos{get;set;}=new();public DataSet Opciones{get;set;}=new();public string? Error{get;set;}
 public DataRow? Carga=>Opciones.Tables.Count>0&&Opciones.Tables[0].Rows.Count>0?Opciones.Tables[0].Rows[0]:null;
 public bool TieneCostos=>Carga is{} c&&c["Costos"]!=DBNull.Value;
 public DataRow? Resumen=>Datos.Tables.Count>2?Datos.Tables[2].Rows[0]:null;
 public IEnumerable<DataRow> Filas=>Datos.Tables.Count>0?Datos.Tables[0].Rows.Cast<DataRow>():[];
 public IEnumerable<DataRow> Catalogo(int i)=>Opciones.Tables.Count>i?Opciones.Tables[i].Rows.Cast<DataRow>():[];
 public int Total=>Datos.Tables.Count>1?Datos.Tables[1].Rows[0].I("Total"):0;public int Paginas=>Math.Max(1,(Total+19)/20);
 public static string Valor(DataRow r,string campo)=>r[campo]==DBNull.Value?"Sin costo":r.Dinero(campo);
}
