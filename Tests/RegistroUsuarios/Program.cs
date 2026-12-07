using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Sigav.Data;
using Sigav.Models;
var root = Path.GetFullPath(args.Length > 0 ? args[0] : ".");
var config = new ConfigurationBuilder().SetBasePath(root).AddJsonFile("appsettings.json").AddJsonFile("appsettings.Development.json", true).AddEnvironmentVariables().Build();
await using var db = new SigavSeguridadContext(new DbContextOptionsBuilder<SigavSeguridadContext>().UseSqlServer(config.GetConnectionString("SigavSeguridadContext")).Options);
void Check(bool ok, string message) { if (!ok) throw new Exception(message); Console.WriteLine("OK: " + message); }
var admin = await db.Usuarios.AsNoTracking().Include(u => u.Rol).Include(u => u.TipoIdentificacion).SingleAsync(u => u.usuario == "admin");
Check(admin.idCliente > 0 && admin.estado && admin.Rol.nombre == "Administrador" && admin.Rol.estado, "Cuenta admin activa con rol Administrador");
Check(admin.numeroIdentificacion == "12345" && admin.TipoIdentificacion.codigo == "CC", "Identificacion inicial CC 12345");
Check(BCrypt.Net.BCrypt.Verify("123", admin.pass) && admin.pass != "123", "Contrasena inicial protegida con BCrypt");
Check(admin.fechaRegistro.Offset == TimeSpan.FromHours(-5), "Fecha de registro conserva zona de Colombia");
Console.WriteLine($"Admin ID={admin.idCliente}; fecha={admin.fechaRegistro:yyyy-MM-dd HH:mm:ss zzz}");
var count = await db.Usuarios.CountAsync();
await InicializadorSeguridad.InicializarAsync(db, root);
Check(await db.Usuarios.CountAsync() == count && (await db.Usuarios.AsNoTracking().SingleAsync(u => u.usuario == "admin")).pass == admin.pass, "Inicializador repetible sin duplicar ni cambiar credenciales");
await using var tx = await db.Database.BeginTransactionAsync();
var tag = Guid.NewGuid().ToString("N")[..10];
try
{
    var user = new Usuario { usuario = "db_" + tag, numeroIdentificacion = tag, idTipoIdentificacion = admin.idTipoIdentificacion, idRol = admin.idRol,
        pass = BCrypt.Net.BCrypt.HashPassword("Prueba123"), estado = false };
    db.Usuarios.Add(user); await db.SaveChangesAsync();
    db.ChangeTracker.Clear();
    var saved = await db.Usuarios.AsNoTracking().SingleAsync(u => u.idCliente == user.idCliente);
    Check(saved.idCliente > admin.idCliente && !saved.estado && saved.fechaRegistro.Year > 2020, "Identity, estado inactivo y fecha automatica de SQL");
    async Task Reject(Usuario u, string message)
    {
        db.Usuarios.Add(u);
        try { await db.SaveChangesAsync(); throw new Exception("Restriccion no aplicada: " + message); }
        catch (DbUpdateException) { Console.WriteLine("OK: " + message); }
        finally { db.ChangeTracker.Clear(); }
    }
    Usuario Nuevo() => new() { usuario = "dup_" + Guid.NewGuid().ToString("N")[..10], numeroIdentificacion = Guid.NewGuid().ToString("N")[..10],
        idTipoIdentificacion = admin.idTipoIdentificacion, idRol = admin.idRol, pass = admin.pass, estado = true };
    var duplicate = Nuevo(); duplicate.usuario = saved.usuario; await Reject(duplicate, "SQL impide usuario duplicado");
    duplicate = Nuevo(); duplicate.numeroIdentificacion = saved.numeroIdentificacion; await Reject(duplicate, "SQL impide documento duplicado para el mismo tipo");
    var invalid = Nuevo(); invalid.idRol = int.MaxValue; await Reject(invalid, "SQL impide rol inexistente");
    invalid = Nuevo(); invalid.idTipoIdentificacion = int.MaxValue; await Reject(invalid, "SQL impide tipo inexistente");
}
finally { await tx.RollbackAsync(); }
Check(!await db.Usuarios.AnyAsync(u => u.usuario == "db_" + tag), "Pruebas de datos revertidas");
Console.WriteLine("RESULTADO: pruebas de base de datos aprobadas.");
