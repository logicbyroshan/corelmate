param()

$ErrorActionPreference = 'SilentlyContinue'
$dockerGuids = @(
    '{A63F9C4C-64A3-4E91-9AC9-3A15C783D5D7}',
    '{A63F9C4C-64A3-4E91-9AC9-3A15C783D5E4}',
    '{A63F9C4C-64A3-4E91-9AC9-3A15C783D5E5}',
    '{A63F9C4C-64A3-4E91-9AC9-3A15C783D5E6}',
    '{A63F9C4C-64A3-4E91-9AC9-3A15C783D5E7}'
)

Write-Host "Uninstalling CorelMate..." -ForegroundColor Cyan

# 1. COM unregistration
try {
    $app = [System.Runtime.InteropServices.Marshal]::GetActiveObject('CorelDRAW.Application')
    if ($app) {
        foreach ($dg in $dockerGuids) {
            if ($app.FrameWork.IsDockerVisible($dg)) {
                $app.FrameWork.HideDocker($dg)
            }
            $app.FrameWork.RemoveDocker($dg)
        }
        Write-Host "Dockers removed from running CorelDRAW instance." -ForegroundColor Green
    }
}
catch {
    Write-Host "No active CorelDRAW instance found." -ForegroundColor Gray
}

# 2. Remove Programs Addons directory
$progDir = "C:\Program Files\Corel\CorelDRAW Graphics Suite\27\Programs64\Addons\CorelMate"
if (Test-Path $progDir) {
    try {
        Remove-Item $progDir -Recurse -Force
        Write-Host "Removed Programs Addon directory: $progDir" -ForegroundColor Green
    } catch {}
}

# 3. Remove User AppData Addons, GMS macros, and binaries
$appData = [Environment]::GetFolderPath([Environment+SpecialFolder]::ApplicationData)
$drawRoots = Get-ChildItem -Path (Join-Path $appData "Corel") -Filter "Draw" -Recurse -Depth 4 -ErrorAction SilentlyContinue
foreach ($dRoot in $drawRoots) {
    $uAddon = Join-Path $dRoot.FullName "Addons\CorelMate"
    if (Test-Path $uAddon) {
        try {
            Remove-Item $uAddon -Recurse -Force
            Write-Host "Removed User Addon directory: $uAddon" -ForegroundColor Green
        } catch {}
    }

    $gmsFolder = Join-Path $dRoot.FullName "GMS"
    if (Test-Path $gmsFolder) {
        Get-ChildItem -Path $gmsFolder -Filter "CorelMate*" -ErrorAction SilentlyContinue | ForEach-Object {
            try {
                Remove-Item $_.FullName -Force
                Write-Host "Removed GMS file: $($_.FullName)" -ForegroundColor Green
            } catch {}
        }
    }
}

# 4. Remove LocalAppData runtime binaries (preserve user preference text files if desired)
$localAppData = [Environment]::GetFolderPath([Environment+SpecialFolder]::LocalApplicationData)
$localDir = Join-Path $localAppData "CorelMate"
if (Test-Path $localDir) {
    Get-ChildItem -Path $localDir -Include "*.dll","*.exe","*.pdb","*.config" -File -ErrorAction SilentlyContinue | ForEach-Object {
        try {
            Remove-Item $_.FullName -Force
        } catch {}
    }
    Write-Host "Removed LocalAppData binaries in: $localDir" -ForegroundColor Green
}

Write-Host "[OK] CorelMate uninstallation complete." -ForegroundColor Green
