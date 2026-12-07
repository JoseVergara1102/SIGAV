using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json;
namespace Sigav.Areas.ActivoFijo.Models;

public enum ProcesoGi { Planeacion, Respaldos, Formacion, HardwareSoftware, Plataformas, Innovacion, Seguridad, Mejora }
public enum EstadoGi { Programado, EnCurso, Finalizado, Anulado }
public class AfGestionInformacion:IRegistroAf
{
 public int Id{get;set;}public ProcesoGi Proceso{get;set;}public EstadoGi Estado{get;set;}
 [Required,StringLength(200)]public string Titulo{get;set;}="";
 [Required,StringLength(150)]public string Responsable{get;set;}="";
 [Required,StringLength(150)]public string Unidad{get;set;}="";
 [Required,StringLength(150)]public string Solicitante{get;set;}="";
 [Required,StringLength(3000)]public string Descripcion{get;set;}="";
 public DateOnly Fecha{get;set;}public DateOnly Limite{get;set;}public DateOnly? ProximaFecha{get;set;}
 public int? EquipoId{get;set;}public AfEquipo? Equipo{get;set;}
 [Required]public string DatosJson{get;set;}="{}";
 [StringLength(4000)]public string? Resultado{get;set;}
 public DateTimeOffset Registrado{get;set;}public DateTimeOffset Actualizado{get;set;}public DateTimeOffset? Cierre{get;set;}public DateOnly? Ejecutada{get;set;}
 public int UsuarioId{get;set;}public Sigav.Models.Usuario Usuario{get;set;}=null!;
 public int? CerradoPorId{get;set;}public Sigav.Models.Usuario? CerradoPor{get;set;}
 [Timestamp]public byte[] Version{get;set;}=[];
 public List<AfSeguimientoGi> Seguimientos{get;set;}=[];public List<AfEvidenciaGi> Evidencias{get;set;}=[];
 [NotMapped]public Dictionary<string,string> Datos=>JsonSerializer.Deserialize<Dictionary<string,string>>(DatosJson)??[];
 string IRegistroAf.ReferenciaAuditoria=>$"gestion-informacion:{Id}:{Proceso}";
}
public class AfSeguimientoGi:IRegistroAf
{
 public int Id{get;set;}public int GestionId{get;set;}public AfGestionInformacion Gestion{get;set;}=null!;
 [Required,StringLength(60)]public string Accion{get;set;}="";
 [Required,StringLength(4000)]public string Nota{get;set;}="";
 public string DatosJson{get;set;}="{}";
 public DateTimeOffset Fecha{get;set;}public int UsuarioId{get;set;}public Sigav.Models.Usuario Usuario{get;set;}=null!;
 string IRegistroAf.ReferenciaAuditoria=>$"seguimiento-gi:{GestionId}:{Id}";
}
public class AfEvidenciaGi:IRegistroAf
{
 public int Id{get;set;}public int GestionId{get;set;}public AfGestionInformacion Gestion{get;set;}=null!;
 [Required,StringLength(180)]public string Nombre{get;set;}="";
 [Required,StringLength(80)]public string Clave{get;set;}="";
 [Required,StringLength(100)]public string TipoContenido{get;set;}="";
 [Required,StringLength(64)]public string Sha256{get;set;}="";
 public long Longitud{get;set;}public DateTimeOffset Fecha{get;set;}public int UsuarioId{get;set;}public Sigav.Models.Usuario Usuario{get;set;}=null!;
 string IRegistroAf.ReferenciaAuditoria=>$"evidencia-gi:{GestionId}:{Id}";
}
public class GestionGiEntrada
{
 public int Id{get;set;}public string? Version{get;set;}
 [EnumDataType(typeof(ProcesoGi))]public ProcesoGi Proceso{get;set;}
 [Required,StringLength(200)]public string Titulo{get;set;}="";
 [Required,StringLength(150)]public string Responsable{get;set;}="";
 [Required,StringLength(150)]public string Unidad{get;set;}="";
 [Required,StringLength(150)]public string Solicitante{get;set;}="";
 [Required,StringLength(3000)]public string Descripcion{get;set;}="";
 public DateOnly Fecha{get;set;}public DateOnly Limite{get;set;}public DateOnly? ProximaFecha{get;set;}
 public int? EquipoId{get;set;}public Dictionary<string,string> Datos{get;set;}=[];
}
public class PanelGi
{
 public DateOnly Mes{get;set;}public Dictionary<ProcesoGi,int> Pendientes{get;set;}=[];
 public int Vencidos{get;set;}public int Programados{get;set;}public int EnCurso{get;set;}public int FinalizadosMes{get;set;}
 public List<AfGestionInformacion> Prioridades{get;set;}=[];
}
public class ListaGi
{
 public ProcesoGi? Proceso{get;set;}public EstadoGi? Estado{get;set;}public int Anio{get;set;}public int? Mes{get;set;}
 public int Pagina{get;set;}public int Total{get;set;}public string? Q{get;set;}public bool Vencidos{get;set;}
 public List<AfGestionInformacion> Filas{get;set;}=[];
}
public class AgendaGi
{
 public DateOnly Mes{get;set;}public DateOnly Inicio{get;set;}public DateOnly Fin{get;set;}
 public ProcesoGi? Proceso{get;set;}public int Total{get;set;}public List<AfGestionInformacion> Filas{get;set;}=[];
}
