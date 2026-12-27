param(
 [Parameter(Mandatory=$true)][string]$ServidorOrigen,
 [Parameter(Mandatory=$true)][string]$BaseOrigen,
 [Parameter(Mandatory=$true)][string]$Archivo,
 [Parameter(Mandatory=$true)][datetime]$Corte
)
# Utilidad externa de extracción de costos y tiempos de entrega. Solo SELECT; no instala objetos en el origen.
# El corte debe ser el mismo de la carga de existencias vigente.
$ErrorActionPreference='Stop'
$destinoPaquete=[IO.Path]::GetFullPath($Archivo)
if(Test-Path -LiteralPath $destinoPaquete){throw 'El archivo ya existe. Elige otro nombre para conservar la evidencia anterior.'}
[IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($destinoPaquete)) | Out-Null
$conexion=New-Object System.Data.SqlClient.SqlConnectionStringBuilder
$conexion['Data Source']=$ServidorOrigen;$conexion['Initial Catalog']=$BaseOrigen;$conexion['Integrated Security']=$true;$conexion['Encrypt']=$true;$conexion['TrustServerCertificate']=$true;$conexion['ApplicationIntent']='ReadOnly';$conexion['Connect Timeout']=10
$cn=New-Object System.Data.SqlClient.SqlConnection($conexion.ConnectionString);$escritor=$null;$tx=$null
function Nuevo-Comando([string]$consulta){$c=$cn.CreateCommand();$c.Transaction=$tx;$c.CommandTimeout=120;$c.CommandText=$consulta;$null=$c.Parameters.Add('@Corte',[System.Data.SqlDbType]::Date);$c.Parameters['@Corte'].Value=$Corte.Date;return $c}
function Exportar-Filas([string]$nombre,[string]$consulta){
 $lector=(Nuevo-Comando $consulta).ExecuteReader();$n=0
 try{$escritor.Write(',"'+$nombre+'":[');while($lector.Read()){if($n -gt 0){$escritor.Write(',')};$escritor.Write($lector.GetString(0));$n++};$escritor.Write(']')}finally{$lector.Dispose()}
 return $n
}
try{
 $cn.Open();$captura=[DateTimeOffset]::UtcNow
 $tx=$cn.BeginTransaction([System.Data.IsolationLevel]::Snapshot)
 $escritor=New-Object IO.StreamWriter(($destinoPaquete+'.partial'),$false,(New-Object Text.UTF8Encoding($false)))
 $escritor.Write('{"Formato":1,"Origen":"REFERENCIAS_ABASTECIMIENTO","Capturado":"'+$captura.ToString('o')+'","Corte":"'+$Corte.ToString('yyyy-MM-dd')+'"')
 # El costo a una fecha es la suma de los cambios del promedio hasta ese día (mercancía propia).
 $costos=Exportar-Filas 'Costos' "SELECT CONCAT('[',a,',`"',CONVERT(char(10),f,23),'`",',CONVERT(decimal(18,4),SUM(d) OVER(PARTITION BY a ORDER BY f ROWS UNBOUNDED PRECEDING)),']') FROM(SELECT id_articulo a,CONVERT(date,fecha2) f,SUM(ISNULL(costo_promedio_actual,0)-ISNULL(costo_promedio_anterior,0)) d FROM dbo.costo WHERE ISNULL(consignacion,0)=0 AND fecha2 IS NOT NULL GROUP BY id_articulo,CONVERT(date,fecha2))x ORDER BY a,f;"
 $entregas=Exportar-Filas 'Entregas' "SELECT CONCAT('[',e.id,',',d.id_articulo,',',d.id_bodega,',`"',CONVERT(char(10),CONVERT(date,o.fecha),23),'`",`"',CONVERT(char(10),CONVERT(date,e.fecha),23),'`",',CONVERT(decimal(18,4),SUM(d.cantidad)),']') FROM dbo.entrada e JOIN dbo.orden_compra o ON o.id=e.id_orden_compra JOIN dbo.entrada_detalle d ON d.id_entrada=e.id WHERE e.estado=0 AND o.fecha IS NOT NULL AND e.fecha IS NOT NULL GROUP BY e.id,d.id_articulo,d.id_bodega,CONVERT(date,o.fecha),CONVERT(date,e.fecha) ORDER BY e.id,d.id_articulo,d.id_bodega;"
 $valor=(Nuevo-Comando 'WITH s AS(SELECT id_articulo a,SUM(existencia) q FROM dbo.existencia WHERE fecha<=@Corte GROUP BY id_unidad_negocio,id_articulo,id_bodega,id_ubicacion,lote,fecha_vencimiento HAVING SUM(existencia)>0),c AS(SELECT id_articulo a,SUM(ISNULL(costo_promedio_actual,0)-ISNULL(costo_promedio_anterior,0)) v FROM dbo.costo WHERE ISNULL(consignacion,0)=0 AND CONVERT(date,fecha2)<=@Corte GROUP BY id_articulo) SELECT ISNULL(SUM(CONVERT(decimal(28,4),s.q*c.v)),0) FROM s JOIN dbo.articulos a ON a.id=s.a JOIN dbo.grupos g ON g.id=a.id_grupo JOIN dbo.fabricante f ON f.id=a.id_fabricante JOIN c ON c.a=s.a;').ExecuteScalar()
 $tx.Commit();$tx=$null
 $escritor.Write(',"Recuento":{"Costos":'+$costos+',"Entregas":'+$entregas+'},"Control":{"Valor":'+([decimal]$valor).ToString([Globalization.CultureInfo]::InvariantCulture)+'}}')
 $escritor.Dispose();$escritor=$null
 Move-Item -LiteralPath ($destinoPaquete+'.partial') -Destination $destinoPaquete
 [pscustomobject]@{Archivo=$destinoPaquete;Costos=$costos;Entregas=$entregas;Valor=$valor;Corte=$Corte.ToString('yyyy-MM-dd')}
}finally{if($null -ne $tx){$tx.Rollback()};if($null -ne $escritor){$escritor.Dispose()};$cn.Dispose()}
