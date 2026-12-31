param(
    [switch]$Silent
)

$ErrorActionPreference = 'SilentlyContinue'
$dockerGuids = @(
    '{A63F9C4C-64A3-4E91-9AC9-3A15C783D5D7}',
    '{A63F9C4C-64A3-4E91-9AC9-3A15C783D5E4}',
    '{A63F9C4C-64A3-4E91-9AC9-3A15C783D5E5}',
    '{A63F9C4C-64A3-4E91-9AC9-3A15C783D5E6}',
    '{A63F9C4C-64A3-4E91-9AC9-3A15C783D5E7}'
)

Write-Host '=== Uninstalling CorelMate ===' -ForegroundColor Cyan

# 1. Remove live Dockers if CorelDRAW is running
try {
    $app = [System.Runtime.InteropServices.Marshal]::GetActiveObject('CorelDRAW.Application')
    if ($app) {
        foreach ($dg in $dockerGuids) {
            if ($app.FrameWork.IsDockerVisible($dg)) { $app.FrameWork.HideDocker($dg) }
            $app.FrameWork.RemoveDocker($dg)
        }
        Write-Host '  [OK] Unregistered Dockers from active CorelDRAW session.' -ForegroundColor Green
    }
} catch {}

# 2. Remove Program Files Addons\CorelMate across all CorelDRAW suites (v19-v28)
$progRoots = @(
    [Environment]::GetFolderPath([Environment+SpecialFolder]::ProgramFiles),
    [Environment]::GetFolderPath([Environment+SpecialFolder]::ProgramFilesX86)
) | Where-Object { $_ -and (Test-Path $_) } | Select-Object -Unique

foreach ($pf in $progRoots) {
    $corelBase = Join-Path $pf 'Corel'
    if (Test-Path $corelBase) {
        Get-ChildItem -Path $corelBase -Filter 'Addons' -Directory -Recurse -Depth 3 -ErrorAction SilentlyContinue | ForEach-Object {
            $cmAddon = Join-Path $_.FullName 'CorelMate'
            if (Test-Path $cmAddon) {
                Remove-Item -Path $cmAddon -Recurse -Force -ErrorAction SilentlyContinue
                Write-Host "  [OK] Removed Program Addon: $cmAddon" -ForegroundColor Green
            }
        }
    }
}

# 3. Remove User AppData Addons and GMS files across all CorelDRAW versions
$appData = [Environment]::GetFolderPath([Environment+SpecialFolder]::ApplicationData)
$corelAppData = Join-Path $appData 'Corel'
if (Test-Path $corelAppData) {
    $drawRoots = Get-ChildItem -Path $corelAppData -Filter 'Draw' -Directory -Recurse -Depth 4 -ErrorAction SilentlyContinue
    foreach ($dRoot in $drawRoots) {
        $uAddon = Join-Path $dRoot.FullName 'Addons\CorelMate'
        if (Test-Path $uAddon) {
            Remove-Item -Path $uAddon -Recurse -Force -ErrorAction SilentlyContinue
            Write-Host "  [OK] Removed User Addon: $uAddon" -ForegroundColor Green
        }
        $gmsDir = Join-Path $dRoot.FullName 'GMS'
        if (Test-Path $gmsDir) {
            Get-ChildItem -Path $gmsDir -Filter 'CorelMate*' -ErrorAction SilentlyContinue | ForEach-Object {
                Remove-Item -Path $_.FullName -Force -ErrorAction SilentlyContinue
                Write-Host "  [OK] Removed GMS file: $($_.FullName)" -ForegroundColor Green
            }
        }
    }
}

# 4. Remove LocalAppData binaries and Apps & Features registry key
$localAppData = [Environment]::GetFolderPath([Environment+SpecialFolder]::LocalApplicationData)
Get-Process -Name 'corelmeet' -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
$localMeetDir = Join-Path $localAppData 'CorelMeet'
if (Test-Path $localMeetDir) {
    Remove-Item -Path $localMeetDir -Recurse -Force -ErrorAction SilentlyContinue
}
$localDir = Join-Path $localAppData 'CorelMate'
if (Test-Path $localDir) {
    Get-ChildItem -Path $localDir -Include '*.dll','*.exe','*.pdb','*.config','Uninstall-CorelMate.*' -File -ErrorAction SilentlyContinue | ForEach-Object {
        Remove-Item -Path $_.FullName -Force -ErrorAction SilentlyContinue
    }
    Write-Host "  [OK] Cleaned LocalAppData binaries in: $localDir" -ForegroundColor Green
}

$uninstRegPath = 'Registry::HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Uninstall\CorelMate'
if (Test-Path $uninstRegPath) {
    Remove-Item -Path $uninstRegPath -Force -ErrorAction SilentlyContinue
}

Write-Host '[OK] CorelMate uninstallation complete.' -ForegroundColor Green
