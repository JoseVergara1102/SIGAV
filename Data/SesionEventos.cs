using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
namespace Sigav.Data;
public class SesionEventos(SigavSeguridadContext db, ILogger<SesionEventos> logger) : CookieAuthenticationEvents
{
    public override async Task SigningIn(CookieSigningInContext context)
    {
        try{var minutos=await db.ParametrosSistema.AsNoTracking().Select(x=>x.SesionMinutos).SingleAsync();context.Properties.IssuedUtc=DateTimeOffset.UtcNow;context.Properties.ExpiresUtc=context.Properties.IssuedUtc.Value.AddMinutes(minutos);}
        catch(Exception ex)when(ErroresDatos.EsError(ex)){logger.LogWarning(ex,"Se conserva el tiempo de sesión predeterminado.");}
    }
    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        try
        {
            var id = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            var actual = int.TryParse(id, out var cliente)
                ? await db.Usuarios.AsNoTracking().Include(u => u.Rol).SingleOrDefaultAsync(u => u.idCliente == cliente) : null;
            if (actual != null && actual.estado && actual.Rol.estado
                && actual.usuario == context.Principal?.Identity?.Name
                && actual.Rol.nombre == context.Principal?.FindFirstValue(ClaimTypes.Role)
                && context.Principal?.FindFirstValue("credencial") == Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(actual.pass))))
            { context.HttpContext.Items["Sigav.RolId"]=actual.idRol;context.HttpContext.Items["Sigav.DebeCambiarClave"]=actual.DebeCambiarClave; return; }
        }
        catch (Exception ex) when (ErroresDatos.EsError(ex)) { logger.LogError(ex, "No fue posible validar la sesión."); }
        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    }
}
