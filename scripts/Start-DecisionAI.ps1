param(
    [string]$Model = "jaredpalmer/kev-0.8b",
    [int]$Port = 8000,
    [string]$Device = "cpu",
    [switch]$Background
)

$ErrorActionPreference = "Stop"
$localAppData = [Environment]::GetFolderPath([Environment+SpecialFolder]::LocalApplicationData)
$kevDir = Join-Path $localAppData "CorelMate\kev"

if (-not (Get-Command "uv" -ErrorAction SilentlyContinue)) {
    throw "'uv' is not installed. Install uv or Python 3.12+ first."
}

if (-not (Test-Path (Join-Path $kevDir "pyproject.toml"))) {
    Write-Host "Cloning jaredpalmer/kev into $kevDir..." -ForegroundColor Cyan
    New-Item -ItemType Directory -Path (Split-Path $kevDir -Parent) -Force | Out-Null
    git clone --depth 1 https://github.com/jaredpalmer/kev.git $kevDir
    if ($LASTEXITCODE -ne 0) { throw "Failed to clone jaredpalmer/kev." }
}

Push-Location $kevDir
try {
    $venvPython = Join-Path $kevDir ".venv\Scripts\python.exe"
    if (-not (Test-Path $venvPython)) {
        Write-Host "Syncing Kev serve environment via uv (first-time setup)..." -ForegroundColor Cyan
        uv sync --extra serve --no-dev
        if ($LASTEXITCODE -ne 0) { throw "uv sync failed." }
    }

    $env:KEV_DTYPE = "fp32"
    $env:PYTHONUNBUFFERED = "1"
    $env:HF_HUB_DISABLE_SYMLINKS_WARNING = "1"

    $serveArgs = "-u -m kev.serve --run $Model --device $Device --port $Port"
    if ($Background) {
        $logOut = Join-Path $localAppData "CorelMate\kev-stdout.log"
        $logErr = Join-Path $localAppData "CorelMate\kev-stderr.log"
        Write-Host "Starting local Decision AI server ($Model on http://127.0.0.1:$Port/v1/systemone) in background..." -ForegroundColor Cyan
        $proc = Start-Process -FilePath $venvPython -ArgumentList $serveArgs -WorkingDirectory $kevDir -RedirectStandardOutput $logOut -RedirectStandardError $logErr -WindowStyle Hidden -PassThru
        Write-Host "[OK] Kev server started (PID=$($proc.Id)). Logs: $logOut" -ForegroundColor Green
    } else {
        Write-Host "Starting local Decision AI server ($Model on http://127.0.0.1:$Port/v1/systemone)..." -ForegroundColor Cyan
        & $venvPython -u -m kev.serve --run $Model --device $Device --port $Port
    }
}
finally {
    Pop-Location
}
