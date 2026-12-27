using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Sigav.Data;
namespace Sigav.Security;

// Los accesos del rol Administrador solo los modifica otra cuenta con ese mismo rol.
public static class RolProtegido
{
    public const string Mensaje="Solo un Administrador puede cambiar los accesos del rol Administrador.";
    public static async Task<bool> Bloqueado(SigavSeguridadContext db,ClaimsPrincipal usuario,int rolId)=>
        !usuario.IsInRole("Administrador")&&await db.Roles.AnyAsync(r=>r.idRol==rolId&&r.nombre=="Administrador");
}
