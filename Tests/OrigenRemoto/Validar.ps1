param([string]$Root=(Join-Path $PSScriptRoot '../..'))
$ErrorActionPreference='Stop'
$configOrigen=Get-Content (Join-Path $Root 'appsettings.Development.json') -Raw | ConvertFrom-Json
$cnOrigen=[System.Data.SqlClient.SqlConnection]::new(($configOrigen.ConnectionStrings.SigavSeguridadContext -replace 'Encrypt=Optional','Encrypt=False' -replace 'Encrypt=Mandatory','Encrypt=True'))
$cnOrigen.Open()
function ConsultarOrigen([string]$Sql){
    $cmd=$cnOrigen.CreateCommand();$cmd.CommandText=$Sql;$cmd.CommandTimeout=120
    $adapter=[System.Data.SqlClient.SqlDataAdapter]::new($cmd);$datos=[System.Data.DataSet]::new()
    try{[void]$adapter.Fill($datos);return ,$datos}finally{$adapter.Dispose();$cmd.Dispose()}
}
function VerificarOrigen([bool]$Valor,[string]$Mensaje){if(!$Valor){throw $Mensaje};Write-Output "OK: $Mensaje"}
try{
    $controles=ConsultarOrigen @'
SELECT COUNT(*) ContratosOrigen,SUM(CASE WHEN RegistroId IS NOT NULL THEN 1 ELSE 0 END) Asociados,SUM(CASE WHEN Estado=N'Pendiente' AND Detalle IS NOT NULL THEN 1 ELSE 0 END) Pendientes,
 SUM(CASE WHEN JSON_VALUE(Datos,'$.deshabilitar')=N'0' AND JSON_VALUE(Datos,'$.fecha_liquidacion') IS NULL AND RegistroId IS NULL THEN 1 ELSE 0 END) ActivosSinAsociar
FROM dbo.NmRegistroOrigen WHERE Tabla=N'contratos';
SELECT COUNT(*) Diferencias FROM dbo.NmRegistroOrigen s JOIN dbo.NmContrato c ON c.Id=s.RegistroId
LEFT JOIN dbo.NmRegistroOrigen e ON e.Tabla=N'empleado' AND e.Servidor=s.Servidor AND e.Clave=JSON_VALUE(s.Datos,'$.id_empleado')
WHERE s.Tabla=N'contratos' AND (c.EmpleadoId<>e.RegistroId OR c.Salario<>TRY_CONVERT(decimal(18,4),JSON_VALUE(s.Datos,'$.sueldo_basico')) OR c.HorasMes<>TRY_CONVERT(decimal(18,4),JSON_VALUE(s.Datos,'$.horas_mes')) OR c.TipoSalario<>CASE JSON_VALUE(s.Datos,'$.modalidad_de_remuneracion') WHEN N'1' THEN N'Integral' ELSE N'Ordinario' END OR ISNULL(c.Cuenta,N'')<>ISNULL(JSON_VALUE(s.Datos,'$.cuenta_bancaria'),N'') OR c.Periodicidad<>N'Quincenal');
SELECT COUNT(*) PersonasSinAsociar FROM dbo.NmRegistroOrigen WHERE Tabla=N'empleado' AND RegistroId IS NULL;
SELECT COUNT(*) SinAuditoria FROM dbo.NmRegistroOrigen s WHERE Estado=N'Incorporado' AND RegistroId IS NOT NULL AND (
NOT EXISTS(SELECT 1 FROM dbo.NmAuditoria a WHERE a.Entidad=s.Entidad AND a.RegistroId=s.RegistroId AND a.Operacion=N'ImportarOrigenRemoto') OR
NOT EXISTS(SELECT 1 FROM dbo.NmTrazaProceso a WHERE a.Entidad=s.Entidad AND a.RegistroId=s.RegistroId AND a.Operacion=N'ImportarOrigenRemoto'));
SELECT Tabla,COUNT(*) Registros FROM dbo.NmRegistroOrigen WHERE Tabla IN(N'nomina_empleados_conceptos',N'prestamos_y_libranzas',N'vacaciones_por_empleado',N'saldos_para_liquidacion') GROUP BY Tabla;
SELECT COUNT(*) Inconsistentes FROM dbo.NmRegistroOrigen s JOIN dbo.NmParametroAnual p ON p.Id=s.RegistroId WHERE s.Tabla=N'parametros_anuales' AND (p.Anio<>TRY_CONVERT(int,JSON_VALUE(s.Datos,'$.periodo')) OR p.SalarioMinimo<>TRY_CONVERT(decimal(18,4),JSON_VALUE(s.Datos,'$.salario_minimo')) OR p.AuxilioTransporte<>TRY_CONVERT(decimal(18,4),JSON_VALUE(s.Datos,'$.subsidio_de_transporte')));
'@
    $contratos=$controles.Tables[0].Rows[0]
    VerificarOrigen ($contratos.ContratosOrigen -eq $contratos.Asociados -and $contratos.Pendientes -eq 0) 'Solo se conservan contratos activos, incorporados y sin pendientes historicos'
    $inactivos=ConsultarOrigen @'
SELECT (SELECT COUNT(*) FROM dbo.NmRegistroOrigen WHERE Tabla=N'contratos' AND (ISNULL(JSON_VALUE(Datos,'$.deshabilitar'),N'')<>N'0' OR JSON_VALUE(Datos,'$.fecha_liquidacion') IS NOT NULL)) ReferenciasInactivas,
 (SELECT COUNT(*) FROM dbo.NmContrato c JOIN dbo.NmRegistroOrigen s ON s.Entidad=N'NmContrato' AND s.Tabla=N'contratos' AND s.RegistroId=c.Id WHERE c.Activo=0) ContratosInactivos;
'@
    VerificarOrigen ($inactivos.Tables[0].Rows[0].ReferenciasInactivas -eq 0 -and $inactivos.Tables[0].Rows[0].ContratosInactivos -eq 0) 'No quedan contratos inactivos de ORIGEN en el maestro ni en la consulta importada'
    VerificarOrigen ($contratos.ActivosSinAsociar -eq 0) 'Todos los contratos activos de origen tienen correspondencia operativa'
    VerificarOrigen ($controles.Tables[1].Rows[0].Diferencias -eq 0) 'Salarios, jornadas, tipo salarial, periodicidad, cuentas y empleados coinciden con el origen'
    VerificarOrigen ($controles.Tables[2].Rows[0].PersonasSinAsociar -eq 0) 'Todos los empleados tienen correspondencia en SIGAV'
    VerificarOrigen ($controles.Tables[3].Rows[0].SinAuditoria -eq 0) 'Cada registro operativo nuevo conserva auditoria y traza'
    VerificarOrigen ($controles.Tables[4].Rows.Count -eq 4) 'Historicos de conceptos liquidados, prestamos, vacaciones y acumulados disponibles'
    VerificarOrigen ($controles.Tables[5].Rows[0].Inconsistentes -eq 0) 'Vigencias y valores anuales conservados'
    $sqlEstado=@'
SELECT (SELECT COUNT(*) FROM dbo.NmRegistroOrigen) Archivo,
 (SELECT COUNT(*) FROM dbo.NmAuditoria WHERE Operacion=N'ImportarOrigenRemoto') Auditorias,
 (SELECT c.* FROM dbo.NmContrato c ORDER BY c.Id FOR JSON PATH,INCLUDE_NULL_VALUES) Contratos,
 (SELECT COUNT(*) FROM dbo.NmLiquidacion) Liquidaciones,
 (SELECT COUNT(*) FROM dbo.NmNovedad) Novedades,
 (SELECT COUNT(*) FROM dbo.NmObligacion) Obligaciones,
 (SELECT COUNT(*) FROM dbo.NmReglaCalculo) Reglas;
'@
    $antes=(ConsultarOrigen $sqlEstado).Tables[0].Rows[0]
    [void](ConsultarOrigen @'
DECLARE @Admin int=(SELECT idCliente FROM SigavSeguridad.dbo.Usuarios WHERE usuario=N'admin');
EXEC dbo.usp_Nm_ImportarOrigenRemoto @UsuarioId=@Admin,@Servidor=N'26.1.90.101\SRVCCVC',@Datos=N'[{"Tabla":"contratos","Clave":"TEST-INACTIVO","Datos":{"id":-1,"deshabilitar":1,"fecha_liquidacion":null}}]';
'@)
    $omitido=ConsultarOrigen "SELECT COUNT(*) Total FROM dbo.NmRegistroOrigen WHERE Tabla=N'contratos' AND Clave=N'TEST-INACTIVO';"
    VerificarOrigen ($omitido.Tables[0].Rows[0].Total -eq 0) 'SQL descarta contratos inactivos incluso si llegan en el lote de importacion'
    $repeticion=ConsultarOrigen @'
DECLARE @Admin int=(SELECT idCliente FROM SigavSeguridad.dbo.Usuarios WHERE usuario=N'admin');
EXEC dbo.usp_Nm_ReprocesarOrigenLocal @UsuarioId=@Admin;
'@
    VerificarOrigen ($repeticion.Tables[0].Rows.Count -eq 0) 'Reprocesar no crea duplicados operativos'
    $despues=(ConsultarOrigen $sqlEstado).Tables[0].Rows[0]
    VerificarOrigen ($antes.Archivo -eq $despues.Archivo -and $antes.Auditorias -eq $despues.Auditorias -and $antes.Contratos -ceq $despues.Contratos) 'Se conservan el archivo, los contratos y la auditoria al repetir'
    VerificarOrigen ($antes.Liquidaciones -eq $despues.Liquidaciones -and $antes.Novedades -eq $despues.Novedades -and $antes.Obligaciones -eq $despues.Obligaciones -and $antes.Reglas -eq $despues.Reglas) 'El historico no genera calculos, descuentos, obligaciones ni reglas nuevas'
    $rechazado=$false
    try{[void](ConsultarOrigen 'EXEC dbo.usp_Nm_ConsultarOrigenImportado @UsuarioId=0;')}catch{
        $errorSql=$_.Exception;while($errorSql.InnerException){$errorSql=$errorSql.InnerException}
        if($errorSql -is [System.Data.SqlClient.SqlException] -and $errorSql.Number -eq 51001){$rechazado=$true}else{throw}
    }
    VerificarOrigen $rechazado 'El archivo importado exige permisos de Nomina'
    $codigo=[System.IO.File]::ReadAllText((Join-Path $Root 'Services/Nomina/ImportacionOrigenService.cs'))
    VerificarOrigen ($codigo -notmatch 'CommandText\s*=\s*\$?"\s*(INSERT|UPDATE|DELETE|MERGE|EXEC|ALTER|CREATE|DROP)' -and $codigo.Contains('SELECT t.* FROM dbo.')) 'La extraccion solo envia consultas SELECT al origen'
    VerificarOrigen ($codigo.Contains('WHERE t.deshabilitar=0 AND t.fecha_liquidacion IS NULL')) 'La lectura de ORIGEN filtra contratos activos y sin liquidacion'
    Write-Output "RESULTADO: $($contratos.Asociados) contratos operativos y $($antes.Archivo) registros de referencia verificados."
}finally{$cnOrigen.Dispose()}
