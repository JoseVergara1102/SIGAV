$ErrorActionPreference = 'Stop'
$configAccesos = Get-Content -LiteralPath (Join-Path $PSScriptRoot '../appsettings.Development.json') -Raw | ConvertFrom-Json
$conexionAccesos = [System.Data.SqlClient.SqlConnection]::new(($configAccesos.ConnectionStrings.SigavSeguridadContext -replace 'Encrypt=Optional','Encrypt=False'))
try {
 $conexionAccesos.Open()
 $comandoAccesos = $conexionAccesos.CreateCommand()
 $comandoAccesos.CommandTimeout = 60
 $comandoAccesos.CommandText = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'Compartir-AccesosTalentoUsuario.sql'))
 $datosAccesos = [System.Data.DataSet]::new()
 $adaptadorAccesos = [System.Data.SqlClient.SqlDataAdapter]::new($comandoAccesos)
 [void]$adaptadorAccesos.Fill($datosAccesos)
 foreach($tablaAccesos in $datosAccesos.Tables){$tablaAccesos | Format-Table -AutoSize | Out-String -Width 180 | Write-Output}
} finally { $conexionAccesos.Dispose() }
