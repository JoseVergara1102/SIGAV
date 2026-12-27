using Microsoft.EntityFrameworkCore;

namespace Sigav.Data;

// Contexto independiente: el libro y las consultas de Contabilidad usan sus procedimientos SQL.
public class SigavContabilidadContext(DbContextOptions<SigavContabilidadContext> options):DbContext(options)
{
 public override int SaveChanges()=>throw new InvalidOperationException("Contabilidad se actualiza por sus procedimientos de proceso.");
 public override int SaveChanges(bool acceptAllChangesOnSuccess)=>SaveChanges();
 public override Task<int> SaveChangesAsync(CancellationToken cancellationToken=default)=>Task.FromException<int>(new InvalidOperationException("Contabilidad se actualiza por sus procedimientos de proceso."));
 public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess,CancellationToken cancellationToken=default)=>SaveChangesAsync(cancellationToken);
}
