param([switch]$SinCompilar)
$ErrorActionPreference = 'Stop'
$rutaWeb = Join-Path $PSScriptRoot 'SOFT_TALLER'
$rutaApi = Join-Path (Split-Path -Parent $rutaWeb) 'API_TALLER'
if (-not (Test-Path -LiteralPath (Join-Path $rutaApi 'API_TALLER.csproj'))) { throw 'No se encontró el proyecto API_TALLER junto a SOFT_TALLER.' }
if (-not $SinCompilar) {
    dotnet build (Join-Path $PSScriptRoot 'TALLER_RIOS.slnx') --verbosity minimal
    if ($LASTEXITCODE -ne 0) { throw 'No se pudo compilar la solución.' }
}
$registros = Join-Path $rutaWeb 'Registros'
New-Item -ItemType Directory -Path $registros -Force | Out-Null
$procesos = @()
$entornoAnterior = $env:ASPNETCORE_ENVIRONMENT
$env:ASPNETCORE_ENVIRONMENT = 'Development'
foreach ($servicio in @(@{Nombre='API_TALLER';Ruta=$rutaApi;Puerto=5023},@{Nombre='SOFT_TALLER';Ruta=$rutaWeb;Puerto=5022})) {
    if (Get-NetTCPConnection -LocalPort $servicio.Puerto -State Listen -ErrorAction SilentlyContinue) {
        Write-Host "El puerto $($servicio.Puerto) está ocupado; no se ha iniciado $($servicio.Nombre)."
        continue
    }
    $ensamblado = Join-Path $servicio.Ruta "bin\Debug\net10.0\$($servicio.Nombre).dll"
    if (-not (Test-Path -LiteralPath $ensamblado)) { throw "Falta compilar $($servicio.Nombre)." }
    $proceso = Start-Process -FilePath (Get-Command dotnet).Source -ArgumentList @(('"' + $ensamblado + '"'),'--urls',"http://127.0.0.1:$($servicio.Puerto)") -WorkingDirectory $servicio.Ruta -WindowStyle Hidden -RedirectStandardOutput (Join-Path $registros "$($servicio.Nombre).salida.log") -RedirectStandardError (Join-Path $registros "$($servicio.Nombre).errores.log") -PassThru
    $procesos += [PSCustomObject]@{Servicio=$servicio.Nombre;IdentificadorProceso=$proceso.Id;Puerto=$servicio.Puerto}
}
if ($procesos.Count -gt 0) { $procesos | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $registros 'procesos.json') -Encoding UTF8 }
$env:ASPNETCORE_ENVIRONMENT = $entornoAnterior
Write-Host 'Taller Ríos: http://localhost:5022'
Write-Host 'La clave del asistente se configura únicamente en API_TALLER.'
