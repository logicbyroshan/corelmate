param(
    [string]$TargetVersion = ''
)

$ErrorActionPreference = 'Stop'

Write-Host "=== CorelMate Suite Installer ===" -ForegroundColor Cyan
Write-Host "Detecting CorelDRAW installations (2017-2026)..." -ForegroundColor Cyan

$installations = @()
$regPaths = @("Registry::HKEY_LOCAL_MACHINE\SOFTWARE\Corel\CorelDRAW\*", "Registry::HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Corel\CorelDRAW\*")
foreach ($regPath in $regPaths) {
    Get-ItemProperty -Path $regPath -ErrorAction SilentlyContinue | ForEach-Object {
        $ver = $_.PSChildName
        $progDir = $_.ProgramsDir
        if (-not $progDir -and $_.PluginDir) {
            $progDir = Join-Path (Split-Path $_.PluginDir -Parent) "Programs64"
        }
        if ($progDir -and (Test-Path $progDir)) {
            $major = 0
            if ([double]::TryParse($ver, [ref]$major)) {
                $majorInt = [int][Math]::Floor($major)
                $installations += [PSCustomObject]@{
                    Major = $majorInt
                    Version = $ver
                    ProgramsDir = $progDir
                }
            }
        }
    }
}

if ($installations.Count -eq 0) {
    $progFiles = [Environment]::GetFolderPath([Environment+SpecialFolder]::ProgramFiles)
    $fallback = Join-Path $progFiles "Corel\CorelDRAW Graphics Suite\27\Programs64"
    if (Test-Path $fallback) {
        $installations += [PSCustomObject]@{ Major = 27; Version = "27.0"; ProgramsDir = $fallback }
    }
}

if ($installations.Count -eq 0) {
    throw "No CorelDRAW installation detected. CorelMate requires CorelDRAW 2017 (v19) or newer."
}

$selected = $installations | Sort-Object Major -Descending | Select-Object -First 1
if ($TargetVersion) {
    $match = $installations | Where-Object { $_.Major -eq $TargetVersion -or $_.Version -like "*$TargetVersion*" } | Select-Object -First 1
    if ($match) { $selected = $match }
}

if ($selected.Major -lt 19) {
    throw "CorelDRAW v$($selected.Major) is not supported. CorelMate requires CorelDRAW 2017 (v19) through 2026."
}

Write-Host "Configuring CorelMate for CorelDRAW v$($selected.Major)..." -ForegroundColor Green

$appData = [Environment]::GetFolderPath([Environment+SpecialFolder]::ApplicationData)

# 1. Deploy CorelMate.gms and companion macros
Write-Host "Deploying CorelMate native companion macros into Draw\GMS and GlobalMacros..." -ForegroundColor Cyan
$rootPath = $PSScriptRoot
if (-not (Test-Path (Join-Path $rootPath "assets"))) { $rootPath = Split-Path -Parent $PSScriptRoot }

# Deploy precompiled CorelMate.gms directly into all Draw\GMS folders
$srcCorelMateGms = Join-Path $rootPath "assets\gms\CorelMate.gms"
if (Test-Path $srcCorelMateGms) {
    $drawRoots = Get-ChildItem -Path (Join-Path $appData "Corel") -Filter "Draw" -Recurse -Depth 4 -ErrorAction SilentlyContinue
    foreach ($dRoot in $drawRoots) {
        try {
            $gmsFolder = Join-Path $dRoot.FullName "GMS"
            if (-not (Test-Path $gmsFolder)) { New-Item -ItemType Directory -Path $gmsFolder -Force | Out-Null }
            $destGms = Join-Path $gmsFolder "CorelMate.gms"
            Copy-Item -Path $srcCorelMateGms -Destination $destGms -Force
            Write-Host "  [OK] Deployed CorelMate.gms to: $destGms" -ForegroundColor Green
        } catch {}
    }
}

# Copy pre-compiled GlobalMacros.gms asset
$srcGlobalMacros = Join-Path $rootPath "assets\gms\GlobalMacros.gms"
if (Test-Path $srcGlobalMacros) {
    $drawRoots = Get-ChildItem -Path (Join-Path $appData "Corel") -Filter "Draw" -Recurse -Depth 4 -ErrorAction SilentlyContinue
    foreach ($dRoot in $drawRoots) {
        try {
            $destGm = Join-Path $dRoot.FullName "GlobalMacros.gms"
            Copy-Item -Path $srcGlobalMacros -Destination $destGm -Force
            Write-Host "  [OK] Deployed GlobalMacros.gms to: $destGm" -ForegroundColor Green
        } catch {}
    }
}

# Live VBA import if CorelDRAW is running
try {
    $app = [System.Runtime.InteropServices.Marshal]::GetActiveObject("CorelDRAW.Application")
    if ($app) {
        $app.InitializeVBA()
        $basFile = Join-Path $rootPath "assets\vba\CorelMate.bas"
        if (Test-Path $basFile) {
            foreach ($vp in $app.VBE.VBProjects) {
                if ($vp.Name -eq "GlobalMacros" -or $vp.Name -eq "CorelMate") {
                    foreach ($c in $vp.VBComponents) {
                        if ($c.Name -eq "CorelMate" -or $c.Name -eq "Workflows") {
                            $vp.VBComponents.Remove($c)
                            break
                        }
                    }
                    $vp.VBComponents.Import($basFile) | Out-Null
                    Write-Host "  [OK] Live CorelMate VBA module imported into active $($vp.Name) project" -ForegroundColor Green
                }
            }
        }
    }
} catch {}

# 2. Deploy UserDraw.xslt Addon, WPF Dockers, and CorelMate.Dialogs modal host
$coreDll = Join-Path $PSScriptRoot "CorelMate.Core.dll"
if (-not (Test-Path $coreDll)) { $coreDll = Join-Path (Split-Path -Parent $PSScriptRoot) "src\CorelMate.Core\bin\Release\netstandard2.0\CorelMate.Core.dll" }
$hostDll = Join-Path $PSScriptRoot "CorelMate.Host.dll"
if (-not (Test-Path $hostDll)) { $hostDll = Join-Path (Split-Path -Parent $PSScriptRoot) "src\CorelMate.Host\bin\Release\net48\CorelMate.Host.dll" }
$uiOutputDir = Join-Path (Split-Path -Parent $PSScriptRoot) "src\CorelMate.UI\bin\Release\net48"
if (-not (Test-Path $uiOutputDir)) { $uiOutputDir = $PSScriptRoot }

$dialogsExe = Join-Path $PSScriptRoot "CorelMate.Dialogs.exe"
if (-not (Test-Path $dialogsExe)) { $dialogsExe = Join-Path (Split-Path -Parent $PSScriptRoot) "src\CorelMate.Dialogs\bin\Release\net48\CorelMate.Dialogs.exe" }
$hindiDll = Join-Path $PSScriptRoot "CorelMate.HindiConverter.dll"
if (-not (Test-Path $hindiDll)) { $hindiDll = Join-Path (Split-Path -Parent $PSScriptRoot) "src\CorelMate.HindiConverter\bin\Release\netstandard2.0\CorelMate.HindiConverter.dll" }
$localAppData = [Environment]::GetFolderPath([Environment+SpecialFolder]::LocalApplicationData)

if ((Test-Path $coreDll) -and (Test-Path $hostDll)) {
    Add-Type -Path $coreDll
    Add-Type -Path $hostDll
    $xsltContent = [CorelMate.Host.CorelMenuIntegration]::GenerateUserDrawXslt()
} else {
    Write-Warning "CorelMate assemblies not found beside installer. Manual workspace restart may be required."
}

$firstDeployedUi = ""
if ($xsltContent) {
    Write-Host "Deploying CorelMate native UI Addon (UserDraw.xslt), WPF Dockers, and modal host..." -ForegroundColor Cyan
    $userAddonRoots = Get-ChildItem -Path (Join-Path $appData "Corel") -Filter "Draw" -Recurse -Depth 4 -ErrorAction SilentlyContinue
    foreach ($dRoot in $userAddonRoots) {
        try {
            $uAddon = Join-Path $dRoot.FullName "Addons\CorelMate"
            if (-not (Test-Path $uAddon)) { New-Item -ItemType Directory -Path $uAddon -Force | Out-Null }
            [System.IO.File]::WriteAllBytes((Join-Path $uAddon "Coreldrw.addon"), @())
            [System.IO.File]::WriteAllText((Join-Path $uAddon "UserDraw.xslt"), $xsltContent, [System.Text.Encoding]::UTF8)
            if (Test-Path $srcCorelMateGms) {
                Copy-Item -Path $srcCorelMateGms -Destination (Join-Path $uAddon "CorelMate.gms") -Force
            }
            if (Test-Path $uiOutputDir) {
                Get-ChildItem -Path $uiOutputDir -Filter "*.dll" | Where-Object { $_.Name -notlike "Corel.Interop.*" } | ForEach-Object {
                    Copy-Item -Path $_.FullName -Destination (Join-Path $uAddon $_.Name) -Force
                }
                $deployedUi = Join-Path $uAddon "CorelMate.UI.dll"
                if (Test-Path $deployedUi) { $firstDeployedUi = $deployedUi }
            }
            if ((Test-Path $dialogsExe) -and (Test-Path $coreDll)) {
                Copy-Item -Path $dialogsExe -Destination (Join-Path $uAddon "CorelMate.Dialogs.exe") -Force
                Copy-Item -Path $coreDll -Destination (Join-Path $uAddon "CorelMate.Core.dll") -Force
                if (Test-Path $hindiDll) { Copy-Item -Path $hindiDll -Destination (Join-Path $uAddon "CorelMate.HindiConverter.dll") -Force }
                $gmsFolder = Join-Path $dRoot.FullName "GMS"
                if (Test-Path $gmsFolder) {
                    Copy-Item -Path $dialogsExe -Destination (Join-Path $gmsFolder "CorelMate.Dialogs.exe") -Force
                    Copy-Item -Path $coreDll -Destination (Join-Path $gmsFolder "CorelMate.Core.dll") -Force
                    if (Test-Path $hindiDll) { Copy-Item -Path $hindiDll -Destination (Join-Path $gmsFolder "CorelMate.HindiConverter.dll") -Force }
                }
            }
            Write-Host "  [OK] CorelMate Addon, Dockers & modal host deployed to User AppData: $uAddon" -ForegroundColor Green
        } catch {
            Write-Warning "Failed to update '$uAddon': $($_.Exception.Message). Close CorelDRAW completely and re-run Install-CorelMate.ps1."
        }
    }

    try {
        $localModalDir = Join-Path $localAppData "CorelMate"
        if (-not (Test-Path $localModalDir)) { New-Item -ItemType Directory -Path $localModalDir -Force | Out-Null }
        if (Test-Path $uiOutputDir) {
            Get-ChildItem -Path $uiOutputDir -Filter "*.dll" | Where-Object { $_.Name -notlike "Corel.Interop.*" } | ForEach-Object {
                Copy-Item -Path $_.FullName -Destination (Join-Path $localModalDir $_.Name) -Force
            }
        }
        if ((Test-Path $dialogsExe) -and (Test-Path $coreDll)) {
            Copy-Item -Path $dialogsExe -Destination (Join-Path $localModalDir "CorelMate.Dialogs.exe") -Force
            Copy-Item -Path $coreDll -Destination (Join-Path $localModalDir "CorelMate.Core.dll") -Force
            if (Test-Path $hindiDll) { Copy-Item -Path $hindiDll -Destination (Join-Path $localModalDir "CorelMate.HindiConverter.dll") -Force }
        }
    } catch {}

    $addonDir = Join-Path $selected.ProgramsDir "Addons\CorelMate"
    try {
        if (-not (Test-Path $addonDir)) { New-Item -ItemType Directory -Path $addonDir -Force | Out-Null }
        $marker = Join-Path $addonDir "Coreldrw.addon"
        if (-not (Test-Path $marker)) { [System.IO.File]::WriteAllBytes($marker, @()) }
        $xslt = Join-Path $addonDir "UserDraw.xslt"
        [System.IO.File]::WriteAllText($xslt, $xsltContent, [System.Text.Encoding]::UTF8)
        Write-Host "  [OK] CorelMate Addon deployed to Programs: $addonDir" -ForegroundColor Green
    } catch {}
}

# 3. Patch active user workspaces (.cdws) with single-word menu items + Hindi & IDCard Dockers
$runningCorel = Get-Process -Name "CorelDRW" -ErrorAction SilentlyContinue
if ($runningCorel) {
    Write-Warning "CorelDRAW is currently running! Close CorelDRAW BEFORE running Install-CorelMate.ps1, otherwise CorelDRAW will overwrite _default.cdws when it exits."
}
Write-Host "Patching CorelDRAW workspaces (single-word menus, Hindi & IDCard Dockers)..." -ForegroundColor Cyan
if ((Test-Path $coreDll) -and (Test-Path $hostDll)) {
    $patchMsg = ""
    [bool]$patched = [CorelMate.Core.CorelWorkspacePatcher]::PatchAllUserWorkspaces("", [ref]$patchMsg)
    Write-Host "  $patchMsg" -ForegroundColor $(if ($patched) { "Green" } else { "Yellow" })
}

# 4. Update Docker registrations if CorelDRAW is running
try {
    $app = [System.Runtime.InteropServices.Marshal]::GetActiveObject('CorelDRAW.Application')
    if ($app) {
        $legacyGuid = '{A63F9C4C-64A3-4E91-9AC9-3A15C783D5D7}'
        try {
            if ($app.FrameWork.IsDockerVisible($legacyGuid)) { $app.FrameWork.HideDocker($legacyGuid) }
            $app.FrameWork.RemoveDocker($legacyGuid)
        } catch {}

        $hindiGuid = [CorelMate.Core.CorelWorkspacePatcher]::HindiDockerGuid
        $idCardGuid = [CorelMate.Core.CorelWorkspacePatcher]::IdCardDockerGuid
        $fontsGuid = [CorelMate.Core.CorelWorkspacePatcher]::FontsDockerGuid
        try { $app.FrameWork.RemoveDocker($hindiGuid) } catch {}
        try { $app.FrameWork.RemoveDocker($idCardGuid) } catch {}
        try { $app.FrameWork.RemoveDocker($fontsGuid) } catch {}
        if ($firstDeployedUi -and (Test-Path $firstDeployedUi)) {
            $app.FrameWork.AddDocker($idCardGuid, [CorelMate.Core.CorelWorkspacePatcher]::IdCardDockerClassName, $firstDeployedUi)
            $app.FrameWork.AddDocker($hindiGuid, [CorelMate.Core.CorelWorkspacePatcher]::HindiDockerClassName, $firstDeployedUi)
            $app.FrameWork.AddDocker($fontsGuid, [CorelMate.Core.CorelWorkspacePatcher]::FontsDockerClassName, $firstDeployedUi)
            Write-Host "  [OK] IDCard, Hindi, and Fonts Dockers registered on active CorelDRAW instance." -ForegroundColor Green
        }
    }
} catch {}

Write-Host "`n=== Installation Complete! ===" -ForegroundColor Green
Write-Host "CorelMate single-word Navbar menu + right-side Dockers installed before Help:" -ForegroundColor Cyan
Write-Host "  CorelMate (Navbar immediately before Help, no icons)" -ForegroundColor White
Write-Host "    -> Curves  (Current Page | All Pages | Selected Objects modal)" -ForegroundColor White
Write-Host "    -> Export  (Print CMYK PDF | ID Card modal)" -ForegroundColor White
Write-Host "    -> Color   (Convert to CMYK | Convert to RGB modal)" -ForegroundColor White
Write-Host "    -> IDCard  (Right-side native Docker drawer)" -ForegroundColor White
Write-Host "    -> Hindi   (Right-side native Docker drawer)" -ForegroundColor White
Write-Host "    -> Fonts   (Google Fonts auto-install + pre-open curve Docker)" -ForegroundColor White
Write-Host "  (Restart CorelDRAW to load updated workspace Dockers & menus)`n" -ForegroundColor Gray
