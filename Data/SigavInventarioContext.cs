using Microsoft.EntityFrameworkCore;

namespace Sigav.Data;

// Contexto independiente: las operaciones y consultas de Inventario usan sus procedimientos SQL.
public class SigavInventarioContext(DbContextOptions<SigavInventarioContext> options):DbContext(options)
{
 public override int SaveChanges()=>throw new InvalidOperationException("Inventario se actualiza por sus procedimientos de proceso.");
 public override int SaveChanges(bool acceptAllChangesOnSuccess)=>SaveChanges();
 public override Task<int> SaveChangesAsync(CancellationToken cancellationToken=default)=>Task.FromException<int>(new InvalidOperationException("Inventario se actualiza por sus procedimientos de proceso."));
 public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess,CancellationToken cancellationToken=default)=>SaveChangesAsync(cancellationToken);
}
