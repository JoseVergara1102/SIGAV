namespace Sigav.Security;

public static class FlujoInicio
{
 public static bool EsUsuario(string? rol)=>string.Equals(rol?.Trim(),"USUARIO",StringComparison.OrdinalIgnoreCase);
}
