using System.ComponentModel.DataAnnotations;
using Sigav.Models.Navegacion;
namespace Sigav.Areas.Configuracion.Models;
public class ModuloEdicion
{
    public int Id { get; set; }
    [Required, StringLength(80), RegularExpression(@"[a-z0-9._-]+", ErrorMessage = "Usa minúsculas, números, punto, guion o guion bajo.")]
    public string Codigo { get; set; } = "";
    [Required, StringLength(100)] public string Nombre { get; set; } = "";
    [StringLength(250)] public string? Descripcion { get; set; }
    [Required, StringLength(40)] public string Icono { get; set; } = "folder";
    public int? PadreId { get; set; }
    [Range(0,100000)] public int Orden { get; set; }
    public bool Activo { get; set; } = true;
    public bool Visible { get; set; } = true;
    public bool Implementado { get; set; }
    [StringLength(80), RegularExpression(@"[A-Za-z][A-Za-z0-9_]*")] public string? Area { get; set; }
    [StringLength(80), RegularExpression(@"[A-Za-z][A-Za-z0-9_]*")] public string? Controlador { get; set; }
    [StringLength(80), RegularExpression(@"[A-Za-z][A-Za-z0-9_]*")] public string? Accion { get; set; }
    public string Version { get; set; } = "";
}
public class ModulosLista
{
    public List<Modulo> Modulos { get; set; } = [];
    public bool Submodulos { get; set; }
}
public class PermisoEdicion
{
    public int RolId { get; set; }
    public int ModuloId { get; set; }
    public bool Consultar { get; set; }
    public bool Crear { get; set; }
    public bool Editar { get; set; }
    public bool Eliminar { get; set; }
    public bool Aprobar { get; set; }
    public bool Anular { get; set; }
    public bool Exportar { get; set; }
    public bool Imprimir { get; set; }
    public string Version { get; set; } = "";
}
public class PermisosLista
{
    public int RolId { get; set; }
    public List<Sigav.Models.Rol> Roles { get; set; } = [];
    public List<Modulo> Modulos { get; set; } = [];
    public Dictionary<int, PermisoRol> Permisos { get; set; } = [];
}
public class AccesoModuloEdicion
{
    public int ModuloId { get; set; }
    public bool Habilitado { get; set; }
    public string Version { get; set; } = "";
}
public class AccesosRolEdicion
{
    public int RolId { get; set; }
    public List<AccesoModuloEdicion> Modulos { get; set; } = [];
}
