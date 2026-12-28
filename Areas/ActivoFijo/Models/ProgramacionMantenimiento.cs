using System.ComponentModel.DataAnnotations;
namespace Sigav.Areas.ActivoFijo.Models;
/// <summary>Quién atiende una orden: una cuenta interna («u12»), un proveedor («p5») o nadie todavía (vacío).</summary>
public record ResponsableMantenimientoAf(string Valor,string Nombre,int? UsuarioId,int? ProveedorId);
/// <summary>Filtros comunes del calendario, el listado de órdenes y sus descargas.</summary>
public class FiltroMantenimientos
{
 [StringLength(100)]public string? Q{get;set;}
 public int? EquipoId{get;set;}public int? UbicacionId{get;set;}
 public TipoMantenimientoAf? Tipo{get;set;}public EstadoMantenimientoAf? Estado{get;set;}
 [StringLength(20)]public string? Responsable{get;set;}
 public Dictionary<string,string> Ruta()
 {
  var r=new Dictionary<string,string>();void Poner(string clave,object? valor){if(valor?.ToString() is {Length:>0} v)r[clave]=v;}
  Poner("q",Q);Poner("equipoId",EquipoId);Poner("ubicacionId",UbicacionId);Poner("tipo",Tipo);Poner("estado",Estado);Poner("responsable",Responsable);return r;
 }
}
public class ProgramacionMasivaEntrada
{
 public List<int> EquipoIds{get;set;}=[];
 [Required(ErrorMessage="Indica la fecha inicial.")]public DateOnly? Fecha{get;set;}
 [Range(1,50,ErrorMessage="Programa entre 1 y 50 equipos por día.")]public int PorDia{get;set;}=4;
 public bool IncluirSabados{get;set;}
 public List<string> Responsables{get;set;}=[];
 [Required(ErrorMessage="Describe el trabajo que se va a realizar."),StringLength(1500)]public string Descripcion{get;set;}="";
 [StringLength(2000)]public string? Actividades{get;set;}
 public bool CrearPlan{get;set;}
 [StringLength(200)]public string? NombrePlan{get;set;}
 [Range(1,60,ErrorMessage="La frecuencia debe estar entre 1 y 60 meses.")]public int FrecuenciaMeses{get;set;}=6;
}
public record FilaProgramacionAf(AfEquipo Equipo,DateOnly Fecha,ResponsableMantenimientoAf Responsable);
public class DistribucionMasivaAf
{
 public List<FilaProgramacionAf> Filas{get;set;}=[];
 /// <summary>Equipos elegidos que ya tienen un preventivo pendiente; no se programan de nuevo.</summary>
 public List<AfEquipo> Omitidos{get;set;}=[];
}
public class EquipoProgramableAf
{
 public int Id{get;set;}public string Codigo{get;set;}="";public string Nombre{get;set;}="";public string Categoria{get;set;}="";public string Ubicacion{get;set;}="";
 public DateOnly? Ultimo{get;set;}public DateOnly? Pendiente{get;set;}public bool ConPlan{get;set;}
}
public class ProgramacionMasivaVista
{
 public ProgramacionMasivaEntrada Entrada{get;set;}=new();public List<EquipoProgramableAf> Equipos{get;set;}=[];public int TotalEquipos{get;set;}
 public List<ResponsableMantenimientoAf> Responsables{get;set;}=[];public DistribucionMasivaAf? Distribucion{get;set;}
}
public class PlanMantenimientoVista
{
 public AfPlanMantenimiento Plan{get;set;}=new();public AfMantenimiento? Pendiente{get;set;}
 public List<AfMantenimiento> Ordenes{get;set;}=[];public List<ResponsableMantenimientoAf> Responsables{get;set;}=[];
}
