using System.ComponentModel.DataAnnotations;
namespace Sigav.Models.Navegacion;
public enum AccionPermiso { Consultar, Crear, Editar, Eliminar, Aprobar, Anular, Exportar, Imprimir }
public class Modulo
{
    public int Id { get; set; }
    [Required, StringLength(80)] public string Codigo { get; set; } = "";
    [Required, StringLength(100)] public string Nombre { get; set; } = "";
    [StringLength(250)] public string? Descripcion { get; set; }
    [Required, StringLength(40)] public string Icono { get; set; } = "folder";
    public int? PadreId { get; set; }
    public Modulo? Padre { get; set; }
    public int Orden { get; set; }
    public bool Activo { get; set; } = true;
    public bool Visible { get; set; } = true;
    public bool Implementado { get; set; }
    [StringLength(80)] public string? Area { get; set; }
    [StringLength(80)] public string? Controlador { get; set; }
    [StringLength(80)] public string? Accion { get; set; }
    [Timestamp] public byte[] Version { get; set; } = [];
}
public class PermisoRol
{
    public int Id { get; set; }
    public int RolId { get; set; }
    public Sigav.Models.Rol Rol { get; set; } = null!;
    public int ModuloId { get; set; }
    public Modulo Modulo { get; set; } = null!;
    public bool Consultar { get; set; }
    public bool Crear { get; set; }
    public bool Editar { get; set; }
    public bool Eliminar { get; set; }
    public bool Aprobar { get; set; }
    public bool Anular { get; set; }
    public bool Exportar { get; set; }
    public bool Imprimir { get; set; }
    [Timestamp] public byte[] Version { get; set; } = [];
    public bool Permite(AccionPermiso accion) => accion switch {
        AccionPermiso.Consultar => Consultar, AccionPermiso.Crear => Crear, AccionPermiso.Editar => Editar,
        AccionPermiso.Eliminar => Eliminar, AccionPermiso.Aprobar => Aprobar, AccionPermiso.Anular => Anular,
        AccionPermiso.Exportar => Exportar, AccionPermiso.Imprimir => Imprimir, _ => false };
}
public class RegistroAuditoria
{
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public string Titulo => Entidad switch { "ThEmpleado"=>"Colaboradores", "ThContrato"=>"Contratos", "ThDocumento"=>"Documentos", "ThVencimiento"=>"Vigencias", "ThAusencia"=>"Ausentismo", "ThTurno"=>"Turnos", "ThEvaluacion"=>"Evaluaciones", "ThAsignacionEvaluacion"=>"Participantes de evaluación", "ThRutaInduccion"=>"Inducción", "ThAsignacionInduccion"=>"Asignaciones de inducción", "ThCargo"=>"Cargos", "ThVacacion"=>"Vacaciones", "ThPrestamo"=>"Préstamos y libranzas", "ThAbonoPrestamo"=>"Abonos de préstamos", "ThCertificado"=>"Certificados y cartas", "ThCandidato"=>"Candidatos", "ThVacante"=>"Vacantes", "ThMovimientoCandidato"=>"Seguimiento de selección", "ThSolicitudDocumento"=>"Solicitudes de documentos", "ThMotivoAusencia"=>"Motivos de ausencia", "ThPasoInduccion"=>"Contenido de inducción", "ThPregunta"=>"Preguntas de evaluación", "ThEleccion"=>"Elecciones", "ThPostulacion"=>"Postulaciones", "ThParametros"=>"Configuración de alertas", "Votacion"=>"Participación interna", "Modulo"=>"Navegación", "PermisoRol"=>"Permisos de acceso", "TkRolArea"=>"Accesos de tickets por área", "TkPoliticaRol"=>"Política de tickets por rol", "Rol"=>"Roles", "TipoIdentificacion"=>"Tipos de identificación", "Institucion"=>"Información institucional", "Usuario"=>"Usuarios", "Cuenta"=>"Seguridad de la cuenta", _=>Entidad };
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public string Evento => Operacion switch { "Added"=>"Registro creado", "Modified"=>"Registro actualizado", "Deleted"=>"Registro eliminado", "Instalacion"=>"Configuración inicial", "CambioClave"=>"Cambio de contraseña", "Participacion"=>"Participación registrada", _=>Operacion };
    public long Id { get; set; }
    public DateTimeOffset Fecha { get; set; }
    [StringLength(50)] public string Usuario { get; set; } = "Sistema";
    [StringLength(80)] public string Entidad { get; set; } = "";
    [StringLength(30)] public string Operacion { get; set; } = "";
    [StringLength(100)] public string Registro { get; set; } = "";
    public string? Antes { get; set; }
    public string? Despues { get; set; }
    [StringLength(64)] public string? Ip { get; set; }
}
public class Institucion
{
    [StringLength(30)] public string? CodigoPrestador { get; set; }
    [StringLength(30)] public string? Nit { get; set; }
    [StringLength(200)] public string? Direccion { get; set; }
    [StringLength(40)] public string? Telefono { get; set; }
    [StringLength(200),Url] public string? Web { get; set; }
    [StringLength(150),EmailAddress] public string? Email { get; set; }
    public int Id { get; set; }
    [Required, StringLength(120)] public string Nombre { get; set; } = "Institución de salud";
    [Required, StringLength(30)] public string Sigla { get; set; } = "SigavCCV";
    [StringLength(160)] public string? Lema { get; set; } = "Gestión administrativa institucional";
    [StringLength(200)] public string? Logo { get; set; }
    [Required, RegularExpression("^#[0-9a-fA-F]{6}$")] public string ColorPrimario { get; set; } = "#176b87";
    [Required, RegularExpression("^#[0-9a-fA-F]{6}$")] public string ColorSidebar { get; set; } = "#102c46";
    [Timestamp] public byte[] Version { get; set; } = [];
}
public class Sede
{
    [Timestamp] public byte[] Version {get;set;}=[];
    public int Id { get; set; }
    [Required, StringLength(20)] public string Codigo { get; set; } = "";
    [Required, StringLength(120)] public string Nombre { get; set; } = "";
    public bool Activa { get; set; } = true;
}
public class Dependencia
{
    [Timestamp] public byte[] Version {get;set;}=[];
    public int Id { get; set; }
    public int SedeId { get; set; }
    public Sede Sede { get; set; } = null!;
    [Required, StringLength(20)] public string Codigo { get; set; } = "";
    [Required, StringLength(120)] public string Nombre { get; set; } = "";
    public bool Activa { get; set; } = true;
}
public class UsuarioSede
{
    public int UsuarioId { get; set; }
    public Sigav.Models.Usuario Usuario { get; set; } = null!;
    public int SedeId { get; set; }
    public Sede Sede { get; set; } = null!;
}
public class Favorito
{
    public int UsuarioId { get; set; }
    public Sigav.Models.Usuario Usuario { get; set; } = null!;
    public int ModuloId { get; set; }
    public Modulo Modulo { get; set; } = null!;
}
public class AvisoInstitucional
{
    [Timestamp] public byte[] Version {get;set;}=[];
    public int Id { get; set; }
    [Required, StringLength(120)] public string Titulo { get; set; } = "";
    [Required, StringLength(600)] public string Contenido { get; set; } = "";
    public DateTimeOffset Fecha { get; set; }
    public bool Activo { get; set; } = true;
}

