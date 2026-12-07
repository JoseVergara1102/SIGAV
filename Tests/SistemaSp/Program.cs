using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Sigav.Data;
using Sigav.Models;
using Sigav.Models.Navegacion;

var root=Path.GetFullPath(args.FirstOrDefault()??".");
var cfg=new ConfigurationBuilder().SetBasePath(root).AddJsonFile("appsettings.json").AddJsonFile("appsettings.Development.json",true).AddEnvironmentVariables().Build();
await using var db=new SigavSeguridadContext(new DbContextOptionsBuilder<SigavSeguridadContext>().UseSqlServer(cfg.GetConnectionString("SigavSeguridadContext")).Options);
void Check(bool ok,string message){if(!ok)throw new Exception(message);Console.WriteLine("OK: "+message);}
await using var tx=await db.Database.BeginTransactionAsync();
try
{
 var entities=db.Model.GetEntityTypes().Where(e=>e.FindPrimaryKey()!=null).ToList();
 Check(entities.All(e=>e.GetInsertStoredProcedure()!=null&&e.GetUpdateStoredProcedure()!=null&&e.GetDeleteStoredProcedure()!=null),$"{entities.Count} entidades de todos los módulos tienen INSERT/UPDATE/DELETE en SP");
 var tag=Guid.NewGuid().ToString("N")[..10];var sql=$"SELECT CAST(7 AS int) AS [Value] /* SIGAV_CONTRATO_TEST_{tag} */";
 Check(await db.Database.SqlQueryRaw<int>(sql).SingleAsync()==7,"Consulta inicial ejecutada mediante catálogo SQL");
 var patron="%SIGAV_CONTRATO_TEST_"+tag+"%";
 var clave=await db.Database.SqlQueryRaw<string>("SELECT Clave AS [Value] FROM dbo.SigavConsulta WHERE Texto LIKE @Patron",new SqlParameter("Patron",patron)).SingleAsync();
 var version=await db.Database.SqlQueryRaw<byte[]>("SELECT Version AS [Value] FROM dbo.SigavConsulta WHERE Clave=@Clave",new SqlParameter("Clave",clave)).SingleAsync();
 var original=await db.Database.SqlQueryRaw<string>("SELECT Texto AS [Value] FROM dbo.SigavConsulta WHERE Clave=@Clave",new SqlParameter("Clave",clave)).SingleAsync();
 var corregida=original.Replace("CAST(7 AS int)","CAST(9 AS int)");
 await db.Database.ExecuteSqlInterpolatedAsync($"EXEC dbo.usp_Sigav_ActualizarConsulta @Clave={clave},@Texto={corregida},@Version={version},@Usuario={"Prueba SQL"},@Motivo={"Verificación de corrección sin recompilar"}");
 Check(await db.Database.SqlQueryRaw<int>(sql).SingleAsync()==9,"Corrección en base de datos cambia el resultado sin modificar ni recompilar C#");
 Check(await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS [Value] FROM dbo.SigavConsultaRevision WHERE Clave=@Clave",new SqlParameter("Clave",clave)).SingleAsync()==1,"Corrección de consulta conserva revisión con motivo y responsable");
 var text="á漢字'"+new string('x',6000);
 Check(await db.Database.SqlQueryRaw<int>("SELECT CASE WHEN DATALENGTH(@Texto)>8000 AND LEFT(@Texto,4)=N'á漢字''' THEN 1 ELSE 0 END AS [Value]",new SqlParameter("Texto",SqlDbType.NVarChar,-1){Value=text}).SingleAsync()==1,"Parámetros Unicode de más de 4000 caracteres y comillas se mantienen parametrizados");
 Check(await db.Database.SqlQueryRaw<int>("SELECT CASE WHEN @Bin=0x0001FF THEN 1 ELSE 0 END AS [Value]",new SqlParameter("Bin",SqlDbType.VarBinary,-1){Value=new byte[]{0,1,255}}).SingleAsync()==1,"Parámetros binarios conservan todos sus bytes");
 Check(await db.Database.SqlQueryRaw<int>("SELECT CASE WHEN @Valor IS NULL THEN 1 ELSE 0 END AS [Value]",new SqlParameter("Valor",SqlDbType.Date){Value=DBNull.Value}).SingleAsync()==1,"Parámetros nulos conservan el tipo SQL");
 var tipo=await db.TiposIdentificacion.FirstAsync();var rol=await db.Roles.FirstAsync(r=>r.estado);var sede=await db.Sedes.FirstAsync();
 var usuario=new Usuario{usuario="spTest_"+tag,numeroIdentificacion="SP_"+tag,nombre="Prueba transaccional",idTipoIdentificacion=tipo.idTipoIdentificacion,idRol=rol.idRol,pass="NoEsUnaCuentaDeAcceso",estado=false,fechaRegistro=DateTimeOffset.UtcNow};
 db.Usuarios.Add(usuario);await db.SaveChangesAsync();Check(usuario.idCliente>0,"Usuario creado por SP con clave de identidad");
 var asignacion=new UsuarioSede{UsuarioId=usuario.idCliente,SedeId=sede.Id};db.UsuarioSedes.Add(asignacion);await db.SaveChangesAsync();
 db.ChangeTracker.Clear();Check(await db.UsuarioSedes.AnyAsync(x=>x.UsuarioId==usuario.idCliente&&x.SedeId==sede.Id),"SP admite claves compuestas de seguridad");
 db.UsuarioSedes.Remove(await db.UsuarioSedes.SingleAsync(x=>x.UsuarioId==usuario.idCliente&&x.SedeId==sede.Id));await db.SaveChangesAsync();
 Check(!await db.UsuarioSedes.AnyAsync(x=>x.UsuarioId==usuario.idCliente),"Eliminación por SP respeta todas las columnas de la clave compuesta");
 var stored=await db.Usuarios.SingleAsync(x=>x.idCliente==usuario.idCliente);stored.nombre="Actualizado mediante SP";await db.SaveChangesAsync();db.ChangeTracker.Clear();
 Check(await db.Usuarios.AnyAsync(x=>x.idCliente==usuario.idCliente&&x.nombre=="Actualizado mediante SP"),"Actualización de seguridad mediante SP");
}
finally{await tx.RollbackAsync();Console.WriteLine("Transacción de prueba revertida; no se conservaron usuarios de prueba.");}

var concurrentTag="SIGAV_CONCURRENCIA_"+Guid.NewGuid().ToString("N");
var concurrentSql=$"SELECT CAST(1 AS int) AS [Value] /* {concurrentTag} */";
try
{
 var results=await Task.WhenAll(Enumerable.Range(0,8).Select(async _=>{
  await using var context=new SigavSeguridadContext(new DbContextOptionsBuilder<SigavSeguridadContext>().UseSqlServer(cfg.GetConnectionString("SigavSeguridadContext")).Options);
  await using var transaction=await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
  var value=await context.Database.SqlQueryRaw<int>(concurrentSql).SingleAsync();await transaction.CommitAsync();return value;
 }));
 Check(results.All(x=>x==1),"Registro inicial concurrente de una consulta funciona en ocho transacciones serializables");
}
finally
{
 await using var cleanup=new SigavSeguridadContext(new DbContextOptionsBuilder<SigavSeguridadContext>().UseSqlServer(cfg.GetConnectionString("SigavSeguridadContext")).Options);
 await cleanup.Database.ExecuteSqlInterpolatedAsync($"DELETE dbo.SigavConsulta WHERE Texto LIKE {"%"+concurrentTag+"%"}");
}
Console.WriteLine("RESULTADO: contratos SP globales, catálogo de consultas, concurrencia y claves compuestas verificados.");
