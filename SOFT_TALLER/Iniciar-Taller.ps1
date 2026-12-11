param([switch]$SinCompilar)

$ErrorActionPreference = 'Stop'
$rutaWeb = $PSScriptRoot
$puerto = 5022
$red = [System.Net.NetworkInformation.IPGlobalProperties]::GetIPGlobalProperties()
if ($puerto -in $red.GetActiveTcpListeners().Port) {
    Write-Host "El puerto $puerto está ocupado; no se ha iniciado SOFT_TALLER."
    return
}

$dotnet = (Get-Command dotnet).Source
if (-not $SinCompilar) {
    & $dotnet build (Join-Path $rutaWeb 'SOFT_TALLER.slnx') --verbosity minimal
    if ($LASTEXITCODE -ne 0) { throw 'No se pudo compilar la solución.' }
}

$ensamblado = Join-Path $rutaWeb 'bin\Debug\net10.0\SOFT_TALLER.dll'
if (-not (Test-Path -LiteralPath $ensamblado)) { throw 'Falta compilar SOFT_TALLER.' }

$registros = Join-Path $rutaWeb 'Registros'
New-Item -ItemType Directory -Path $registros -Force | Out-Null
$proceso = Start-Process -FilePath $dotnet `
    -ArgumentList @(('"' + $ensamblado + '"'), '--urls', "http://127.0.0.1:$puerto", '--environment', 'Development') `
    -WorkingDirectory $rutaWeb -WindowStyle Hidden -PassThru `
    -RedirectStandardOutput (Join-Path $registros 'SOFT_TALLER.salida.log') `
    -RedirectStandardError (Join-Path $registros 'SOFT_TALLER.errores.log')
[PSCustomObject]@{
    Servicio = 'SOFT_TALLER'
    IdentificadorProceso = $proceso.Id
    Puerto = $puerto
} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $registros 'procesos.json') -Encoding UTF8
Write-Host "Taller Ríos: http://localhost:$puerto"
