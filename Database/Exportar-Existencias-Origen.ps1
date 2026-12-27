param(
 [Parameter(Mandatory=$true)][string]$ServidorOrigen,
 [Parameter(Mandatory=$true)][string]$BaseOrigen,
 [Parameter(Mandatory=$true)][string]$Archivo,
 [datetime]$Corte=([DateTimeOffset]::UtcNow.ToOffset([TimeSpan]::FromHours(-5)).Date)
)
# Utilidad externa de extracción. Solo SELECT; no instala objetos ni ejecuta procesos del origen.
$ErrorActionPreference='Stop'
$destinoPaquete=[IO.Path]::GetFullPath($Archivo)
if(Test-Path -LiteralPath $destinoPaquete){throw 'El archivo ya existe. Elige otro nombre para conservar la evidencia anterior.'}
[IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($destinoPaquete)) | Out-Null
$conexionExportacion=New-Object System.Data.SqlClient.SqlConnectionStringBuilder
$conexionExportacion['Data Source']=$ServidorOrigen
$conexionExportacion['Initial Catalog']=$BaseOrigen
$conexionExportacion['Integrated Security']=$true
$conexionExportacion['Encrypt']=$true
$conexionExportacion['TrustServerCertificate']=$true
$conexionExportacion['ApplicationIntent']='ReadOnly'
$conexionExportacion['Connect Timeout']=10
$cnExportacion=New-Object System.Data.SqlClient.SqlConnection($conexionExportacion.ConnectionString)
$escritorPaquete=$null;$txExportacion=$null;$recuentosPaquete=[ordered]@{}
try {
 $cnExportacion.Open()
 $controlComando=$cnExportacion.CreateCommand();$controlComando.CommandText="SELECT snapshot_isolation_state FROM sys.databases WHERE database_id=DB_ID();"
 if([int]$controlComando.ExecuteScalar() -ne 1){throw 'La extracción consistente requiere que el origen ya admita aislamiento Snapshot. No se modifica su configuración.'}
 $capturaPaquete=[DateTimeOffset]::UtcNow
 $escritorPaquete=New-Object IO.StreamWriter(($destinoPaquete+'.partial'),$false,(New-Object Text.UTF8Encoding($false)))
 $escritorPaquete.Write('{"Formato":2,"Origen":"EXISTENCIAS_OPERATIVAS","Capturado":'+($capturaPaquete.ToString('o')|ConvertTo-Json -Compress)+',"Corte":'+($Corte.ToString('yyyy-MM-dd')|ConvertTo-Json -Compress))
 function Exportar-Tabla([string]$nombreTabla,[string]$consultaTabla) {
  $comandoTabla=$cnExportacion.CreateCommand();$comandoTabla.CommandText=$consultaTabla;$comandoTabla.CommandTimeout=120
  if($null -ne $txExportacion){$comandoTabla.Transaction=$txExportacion}
  $lectorTabla=$comandoTabla.ExecuteReader();$contadorTabla=0
  try {
   $escritorPaquete.Write(',"'+$nombreTabla+'":[')
   while($lectorTabla.Read()) {
    $registroTabla=[ordered]@{}
    for($columnaTabla=0;$columnaTabla -lt $lectorTabla.FieldCount;$columnaTabla++) {
     $valorTabla=$lectorTabla.GetValue($columnaTabla)
     if($valorTabla -is [DBNull]){$valorTabla=$null}
     elseif($valorTabla -is [datetime]){$valorTabla=$valorTabla.ToString('yyyy-MM-dd')}
     $registroTabla[$lectorTabla.GetName($columnaTabla)]=$valorTabla
    }
    if($contadorTabla -gt 0){$escritorPaquete.Write(',')}
    $escritorPaquete.Write(($registroTabla|ConvertTo-Json -Compress -Depth 4));$contadorTabla++
   }
   $escritorPaquete.Write(']');$recuentosPaquete[$nombreTabla]=$contadorTabla
  } finally {$lectorTabla.Dispose();$comandoTabla.Dispose()}
 }
 function Ejecutar-Trabajo([string]$consultaTrabajo) {
  $comandoTrabajo=$cnExportacion.CreateCommand();$comandoTrabajo.Transaction=$txExportacion;$comandoTrabajo.CommandText=$consultaTrabajo;$comandoTrabajo.CommandTimeout=300
  $null=$comandoTrabajo.ExecuteNonQuery();$comandoTrabajo.Dispose()
 }
 # La vista institucional puede pertenecer a otra base; se conserva antes de la transacción del inventario.
 Exportar-Tabla 'Unidades' 'SELECT id Id,codigo Codigo,descripcion Nombre FROM dbo.unidad_negocio ORDER BY id;'
 $txExportacion=$cnExportacion.BeginTransaction([System.Data.IsolationLevel]::Snapshot)
 Exportar-Tabla 'Articulos' 'SELECT a.id Id,ISNULL(a.codigo,'''') Codigo,a.descripcion Nombre,g.id GrupoId,g.descripcion Grupo,f.id FabricanteId,f.nombre Fabricante,CONVERT(bit,ISNULL(a.activo,0)) Activo FROM dbo.articulos a LEFT JOIN dbo.grupos g ON g.id=a.id_grupo LEFT JOIN dbo.fabricante f ON f.id=a.id_fabricante ORDER BY a.id;'
 Exportar-Tabla 'Bodegas' 'SELECT id Id,codigo Codigo,descripcion Nombre,id_unidad_negocio UnidadId FROM dbo.bodegas ORDER BY id;'
 Exportar-Tabla 'Ubicaciones' 'SELECT id Id,codigo Codigo,descripcion Nombre,id_bodega BodegaId FROM dbo.ubicacion ORDER BY id;'
 Exportar-Tabla 'Existencias' 'SELECT id Id,periodo Periodo,fecha Fecha,id_unidad_negocio UnidadId,id_articulo ArticuloId,id_bodega BodegaId,id_ubicacion UbicacionId,lote Lote,fecha_vencimiento Vence,existencia Cantidad FROM dbo.existencia ORDER BY id;'
 # Movimientos por fecha real. Tablas temporales de la sesión: no se crea ningún objeto en el origen.
 $controlComando=$cnExportacion.CreateCommand();$controlComando.Transaction=$txExportacion;$controlComando.CommandTimeout=120
 $controlComando.CommandText='SELECT CASE WHEN COUNT(DISTINCT id_unidad_negocio)>1 OR COUNT(id_ubicacion)>0 THEN 1 ELSE 0 END FROM dbo.existencia;'
 if([int]$controlComando.ExecuteScalar() -ne 0){throw 'El origen usa varias unidades de negocio o ubicaciones: los documentos no permiten separarlas. Amplía la extracción antes de continuar.'}
 Ejecutar-Trabajo "SELECT CONVERT(int,tipo_m) t,CONVERT(date,fecha) f,id_articulo a,CONVERT(int,id_bodega) b,ISNULL(lote,'') l,ISNULL(CONVERT(date,fecha_vencimiento),'19000101') v,CONVERT(decimal(18,4),SUM(CASE WHEN calcular>0 THEN calcular ELSE 0 END)) e,CONVERT(decimal(18,4),SUM(CASE WHEN calcular<0 THEN -calcular ELSE 0 END)) s,COUNT(DISTINCT id) n INTO #m FROM dbo.Vista_consulta_aticulos WHERE calcular<>0 GROUP BY tipo_m,CONVERT(date,fecha),id_articulo,CONVERT(int,id_bodega),ISNULL(lote,''),ISNULL(CONVERT(date,fecha_vencimiento),'19000101');"
 # Diferencia entre documentos y neto mensual (sobre todo lotes renombrados): queda explícita como tipo 99, en el último día con movimientos del mes.
 Ejecutar-Trabajo "SELECT p,MAX(f) f INTO #u FROM(SELECT CONVERT(char(6),f,112) p,f FROM #m UNION ALL SELECT periodo,fecha FROM dbo.existencia)z GROUP BY p; INSERT #m SELECT 99,u.f,r.a,r.b,r.l,r.v,CASE WHEN r.q>0 THEN r.q ELSE 0 END,CASE WHEN r.q<0 THEN -r.q ELSE 0 END,0 FROM(SELECT p,a,b,l,v,SUM(q) q FROM(SELECT periodo p,id_articulo a,id_bodega b,ISNULL(lote,'') l,ISNULL(fecha_vencimiento,'19000101') v,CONVERT(decimal(18,4),existencia) q FROM dbo.existencia UNION ALL SELECT CONVERT(char(6),f,112),a,b,l,v,s-e FROM #m)z GROUP BY p,a,b,l,v HAVING SUM(q)<>0)r JOIN #u u ON u.p=r.p;"
 Ejecutar-Trabajo "SELECT IDENTITY(int,1,1) Id,a,b,l,v INTO #p FROM #m GROUP BY a,b,l,v;"
 Exportar-Tabla 'Posiciones' 'SELECT Id,(SELECT MAX(id_unidad_negocio) FROM dbo.existencia) UnidadId,a ArticuloId,b BodegaId,CONVERT(int,NULL) UbicacionId,l Lote,v Vence FROM #p ORDER BY Id;'
 $comandoMovimientos=$cnExportacion.CreateCommand();$comandoMovimientos.Transaction=$txExportacion;$comandoMovimientos.CommandTimeout=300
 $comandoMovimientos.CommandText="SELECT CONCAT('[',p.Id,',`"',CONVERT(char(10),m.f,23),'`",',m.t,',',m.e,',',m.s,',',m.n,']') FROM #m m JOIN #p p ON p.a=m.a AND p.b=m.b AND p.l=m.l AND p.v=m.v;"
 $lectorMovimientos=$comandoMovimientos.ExecuteReader();$contadorMovimientos=0
 try {
  $escritorPaquete.Write(',"Movimientos":[')
  while($lectorMovimientos.Read()){if($contadorMovimientos -gt 0){$escritorPaquete.Write(',')};$escritorPaquete.Write($lectorMovimientos.GetString(0));$contadorMovimientos++}
  $escritorPaquete.Write(']');$recuentosPaquete['Movimientos']=$contadorMovimientos
 } finally {$lectorMovimientos.Dispose();$comandoMovimientos.Dispose()}
 $controlComando=$cnExportacion.CreateCommand();$controlComando.Transaction=$txExportacion;$controlComando.CommandTimeout=120
 $controlComando.CommandText='WITH s AS(SELECT id_unidad_negocio,id_articulo,id_bodega,id_ubicacion,lote,fecha_vencimiento,SUM(existencia) Cantidad FROM dbo.existencia WHERE fecha<=@Corte GROUP BY id_unidad_negocio,id_articulo,id_bodega,id_ubicacion,lote,fecha_vencimiento) SELECT COUNT(*) Posiciones,ISNULL(SUM(s.Cantidad),0) Cantidad FROM s JOIN dbo.articulos a ON a.id=s.id_articulo JOIN dbo.grupos g ON g.id=a.id_grupo JOIN dbo.fabricante f ON f.id=a.id_fabricante JOIN dbo.bodegas b ON b.id=s.id_bodega WHERE s.Cantidad>0;'
 $null=$controlComando.Parameters.Add('@Corte',[System.Data.SqlDbType]::Date);$controlComando.Parameters['@Corte'].Value=$Corte.Date
 $lectorControl=$controlComando.ExecuteReader();$null=$lectorControl.Read();$controlPaquete=[ordered]@{Posiciones=$lectorControl.GetInt32(0);Cantidad=$lectorControl.GetDecimal(1)};$lectorControl.Dispose()
 $txExportacion.Commit();$txExportacion.Dispose();$txExportacion=$null
 $escritorPaquete.Write(',"Recuento":'+($recuentosPaquete|ConvertTo-Json -Compress)+',"Control":'+($controlPaquete|ConvertTo-Json -Compress)+'}')
 $escritorPaquete.Dispose();$escritorPaquete=$null
 Move-Item -LiteralPath ($destinoPaquete+'.partial') -Destination $destinoPaquete
 [pscustomobject]@{Archivo=$destinoPaquete;Registros=$recuentosPaquete.Existencias;Movimientos=$recuentosPaquete.Movimientos;Posiciones=$controlPaquete.Posiciones;Existencia=$controlPaquete.Cantidad;Corte=$Corte.ToString('yyyy-MM-dd')}
} finally {
 if($null -ne $txExportacion){$txExportacion.Rollback();$txExportacion.Dispose()}
 if($null -ne $escritorPaquete){$escritorPaquete.Dispose()}
 $cnExportacion.Dispose()
}
