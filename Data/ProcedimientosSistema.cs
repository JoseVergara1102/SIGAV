using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using System.Text;
namespace Sigav.Data;

public static class ProcedimientosSistema
{
 private static bool Identidad(IReadOnlyProperty p)=>p.IsPrimaryKey()&&p.ValueGenerated==ValueGenerated.OnAdd&&(p.ClrType==typeof(int)||p.ClrType==typeof(long));
 private static bool Generada(IReadOnlyProperty p)=>Identidad(p)||p.ValueGenerated==ValueGenerated.OnAddOrUpdate;
 private static bool Original(IReadOnlyProperty p)=>p.IsConcurrencyToken||p.GetAfterSaveBehavior()==PropertySaveBehavior.Throw;
 public static void Configurar(ModelBuilder model)
 {
  foreach(var entity in model.Model.GetEntityTypes().Where(e=>e.FindPrimaryKey()!=null&&e.GetInsertStoredProcedure()==null).ToArray())
  {
   var b=model.Entity(entity.ClrType);var properties=entity.GetProperties().ToArray();
   foreach(var p in properties.Where(p=>!Generada(p)))b.Property(p.Name).ValueGeneratedNever();
   b.InsertUsingStoredProcedure("usp_"+entity.GetTableName()+"_Insertar","dbo",sp=>{
    foreach(var p in properties)if(Generada(p))sp.HasResultColumn(p.Name);else sp.HasParameter(p.Name);
   });
   b.UpdateUsingStoredProcedure("usp_"+entity.GetTableName()+"_Actualizar","dbo",sp=>{
    foreach(var p in properties)
    {
     if(p.IsPrimaryKey())sp.HasOriginalValueParameter(p.Name,x=>x.HasName(p.Name));
     else if(Original(p))sp.HasOriginalValueParameter(p.Name,x=>x.HasName(p.Name+"_Original"));
     else if(!Generada(p))sp.HasParameter(p.Name);
     if(!p.IsPrimaryKey()&&Generada(p))sp.HasResultColumn(p.Name);
    }
    if(!properties.Any(p=>!p.IsPrimaryKey()&&Generada(p)))sp.HasRowsAffectedResultColumn(x=>x.HasName("Filas"));
   });
   b.DeleteUsingStoredProcedure("usp_"+entity.GetTableName()+"_Eliminar","dbo",sp=>{
    foreach(var p in properties.Where(p=>p.IsPrimaryKey()||p.IsConcurrencyToken))sp.HasOriginalValueParameter(p.Name,x=>x.HasName(p.IsPrimaryKey()?p.Name:p.Name+"_Original"));
    sp.HasRowsAffectedResultColumn(x=>x.HasName("Filas"));
   });
  }
 }
 public static string Generar(IModel model)=>Generar(model,null);
 public static string Generar(IModel model,IReadOnlyCollection<Type>? tipos)
 {
  var sql=new StringBuilder("-- Persistencia de todos los módulos, seguridad y configuración.\nSET XACT_ABORT ON;\n");
  foreach(var e in model.GetEntityTypes().Where(e=>e.FindPrimaryKey()!=null&&e.ClrType.Namespace!="Sigav.Areas.ActivoFijo.Models"&&e.FindAnnotation("Sigav:MaestroCompartido")?.Value is not true&&(tipos==null||tipos.Contains(e.ClrType))).OrderBy(e=>e.GetTableName()))
  {
   var table=e.GetTableName()!;var props=e.GetProperties().ToArray();
   string Col(IProperty p)=>"["+p.GetColumnName()+"]";
   string Type(IProperty p)=>p.GetColumnType() is "rowversion" or "timestamp"?"binary(8)":p.GetRelationalTypeMapping().StoreType;
   string Param(IProperty p,string? name=null)=>"@"+(name??p.Name)+" "+Type(p);
   void Proc(string action,string parameters,string body)=>sql.AppendLine("EXEC(N'"+($"CREATE OR ALTER PROCEDURE dbo.usp_{table}_{action} {parameters}\nAS BEGIN\n SET NOCOUNT ON; SET XACT_ABORT ON;\n{body}\nEND;").Replace("'","''")+"');");
   var insert=props.Where(p=>!Generada(p)).ToArray();var generated=props.Where(Generada).ToArray();
   string Captura(IProperty[] campos)=>campos.Length==0?"":$" DECLARE @SigavResultadoGenerado TABLE ({string.Join(",",campos.Select(p=>Col(p)+" "+Type(p)))});\n";
   string Retorno(IProperty[] campos)=>campos.Length==0?"":$" SELECT {string.Join(",",campos.Select(Col))} FROM @SigavResultadoGenerado;";
   var output=generated.Length==0?"":" OUTPUT "+string.Join(",",generated.Select(p=>"INSERTED."+Col(p)))+" INTO @SigavResultadoGenerado";
   Proc("Insertar",string.Join(",",insert.Select(p=>Param(p))),Captura(generated)+$" INSERT dbo.[{table}] ({string.Join(",",insert.Select(Col))}){output} VALUES ({string.Join(",",insert.Select(p=>"@"+p.Name))});"+Retorno(generated));
   var predicate=string.Join(" AND ",props.Where(p=>p.IsPrimaryKey()||p.IsConcurrencyToken).Select(p=>Col(p)+"=@"+p.Name+(p.IsPrimaryKey()?"":"_Original")));
   var updateParameters=props.Where(p=>!Generada(p)||p.IsPrimaryKey()||Original(p)).Select(p=>Param(p,Original(p)&&!p.IsPrimaryKey()?p.Name+"_Original":p.Name));
   var set=props.Where(p=>!p.IsPrimaryKey()&&!Generada(p)&&!Original(p)).ToArray();var returned=props.Where(p=>!p.IsPrimaryKey()&&Generada(p)).ToArray();
   var assignments=set.Length==0?Col(props.First(p=>p.IsPrimaryKey()))+"="+Col(props.First(p=>p.IsPrimaryKey())):string.Join(",",set.Select(p=>Col(p)+"=@"+p.Name));
   output=returned.Length==0?"":" OUTPUT "+string.Join(",",returned.Select(p=>"INSERTED."+Col(p)))+" INTO @SigavResultadoGenerado";
   Proc("Actualizar",string.Join(",",updateParameters),Captura(returned)+$" UPDATE dbo.[{table}] SET {assignments}{output} WHERE {predicate};"+(returned.Length==0?" SELECT @@ROWCOUNT AS Filas;":Retorno(returned)));
   Proc("Eliminar",string.Join(",",props.Where(p=>p.IsPrimaryKey()||p.IsConcurrencyToken).Select(p=>Param(p,p.IsPrimaryKey()?p.Name:p.Name+"_Original"))),$" DELETE dbo.[{table}] WHERE {predicate}; SELECT @@ROWCOUNT AS Filas;");
  }
  return sql.ToString();
 }
}
