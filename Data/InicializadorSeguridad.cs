using Microsoft.EntityFrameworkCore;
using Sigav.Models;
namespace Sigav.Data;
public static class InicializadorSeguridad
{
    public static async Task InicializarAsync(SigavSeguridadContext db, string root)
    {
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var sql = await File.ReadAllTextAsync(Path.Combine(root, "Database", "CrearSeguridad.sql"));
        await db.Database.ExecuteSqlRawAsync(sql);
        await db.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(Path.Combine(root,"Database","ActualizarCuentasBuscadores.sql")));
        await db.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(Path.Combine(root,"Database","ActualizarFirmasUsuarios.sql")));
        await db.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(Path.Combine(root, "Database", "ActualizarNavegacion.sql")));
        foreach (var nombre in new[] { "Administrador", "Usuario" })
            if (!await db.Roles.AnyAsync(r => r.nombre == nombre)) db.Roles.Add(new Rol { nombre = nombre });
        if (!await db.TiposIdentificacion.AnyAsync(t => t.codigo == "CC"))
            db.TiposIdentificacion.Add(new TipoIdentificacion { codigo = "CC", nombre = "Cédula de ciudadanía" });
        await db.SaveChangesAsync();
        if (!await db.Usuarios.AnyAsync(u => u.usuario == "admin"))
        {
            var rol = await db.Roles.SingleAsync(r => r.nombre == "Administrador");
            var tipo = await db.TiposIdentificacion.SingleAsync(t => t.codigo == "CC");
            db.Usuarios.Add(new Usuario {
                usuario = "admin", nombre = "ADMINISTRADOR", numeroIdentificacion = "12345",
                idTipoIdentificacion = tipo.idTipoIdentificacion, idRol = rol.idRol,
                pass = BCrypt.Net.BCrypt.HashPassword("123"), estado = true,
                fechaRegistro = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(-5))
            });
            await db.SaveChangesAsync();
        }
        await tx.CommitAsync();
        await InicializadorNavegacion.ActualizarAsync(db, root);
        await InicializadorTalentoHumano.ActualizarAsync(db, root);
        await InicializadorActivoFijo.ActualizarAsync(db, root);
        await InicializadorTickets.ActualizarAsync(db, root);
    }
}
