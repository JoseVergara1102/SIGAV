using System.ComponentModel.DataAnnotations;
namespace Sigav.Areas.ActivoFijo.Models;
public partial class EquipoEntrada
{
 [StringLength(80)]public string? MonitorMarca{get;set;}
 [StringLength(100)]public string? MonitorModelo{get;set;}
 [StringLength(100)]public string? MonitorSerie{get;set;}
 [StringLength(30)]public string? MonitorTamano{get;set;}
 [StringLength(40)]public string? MonitorResolucion{get;set;}
 [StringLength(80)]public string? MonitorConexion{get;set;}
 [StringLength(500)]public string? MonitorObservaciones{get;set;}
 public bool? LicenciaWindows{get;set;}
 public bool? AntivirusInstalado{get;set;}
 public bool ManejaTeclado{get;set;}
 public bool ManejaMouse{get;set;}
 public int Id{get;set;}public string? Version{get;set;}
 [StringLength(50)]public string? CodigoAnterior{get;set;}[Required,StringLength(150)]public string Nombre{get;set;}="";
 [Range(1,int.MaxValue)]public int CategoriaId{get;set;}[Required,StringLength(80)]public string Marca{get;set;}="";
 [Required,StringLength(100)]public string Modelo{get;set;}="";[StringLength(100)]public string? Serie{get;set;}
 [StringLength(100)]public string? Hostname{get;set;}[StringLength(150)]public string? Dominio{get;set;}[StringLength(45)]public string? Ip{get;set;}[StringLength(32)]public string? Mac{get;set;}
 [StringLength(150)]public string? SistemaOperativo{get;set;}[StringLength(150)]public string? Procesador{get;set;}[Range(0,8192)]public int RamGb{get;set;}[Range(0,10000000)]public int AlmacenamientoGb{get;set;}
 [StringLength(40)]public string? TipoAlmacenamiento{get;set;}[StringLength(100)]public string? VersionBios{get;set;}public bool Virtual{get;set;}
 [EnumDataType(typeof(CondicionEquipo))]public CondicionEquipo Condicion{get;set;}=CondicionEquipo.Bueno;
 [EnumDataType(typeof(CriticidadEquipo))]public CriticidadEquipo Criticidad{get;set;}=CriticidadEquipo.Media;
 [EnumDataType(typeof(PropiedadEquipo))]public PropiedadEquipo Propiedad{get;set;}
 [Range(1,int.MaxValue)]public int UbicacionId{get;set;}public int? ResponsableId{get;set;}[StringLength(80)]public string? ResponsableGenerico{get;set;}/// <summary>El formulario incluye el responsable; sin esta marca, editar conserva el actual.</summary>
 public bool CambiaResponsable{get;set;}public int? ProveedorId{get;set;}
 [DataType(DataType.Date)]public DateOnly? FechaCompra{get;set;}[DataType(DataType.Date)]public DateOnly? PuestaServicio{get;set;}[DataType(DataType.Date)]public DateOnly? GarantiaHasta{get;set;}
 [Range(typeof(decimal),"0","999999999999",ParseLimitsInInvariantCulture=true)]public decimal Costo{get;set;}
 [Range(typeof(decimal),"0","999999999999",ParseLimitsInInvariantCulture=true)]public decimal ValorResidual{get;set;}[Range(1,600)]public int VidaUtilMeses{get;set;}=36;
 [StringLength(100)]public string? Factura{get;set;}[StringLength(100)]public string? ContratoCompra{get;set;}[StringLength(3000)]public string? Observaciones{get;set;}
}
public class EquipoDetalle
{
 public List<AfRevisionOrden> Revisiones{get;set;}=[];
 public List<AfAceptacionMovimiento> Aceptaciones{get;set;}=[];
 public List<AfVerificacionSoftware> VerificacionesSoftware{get;set;}=[];
 public int? Anio{get;set;}
 public List<int> AniosDisponibles{get;set;}=[];
 public string Periodo=>Anio?.ToString(System.Globalization.CultureInfo.InvariantCulture)??"todos";
 public string EtiquetaPeriodo=>Anio.HasValue?$"Año {Anio.Value}":"Todos los años · Hoja de vida completa";
 public decimal? CostoMantenimientoAcumulado{get;set;}public int OrdenesFinalizadas{get;set;}
 public List<AfSalidaEquipo> Salidas{get;set;}=[];
 public List<AfControlTecnico> Controles{get;set;}=[];public List<AfEventoSeguridad> Eventos{get;set;}=[];public List<AfCapacitacionTecnica> Capacitaciones{get;set;}=[];public List<AfCoberturaContrato> Contratos{get;set;}=[];
 public AfEquipo Equipo{get;set;}=null!;public List<AfMovimiento> Movimientos{get;set;}=[];public List<AfComponente> Componentes{get;set;}=[];
 public List<AfMantenimiento> Mantenimientos{get;set;}=[];public List<AfPlanMantenimiento> Planes{get;set;}=[];
 public List<AfIncidencia> Incidencias{get;set;}=[];public List<AfInstalacion> Software{get;set;}=[];public List<AfAdjunto> Adjuntos{get;set;}=[];
 public List<AfBaja> Bajas{get;set;}=[];public string? FotoDataUrl{get;set;}
}
public record SoportesEquipoLista(int Total,int Imagenes,int? ImagenId);
public class EquiposLista
{
 public bool SoportesVisibles{get;set;}
 public Dictionary<int,SoportesEquipoLista> Soportes{get;set;}=[];
 public int TotalTeclados{get;set;}
 public int TotalMouse{get;set;}
 public List<AfEquipo> Filas{get;set;}=[];public string? Q{get;set;}public EstadoEquipo? Estado{get;set;}public int? CategoriaId{get;set;}public int? UbicacionId{get;set;}public int? ResponsableId{get;set;}
 public int Pagina{get;set;}=1;public int Total{get;set;}public int Paginas=>(int)Math.Ceiling(Total/15m);
}
public class MovimientoEntrada
{
 public int EquipoId{get;set;}[Required]public string Version{get;set;}="";[EnumDataType(typeof(TipoMovimientoAf))]public TipoMovimientoAf Tipo{get;set;}
 public int? UbicacionId{get;set;}public EstadoEquipo? Disponibilidad{get;set;}
 [Required,StringLength(1000)]public string Motivo{get;set;}="";
}
public class OrdenCierre
{
 public int Id{get;set;}[Required]public string Version{get;set;}="";[Required,StringLength(2000)]public string Diagnostico{get;set;}="";
 [Required,StringLength(3000)]public string Trabajo{get;set;}="";[StringLength(2000)]public string? Repuestos{get;set;}[Required,StringLength(2000)]public string Pruebas{get;set;}="";
 [Range(typeof(decimal),"0","999999999999",ParseLimitsInInvariantCulture=true)]public decimal Costo{get;set;}public bool Operativo{get;set;}=true;
 public GrupoComprobacionesEntrada? Comprobaciones{get;set;}
}
public class DetalleInventarioAf { public AfInventario Inventario{get;set;}=null!;public List<AfConteo> Filas{get;set;}=[];public int Total{get;set;}public int Pendientes{get;set;}public int Diferencias{get;set;}public string? Q{get;set;}public int Pagina{get;set;}=1; }
public class LicenciaDetalleAf
{
 public AfLicencia Licencia{get;set;}=null!;public List<AfInstalacion> Instalaciones{get;set;}=[];public int Ocupados=>Instalaciones.Count(i=>!i.Retirada);
 public int? Disponibles=>Licencia.Cupos==0?null:Math.Max(0,Licencia.Cupos-Ocupados);
 public bool Asignable=>Licencia.Activa&&Licencia.Inicio<=Sigav.Services.ActivoFijo.ActivoFijoService.Hoy&&!(Licencia.Vence<Sigav.Services.ActivoFijo.ActivoFijoService.Hoy)&&Disponibles!=0;
 public string? Q{get;set;}public int Pagina{get;set;}=1;public int TotalEquipos{get;set;}public List<AfEquipo> Equipos{get;set;}=[];
}
public record ValorEquipoAf(decimal Depreciacion,decimal ValorLibro,int Meses);
public class HojaVidaAf:Sigav.Areas.TalentoHumano.Models.ReporteInstitucional {public EquipoDetalle Detalle{get;set;}=null!;}
public class EtiquetasAf:Sigav.Areas.TalentoHumano.Models.ReporteInstitucional {public List<AfEquipo> Equipos{get;set;}=[];}

public class OrdenAvance
{
 public GrupoComprobacionesEntrada? Comprobaciones{get;set;}
 [Range(typeof(decimal),"0","999999999999",ParseLimitsInInvariantCulture=true)]public decimal? Costo{get;set;}
 public int Id{get;set;}public string? Version{get;set;}
 [StringLength(2000)]public string? Diagnostico{get;set;}
 [StringLength(3000)]public string? Trabajo{get;set;}
 [StringLength(3000)]public string? Repuestos{get;set;}
 [StringLength(2000)]public string? Pruebas{get;set;}
}
public class GrupoComprobacionesEntrada
{
 public int OrdenId{get;set;}public string? VersionOrden{get;set;}
 public List<ActividadComprobacionEntrada> Filas{get;set;}=[];
}
public class ActividadComprobacionEntrada
{
 public int Id{get;set;}public string? Version{get;set;}
 public ResultadoComprobacionAf? Resultado{get;set;}public string? Observacion{get;set;}
}
