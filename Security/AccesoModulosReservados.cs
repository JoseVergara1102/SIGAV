using System.Security.Claims;
using Sigav.Models.Navegacion;

namespace Sigav.Security;

public static class AccesoModulosReservados
{
    public const string Mensaje = "Por el momento, Nómina y los módulos futuros están reservados al usuario admin con rol Administrador.";

    public static bool EsAdminInicial(string? usuario, string? rol) => usuario == "admin" && rol == "Administrador";
    public static bool EsAdminInicial(ClaimsPrincipal? usuario) => usuario?.Identity?.IsAuthenticated == true &&
        EsAdminInicial(usuario.Identity.Name, usuario.FindFirstValue(ClaimTypes.Role));

    public static bool Reservado(string? codigo) => !string.IsNullOrEmpty(codigo) && new[] { "nom", "con", "inv" }
        .Any(raiz => codigo == raiz || codigo.StartsWith(raiz + ".", StringComparison.Ordinal));

    public static bool Reservado(Modulo modulo, IEnumerable<Modulo> catalogo)
    {
        var vistos = new HashSet<int>();
        while (vistos.Add(modulo.Id))
        {
            if (Reservado(modulo.Codigo)) return true;
            var padre = catalogo.FirstOrDefault(m => m.Id == modulo.PadreId);
            if (padre == null) break;
            modulo = padre;
        }
        return false;
    }
}
