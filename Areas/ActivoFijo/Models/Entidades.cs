using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Models;
namespace Sigav.Areas.ActivoFijo.Models;
public interface IRegistroAf { string ReferenciaAuditoria {get;} }
public enum EstadoEquipo { Disponible, Asignado, EnMantenimiento, FueraServicio, Baja }
public enum CondicionEquipo { Nuevo, Bueno, Regular, Malo }
public enum CriticidadEquipo { Baja, Media, Alta }
public enum PropiedadEquipo { Propio, Arrendado, Comodato }
public enum TipoMovimientoAf { Alta, Actualizacion, Asignacion, Devolucion, Traslado, Disponibilidad, Mantenimiento, Baja, SalidaExterna, RetornoExterno }
public enum TipoMantenimientoAf { Preventivo, Correctivo }
public enum EstadoMantenimientoAf { Programado, EnCurso, Finalizado, Cancelado }
public enum EstadoIncidenciaAf { Abierta, EnAtencion, Resuelta, Cerrada }
public enum TipoIncidenciaAf { Hardware, Software, Red, Impresion, Seguridad, Otro }
public enum TipoLicenciaAf { Perpetua, Suscripcion, Libre }
public enum EstadoConteoAf { Abierto, Cerrado, Anulado }
public enum ResultadoConteoAf { Pendiente, Encontrado, NoEncontrado }
public enum EstadoBajaAf { Pendiente, Aprobada, Rechazada }
public enum CategoriaAdjuntoAf { Fotografia, Factura, Garantia, Mantenimiento, Autorizacion, Acta, Otro }
public class AfCategoria:IRegistroAf
{
 public EspecialidadAf Especialidad{get;set;}
 public int Id{get;set;} [Required,StringLength(100)]public string Nombre{get;set;}="";public bool Activa{get;set;}=true;
 [Timestamp]public byte[] Version{get;set;}=[];string IRegistroAf.ReferenciaAuditoria=>Nombre;
}
public class AfProveedor:IRegistroAf
{
 public EspecialidadAf Especialidad{get;set;}
 public int Id{get;set;} [StringLength(30)]public string? Nit{get;set;} [Required,StringLength(150)]public string Nombre{get;set;}="";
 [StringLength(100)]public string? Contacto{get;set;} [StringLength(40)]public string? Telefono{get;set;} [EmailAddress,StringLength(150)]public string? Email{get;set;}
 [StringLength(200)]public string? Direccion{get;set;}public bool Activo{get;set;}=true;[Timestamp]public byte[] Version{get;set;}=[];string IRegistroAf.ReferenciaAuditoria=>Nombre;
}
public class AfUbicacion:IRegistroAf
{
 public EspecialidadAf Especialidad{get;set;}
 public int Id{get;set;}public int DependenciaId{get;set;}public Sigav.Models.Navegacion.Dependencia Dependencia{get;set;}=null!;
 [Required,StringLength(120)]public string Nombre{get;set;}="";public bool Activa{get;set;}=true;
 [Timestamp]public byte[] Version{get;set;}=[];[NotMapped]public string Descripcion=>Dependencia==null?Nombre:(Dependencia.Sede?.Nombre??"")+" · "+Dependencia.Nombre+" · "+Nombre;string IRegistroAf.ReferenciaAuditoria=>$"ubicacion:{Id}:{Nombre}";
}
public partial class AfEquipo:IRegistroAf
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
 public bool Activo{get;set;}=true;
 public int Id{get;set;}[Required,StringLength(30)]public string Codigo{get;set;}="";
 [StringLength(50)]public string? CodigoAnterior{get;set;}[Required,StringLength(150)]public string Nombre{get;set;}="";
 public int CategoriaId{get;set;}public AfCategoria Categoria{get;set;}=null!;
 [Required,StringLength(80)]public string Marca{get;set;}="";[Required,StringLength(100)]public string Modelo{get;set;}="";[StringLength(100)]public string? Serie{get;set;}
 [StringLength(100)]public string? Hostname{get;set;}[StringLength(150)]public string? Dominio{get;set;}[StringLength(45)]public string? Ip{get;set;}[StringLength(32)]public string? Mac{get;set;}
 [StringLength(150)]public string? SistemaOperativo{get;set;}[StringLength(150)]public string? Procesador{get;set;}public int RamGb{get;set;}public int AlmacenamientoGb{get;set;}
 [StringLength(40)]public string? TipoAlmacenamiento{get;set;}[StringLength(100)]public string? VersionBios{get;set;}public bool Virtual{get;set;}
 public CondicionEquipo Condicion{get;set;}=CondicionEquipo.Bueno;public CriticidadEquipo Criticidad{get;set;}=CriticidadEquipo.Media;public PropiedadEquipo Propiedad{get;set;}
 public EstadoEquipo Estado{get;set;}=EstadoEquipo.Disponible;public int UbicacionId{get;set;}public AfUbicacion Ubicacion{get;set;}=null!;
 public int? ResponsableId{get;set;}public ThEmpleado? Responsable{get;set;}
 [StringLength(80)]public string? ResponsableGenerico{get;set;}
 [System.ComponentModel.DataAnnotations.Schema.NotMapped]public string? ResponsableNombre=>Responsable?.NombreCompleto??ResponsableGenerico;
 [System.ComponentModel.DataAnnotations.Schema.NotMapped]public bool TieneResponsable=>ResponsableId!=null||Responsable!=null||ResponsableGenerico!=null;
 public int? ProveedorId{get;set;}public AfProveedor? Proveedor{get;set;}
 public DateOnly? FechaCompra{get;set;}public DateOnly? PuestaServicio{get;set;}public DateOnly? GarantiaHasta{get;set;}
 public decimal Costo{get;set;}public decimal ValorResidual{get;set;}public int VidaUtilMeses{get;set;}=36;
 [StringLength(100)]public string? Factura{get;set;}[StringLength(100)]public string? ContratoCompra{get;set;}[StringLength(3000)]public string? Observaciones{get;set;}
 public DateTimeOffset FechaRegistro{get;set;}public DateTimeOffset Actualizado{get;set;}[Timestamp]public byte[] Version{get;set;}=[];
 string IRegistroAf.ReferenciaAuditoria=>Codigo;
}
public class AfMovimiento:IRegistroAf
{
 public int? OrdenId{get;set;}
 public int Id{get;set;}public int EquipoId{get;set;}public AfEquipo Equipo{get;set;}=null!;public TipoMovimientoAf Tipo{get;set;}
 [Required,StringLength(1000)]public string Motivo{get;set;}="";public string Antes{get;set;}="";public string Despues{get;set;}="";
 public int UsuarioId{get;set;}public Usuario Usuario{get;set;}=null!;public DateTimeOffset Fecha{get;set;}
 string IRegistroAf.ReferenciaAuditoria=>$"movimiento:{EquipoId}:{Tipo}";
}
public class AfComponente:IRegistroAf
{
 public int Id{get;set;}public int EquipoId{get;set;}public AfEquipo Equipo{get;set;}=null!;
 [Required,StringLength(100)]public string Tipo{get;set;}="";[Required,StringLength(150)]public string Descripcion{get;set;}="";
 [StringLength(100)]public string? Serie{get;set;}[StringLength(500)]public string? Observacion{get;set;}public bool Retirado{get;set;}
 public DateTimeOffset Fecha{get;set;}[Timestamp]public byte[] Version{get;set;}=[];string IRegistroAf.ReferenciaAuditoria=>$"componente:{EquipoId}:{Tipo}";
}
public class AfPlanMantenimiento:IRegistroAf
{
 public int Id{get;set;}public int EquipoId{get;set;}public AfEquipo Equipo{get;set;}=null!;
 [Required,StringLength(200)]public string Nombre{get;set;}="";public int FrecuenciaMeses{get;set;}=6;public DateOnly ProximaFecha{get;set;}
 [StringLength(2000)]public string? Actividades{get;set;}public bool Activo{get;set;}=true;[Timestamp]public byte[] Version{get;set;}=[];string IRegistroAf.ReferenciaAuditoria=>$"plan:{EquipoId}:{Nombre}";
}
public class AfMantenimiento:IRegistroAf
{
 public int? UsuarioTecnicoId{get;set;}public DateTimeOffset? RecepcionTecnico{get;set;}public bool? Realizado{get;set;}public int? ResultadoPorId{get;set;}[StringLength(2000)]public string? MotivoNoRealizado{get;set;}
 public bool Eliminado{get;set;}
 public List<AfComprobacion> Comprobaciones{get;set;}=[];
 public int Id{get;set;}public int EquipoId{get;set;}public AfEquipo Equipo{get;set;}=null!;
 public int? PlanId{get;set;}public AfPlanMantenimiento? Plan{get;set;}public TipoMantenimientoAf Tipo{get;set;}public EstadoMantenimientoAf Estado{get;set;}
 public DateOnly Programada{get;set;}public DateOnly? Inicio{get;set;}public DateOnly? Cierre{get;set;}public EstadoEquipo EstadoPrevio{get;set;}
 [Required,StringLength(2000)]public string Descripcion{get;set;}="";[Required,StringLength(150)]public string Tecnico{get;set;}="";
 public int? ProveedorId{get;set;}public AfProveedor? Proveedor{get;set;}[StringLength(2000)]public string? Diagnostico{get;set;}[StringLength(3000)]public string? Trabajo{get;set;}
 [StringLength(2000)]public string? Repuestos{get;set;}[StringLength(2000)]public string? Pruebas{get;set;}public decimal Costo{get;set;}
 public int RegistradoPorId{get;set;}public Usuario RegistradoPor{get;set;}=null!;[Timestamp]public byte[] Version{get;set;}=[];string IRegistroAf.ReferenciaAuditoria=>$"orden:{Id}:equipo:{EquipoId}";
}
public class AfIncidencia:IRegistroAf
{
 public int Id{get;set;}[Required,StringLength(30)]public string Codigo{get;set;}="";public int EquipoId{get;set;}public AfEquipo Equipo{get;set;}=null!;
 public TipoIncidenciaAf Tipo{get;set;}public CriticidadEquipo Prioridad{get;set;}public EstadoIncidenciaAf Estado{get;set;}
 [Required,StringLength(150)]public string Reportante{get;set;}="";[Required,StringLength(3000)]public string Descripcion{get;set;}="";
 [StringLength(150)]public string? Tecnico{get;set;}[StringLength(3000)]public string? Solucion{get;set;}public DateTimeOffset Fecha{get;set;}public DateTimeOffset? Resuelta{get;set;}
 public int? OrdenId{get;set;}public AfMantenimiento? Orden{get;set;}public int UsuarioId{get;set;}public Usuario Usuario{get;set;}=null!;
 [Timestamp]public byte[] Version{get;set;}=[];string IRegistroAf.ReferenciaAuditoria=>Codigo;
}
public class AfLicencia:IRegistroAf
{
 public int Id{get;set;}[Required,StringLength(150)]public string Producto{get;set;}="";[StringLength(100)]public string? VersionProducto{get;set;}
 [StringLength(100)]public string? Fabricante{get;set;}[Required,StringLength(100)]public string Referencia{get;set;}="";public TipoLicenciaAf Tipo{get;set;}
 public int Cupos{get;set;}public DateOnly Inicio{get;set;}public DateOnly? Vence{get;set;}public int? ProveedorId{get;set;}public AfProveedor? Proveedor{get;set;}
 [StringLength(2000)]public string? Observaciones{get;set;}public bool Activa{get;set;}=true;[Timestamp]public byte[] Version{get;set;}=[];string IRegistroAf.ReferenciaAuditoria=>$"licencia:{Producto}:{Referencia}";
}
public class AfInstalacion:IRegistroAf
{
 public int Id{get;set;}public int EquipoId{get;set;}public AfEquipo Equipo{get;set;}=null!;public int LicenciaId{get;set;}public AfLicencia Licencia{get;set;}=null!;
 public DateOnly Fecha{get;set;}[StringLength(100)]public string? VersionInstalada{get;set;}public bool Retirada{get;set;}public DateOnly? FechaRetiro{get;set;}
 [Timestamp]public byte[] Version{get;set;}=[];string IRegistroAf.ReferenciaAuditoria=>$"software:{EquipoId}:{LicenciaId}";
}
public class AfInventario:IRegistroAf
{
 public EspecialidadAf Especialidad{get;set;}
 public int Id{get;set;}[Required,StringLength(150)]public string Nombre{get;set;}="";public DateOnly Fecha{get;set;}public int? UbicacionId{get;set;}public AfUbicacion? Ubicacion{get;set;}
 public EstadoConteoAf Estado{get;set;}public int UsuarioId{get;set;}public Usuario Usuario{get;set;}=null!;public DateTimeOffset? Cierre{get;set;}
 [StringLength(2000)]public string? Observaciones{get;set;}[Timestamp]public byte[] Version{get;set;}=[];string IRegistroAf.ReferenciaAuditoria=>$"inventario:{Id}:{Nombre}";
}
public class AfConteo:IRegistroAf
{
 public int Id{get;set;}public int InventarioId{get;set;}public AfInventario Inventario{get;set;}=null!;public int EquipoId{get;set;}public AfEquipo Equipo{get;set;}=null!;
 public int UbicacionEsperadaId{get;set;}public AfUbicacion UbicacionEsperada{get;set;}=null!;[StringLength(200)]public string? CustodioEsperado{get;set;}
 public int? UbicacionEncontradaId{get;set;}public AfUbicacion? UbicacionEncontrada{get;set;}public ResultadoConteoAf Resultado{get;set;}public CondicionEquipo? Condicion{get;set;}
 [StringLength(1000)]public string? Observacion{get;set;}public DateTimeOffset? Verificado{get;set;}public int? UsuarioId{get;set;}public Usuario? Usuario{get;set;}
 [Timestamp]public byte[] Version{get;set;}=[];string IRegistroAf.ReferenciaAuditoria=>$"conteo:{InventarioId}:{EquipoId}";
}
public enum ElementoBajaAf { Equipo, Monitor, Teclado, Mouse, Componente }
public class AfBaja:IRegistroAf
{
 public EspecialidadAf Especialidad{get;set;}
 public ElementoBajaAf Elemento{get;set;}
 public int? ComponenteId{get;set;}public AfComponente? Componente{get;set;}
 [StringLength(2000)]public string? DetalleElemento{get;set;}
 [System.ComponentModel.DataAnnotations.Schema.NotMapped]public string ElementoNombre=>Elemento==ElementoBajaAf.Componente?"Otro accesorio / componente":Elemento.ToString();
 public int Id{get;set;}public int? EquipoId{get;set;}public AfEquipo? Equipo{get;set;}[Required,StringLength(1000)]public string Motivo{get;set;}="";
 [Required,StringLength(2000)]public string ConceptoTecnico{get;set;}="";[Required,StringLength(500)]public string Disposicion{get;set;}="";
 [StringLength(1000)]public string? SaneamientoDatos{get;set;}public decimal ValorRecuperacion{get;set;}public EstadoBajaAf Estado{get;set;}
 public int SolicitanteId{get;set;}public Usuario Solicitante{get;set;}=null!;public int? AprobadorId{get;set;}public Usuario? Aprobador{get;set;}
 public DateTimeOffset Fecha{get;set;}public DateTimeOffset? Resolucion{get;set;}[StringLength(1000)]public string? Observacion{get;set;}
 [Timestamp]public byte[] Version{get;set;}=[];string IRegistroAf.ReferenciaAuditoria=>$"baja:{Id}:equipo:{EquipoId}";
}
public class AfAdjunto:IRegistroAf
{
 public int Id{get;set;}public int EquipoId{get;set;}public AfEquipo Equipo{get;set;}=null!;public CategoriaAdjuntoAf Categoria{get;set;}
 [Required,StringLength(180)]public string Nombre{get;set;}="";[Required,StringLength(80)]public string Clave{get;set;}="";[Required,StringLength(100)]public string TipoContenido{get;set;}="";
 [Required,StringLength(64)]public string Sha256{get;set;}="";public long Longitud{get;set;}public bool Anulado{get;set;}public DateTimeOffset Fecha{get;set;}
 public int UsuarioId{get;set;}public Usuario Usuario{get;set;}=null!;[Timestamp]public byte[] Version{get;set;}=[];string IRegistroAf.ReferenciaAuditoria=>$"adjunto:{EquipoId}:{Nombre}";
}
public class AfImportacion:IRegistroAf
{
 public EspecialidadAf Especialidad{get;set;}
 public Guid Id{get;set;}=Guid.NewGuid();public int UsuarioId{get;set;}public Usuario Usuario{get;set;}=null!;
 [Required,StringLength(64)]public string Sha256{get;set;}="";[Required,StringLength(180)]public string Archivo{get;set;}="";
 public string DatosJson{get;set;}="";public DateTimeOffset Fecha{get;set;}public bool Confirmada{get;set;}[Timestamp]public byte[] Version{get;set;}=[];
 string IRegistroAf.ReferenciaAuditoria=>$"importacion:{Id}";
}
