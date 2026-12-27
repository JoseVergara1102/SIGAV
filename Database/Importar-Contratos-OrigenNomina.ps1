$ErrorActionPreference = 'Stop'
$raiz = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
dotnet run --project (Join-Path $raiz 'SigavCCV.csproj') -- --importar-origen-remoto
if ($LASTEXITCODE -ne 0) { throw 'No se completo la importacion del origen de nomina.' }