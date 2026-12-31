param(
 [Parameter(Mandatory=$true)][string]$ServidorOrigen,
 [Parameter(Mandatory=$true)][string]$BaseOrigen,
 [Parameter(Mandatory=$true)][string]$Archivo
)
# Utilidad externa de extracción del historial de compras: órdenes, entradas, remisiones facturadas y devoluciones.
# Solo SELECT; no instala objetos en el origen. No lee los textos libres de los documentos porque pueden identificar pacientes:
# de las devoluciones únicamente se conserva la clase del motivo.
$ErrorActionPreference='Stop'
$destinoPaquete=[IO.Path]::GetFullPath($Archivo)
if(Test-Path -LiteralPath $destinoPaquete){throw 'El archivo ya existe. Elige otro nombre para conservar la evidencia anterior.'}
[IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($destinoPaquete)) | Out-Null
$conexion=New-Object System.Data.SqlClient.SqlConnectionStringBuilder
$conexion['Data Source']=$ServidorOrigen;$conexion['Initial Catalog']=$BaseOrigen;$conexion['Integrated Security']=$true;$conexion['Encrypt']=$true;$conexion['TrustServerCertificate']=$true;$conexion['ApplicationIntent']='ReadOnly';$conexion['Connect Timeout']=10
$cn=New-Object System.Data.SqlClient.SqlConnection($conexion.ConnectionString);$escritor=$null;$tx=$null
$parcial=$destinoPaquete+'.partial'
function Exportar-Filas([string]$nombre,[string]$consulta){
 $c=$cn.CreateCommand();$c.Transaction=$tx;$c.CommandTimeout=120;$c.CommandText=$consulta;$lector=$c.ExecuteReader();$n=0
 try{$escritor.Write(',"'+$nombre+'":[');while($lector.Read()){if($n -gt 0){$escritor.Write(',')};$escritor.Write($lector.GetString(0));$n++};$escritor.Write(']')}finally{$lector.Dispose()}
 return $n
}
function Leer-Valor([string]$consulta){$c=$cn.CreateCommand();$c.Transaction=$tx;$c.CommandTimeout=120;$c.CommandText=$consulta;return ([decimal]$c.ExecuteScalar()).ToString([Globalization.CultureInfo]::InvariantCulture)}
$texto={param($c) "ISNULL('`"'+STRING_ESCAPE(NULLIF(LTRIM(RTRIM($c)),''),'json')+'`"','null')"}
$fecha={param($c) "ISNULL('`"'+CONVERT(char(10),CONVERT(date,$c),23)+'`"','null')"}
try{
 $cn.Open();$captura=[DateTimeOffset]::UtcNow
 $tx=$cn.BeginTransaction([System.Data.IsolationLevel]::Snapshot)
 $escritor=New-Object IO.StreamWriter($parcial,$false,(New-Object Text.UTF8Encoding($false)))
 $escritor.Write('{"Formato":1,"Origen":"HISTORICO_COMPRAS","Capturado":"'+$captura.ToString('o')+'"')
 # Orden: [id, número, fecha, proveedor, estado, fecha de aprobación]
 $n1=Exportar-Filas 'Ordenes' "SELECT CONCAT('[',id,',',$(& $texto 'numero_documento'),',',$(& $fecha 'fecha'),',',id_proveedor,',',estado,',',$(& $fecha 'fecha_aprobacion'),']') FROM dbo.orden_compra ORDER BY id;"
 # Línea de orden: [id, orden, artículo, cantidad, precio, IVA mayor valor, recibido]
 $n2=Exportar-Filas 'OrdenLineas' "SELECT CONCAT('[',id,',',id_orden_compra,',',id_articulo,',',cantidad,',',CONVERT(decimal(18,4),precio_unitario),',',ISNULL(iva_mvc,0),',',ISNULL(total_entregado,0),']') FROM dbo.orden_compra_detalle ORDER BY id;"
 # Entrada: [id, número, fecha, proveedor, orden, factura, fecha factura, vence factura, anulada, es remisión, facturada con]
 $n3=Exportar-Filas 'Entradas' "SELECT CONCAT('[',e.id,',',$(& $texto 'e.numero_documento'),',',$(& $fecha 'e.fecha'),',',e.id_proveedor,',',ISNULL(CONVERT(varchar(12),e.id_orden_compra),'null'),',',$(& $texto 'e.numero_factura'),',',$(& $fecha 'e.fecha_fact'),',',$(& $fecha 'e.fecha_vcto'),',',CASE WHEN e.estado=1 THEN 1 ELSE 0 END,',',CASE WHEN e.id_tipo_factura=11 THEN 1 ELSE 0 END,',',$(& $texto 'f.numero_factura'),']') FROM dbo.entrada e OUTER APPLY(SELECT TOP(1) r.numero_factura FROM dbo.remisiones_factura_detalle d JOIN dbo.remisiones_factura r ON r.id=d.id_remision_factura AND r.estado=0 WHERE d.id_entrada=e.id ORDER BY r.id DESC)f ORDER BY e.id;"
 # Línea de entrada: [id, entrada, artículo, bodega, lote, vence, cantidad, precio, IVA mayor valor, neto]
 $n4=Exportar-Filas 'EntradaLineas' "SELECT CONCAT('[',id,',',id_entrada,',',id_articulo,',',id_bodega,',',$(& $texto 'lote'),',',$(& $fecha 'fecha_vencimiento'),',',cantidad,',',CONVERT(decimal(18,4),precio_unitario),',',ISNULL(iva_mvc,0),',',CONVERT(decimal(18,4),valor_neto),']') FROM dbo.entrada_detalle ORDER BY id;"
 # Devolución: [id, número, fecha, entrada, anulada, clase del motivo]
 $n5=Exportar-Filas 'Devoluciones' "SELECT CONCAT('[',id,',',$(& $texto 'numero_documento'),',',$(& $fecha 'fecha'),',',id_entrada,',',CASE WHEN estado=1 THEN 1 ELSE 0 END,',`"',CASE WHEN detalle LIKE '%AVERI%' OR detalle LIKE '%DA[_]AD%' OR detalle LIKE '%DA'+NCHAR(209)+'AD%' OR detalle LIKE '%MAL ESTADO%' THEN 'AVERIA' WHEN detalle LIKE '%VENC%' THEN 'VENCIMIENTO' WHEN detalle LIKE '%ROTACI%' THEN 'ROTACION' WHEN detalle LIKE '%NEGOC%' THEN 'NEGOCIACION' WHEN detalle LIKE '%RETIRO%' OR detalle LIKE '%ALERTA%' OR detalle LIKE '%SOLICITUD%PROVEEDOR%' THEN 'RETIRO' WHEN detalle LIKE '%PRECIO%' THEN 'PRECIO' WHEN detalle LIKE '%FACTUR%' THEN 'FACTURACION' WHEN detalle LIKE '%INSTITUC%' THEN 'TRASLADO' WHEN detalle LIKE '%ERRAD%' OR detalle LIKE '%EQUIVOC%' THEN 'REFERENCIA' ELSE 'OTRO' END,'`"]') FROM dbo.devolucion WHERE id_entrada IS NOT NULL ORDER BY id;"
 # Línea de devolución: [id, devolución, artículo, bodega, lote, vence, cantidad, neto, IVA mayor valor]
 $n6=Exportar-Filas 'DevolucionLineas' "SELECT CONCAT('[',l.id,',',l.id_devolucion,',',l.id_articulo,',',l.id_bodega,',',$(& $texto 'l.lote'),',',$(& $fecha 'l.fecha_vencimiento'),',',l.cantidad,',',CONVERT(decimal(18,4),l.valor_neto),',',ISNULL(l.iva_mvc,0),']') FROM dbo.devolucion_detalle l JOIN dbo.devolucion d ON d.id=l.id_devolucion AND d.id_entrada IS NOT NULL ORDER BY l.id;"
 $v1=Leer-Valor 'SELECT ISNULL(SUM(CONVERT(decimal(28,4),valor_neto)),0) FROM dbo.entrada_detalle;'
 $v2=Leer-Valor 'SELECT ISNULL(SUM(CONVERT(decimal(28,4),cantidad*precio_unitario)),0) FROM dbo.orden_compra_detalle;'
 $v3=Leer-Valor 'SELECT ISNULL(SUM(CONVERT(decimal(28,4),l.valor_neto)),0) FROM dbo.devolucion_detalle l JOIN dbo.devolucion d ON d.id=l.id_devolucion AND d.id_entrada IS NOT NULL;'
 $tx.Commit();$tx=$null
 $escritor.Write(',"Control":{"Ordenes":'+$n1+',"OrdenLineas":'+$n2+',"Entradas":'+$n3+',"EntradaLineas":'+$n4+',"Devoluciones":'+$n5+',"DevolucionLineas":'+$n6+',"ValorEntradas":'+$v1+',"ValorOrdenes":'+$v2+',"ValorDevoluciones":'+$v3+'}}')
 $escritor.Dispose();$escritor=$null
 Move-Item -LiteralPath $parcial -Destination $destinoPaquete
 [pscustomobject]@{Archivo=$destinoPaquete;Ordenes=$n1;LineasOrden=$n2;Entradas=$n3;LineasEntrada=$n4;Devoluciones=$n5;LineasDevolucion=$n6;ValorEntradas=$v1;ValorOrdenes=$v2;ValorDevoluciones=$v3}
}finally{if($null -ne $tx){$tx.Rollback()};if($null -ne $escritor){$escritor.Dispose()};$cn.Dispose()}
