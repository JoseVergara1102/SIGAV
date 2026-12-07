using System.Data;
using System.Data.Common;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore.Diagnostics;
namespace Sigav.Data;

// Conserva los contratos de lectura de EF; la sentencia efectiva se administra en SQL Server.
public sealed class ConsultasSistemaInterceptor:DbCommandInterceptor
{
 public static readonly ConsultasSistemaInterceptor Instancia=new();
 private static readonly Regex Lectura=new(@"\A\s*(?:(?:--[^\r\n]*[\r\n]+)\s*)*(SELECT|WITH)\b",RegexOptions.IgnoreCase|RegexOptions.Compiled);
 private static string Tipo(SqlParameter p)=>p.SqlDbType switch{
  SqlDbType.BigInt=>"bigint",SqlDbType.Int=>"int",SqlDbType.SmallInt=>"smallint",SqlDbType.TinyInt=>"tinyint",SqlDbType.Bit=>"bit",
  SqlDbType.UniqueIdentifier=>"uniqueidentifier",SqlDbType.Date=>"date",SqlDbType.DateTimeOffset=>"datetimeoffset(7)",SqlDbType.DateTime or SqlDbType.DateTime2 or SqlDbType.SmallDateTime=>"datetime2(7)",SqlDbType.Time=>"time(7)",
  SqlDbType.Decimal=>"decimal("+(p.Precision==0?38:p.Precision)+","+(p.Precision==0?18:p.Scale)+")",SqlDbType.Money=>"money",SqlDbType.SmallMoney=>"smallmoney",SqlDbType.Real=>"real",SqlDbType.Float=>"float",
  SqlDbType.Binary or SqlDbType.VarBinary or SqlDbType.Image or SqlDbType.Timestamp=>"varbinary(max)",
  SqlDbType.Char or SqlDbType.VarChar or SqlDbType.Text=>"varchar(max)",SqlDbType.NChar or SqlDbType.NVarChar or SqlDbType.NText=>"nvarchar(max)",
  _=>throw new NotSupportedException("Tipo de parámetro de consulta no soportado: "+p.SqlDbType)
 };
 private static string? Valor(object? value)=>value switch{
  null or DBNull=>null,byte[] b=>"0x"+Convert.ToHexString(b),bool b=>b?"1":"0",DateOnly d=>d.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture),
  DateTimeOffset d=>d.ToString("O",CultureInfo.InvariantCulture),DateTime d=>d.ToString("O",CultureInfo.InvariantCulture),TimeOnly t=>t.ToString("HH:mm:ss.fffffff",CultureInfo.InvariantCulture),
  TimeSpan t=>t.ToString("c",CultureInfo.InvariantCulture),IFormattable f=>f.ToString(null,CultureInfo.InvariantCulture),_=>value.ToString()
 };
 private static void Preparar(DbCommand command)
 {
  if(command.CommandType!=CommandType.Text||!Lectura.IsMatch(command.CommandText))return;
  var text=command.CommandText;var declarations=new StringBuilder();var values=new List<object>();
  foreach(SqlParameter p in command.Parameters)
  {
   var name=p.ParameterName.StartsWith('@')?p.ParameterName:"@"+p.ParameterName;
   if(p.Direction!=ParameterDirection.Input||!Regex.IsMatch(name,@"^@[A-Za-z_][A-Za-z0-9_]*$"))throw new InvalidOperationException("Contrato de consulta inválido.");
   var type=Tipo(p);var index=values.Count;
   // OPENJSON conserva cadenas largas, nulos y Unicode; los valores nunca se concatenan al SQL.
   declarations.Append("DECLARE ").Append(name).Append(' ').Append(type).Append("=(SELECT CONVERT(").Append(type).Append(",Valor").Append(type=="varbinary(max)"?",1":"").Append(") FROM OPENJSON(@sigavDatos,N'$[").Append(index).Append("]') WITH(Valor nvarchar(max) '$.Valor'));\n");
   values.Add(new{Valor=Valor(p.Value)});
  }
  var contract=declarations.ToString();var key=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text+"\n"+contract)));
  var tables=string.Join(", ",Regex.Matches(text,@"(?:FROM|JOIN)\s+(?:\[dbo\]\.)?\[([^\]]+)\]",RegexOptions.IgnoreCase).Select(m=>m.Groups[1].Value).Distinct());
  command.Parameters.Clear();
  command.CommandText="EXEC dbo.usp_Sigav_Consultar @Clave,@TextoInicial,@DeclaracionesIniciales,@Datos,@Origen";
  command.Parameters.Add(new SqlParameter("@Clave",SqlDbType.Char,64){Value=key});
  command.Parameters.Add(new SqlParameter("@TextoInicial",SqlDbType.NVarChar,-1){Value=text});
  command.Parameters.Add(new SqlParameter("@DeclaracionesIniciales",SqlDbType.NVarChar,-1){Value=contract});
  command.Parameters.Add(new SqlParameter("@Datos",SqlDbType.NVarChar,-1){Value=JsonSerializer.Serialize(values)});
  command.Parameters.Add(new SqlParameter("@Origen",SqlDbType.NVarChar,500){Value=tables[..Math.Min(500,tables.Length)]});
 }
 public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command,CommandEventData eventData,InterceptionResult<DbDataReader> result){Preparar(command);return result;}
 public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command,CommandEventData eventData,InterceptionResult<DbDataReader> result,CancellationToken cancellationToken=default){Preparar(command);return ValueTask.FromResult(result);}
 public override InterceptionResult<object> ScalarExecuting(DbCommand command,CommandEventData eventData,InterceptionResult<object> result){Preparar(command);return result;}
 public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(DbCommand command,CommandEventData eventData,InterceptionResult<object> result,CancellationToken cancellationToken=default){Preparar(command);return ValueTask.FromResult(result);}
}
