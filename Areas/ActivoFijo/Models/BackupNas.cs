using System.ComponentModel.DataAnnotations;
namespace Sigav.Areas.ActivoFijo.Models;

public class AfBackupNas : IRegistroAf
{
 public int Id { get; set; }
 [Required(ErrorMessage="Selecciona el origen de la copia."),Range(1,int.MaxValue)] public int? OrigenId { get; set; }
 public AfOrigenBackup? OrigenConfigurado { get; set; }
 [StringLength(200)] public string Origen { get; set; } = "";
 [StringLength(150)] public string Nas { get; set; } = "";
 [StringLength(500)] public string Ruta { get; set; } = "";
 public bool ControlDiario { get; set; } = true;
 [Required(ErrorMessage="Indica si se realizó la copia.")] public bool? Realizada { get; set; }
 [Required(ErrorMessage="Indica si existe una copia de seguridad.")] public bool? ExisteCopia { get; set; }
 public bool EstadoVerificado { get; set; }
 public bool PruebaRealizada { get; set; }
 public bool EnNas { get; set; }
 public DateOnly? FechaSubidaNas { get; set; }
 public bool EnNube { get; set; }
 public bool EliminadaNas { get; set; }
 public bool EliminadaEquipo { get; set; }
 public bool EliminadaServidorLocal { get; set; }
 public DateOnly? FechaPrueba { get; set; }
 [StringLength(1000)] public string? ResultadoVerificacion { get; set; }
 [StringLength(1000)] public string? ResultadoPrueba { get; set; }
 [StringLength(500)] public string? RutaNube { get; set; }
 [StringLength(500)] public string? RutaEquipo { get; set; }
 [StringLength(500)] public string? RutaServidorLocal { get; set; }
 public DateOnly FechaCopia { get; set; }
 [Required, StringLength(30)] public string Tipo { get; set; } = "Completa";
 public decimal TamanoGb { get; set; }
 public DateOnly? ConservarHasta { get; set; }
 public DateOnly? Verificada { get; set; }
 [StringLength(2000)] public string? Observaciones { get; set; }
 public bool Disponible { get; set; } = true;
 public int UsuarioId { get; set; }
 public Sigav.Models.Usuario Usuario { get; set; } = null!;
 public DateTimeOffset Registrado { get; set; }
 [Timestamp] public byte[] Version { get; set; } = [];
 string IRegistroAf.ReferenciaAuditoria => $"backup-nas:{Id}:{Origen}";
}

public class AfOrigenBackup : IRegistroAf
{
 public int Id { get; set; }
 [Required,StringLength(200)] public string Nombre { get; set; } = "";
 [StringLength(1000)] public string? Descripcion { get; set; }
 [StringLength(150)] public string? Nas { get; set; }
 [StringLength(500)] public string? RutaNas { get; set; }
 [StringLength(500)] public string? RutaNube { get; set; }
 [StringLength(500)] public string? RutaEquipo { get; set; }
 [StringLength(500)] public string? RutaServidorLocal { get; set; }
 /// <summary>Días en que corre la copia: lunes=1, martes=2, miércoles=4 … domingo=64.</summary>
 public int DiasSemana { get; set; } = 127;
 public TimeOnly? HoraProgramada { get; set; }
 public bool Activo { get; set; } = true;
 [Timestamp] public byte[] Version { get; set; } = [];
 string IRegistroAf.ReferenciaAuditoria => $"origen-backup:{Id}:{Nombre}";
}

/// <summary>Una línea del control del día: lo que pasó con una copia programada.</summary>
public class ControlCopiaDia
{
 public const string EnNas="nas",PorSubir="por-subir",Fallida="fallida";
 public int OrigenId { get; set; }
 public string? Resultado { get; set; }
 [Range(0,9999999,ErrorMessage="El tamaño de la copia no es válido.")] public decimal? TamanoGb { get; set; }
 public DateOnly? FechaSubidaNas { get; set; }
 [StringLength(150)] public string? Nas { get; set; }
 [StringLength(500)] public string? Ruta { get; set; }
 public bool Revisada { get; set; }
 [StringLength(2000)] public string? Observaciones { get; set; }
}
