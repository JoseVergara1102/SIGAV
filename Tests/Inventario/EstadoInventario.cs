using Microsoft.Data.SqlClient;

static class EstadoInventario
{
 public static async Task Ejecutar(string cs)
 {
  await using var cn=new SqlConnection(cs);await cn.OpenAsync();await using var cmd=cn.CreateCommand();
  cmd.CommandText="""
SELECT N'Artículos' Entidad,COUNT(*) Cantidad FROM dbo.IvArticulo
UNION ALL SELECT N'Bodegas',COUNT(*) FROM dbo.IvBodega
UNION ALL SELECT N'Proveedores',COUNT(*) FROM dbo.IvProveedor
UNION ALL SELECT N'Referencias de maestros',COUNT(*) FROM dbo.IvReferenciaMaestro
UNION ALL SELECT N'Precios de referencia',COUNT(*) FROM dbo.IvReferenciaPrecio
UNION ALL SELECT N'Documentos operativos',COUNT(*) FROM dbo.IvDocumento
UNION ALL SELECT N'Posiciones de existencia',COUNT(*) FROM dbo.IvSaldo
UNION ALL SELECT N'Puntos ambientales',COUNT(*) FROM dbo.IvRangoAmbiental
UNION ALL SELECT N'Lecturas ambientales',COUNT(*) FROM dbo.IvLecturaAmbiental
UNION ALL SELECT N'Remisiones consignadas',COUNT(*) FROM dbo.IvConsignacion
UNION ALL SELECT N'Presupuestos',COUNT(*) FROM dbo.IvPresupuesto
UNION ALL SELECT N'Evaluaciones de proveedor',COUNT(*) FROM dbo.IvEvaluacionProveedor
UNION ALL SELECT N'Dependencias externas no autorizadas',COUNT(*) FROM sys.sql_expression_dependencies WHERE referenced_database_name IS NOT NULL AND referenced_database_name NOT IN(N'SigavInventario',N'SigavSeguridad');
""";
  await using var rd=await cmd.ExecuteReaderAsync();while(await rd.ReadAsync())Console.WriteLine(rd.GetString(0)+": "+rd.GetInt32(1));
 }
}
