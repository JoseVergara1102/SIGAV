param([switch]$SoloCompilar)
$ErrorActionPreference = 'Stop'
$raizTicketera = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$ejecutableTicketera = Join-Path $raizTicketera 'bin/Debug/net10.0/SigavCCV.exe'
$proyectoTicketera = Join-Path $raizTicketera 'SigavCCV.csproj'
$instanciasTicketera = @(Get-Process -Name SigavCCV -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $ejecutableTicketera })
foreach ($instanciaTicketera in $instanciasTicketera) {
    Stop-Process -Id $instanciaTicketera.Id
    if (-not $instanciaTicketera.WaitForExit(10000)) { throw 'La instancia local no se detuvo.' }
}
& dotnet build $proyectoTicketera --no-restore
if ($LASTEXITCODE -ne 0) { throw 'La compilación falló; revisa la salida antes de iniciar la aplicación.' }
if ($SoloCompilar) {
    Write-Output 'Compilación verificada. La aplicación queda detenida para ejecutarla desde Visual Studio.'
    return
}
$salidaTicketera = Join-Path $raizTicketera 'artifacts'
[void][IO.Directory]::CreateDirectory($salidaTicketera)
$inicioTicketera = Start-Process -FilePath $ejecutableTicketera -ArgumentList @('--environment', 'Development', '--urls', 'https://localhost:7225;http://localhost:5153') -WorkingDirectory $raizTicketera -WindowStyle Hidden -RedirectStandardOutput (Join-Path $salidaTicketera 'ticketera-local.log') -RedirectStandardError (Join-Path $salidaTicketera 'ticketera-local-error.log') -PassThru
Write-Output "Aplicación local actualizada. PID: $($inicioTicketera.Id). HTTP: 5153; HTTPS: 7225."
