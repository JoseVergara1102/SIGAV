using Microsoft.EntityFrameworkCore;
using Sigav.Data;
namespace Sigav.Security;

/// <summary>El rol Director de Proyecto lo tiene una sola persona. La regla la garantiza el índice UX_Usuarios_DirectorProyecto; aquí se avisa antes de guardar.</summary>
public static class RolUnico
{
 public const string Director="Director de Proyecto";
 public static async Task<string?> Ocupado(SigavSeguridadContext db,int rolId,int excluir=0)
 {
  if(!await db.Roles.AnyAsync(r=>r.idRol==rolId&&r.nombre==Director))return null;
  var actual=await db.Usuarios.AsNoTracking().Where(u=>u.idRol==rolId&&u.idCliente!=excluir).Select(u=>u.nombre??u.usuario).FirstOrDefaultAsync();
  return actual==null?null:$"El rol {Director} solo lo puede tener una persona y hoy lo tiene {actual}. Cámbiale primero el rol a esa cuenta.";
 }
}
