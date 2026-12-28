param([string]$Root=(Join-Path $PSScriptRoot '../..'))
$ErrorActionPreference='Stop'
$configConceptos=Get-Content (Join-Path $Root 'appsettings.Development.json') -Raw | ConvertFrom-Json
$conexionConceptos=$configConceptos.ConnectionStrings.SigavSeguridadContext -replace 'Encrypt=Mandatory','Encrypt=True' -replace 'Encrypt=Optional','Encrypt=False'
$cnConceptos=New-Object System.Data.SqlClient.SqlConnection($conexionConceptos)
$cnConceptos.Open()
function ConsultarConceptos([string]$Sql){
    $comando=$cnConceptos.CreateCommand();$comando.CommandText=$Sql;$comando.CommandTimeout=120
    $adaptador=New-Object System.Data.SqlClient.SqlDataAdapter($comando)
    $datos=New-Object System.Data.DataSet
    try{[void]$adaptador.Fill($datos);return ,$datos}finally{$adaptador.Dispose();$comando.Dispose()}
}
function ComprobarConceptos([bool]$Condicion,[string]$Mensaje){if(!$Condicion){throw $Mensaje};Write-Output "OK: $Mensaje"}
try{
    $previo=ConsultarConceptos @'
SELECT (SELECT c.* FROM dbo.NmConceptoOrigen fuente CROSS APPLY OPENJSON(fuente.DatosOrigen) WITH(id int,codigo nvarchar(50),nombre nvarchar(150),tipo int,es_salarial bit)c ORDER BY c.id FOR JSON PATH,INCLUDE_NULL_VALUES) Fuente,
 (SELECT n.* FROM dbo.NmConcepto n ORDER BY n.Id FOR JSON PATH,INCLUDE_NULL_VALUES) Destino,
 (SELECT COUNT(*) FROM dbo.NmAuditoria WHERE Entidad=N'NmConcepto' AND Operacion=N'ImportarOrigen') Auditorias,
 (SELECT COUNT(*) FROM dbo.NmReglaCalculo) Reglas;
'@
    $vista=ConsultarConceptos @'
DECLARE @Admin int=(SELECT idCliente FROM SigavSeguridad.dbo.Usuarios WHERE usuario=N'admin');
EXEC dbo.usp_Nm_ImportarConceptosOrigen @UsuarioId=@Admin,@Confirmar=0;
'@
    ComprobarConceptos ($vista.Tables[0].Rows[0].PorIncorporar -eq 0) 'Todos los conceptos del origen tienen correspondencia en SIGAV'
    $repeticion=ConsultarConceptos @'
DECLARE @Admin int=(SELECT idCliente FROM SigavSeguridad.dbo.Usuarios WHERE usuario=N'admin');
EXEC dbo.usp_Nm_ImportarConceptosOrigen @UsuarioId=@Admin,@Confirmar=1;
'@
    ComprobarConceptos ($repeticion.Tables[0].Rows[0].Incorporados -eq 0) 'Repetir la importacion no crea conceptos duplicados'
    $control=ConsultarConceptos @'
SELECT COUNT(*) TotalOrigen,
 SUM(CASE WHEN n.Id IS NULL THEN 1 ELSE 0 END) Faltantes,
 SUM(CASE WHEN n.Codigo<>UPPER(LTRIM(RTRIM(c.codigo))) COLLATE DATABASE_DEFAULT OR n.Nombre<>LTRIM(RTRIM(c.nombre)) COLLATE DATABASE_DEFAULT OR n.Naturaleza<>CASE c.tipo WHEN 1 THEN N'Deduccion' WHEN 2 THEN N'Devengo' END OR n.Salarial<>ISNULL(c.es_salarial,0) THEN 1 ELSE 0 END) Diferencias,
 SUM(CASE WHEN s.DatosOrigen<>fuente.DatosOrigen COLLATE DATABASE_DEFAULT THEN 1 ELSE 0 END) OrigenDistinto,
 SUM(CASE WHEN s.ConceptoId IS NULL OR ISJSON(s.DatosOrigen)<>1 THEN 1 ELSE 0 END) SinReferencia
FROM dbo.NmConceptoOrigen fuente CROSS APPLY OPENJSON(fuente.DatosOrigen) WITH(id int,codigo nvarchar(50),nombre nvarchar(150),tipo int,es_salarial bit)c CROSS APPLY(SELECT (SELECT c.* FOR JSON PATH,WITHOUT_ARRAY_WRAPPER,INCLUDE_NULL_VALUES) DatosActuales) actual LEFT JOIN dbo.NmConcepto n ON n.Codigo=UPPER(LTRIM(RTRIM(c.codigo))) COLLATE DATABASE_DEFAULT LEFT JOIN dbo.NmConceptoOrigen s ON s.OrigenId=c.id AND s.ConceptoId=n.Id;
SELECT (SELECT c.* FROM dbo.NmConceptoOrigen fuente CROSS APPLY OPENJSON(fuente.DatosOrigen) WITH(id int,codigo nvarchar(50),nombre nvarchar(150),tipo int,es_salarial bit)c ORDER BY c.id FOR JSON PATH,INCLUDE_NULL_VALUES) Fuente,
 (SELECT n.* FROM dbo.NmConcepto n ORDER BY n.Id FOR JSON PATH,INCLUDE_NULL_VALUES) Destino,
 (SELECT COUNT(*) FROM dbo.NmAuditoria WHERE Entidad=N'NmConcepto' AND Operacion=N'ImportarOrigen') Auditorias,
 (SELECT COUNT(*) FROM dbo.NmReglaCalculo) Reglas;
SELECT COUNT(*) SinTraza FROM dbo.NmConceptoOrigen s WHERE s.CreadoEnSigav=1 AND (
 NOT EXISTS(SELECT 1 FROM dbo.NmAuditoria a WHERE a.Entidad=N'NmConcepto' AND a.RegistroId=s.ConceptoId AND a.Operacion=N'ImportarOrigen') OR
 NOT EXISTS(SELECT 1 FROM dbo.NmTrazaProceso t WHERE t.Entidad=N'NmConcepto' AND t.RegistroId=s.ConceptoId AND t.Operacion=N'ImportarOrigen'));
'@
    $fila=$control.Tables[0].Rows[0];$despues=$control.Tables[1].Rows[0]
    ComprobarConceptos ($fila.TotalOrigen -gt 0 -and $fila.Faltantes -eq 0 -and $fila.Diferencias -eq 0) 'Codigos, nombres, naturaleza e indicador salarial coinciden con ORIGEN'
    ComprobarConceptos ($fila.OrigenDistinto -eq 0 -and $fila.SinReferencia -eq 0) 'Configuracion y formulas originales conservadas completas como referencia'
    ComprobarConceptos ($control.Tables[2].Rows[0].SinTraza -eq 0) 'Cada concepto nuevo conserva auditoria y trazabilidad'
    ComprobarConceptos ($previo.Tables[0].Rows[0].Fuente -ceq $despues.Fuente) 'El catalogo de ORIGEN permanece sin modificaciones'
    ComprobarConceptos ($previo.Tables[0].Rows[0].Destino -ceq $despues.Destino -and $previo.Tables[0].Rows[0].Auditorias -eq $despues.Auditorias) 'El reintento conserva datos y no duplica eventos de auditoria'
    ComprobarConceptos ($previo.Tables[0].Rows[0].Reglas -eq $despues.Reglas) 'La importacion no genera reglas de calculo'
    $rechazado=$false
    try{[void](ConsultarConceptos 'EXEC dbo.usp_Nm_ImportarConceptosOrigen @UsuarioId=0,@Confirmar=1;')}catch{
        $errorSql=$_.Exception
        while($errorSql.InnerException){$errorSql=$errorSql.InnerException}
        if($errorSql -is [System.Data.SqlClient.SqlException] -and $errorSql.Number -eq 51001){$rechazado=$true}else{throw}
    }
    ComprobarConceptos $rechazado 'El procedimiento exige usuario y permisos autorizados'
    Write-Output "RESULTADO: $($fila.TotalOrigen) conceptos verificados en SIGAV Nomina."
}finally{$cnConceptos.Dispose()}
