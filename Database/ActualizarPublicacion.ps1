[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$ConfigurationPath,
    [string]$ScriptsPath,
    [switch]$Backup
)

$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrWhiteSpace($ScriptsPath)) {
    if ($PSScriptRoot) { $ScriptsPath = $PSScriptRoot }
    elseif ($MyInvocation.MyCommand.Path) { $ScriptsPath = Split-Path -Parent $MyInvocation.MyCommand.Path }
    else { $ScriptsPath = Join-Path (Get-Location) 'Database' }
}
$configuration = Get-Content -LiteralPath $ConfigurationPath -Raw -Encoding UTF8 | ConvertFrom-Json
# System.Data.SqlClient utiliza el valor booleano equivalente al modo Optional.
$connectionText = $configuration.ConnectionStrings.SigavSeguridadContext -replace '(?i)Encrypt=Optional', 'Encrypt=False'
$builder = New-Object System.Data.SqlClient.SqlConnectionStringBuilder($connectionText)
if ($builder.InitialCatalog -ne 'SigavSeguridad') { throw 'La actualización requiere la base SigavSeguridad.' }
$connection = New-Object System.Data.SqlClient.SqlConnection($builder.ConnectionString)
$transaction = $null
try {
    $connection.Open()
    Write-Output ('Destino: {0} / {1}' -f $connection.DataSource, $connection.Database)
    if ($Backup) {
        $backupCommand = $connection.CreateCommand()
        $backupCommand.CommandTimeout = 300
        $backupCommand.CommandText = @'
DECLARE @Directorio nvarchar(4000)=CONVERT(nvarchar(4000),SERVERPROPERTY('InstanceDefaultBackupPath'));
IF @Directorio IS NULL THROW 50001,N'No se encontró el directorio de respaldo de la instancia.',1;
DECLARE @Archivo nvarchar(4000)=@Directorio+CASE WHEN RIGHT(@Directorio,1) IN(N'\',N'/') THEN N'' ELSE N'\' END
 +N'SigavSeguridad_AntesActualizar_'+CONVERT(nvarchar(8),GETDATE(),112)+N'_'+REPLACE(CONVERT(nvarchar(8),GETDATE(),108),N':',N'')+N'_'+CONVERT(nvarchar(36),NEWID())+N'.bak';
BACKUP DATABASE [SigavSeguridad] TO DISK=@Archivo WITH COPY_ONLY,CHECKSUM,COMPRESSION;
RESTORE VERIFYONLY FROM DISK=@Archivo WITH CHECKSUM;
SELECT @Archivo;
'@
        Write-Output ('Respaldo verificado: ' + $backupCommand.ExecuteScalar())
    }
    $files = @(
        'ActualizarCuentasBuscadores.sql',
        'ActualizarResponsableGenerico.sql',
        'IntegrarTicketsTalentoSistemas.sql',
        'MesaServiciosIntegral.sql',
        'MesaServiciosTransversal.sql',
        'ActualizarGestionLaboral.sql',
        'ActualizarSalariosTalento.sql',
        'ActualizarTurnosTalento.sql',
        'ActualizarCorreoTalento.sql',
        'ActualizarComunicacionesTalento.sql',
        'CorreoTalento-Navegacion.sql',
        'ComunicacionesTalento-Navegacion.sql',
        'SalariosTalento-Navegacion.sql',
        'BaseNomina.sql',
        'NominaCompatibilidadPublicacion.sql',
        'NominaMunicipios.sql',
        'NominaOrganizacion.sql',
        'NominaProcesos.sql',
        'NominaPrivada2027.sql',
        'NominaLiquidacion.sql',
        'NominaSalarioMinimo.sql',
        'NominaMensual.sql',
        'NominaGestion.sql',
        'NominaTalento.sql',
        'NominaConceptosOrigen.sql',
        'NominaOrigenRemoto.sql',
        'NominaAutomatizacion.sql',
        'NominaValidacion.sql',
        'NominaContratoFechas.sql',
        'NominaAfiliacionesOrigen.sql',
        'NominaDatosPersonales.sql',
        'NominaOperacion.sql',
        'NominaElectronica.sql',
        'NominaCaptura.sql',
        'NominaEliminacion.sql',
        'NominaTurnos.sql',
        'MaestrosPersonal-Persistencia.sql',
        'ActualizarControlDiarioBackups.sql',
        'FormatosIndicadores.sql',
        'DireccionProyectos.sql',
        'FormatosSistemas.sql',
        'IndicadoresCalidad.sql',
        'FormatosCalidad.sql',
        'GestionDocumentalCalidad.sql',
        'LecturaTurnosExcel.sql',
        'UbicacionesPorArea.sql',
        'ProcedimientosActivoFijo.sql',
        'ProcedimientosSistema.sql'
    )
    foreach ($file in $files) {
        if (-not (Test-Path -LiteralPath (Join-Path $ScriptsPath $file) -PathType Leaf)) { throw "Falta el script $file." }
    }
    $transaction = $connection.BeginTransaction()
    $lockCommand = $connection.CreateCommand()
    $lockCommand.Transaction = $transaction
    $lockCommand.CommandText = "DECLARE @Resultado int; EXEC @Resultado=sys.sp_getapplock @Resource=N'Sigav.ActualizarPublicacion',@LockMode=N'Exclusive',@LockOwner=N'Transaction',@LockTimeout=15000; IF @Resultado<0 THROW 50001,N'Hay otra actualización de SIGAV en curso.',1;"
    [void]$lockCommand.ExecuteNonQuery()
    foreach ($file in $files) {
        $sql = Get-Content -LiteralPath (Join-Path $ScriptsPath $file) -Raw -Encoding UTF8
        foreach ($batch in [regex]::Split($sql, '(?im)^\s*GO\s*$')) {
            if ([string]::IsNullOrWhiteSpace($batch)) { continue }
            $command = $connection.CreateCommand()
            $command.Transaction = $transaction
            $command.CommandTimeout = 300
            $command.CommandText = $batch
            try { [void]$command.ExecuteNonQuery() } catch { throw "Error en ${file}: $($_.Exception.Message)" }
        }
        Write-Output ('Preparado: ' + $file)
    }
    $transaction.Commit()
    $transaction.Dispose()
    $transaction = $null
    Write-Output 'Actualización de publicación confirmada.'
} finally {
    if ($null -ne $transaction) {
        try { $transaction.Rollback() } catch { Write-Warning 'La transacción ya fue revertida por SQL Server.' }
        $transaction.Dispose()
    }
    $connection.Dispose()
}
