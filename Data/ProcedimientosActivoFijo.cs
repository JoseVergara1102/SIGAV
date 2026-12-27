using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using System.Text;
namespace Sigav.Data;

// El contrato de parámetros es compartido por el modelo EF y el script instalable.
public static class ProcedimientosActivoFijo
{
 public static void Configurar(ModelBuilder model)
 {
  foreach (var entity in model.Model.GetEntityTypes().Where(e => e.ClrType.Namespace == "Sigav.Areas.ActivoFijo.Models").ToArray())
  {
   var builder = model.Entity(entity.ClrType);
   var properties = entity.GetProperties().ToArray();
   foreach(var p in properties.Where(p=>(p.Name is not "Id" and not "Version")||p.ClrType==typeof(Guid))) builder.Property(p.Name).ValueGeneratedNever();
   builder.InsertUsingStoredProcedure("usp_" + entity.GetTableName() + "_Insertar", "dbo", sp => {
    foreach (var p in properties)
     if (p.Name=="Version"||p.Name=="Id"&&p.ClrType==typeof(int)) sp.HasResultColumn(p.Name);
     else sp.HasParameter(p.Name);
   });
   builder.UpdateUsingStoredProcedure("usp_" + entity.GetTableName() + "_Actualizar", "dbo", sp => {
    foreach (var p in properties)
     if (p.Name == "Version") { sp.HasOriginalValueParameter(p.Name); sp.HasResultColumn(p.Name); }
     else if(p.Name=="Id") sp.HasOriginalValueParameter(p.Name,p=>p.HasName("Id"));
     else sp.HasParameter(p.Name);
    if(!properties.Any(p=>p.Name=="Version"))sp.HasRowsAffectedResultColumn(c=>c.HasName("Filas"));
   });
   builder.DeleteUsingStoredProcedure("usp_" + entity.GetTableName() + "_Eliminar", "dbo", sp => {
    sp.HasOriginalValueParameter("Id",p=>p.HasName("Id"));
    if (properties.Any(p => p.Name == "Version")) sp.HasOriginalValueParameter("Version");
    sp.HasRowsAffectedResultColumn(c=>c.HasName("Filas"));
   });
  }
 }

 public static string Generar(IModel model,IReadOnlyCollection<Type>? tipos=null)
 {
  var sql = new StringBuilder("-- Contratos de persistencia de Activo Fijo. Editables por DBA.\nSET XACT_ABORT ON;\n");
  foreach (var e in model.GetEntityTypes().Where(e => e.ClrType.Namespace == "Sigav.Areas.ActivoFijo.Models"&&(tipos==null||tipos.Contains(e.ClrType))).OrderBy(e => e.GetTableName()))
  {
   var table = e.GetTableName()!;
   // SQL Server recibe estos parámetros por posición; debe coincidir con el orden del mapeo EF (clave primero).
   var props = e.GetProperties().ToArray();
   var writable = props.Where(p => p.Name is not "Id" and not "Version").ToArray();
   var insertable=props.Where(p=>p.Name!="Version"&&(p.Name!="Id"||p.ClrType!=typeof(int))).ToArray();
   string Column(IProperty p) => "[" + p.GetColumnName() + "]";
   string Type(IProperty p) => p.Name == "Version" ? "binary(8)" : p.GetRelationalTypeMapping().StoreType;
   string Parameter(IProperty p) => "@" + p.Name + " " + Type(p);
   var version = props.FirstOrDefault(p => p.Name == "Version");
   var output = string.Join(",",props.Where(p=>p.Name=="Version"||p.Name=="Id"&&p.ClrType==typeof(int)).Select(p=>"INSERTED."+Column(p)));
   var generadas=props.Where(p=>p.Name=="Version"||p.Name=="Id"&&p.ClrType==typeof(int)).ToArray();
   var capturar=$" DECLARE @SigavResultadoGenerado TABLE ({string.Join(",",generadas.Select(p=>Column(p)+" "+Type(p)))});\n";
   void Procedure(string action, string parameters, string body)
   {
    var statement = $"CREATE OR ALTER PROCEDURE dbo.usp_{table}_{action} {parameters}\nAS\nBEGIN\n SET NOCOUNT ON; SET XACT_ABORT ON;\n{body}\nEND;";
    sql.AppendLine("EXEC(N'" + statement.Replace("'", "''") + "');");
   }
   Procedure("Insertar", string.Join(",", insertable.Select(Parameter)),
    capturar+$" INSERT dbo.[{table}] ({string.Join(",", insertable.Select(Column))}) OUTPUT {output} INTO @SigavResultadoGenerado VALUES ({string.Join(",", insertable.Select(p => "@" + p.Name))}); SELECT {string.Join(",",generadas.Select(Column))} FROM @SigavResultadoGenerado;");
   var where = "[Id]=@Id" + (version != null ? " AND [Version]=@Version_Original" : "");
   var parameters = string.Join(",", props.Select(p => p.Name == "Version" ? "@Version_Original binary(8)" : Parameter(p)));
   // Cero filas de versión es un conflicto de concurrencia para EF.
   var update = version != null
    ? $" DECLARE @SigavResultadoGenerado TABLE ([Version] binary(8)); UPDATE dbo.[{table}] SET {string.Join(",", writable.Select(p => Column(p) + "=@" + p.Name))} OUTPUT INSERTED.[Version] INTO @SigavResultadoGenerado WHERE {where}; SELECT [Version] FROM @SigavResultadoGenerado;"
    : $" UPDATE dbo.[{table}] SET {string.Join(",", writable.Select(p => Column(p) + "=@" + p.Name))} WHERE {where}; SELECT @@ROWCOUNT AS Filas;";
   Procedure("Actualizar", parameters, update);
   Procedure("Eliminar", Parameter(props.Single(p=>p.Name=="Id")) + (version != null ? ",@Version_Original binary(8)" : ""), $" DELETE dbo.[{table}] WHERE {where}; SELECT @@ROWCOUNT AS Filas;");
  }
  return sql.ToString();
 }
}
