using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Sigav.Data;

namespace Sigav.Services.Contabilidad;

// Lleva el histórico del origen a SigavContabilidad. El origen solo recibe consultas SELECT; todo lo demás ocurre en las tablas de paso locales.
public static class CargaContabilidad
{
 // Recibos, anulaciones, glosas y devoluciones traen nombres, documentos o notas de pacientes: su texto no se copia.
 private const string ConPacientes="t.codigo IN('01','ANR','ZX','AN','26','19','20','DV')";
 private const string Limpio="NULLIF(LTRIM(RTRIM(REPLACE(REPLACE(REPLACE({0},CHAR(9),' '),CHAR(10),' '),CHAR(13),' '))),'')";
 private static string L(string campo)=>string.Format(Limpio,campo);
 private static (string Tabla,string Sql)[] Consultas()=>[
  ("Cuenta",$"SELECT cuenta Codigo,LEFT(ISNULL({L("descripcion")},cuenta),250) Nombre,CONVERT(bit,CASE WHEN tipo='D' THEN 1 ELSE 0 END) Detalle,atributos Atributo,ISNULL(NULLIF(retencion,0),impuesto) Tasa,CONVERT(bit,CASE WHEN id_tipo_retencion=3 THEN 1 ELSE 0 END) PorMil,CONVERT(bit,CASE WHEN deshabilitar=1 THEN 0 ELSE 1 END) Activo FROM plan_de_cuenta"),
  ("Tercero",$"SELECT id OrigenId,LTRIM(RTRIM(numero_identificacion)) Identificacion,id_tipo_identificacion TipoId,digito_verificacion Dv,LEFT(COALESCE({L("r_social")},{L("nombre_comercial")},{L("CONCAT(nombres,' ',nombres2,' ',apellidos,' ',apellidos2)")},numero_identificacion),250) Nombre,LEFT({L("correo")},150) Correo,LEFT({L("telefono1")},60) Telefono,LEFT({L("direccion1")},250) Direccion,tipo Tipo,TRY_CONVERT(int,dias_vcto_cliente) DiasCliente,TRY_CONVERT(int,dias_vcto_proveedor) DiasProveedor FROM Terceros"),
  ("Centro",$"SELECT c.id OrigenId,LTRIM(RTRIM(c.codigo)) Codigo,c.descripcion Nombre,NULLIF(CONVERT(varchar(20),c.id_centro_costo),'0') PadreCodigo,CONVERT(bit,CASE WHEN c.tipo='G' THEN 1 ELSE 0 END) Grupo,CONVERT(bit,CASE WHEN c.deshabilitar=1 THEN 0 ELSE 1 END) Activo FROM Centro_Costo c"),
  ("TipoDocumento",$"SELECT id OrigenId,LTRIM(RTRIM(codigo)) Codigo,LEFT({L("descripcion")},150) Nombre,ultimo_consecutivo Consecutivo,id_categoria_documento Categoria FROM tipodocumentos"),
  ("Auxiliar",$"SELECT a.id OrigenId,ISNULL(NULLIF(LTRIM(RTRIM(a.codigo)),''),CONVERT(varchar(20),a.id)) Codigo,NULLIF(a.id_cuenta,'') Cuenta,CASE WHEN ISNULL(a.id_cuenta,'0') IN('','0') OR a.id_cuenta LIKE '2502%' OR a.id_cuenta LIKE '8395%' THEN NULL ELSE LEFT({L("a.descripcion")},150) END Nombre FROM auxiliares a WHERE a.id IN(SELECT id_auxiliar FROM causacion)"),
  ("CuentaBancaria","SELECT c.cuenta_contable Codigo,CONCAT(RTRIM(b.descripcion),' · ',RIGHT(c.cuenta,4)) Nombre,'Banco' Tipo,c.cuenta Numero,c.cuenta_contable Cuenta FROM cuentas_bancarias c LEFT JOIN bancos b ON b.id=c.id_banco UNION ALL SELECT k.cuenta,RTRIM(k.descripcion),CASE WHEN k.caja_menor=1 THEN 'CajaMenor' ELSE 'Caja' END,NULL,k.cuenta FROM cajas k"),
  ("Concepto",$"SELECT LTRIM(RTRIM(codigo)) Codigo,LEFT({L("descripcion")},150) Nombre,id_cuenta Cuenta,CONVERT(bit,1) Activo FROM conceptos WHERE tipo='E' AND NULLIF(id_cuenta,'') IS NOT NULL"),
  ("Exogena",$"SELECT DISTINCT LTRIM(RTRIM(f.codigo)) Formato,LTRIM(RTRIM(c.codigo)) Concepto,LEFT({L("c.descripcion")},250) Nombre FROM formatos_concepto_exogena x JOIN formatos_exogena f ON f.id=x.id_formato JOIN conceptos_exogena c ON c.id=x.id_concepto"),
  ("Periodo","SELECT m.Id,CONVERT(bit,ISNULL((SELECT MAX(CONVERT(int,estado)) FROM calendario c WHERE c.modulo=1 AND YEAR(c.fecha)*100+MONTH(c.fecha)=m.Id),0)) Abierto FROM(SELECT a.A*100+n.N Id FROM(SELECT DISTINCT YEAR(fecha_documento) A FROM cabecera)a CROSS JOIN(VALUES(1),(2),(3),(4),(5),(6),(7),(8),(9),(10),(11),(12))n(N))m WHERE m.Id<=(SELECT MAX(YEAR(fecha)*100+MONTH(fecha)) FROM calendario WHERE modulo=1)"),
  ("Cierre","SELECT Anio,Utilidad,Perdida FROM(SELECT CONVERT(int,periodo) Anio,cuenta_utilidad Utilidad,cuenta_perdida Perdida,ROW_NUMBER() OVER(PARTITION BY periodo ORDER BY CASE WHEN cuenta_utilidad<>cuenta_perdida THEN 0 ELSE 1 END,fecha DESC) O FROM cierre_anual)x WHERE O=1"),
  ("Documento",$"SELECT c.id OrigenId,c.id_tipo_documento TipoOrigen,LTRIM(RTRIM(c.numero_documento)) Numero,c.fecha_documento Fecha,c.id_tercero TerceroOrigen,CASE WHEN {ConPacientes} THEN LEFT(CONCAT(RTRIM(t.descripcion),' # ',LTRIM(RTRIM(c.numero_documento)),CASE WHEN NULLIF(c.numero_referencia_salud,'') IS NOT NULL THEN ' · referencia '+LTRIM(RTRIM(c.numero_referencia_salud)) END),1000) ELSE LEFT({L("c.detalle")},1000) END Detalle,c.id_documento_rev ReversaOrigen,NULLIF(LTRIM(RTRIM(CONVERT(varchar(20),c.id_fuente_salud))),'') Fuente,NULLIF(LTRIM(RTRIM(c.numero_referencia_salud)),'') Referencia,c.fecha_creacion Creado FROM cabecera c JOIN tipodocumentos t ON t.id=c.id_tipo_documento"),
  ("Movimiento",$"SELECT m.id OrigenId,m.id_cabecera DocOrigen,m.cuenta Cuenta,m.id_tercero TerceroOrigen,m.id_centro_costo CentroOrigen,m.id_auxiliar AuxiliarOrigen,m.fecha Fecha,CONVERT(decimal(19,4),m.transaccion) Valor,CASE WHEN {ConPacientes} THEN NULL ELSE LEFT({L("m.detalles")},300) END Detalle,NULLIF(UPPER(LTRIM(RTRIM(m.numero_factura))),'') DocRef,m.fecha_fact FechaRef,m.fecha_vcto Vence,NULLIF(CONVERT(decimal(19,4),m.valor_base),0) Base,NULLIF(CONVERT(decimal(18,8),m.tasa),0) Tasa,m.id_medio_pago Medio,NULLIF(LTRIM(RTRIM(m.numero_referencia)),'') RefPago FROM causacion m JOIN cabecera c ON c.id=m.id_cabecera JOIN tipodocumentos t ON t.id=c.id_tipo_documento"),
  ("Apertura","""
   WITH p AS(SELECT CONVERT(varchar(4),MIN(YEAR(fecha_documento)))+'00' P FROM cabecera),
   g AS(SELECT RTRIM(cuenta) cuenta,id_tercero,SUM(CONVERT(decimal(19,4),movimiento)) V FROM saldo_general_acumulado WHERE periodo=(SELECT P FROM p) GROUP BY RTRIM(cuenta),id_tercero),
   f AS(SELECT RTRIM(cuenta) cuenta,id_tercero,NULLIF(UPPER(LTRIM(RTRIM(numero_factura))),'') D,MIN(fecha) F,MIN(fecha_vcto) K,SUM(CONVERT(decimal(19,4),movimiento)) V FROM saldo_facturas_acumulado WHERE periodo=(SELECT P FROM p) GROUP BY RTRIM(cuenta),id_tercero,NULLIF(UPPER(LTRIM(RTRIM(numero_factura))),'')),
   r AS(SELECT g.cuenta,g.id_tercero,g.V-ISNULL(SUM(f.V),0) V FROM g LEFT JOIN f ON f.cuenta=g.cuenta AND f.id_tercero=g.id_tercero GROUP BY g.cuenta,g.id_tercero,g.V)
   SELECT f.cuenta Cuenta,f.id_tercero TerceroOrigen,NULL AuxiliarOrigen,f.D DocRef,f.F FechaRef,f.K Vence,f.V Valor FROM f JOIN g ON g.cuenta=f.cuenta AND g.id_tercero=f.id_tercero WHERE f.V<>0 UNION ALL SELECT cuenta,id_tercero,NULL,NULL,NULL,NULL,V FROM r WHERE V<>0
   """),
  ("Control","SELECT YEAR(fecha)*100+MONTH(fecha) PeriodoId,cuenta Cuenta,COUNT(*) Lineas,SUM(CASE WHEN transaccion>0 THEN CONVERT(decimal(19,4),transaccion) ELSE 0 END) Debito,SUM(CONVERT(decimal(19,4),transaccion)) Neto FROM causacion GROUP BY YEAR(fecha)*100+MONTH(fecha),cuenta"),
  // Saldo que muestra el origen: su última apertura anual más los movimientos de ese año.
  ("SaldoFinal","""
   SELECT Cuenta,TerceroOrigen,SUM(V) Valor FROM(SELECT RTRIM(cuenta) Cuenta,id_tercero TerceroOrigen,CONVERT(decimal(19,4),movimiento) V FROM saldo_general_acumulado WHERE periodo=(SELECT MAX(periodo) FROM saldo_general_acumulado)
   UNION ALL SELECT cuenta,id_tercero,CONVERT(decimal(19,4),transaccion) FROM causacion WHERE YEAR(fecha)>=(SELECT CONVERT(int,LEFT(MAX(periodo),4)) FROM saldo_general_acumulado))x WHERE LEFT(Cuenta,1) IN('1','2','8','9') GROUP BY Cuenta,TerceroOrigen HAVING SUM(V)<>0
   """)];

 public static async Task<string> Ejecutar(SigavContabilidadContext db,int usuarioId,string origen,string nit,bool aplicar,Action<string> avisar)
 {
  var destino=new SqlConnectionStringBuilder(db.Database.GetConnectionString());
  if(!destino.InitialCatalog.Equals("SigavContabilidad",StringComparison.OrdinalIgnoreCase)||!destino.DataSource.Replace("lpc:","",StringComparison.OrdinalIgnoreCase).Equals("DESKTOP-1PSCFFQ",StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("La carga requiere la base local SigavContabilidad.");
  if(origen.StartsWith("Sigav",StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("El origen debe ser la base contable anterior, no una base de SIGAV.");
  var lectura=new SqlConnectionStringBuilder(destino.ConnectionString){InitialCatalog=origen,ApplicationIntent=ApplicationIntent.ReadOnly};
  await using var cn=new SqlConnection(destino.ConnectionString);await cn.OpenAsync();
  await Vaciar(cn);
  try
  {
   var tareas=Consultas();
   // De tres en tres: suficiente para no saturar el equipo.
   using var cupo=new SemaphoreSlim(3);
   await Task.WhenAll(tareas.OrderByDescending(t=>t.Tabla=="Movimiento").Select(async t=>
   {
    await cupo.WaitAsync();
    try
    {
     await using var o=new SqlConnection(lectura.ConnectionString);await o.OpenAsync();
     await using var cmd=new SqlCommand("EXEC sys.sp_executesql @q WITH RESULT SETS(("+await Columnas(o,t.Sql)+"))",o){CommandTimeout=600};cmd.Parameters.Add(new("@q",SqlDbType.NVarChar,-1){Value=t.Sql});await using var rd=await cmd.ExecuteReaderAsync();
     using var copia=new SqlBulkCopy(destino.ConnectionString,SqlBulkCopyOptions.TableLock){DestinationTableName="carga."+t.Tabla,BulkCopyTimeout=600,BatchSize=100_000,EnableStreaming=true};
     for(var i=0;i<rd.FieldCount;i++)copia.ColumnMappings.Add(rd.GetName(i),rd.GetName(i));
     await copia.WriteToServerAsync(rd);lock(tareas)avisar($"{t.Tabla}: {copia.RowsCopied:N0}");
    }
    catch(Exception ex){throw new InvalidOperationException($"No se pudo leer {t.Tabla}: {ex.Message}",ex);}
    finally{cupo.Release();}
   }));
   avisar("Aplicando y comparando con el origen…");
   // Por comando y no con SqlTransaction, cuyo límite para deshacer es de 15 segundos.
   await Orden(cn,"BEGIN TRAN;");
   await using var sp=new SqlCommand("dbo.usp_Cn_AplicarCarga",cn){CommandType=CommandType.StoredProcedure,CommandTimeout=1800};
   sp.Parameters.Add(new("@UsuarioId",SqlDbType.Int){Value=usuarioId});sp.Parameters.Add(new("@NitEmpresa",SqlDbType.NVarChar,50){Value=nit});
   var resumen=Convert.ToString(await sp.ExecuteScalarAsync())??"";
   avisar((aplicar?"Guardando: ":"Simulación correcta, deshaciendo: ")+resumen);
   await Orden(cn,aplicar?"COMMIT;":"ROLLBACK;");
   return resumen;
  }
  finally{if(cn.State==ConnectionState.Open)await Vaciar(cn);}
 }
 // Declara las columnas con la intercalación de SIGAV, que difiere de la del origen.
 private static async Task<string> Columnas(SqlConnection o,string sql)
 {
  await using var cmd=new SqlCommand("SELECT name,system_type_name,collation_name,error_message FROM sys.dm_exec_describe_first_result_set(@q,NULL,0) ORDER BY column_ordinal",o){CommandTimeout=60};cmd.Parameters.Add(new("@q",SqlDbType.NVarChar,-1){Value=sql});
  var lista=new List<string>();await using var rd=await cmd.ExecuteReaderAsync();
  while(await rd.ReadAsync()){if(rd.IsDBNull(0)||rd.IsDBNull(1))throw new InvalidOperationException(rd.IsDBNull(3)?"Columna sin nombre.":rd.GetString(3));lista.Add($"[{rd.GetString(0)}] {rd.GetString(1)}{(rd.IsDBNull(2)?"":" COLLATE Modern_Spanish_CI_AS")} NULL");}
  return string.Join(",",lista);
 }
 private static async Task Orden(SqlConnection cn,string sql){await using var cmd=new SqlCommand(sql,cn){CommandTimeout=1800};await cmd.ExecuteNonQueryAsync();}
 private static async Task Vaciar(SqlConnection cn){await using var cmd=new SqlCommand("dbo.usp_Cn_VaciarCarga",cn){CommandType=CommandType.StoredProcedure,CommandTimeout=120};await cmd.ExecuteNonQueryAsync();}
}
