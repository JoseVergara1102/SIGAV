using System.Data;

namespace Sigav.Areas.Nomina.Models;

public class IntegracionTalentoVista
{
    public DataSet Datos { get; set; } = new();
    public string? Q { get; set; }
    public int Pagina { get; set; } = 1;
    public int? EmpleadoId { get; set; }
    public string? Error { get; set; }
}
