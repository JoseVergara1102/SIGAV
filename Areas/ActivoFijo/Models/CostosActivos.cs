namespace Sigav.Areas.ActivoFijo.Models;
public class CostosActivos
{
 public DateOnly Corte{get;set;}
 public int? UbicacionId{get;set;}public int? CategoriaId{get;set;}public int? ResponsableId{get;set;}
 public List<CostoActivoFila> Filas{get;set;}=[];
 public decimal Adquisicion=>Filas.Sum(f=>f.Adquisicion);
 public decimal Mantenimiento=>Filas.Sum(f=>f.Mantenimiento);
 public decimal Total=>Adquisicion+Mantenimiento;
 public int SinCosto=>Filas.Count(f=>f.Adquisicion==0);
 public const string Alcance="Inventario vigente al consultar. Adquisición registrada más órdenes finalizadas con fecha de cierre hasta el corte. No incluye licencias, energía, mano de obra separada ni otros costos no registrados. Es un costo parcial documentado; no es TCO completo ni saldo contable oficial. Los costos en cero requieren validación. La ubicación corresponde a la asignación actual.";
}
public record CostoActivoFila(int Id,string Codigo,string Nombre,string Categoria,string Ubicacion,string Responsable,decimal Adquisicion,decimal Mantenimiento,int Ordenes)
{
 public decimal Total=>Adquisicion+Mantenimiento;
 public decimal? Relacion=>Adquisicion>0?Mantenimiento*100m/Adquisicion:null;
}