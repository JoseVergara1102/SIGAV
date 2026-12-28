using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json;
namespace Sigav.Areas.TalentoHumano.Models;
public class ThPerfilColaborador:IRegistroTh
{
 public int Id{get;set;}public int EmpleadoId{get;set;}public ThEmpleado Empleado{get;set;}=null!;
 [StringLength(150)]public string? Profesion{get;set;}[StringLength(150)]public string? Especialidad{get;set;}
 [StringLength(100)]public string? CentroCostos{get;set;}[StringLength(100)]public string? TipoVinculacion{get;set;}
 public int? JefeId{get;set;}public ThEmpleado? Jefe{get;set;}
 [StringLength(150)]public string? ContactoEmergencia{get;set;}[StringLength(30)]public string? TelefonoEmergencia{get;set;}
 [StringLength(50)]public string? ParentescoEmergencia{get;set;}
 [StringLength(100)]public string? Eps{get;set;}[StringLength(100)]public string? Arl{get;set;}
 [StringLength(100)]public string? Afp{get;set;}[StringLength(100)]public string? CajaCompensacion{get;set;}
 public int? FotoId{get;set;}public ThDocumento? Foto{get;set;}
 public DateTimeOffset Actualizado{get;set;}[Timestamp]public byte[] Version{get;set;}=[];
 string IRegistroTh.ReferenciaAuditoria=>$"perfil:{EmpleadoId}";
}
public enum TipoTrayectoriaTh{Formacion,Experiencia,Familiar,MovimientoInterno}
public class ThTrayectoriaColaborador:IRegistroTh
{
 public int Id{get;set;}public int EmpleadoId{get;set;}public ThEmpleado Empleado{get;set;}=null!;public TipoTrayectoriaTh Tipo{get;set;}
 [Required,StringLength(200)]public string Titulo{get;set;}="";[StringLength(200)]public string? Institucion{get;set;}
 public DateOnly Inicio{get;set;}public DateOnly? Fin{get;set;}[StringLength(1500)]public string? Detalle{get;set;}
 public int RegistradoPorId{get;set;}public DateTimeOffset Registrado{get;set;}
 string IRegistroTh.ReferenciaAuditoria=>$"trayectoria:{EmpleadoId}:{Tipo}";
}
public class ThRequisitoPersonal:IRegistroTh
{
 public int Id{get;set;}[Required,StringLength(40)]public string Codigo{get;set;}="";
 [Required,StringLength(150)]public string Nombre{get;set;}="";[StringLength(1000)]public string? Descripcion{get;set;}
 [Required,StringLength(60)]public string Categoria{get;set;}="Documental";
 public int? CargoId{get;set;}public ThCargo? Cargo{get;set;}
 public int? DependenciaId{get;set;}public Sigav.Models.Navegacion.Dependencia? Dependencia{get;set;}
 [StringLength(150)]public string? Profesion{get;set;}[Required,StringLength(500)]public string Fuente{get;set;}="Política institucional";
 public bool RequiereVencimiento{get;set;}[Range(0,365)]public int DiasAlerta{get;set;}=30;
 public bool Activo{get;set;}=true;[Timestamp]public byte[] Version{get;set;}=[];
 string IRegistroTh.ReferenciaAuditoria=>$"requisito:{Codigo}";
}
public class ThVerificacionPersonal:IRegistroTh
{
 public int Id{get;set;}public int EmpleadoId{get;set;}public ThEmpleado Empleado{get;set;}=null!;
 public int RequisitoId{get;set;}public ThRequisitoPersonal Requisito{get;set;}=null!;
 public int? DocumentoId{get;set;}public ThDocumento? Documento{get;set;}
 public DateOnly Verificada{get;set;}public DateOnly? Vencimiento{get;set;}
 [Required,StringLength(500)]public string Referencia{get;set;}="";
 public bool Conforme{get;set;}public int VerificadoPorId{get;set;}public DateTimeOffset Registrado{get;set;}
 string IRegistroTh.ReferenciaAuditoria=>$"verificacion:{EmpleadoId}:{RequisitoId}";
}
public enum EstadoGestionTh{Programado,EnCurso,EnRevision,Aprobado,Finalizado,Anulado}
public class ThGestionIntegral:IRegistroTh
{
 public int Id{get;set;}[Required,StringLength(40)]public string Proceso{get;set;}="";
 public int? EmpleadoId{get;set;}public ThEmpleado? Empleado{get;set;}
 [Required,StringLength(200)]public string Titulo{get;set;}="";[Required,StringLength(3000)]public string Descripcion{get;set;}="";
 [Required,StringLength(150)]public string Responsable{get;set;}="";
 public DateOnly Fecha{get;set;}public DateOnly Limite{get;set;}public EstadoGestionTh Estado{get;set;}
 public string DatosJson{get;set;}="{}";public int RegistradoPorId{get;set;}public int? AprobadoPorId{get;set;}
 public DateTimeOffset Registrado{get;set;}public DateTimeOffset Actualizado{get;set;}[Timestamp]public byte[] Version{get;set;}=[];
 [NotMapped]public Dictionary<string,string> Datos=>JsonSerializer.Deserialize<Dictionary<string,string>>(DatosJson)??[];
 public List<ThSeguimientoIntegral> Seguimientos{get;set;}=[];public List<ThEvidenciaIntegral> Evidencias{get;set;}=[];
 string IRegistroTh.ReferenciaAuditoria=>$"gestion:{Proceso}:{Id}";
}
public class ThSeguimientoIntegral:IRegistroTh
{
 public int Id{get;set;}public int GestionId{get;set;}public ThGestionIntegral Gestion{get;set;}=null!;
 [Required,StringLength(2000)]public string Nota{get;set;}="";
 public EstadoGestionTh Estado{get;set;}public int UsuarioId{get;set;}public DateTimeOffset Fecha{get;set;}
 string IRegistroTh.ReferenciaAuditoria=>$"seguimiento:{GestionId}:{Id}";
}
public class ThEvidenciaIntegral:IRegistroTh
{
 public int Id{get;set;}public int GestionId{get;set;}public ThGestionIntegral Gestion{get;set;}=null!;
 [Required,StringLength(180)]public string NombreOriginal{get;set;}="";[Required,StringLength(80)]public string ClaveArchivo{get;set;}="";
 [Required,StringLength(100)]public string TipoContenido{get;set;}="";[Required,StringLength(64)]public string Sha256{get;set;}="";
 public long Longitud{get;set;}public int UsuarioId{get;set;}public DateTimeOffset Fecha{get;set;}
 string IRegistroTh.ReferenciaAuditoria=>$"evidencia-integral:{GestionId}:{Id}";
}
public class FichaIntegralTh
{
 public bool PuedeConsultarSalario{get;set;}public ThSalario? Salario{get;set;}
 public ThEmpleado Empleado{get;set;}=null!;public ThPerfilColaborador Perfil{get;set;}=new();public bool EsPortal{get;set;}
 /// <summary>Contrato activo en Nómina: manda sobre las afiliaciones escritas a mano en el perfil.</summary>
 public Sigav.Areas.Nomina.Models.NmContrato? Nomina{get;set;}public Sigav.Areas.Nomina.Models.NmEmpleado? Persona{get;set;}
 public List<ThTrayectoriaColaborador> Trayectoria{get;set;}=[];public List<ThContrato> Contratos{get;set;}=[];
 public List<ThDocumento> Documentos{get;set;}=[];public List<ThAsignacionInduccion> Inducciones{get;set;}=[];
 public List<ThVacacion> Vacaciones{get;set;}=[];public List<ThTurno> Turnos{get;set;}=[];public List<CeldaCumplimientoTh> Cumplimiento{get;set;}=[];
 public List<ThVencimiento> Vencimientos{get;set;}=[];
}
public record CeldaCumplimientoTh(ThRequisitoPersonal Requisito,ThVerificacionPersonal? Verificacion,string Estado);
public class MatrizPersonalTh
{
 public List<ThRequisitoPersonal> Requisitos{get;set;}=[];public List<(ThEmpleado Empleado,List<CeldaCumplimientoTh> Celdas)> Filas{get;set;}=[];
 public string? Q{get;set;}public int Pagina{get;set;}public int Total{get;set;}public int Paginas=>Math.Max(1,(Total+14)/15);
}
public class VerificacionPersonalEntrada
{
 [Range(1,int.MaxValue)]public int EmpleadoId{get;set;}[Range(1,int.MaxValue)]public int RequisitoId{get;set;}public int? DocumentoId{get;set;}
 public DateOnly Verificada{get;set;}=Sigav.Services.TalentoHumano.RelojTh.Hoy;public DateOnly? Vencimiento{get;set;}
 [Required,StringLength(500)]public string Referencia{get;set;}="";public bool Conforme{get;set;}=true;
}
public class GestionIntegralEntrada
{
 public int Id{get;set;}[Required,StringLength(40)]public string Proceso{get;set;}="";public int? EmpleadoId{get;set;}
 [Required,StringLength(200)]public string Titulo{get;set;}="";[Required,StringLength(3000)]public string Descripcion{get;set;}="";
 [Required,StringLength(150)]public string Responsable{get;set;}="Talento Humano";
 public DateOnly Fecha{get;set;}=Sigav.Services.TalentoHumano.RelojTh.Hoy;public DateOnly Limite{get;set;}=Sigav.Services.TalentoHumano.RelojTh.Hoy.AddDays(30);
 public Dictionary<string,string> Datos{get;set;}=[];public string? Version{get;set;}
}
