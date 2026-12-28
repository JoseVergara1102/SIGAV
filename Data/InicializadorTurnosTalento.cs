using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Sigav.Areas.TalentoHumano.Models;
namespace Sigav.Data;
public static class InicializadorTurnosTalento
{
 public static readonly Type[] Tipos=[typeof(ThGrupoTurno),typeof(ThServicioTurno),typeof(ThTipoTurno),typeof(ThReglaTurno)];
 public static string Generar(SigavSeguridadContext db)
 {
  var nombres=Tipos.Select(t=>t.Name).ToHashSet();var sql=new StringBuilder("-- Grupos, tipos y reglas del cuadro de turnos: instalación aditiva.\nSET XACT_ABORT ON;\n");var indices=new StringBuilder();
  foreach(var batch in Regex.Split(db.Database.GenerateCreateScript(),@"^\s*GO\s*$",RegexOptions.Multiline))
  {
   var tabla=Regex.Match(batch,@"CREATE TABLE (?:\[dbo\]\.)?\[([^\]]+)\]");
   if(tabla.Success&&nombres.Contains(tabla.Groups[1].Value)){sql.AppendLine($"IF OBJECT_ID(N'dbo.{tabla.Groups[1].Value}',N'U') IS NULL BEGIN\n{batch.Trim()}\nEND;");continue;}
   var indice=Regex.Match(batch,@"CREATE (?:UNIQUE )?INDEX \[([^\]]+)\] ON (?:\[dbo\]\.)?\[([^\]]+)\]");
   if(indice.Success&&(nombres.Contains(indice.Groups[2].Value)||indice.Groups[1].Value=="IX_ThTurno_TipoTurnoId"))indices.AppendLine($"IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'{indice.Groups[1].Value}' AND object_id=OBJECT_ID(N'dbo.{indice.Groups[2].Value}')) BEGIN\n{batch.Trim()}\nEND;");
  }
  // Columnas para las bases que ya tenían el cuadro. Van en un lote aparte: los índices y procedimientos las usan.
  sql.AppendLine("""
IF COL_LENGTH(N'dbo.ThTipoTurno',N'GrupoId') IS NULL ALTER TABLE dbo.ThTipoTurno ADD GrupoId int NULL CONSTRAINT FK_ThTipoTurno_ThGrupoTurno_GrupoId REFERENCES dbo.ThGrupoTurno(Id);
IF COL_LENGTH(N'dbo.ThTurno',N'TipoTurnoId') IS NULL ALTER TABLE dbo.ThTurno ADD TipoTurnoId int NULL CONSTRAINT FK_ThTurno_ThTipoTurno_TipoTurnoId REFERENCES dbo.ThTipoTurno(Id) ON DELETE SET NULL;
IF EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_ThTipoTurno_Nombre' AND object_id=OBJECT_ID(N'dbo.ThTipoTurno')) DROP INDEX IX_ThTipoTurno_Nombre ON dbo.ThTipoTurno;
GO
""");
  sql.Append(indices);sql.Append(ProcedimientosSistema.Generar(db.Model,[..Tipos,typeof(ThTurno)]));
  // Solo en la primera instalación: lo que se edite o retire después se respeta.
  sql.AppendLine("""
IF NOT EXISTS(SELECT 1 FROM dbo.ThReglaTurno)
BEGIN
 EXEC(N'INSERT dbo.ThReglaTurno(HorasSemana,HorasDia,NocheInicio,NocheFin,DescansoEntreTurnos) VALUES(42,NULL,''19:00'',''06:00'',12);
 INSERT dbo.ThTipoTurno(Codigo,Nombre,HoraInicio,HoraFin,DescansoMinutos,Color,Orden,Activo) VALUES
 (N''D'',N''Día'',''07:00'',''19:00'',0,N''#2f6fb0'',10,1),(N''N'',N''Noche'',''19:00'',''07:00'',0,N''#4b4fa8'',20,1),
 (N''C'',N''Corrido'',''07:00'',''15:00'',0,N''#1f8a5f'',30,1),(N''M'',N''Mañana'',''07:00'',''13:00'',0,N''#c48a0a'',40,1),
 (N''T'',N''Tarde'',''13:00'',''19:00'',0,N''#c8622b'',50,1),(N''A'',N''Administrativo'',''08:00'',''17:00'',60,N''#5b6b7d'',60,1),(N''24'',N''24 horas'',''07:00'',''07:00'',0,N''#a5323a'',70,1);');
END;
IF NOT EXISTS(SELECT 1 FROM dbo.ThGrupoTurno)
BEGIN
 INSERT dbo.ThGrupoTurno(Nombre,Orden) VALUES(N'Asistencial',10),(N'Administrativo',20);
 UPDATE t SET GrupoId=g.Id FROM dbo.ThTipoTurno t JOIN dbo.ThGrupoTurno g ON g.Nombre=IIF(t.Nombre=N'Administrativo',N'Administrativo',N'Asistencial') WHERE t.GrupoId IS NULL;
 UPDATE r SET TipoTurnoId=t.Id FROM dbo.ThTurno r JOIN dbo.ThTipoTurno t ON t.Nombre=r.Tipo WHERE r.TipoTurnoId IS NULL;
END;
""");
  return sql.ToString();
 }
 public static async Task Actualizar(SigavSeguridadContext db,SigavNominaContext nomina,string root)
 {
  await using(var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable))
  {
   foreach(var lote in Regex.Split(Generar(db),@"^\s*GO\s*$",RegexOptions.Multiline)){await using var cmd=new SqlCommand(lote,(SqlConnection)db.Database.GetDbConnection(),(SqlTransaction)Microsoft.EntityFrameworkCore.Storage.DbContextTransactionExtensions.GetDbTransaction(tx));await cmd.ExecuteNonQueryAsync();}
   await tx.CommitAsync();
  }
  await using var cn=new SqlConnection(nomina.Database.GetConnectionString());await cn.OpenAsync();await using var txn=(SqlTransaction)await cn.BeginTransactionAsync();
  foreach(var lote in Regex.Split(await File.ReadAllTextAsync(Path.Combine(root,"Database","NominaTurnos.sql")),@"^\s*GO\s*$",RegexOptions.Multiline).Where(l=>!string.IsNullOrWhiteSpace(l))){await using var c=new SqlCommand(lote,cn,txn);await c.ExecuteNonQueryAsync();}
  await txn.CommitAsync();
 }
}
