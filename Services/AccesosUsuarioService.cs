using Microsoft.EntityFrameworkCore;
using Sigav.Areas.Tickets.Models;
using Sigav.Data;
using Sigav.Models.Navegacion;
using Sigav.Services.TalentoHumano;
namespace Sigav.Services;

public record ResultadoAccesosUsuario(int Roles, int PermisosAgregados, int PermisosAmpliados, int AreasAgregadas, int AreasAmpliadas);

// Copia aditiva y explícita: los permisos especializados y los perfiles de atención se conservan.
public class AccesosUsuarioService(SigavSeguridadContext db)
{
 public async Task<ResultadoAccesosUsuario> Aplicar(int? rolId = null, CancellationToken ct = default)
 {
  await using var propia = db.Database.CurrentTransaction == null ? await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct) : null;
  var fuenteId = await db.Roles.Where(r => r.nombre == "Usuario").Select(r => (int?)r.idRol).SingleOrDefaultAsync(ct)
   ?? throw new ReglaThException("No existe el rol Usuario para asignar los accesos básicos.");
  var fuente = await db.Permisos.AsNoTracking().Where(p => p.RolId == fuenteId && p.Consultar).ToDictionaryAsync(p => p.ModuloId, ct);
  if (fuente.Count == 0) throw new ReglaThException("El rol Usuario no tiene accesos configurados.");
  var modulos = await db.Modulos.AsNoTracking().ToDictionaryAsync(m => m.Id, ct);
  foreach (var id in fuente.Keys.ToList())
  {
   var actual = modulos[id]; var vistos = new HashSet<int> { id };
   while (actual.PadreId is int padre && vistos.Add(padre))
   {
    fuente.TryAdd(padre, new PermisoRol { ModuloId = padre, Consultar = true });
    actual = modulos[padre];
   }
  }
  var roles = await db.Roles.Where(r => r.idRol != fuenteId && (rolId == null || r.idRol == rolId)).Select(r => r.idRol).ToListAsync(ct);
  var existentes = await db.Permisos.Where(p => roles.Contains(p.RolId)).ToListAsync(ct);
  var areasFuente = await db.TkRolesAreas.AsNoTracking().Where(a => a.RolId == fuenteId && a.Perfil != PerfilesTicket.Ninguno).ToListAsync(ct);
  var areas = await db.TkRolesAreas.Where(a => roles.Contains(a.RolId)).ToListAsync(ct);
  var politicas = await db.TkPoliticasRol.Where(p => roles.Contains(p.RolId)).ToListAsync(ct);
  int agregados = 0, ampliados = 0, areasAgregadas = 0, areasAmpliadas = 0;
  foreach (var rol in roles)
  {
   foreach (var f in fuente.Values)
   {
    var p = existentes.SingleOrDefault(p => p.RolId == rol && p.ModuloId == f.ModuloId);
    var nuevo = p == null;
    if (nuevo) { p = new PermisoRol { RolId = rol, ModuloId = f.ModuloId }; db.Permisos.Add(p); }
    var antes = Mascara(p!);
    p!.Consultar |= f.Consultar; p.Crear |= f.Crear; p.Editar |= f.Editar; p.Eliminar |= f.Eliminar;
    p.Aprobar |= f.Aprobar; p.Anular |= f.Anular; p.Exportar |= f.Exportar; p.Imprimir |= f.Imprimir;
    if (nuevo) agregados++; else if (antes != Mascara(p)) ampliados++;
   }
   var cambioAreas = false;
   foreach (var f in areasFuente)
   {
    var a = areas.SingleOrDefault(a => a.RolId == rol && a.AreaId == f.AreaId);
    var nuevo = a == null;
    if (nuevo) { a = new TkRolArea { RolId = rol, AreaId = f.AreaId }; db.TkRolesAreas.Add(a); }
    var antes = EstadoArea(a!);
    if (Array.IndexOf(PerfilesTicket.Todos, a!.Perfil) < Array.IndexOf(PerfilesTicket.Todos, f.Perfil)) a.Perfil = f.Perfil;
    a.PuedeCrear |= f.PuedeCrear; a.PuedeAsignar |= f.PuedeAsignar; a.PuedeTransferir |= f.PuedeTransferir;
    a.VerInternos |= f.VerInternos; a.VerIndicadores |= f.VerIndicadores; a.Exportar |= f.Exportar; a.Cancelar |= f.Cancelar;
    if (nuevo) { areasAgregadas++; cambioAreas = true; } else if (antes != EstadoArea(a)) { areasAmpliadas++; cambioAreas = true; }
   }
   if (cambioAreas)
   {
    var politica = politicas.SingleOrDefault(p => p.RolId == rol);
    if (politica == null) db.TkPoliticasRol.Add(new() { RolId = rol, Configurado = true });
    // La versión del agregado permite detectar un guardado concurrente de la matriz de tickets.
    else db.Entry(politica).Property(p => p.Configurado).IsModified = true;
   }
  }
  await db.SaveChangesAsync(ct);
  if (propia != null) await propia.CommitAsync(ct);
  return new(roles.Count, agregados, ampliados, areasAgregadas, areasAmpliadas);
 }
 public static int Mascara(PermisoRol p) => (p.Consultar ? 1 : 0) | (p.Crear ? 2 : 0) | (p.Editar ? 4 : 0) | (p.Eliminar ? 8 : 0) | (p.Aprobar ? 16 : 0) | (p.Anular ? 32 : 0) | (p.Exportar ? 64 : 0) | (p.Imprimir ? 128 : 0);
 private static string EstadoArea(TkRolArea a) => $"{a.Perfil}:{a.PuedeCrear}:{a.PuedeAsignar}:{a.PuedeTransferir}:{a.VerInternos}:{a.VerIndicadores}:{a.Exportar}:{a.Cancelar}";
}
