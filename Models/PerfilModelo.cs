using Sigav.Areas.ActivoFijo.Models;
using Sigav.Areas.TalentoHumano.Models;
using Sigav.Models.Navegacion;
namespace Sigav.Models;

// Información propia de la cuenta que inició sesión.
public class PerfilModelo
{
    public Usuario Cuenta { get; set; } = null!;
    public ThEmpleado? Colaborador { get; set; }
    public ThContrato? Contrato { get; set; }
    public List<string> Sedes { get; set; } = [];
    public IReadOnlyList<ModuloIngreso> Modulos { get; set; } = [];
    public List<AfEquipo> Equipos { get; set; } = [];
    public List<RegistroAuditoria> Actividad { get; set; } = [];
    public int TicketsAbiertos { get; set; }
    public int TicketsTotal { get; set; }
    public int? TicketsAsignados { get; set; }
    public int? OrdenesPendientes { get; set; }
    public int Notificaciones { get; set; }
    public bool PortalDisponible { get; set; }
    public string? Error { get; set; }
}
