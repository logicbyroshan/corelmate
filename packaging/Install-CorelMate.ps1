param(
    [string]$TargetVersion = '',
    [switch]$Silent
)

$ErrorActionPreference = 'Stop'
$rootPath = $PSScriptRoot
if (-not (Test-Path (Join-Path $rootPath 'CorelMate.UI.dll'))) {
    $parent = Split-Path -Parent $PSScriptRoot
    if (Test-Path (Join-Path $parent 'CorelMate.UI.dll')) { $rootPath = $parent }
}

Write-Host '=== CorelMate Installer (CorelDRAW 2017 v19 - 2026+ v28) ===' -ForegroundColor Cyan

# 0. Verify .NET Framework 4.8+
$ndpRelease = 0
try {
    $ndp = Get-ItemProperty -Path 'Registry::HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full' -ErrorAction SilentlyContinue
    if ($ndp -and $ndp.Release) { $ndpRelease = [int]$ndp.Release }
} catch {}
if ($ndpRelease -lt 528040) {
    throw '.NET Framework 4.8 or newer is required (https://dotnet.microsoft.com/download/dotnet-framework/net48).'
}

# 1. Detect all installed CorelDRAW suites (64-bit, 32-bit, Registry + Program Files)
Write-Host 'Detecting CorelDRAW installations (v19 / 2017 to v28 / 2026+)...' -ForegroundColor Cyan
$installations = @()
$seenProgDirs = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::OrdinalIgnoreCase)

function Add-CorelCandidate {
    param([string]$ProgDir, [string]$RegKeyName, [string]$Source)
    if ([string]::IsNullOrWhiteSpace($ProgDir)) { return }
    $cleanDir = $ProgDir.Trim().TrimEnd('\', '/')
    $exePath = Join-Path $cleanDir 'CorelDRW.exe'
    if (-not (Test-Path $exePath -PathType Leaf)) { return }
    if (-not $seenProgDirs.Add($cleanDir)) { return }

    $major = 0
    $verString = ''
    try {
        $fvi = (Get-Item $exePath).VersionInfo
        if ($fvi.ProductMajorPart -gt 0) { $major = [int]$fvi.ProductMajorPart }
        elseif ($fvi.FileMajorPart -gt 0) { $major = [int]$fvi.FileMajorPart }
        $verString = $fvi.ProductVersion
    } catch {}

    if ($major -eq 0 -and $RegKeyName) {
        $parsed = 0.0
        if ([double]::TryParse($RegKeyName, [System.Globalization.CultureInfo]::InvariantCulture, [ref]$parsed)) {
            $major = [int][Math]::Floor($parsed)
            $verString = $RegKeyName
        }
    }

    if ($major -gt 0) {
        $arch = if ($cleanDir -like '*Programs64*') { '64-bit' } else { '32-bit/Default' }
        $script:installations += [PSCustomObject]@{
            Major = $major
            Version = if ($verString) { $verString } else { "$major.0" }
            ProgramsDir = $cleanDir
            Executable = $exePath
            Arch = $arch
            Source = $Source
        }
    }
}

$regPaths = @(
    'Registry::HKEY_LOCAL_MACHINE\SOFTWARE\Corel\CorelDRAW\*',
    'Registry::HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Corel\CorelDRAW\*'
)
foreach ($regPath in $regPaths) {
    Get-ItemProperty -Path $regPath -ErrorAction SilentlyContinue | ForEach-Object {
        $keyName = $_.PSChildName
        Add-CorelCandidate -ProgDir $_.ProgramsDir -RegKeyName $keyName -Source 'Registry(ProgramsDir)'
        foreach ($dirProp in @($_.ConfigDir, $_.DrawDir)) {
            if ($dirProp) {
                $suiteRoot = Split-Path ($dirProp.TrimEnd('\', '/')) -Parent
                if ($suiteRoot) {
                    Add-CorelCandidate -ProgDir (Join-Path $suiteRoot 'Programs64') -RegKeyName $keyName -Source 'Registry(SuiteRoot)'
                    Add-CorelCandidate -ProgDir (Join-Path $suiteRoot 'Programs') -RegKeyName $keyName -Source 'Registry(SuiteRoot)'
                }
            }
        }
    }
}

$progRoots = @(
    [Environment]::GetFolderPath([Environment+SpecialFolder]::ProgramFiles),
    [Environment]::GetFolderPath([Environment+SpecialFolder]::ProgramFilesX86)
) | Where-Object { $_ -and (Test-Path $_) } | Select-Object -Unique

foreach ($pf in $progRoots) {
    $corelBase = Join-Path $pf 'Corel'
    if (Test-Path $corelBase) {
        Get-ChildItem -Path $corelBase -Filter 'CorelDRW.exe' -Recurse -Depth 3 -ErrorAction SilentlyContinue | ForEach-Object {
            Add-CorelCandidate -ProgDir $_.DirectoryName -RegKeyName '' -Source 'ProgramFiles'
        }
    }
}

$supportedInstalls = @($installations | Where-Object { $_.Major -ge 19 -and $_.Major -le 28 } | Sort-Object Major -Descending)
if ($TargetVersion) {
    $supportedInstalls = @($supportedInstalls | Where-Object { $_.Major -eq $TargetVersion -or $_.Version -like "*$TargetVersion*" })
}

$appData = [Environment]::GetFolderPath([Environment+SpecialFolder]::ApplicationData)
$localAppData = [Environment]::GetFolderPath([Environment+SpecialFolder]::LocalApplicationData)
$corelAppDataRoot = Join-Path $appData 'Corel'
$existingDrawRoots = @()
if (Test-Path $corelAppDataRoot) {
    $existingDrawRoots = @(Get-ChildItem -Path $corelAppDataRoot -Filter 'Draw' -Directory -Recurse -Depth 4 -ErrorAction SilentlyContinue)
}

if ($supportedInstalls.Count -eq 0 -and $existingDrawRoots.Count -eq 0) {
    $legacyOnly = @($installations | Where-Object { $_.Major -lt 19 })
    if ($legacyOnly.Count -gt 0) {
        throw "Detected CorelDRAW v$($legacyOnly[0].Major), which is unsupported. CorelMate requires CorelDRAW 2017 (v19) or newer."
    }
    throw 'No CorelDRAW installation (v19 / 2017 or newer) was found on this PC.'
}

foreach ($inst in $supportedInstalls) {
    Write-Host ("  [Found] CorelDRAW v{0} ({1}) at '{2}'" -f $inst.Major, $inst.Arch, $inst.ProgramsDir) -ForegroundColor Green
}

$runningCorel = Get-Process -Name 'CorelDRW' -ErrorAction SilentlyContinue
if ($runningCorel) {
    $pids = ($runningCorel | Select-Object -ExpandProperty Id) -join ', '
    Write-Warning "CorelDRAW is currently running (PIDs: $pids). Close CorelDRAW before/after install so workspace patches are not overwritten on exit and updated DLLs are not locked."
}

# 2. Load CorelWorkspacePatcher and stage runtime paths
$coreDll = Join-Path $rootPath 'CorelMate.Core.dll'
$uiDll = Join-Path $rootPath 'CorelMate.UI.dll'
$hindiDll = Join-Path $rootPath 'CorelMate.HindiConverter.dll'
$dialogsExe = Join-Path $rootPath 'CorelMate.Dialogs.exe'
$srcGms = Join-Path $rootPath 'CorelMate.gms'
$srcGlobalGms = Join-Path $rootPath 'GlobalMacros.gms'
$srcBas = Join-Path $rootPath 'CorelMate.bas'

if (-not (Test-Path $coreDll) -or -not (Test-Path $uiDll)) {
    throw "Missing required CorelMate assemblies in '$rootPath'."
}

Add-Type -Path $coreDll

$runtimePayload = @($uiDll, $coreDll, $hindiDll, $dialogsExe) | Where-Object { Test-Path $_ }

function Deploy-CorelMateToAddonDir {
    param([string]$AddonDir, [string]$UiDllTargetPath)
    if (-not (Test-Path $AddonDir)) { New-Item -ItemType Directory -Path $AddonDir -Force | Out-Null }
    [System.IO.File]::WriteAllBytes((Join-Path $AddonDir 'Coreldrw.addon'), @())
    $xsltContent = [CorelMate.Core.CorelWorkspacePatcher]::GenerateUserDrawXslt($UiDllTargetPath)
    [System.IO.File]::WriteAllText((Join-Path $AddonDir 'UserDraw.xslt'), $xsltContent, [System.Text.Encoding]::UTF8)
    foreach ($f in $runtimePayload) {
        Copy-Item -Path $f -Destination (Join-Path $AddonDir (Split-Path $f -Leaf)) -Force
    }
    if (Test-Path $srcGms) {
        Copy-Item -Path $srcGms -Destination (Join-Path $AddonDir 'CorelMate.gms') -Force
    }
}

# 3. Deploy to User AppData Draw roots (covers v19 / 2017 through v28 / 2026+)
$firstDeployedUi = $uiDll
foreach ($dRoot in $existingDrawRoots) {
    try {
        $gmsFolder = Join-Path $dRoot.FullName 'GMS'
        if (-not (Test-Path $gmsFolder)) { New-Item -ItemType Directory -Path $gmsFolder -Force | Out-Null }
        if (Test-Path $srcGms) {
            Copy-Item -Path $srcGms -Destination (Join-Path $gmsFolder 'CorelMate.gms') -Force
        }
        if (Test-Path $srcGlobalGms) {
            Copy-Item -Path $srcGlobalGms -Destination (Join-Path $gmsFolder 'GlobalMacros.gms') -Force
        }
        foreach ($f in @($dialogsExe, $coreDll, $hindiDll)) {
            if (Test-Path $f) { Copy-Item -Path $f -Destination (Join-Path $gmsFolder (Split-Path $f -Leaf)) -Force }
        }

        $uAddon = Join-Path $dRoot.FullName 'Addons\CorelMate'
        $deployedUi = Join-Path $uAddon 'CorelMate.UI.dll'
        Deploy-CorelMateToAddonDir -AddonDir $uAddon -UiDllTargetPath $deployedUi
        if (Test-Path $deployedUi) { $firstDeployedUi = $deployedUi }
        Write-Host "  [OK] Deployed User Addon + GMS to: $($dRoot.FullName)" -ForegroundColor Green
    } catch {
        Write-Warning "Failed to update '$($dRoot.FullName)': $($_.Exception.Message)"
    }
}

# 4. Deploy to Programs\Addons\CorelMate (if writable) so fresh v19-v28 profiles also receive UserDraw.xslt
foreach ($inst in $supportedInstalls) {
    $progAddonDir = Join-Path $inst.ProgramsDir 'Addons\CorelMate'
    $progUi = Join-Path $progAddonDir 'CorelMate.UI.dll'
    try {
        Deploy-CorelMateToAddonDir -AddonDir $progAddonDir -UiDllTargetPath $progUi
        Write-Host "  [OK] Deployed Program Addon (v$($inst.Major)) to: $progAddonDir" -ForegroundColor Green
    } catch {
        Write-Host "  [Info] Skipped Program Files Addon for v$($inst.Major) (non-admin; User AppData install is active)." -ForegroundColor Gray
    }
}

# 5. Deploy fallback runtime + uninstaller to LocalAppData\CorelMate
$localModalDir = Join-Path $localAppData 'CorelMate'
if (-not (Test-Path $localModalDir)) { New-Item -ItemType Directory -Path $localModalDir -Force | Out-Null }
foreach ($f in $runtimePayload) {
    Copy-Item -Path $f -Destination (Join-Path $localModalDir (Split-Path $f -Leaf)) -Force
}
foreach ($uninstName in @('Uninstall-CorelMate.ps1', 'Uninstall-CorelMate.bat')) {
    $uninstSrc = Join-Path $rootPath $uninstName
    if (Test-Path $uninstSrc) {
        Copy-Item -Path $uninstSrc -Destination (Join-Path $localModalDir $uninstName) -Force
    }
}
Write-Host "  [OK] Runtime & uninstaller staged in: $localModalDir" -ForegroundColor Green

# Register per-user Apps & Features uninstall entry (no elevation required)
try {
    $uninstRegPath = 'Registry::HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Uninstall\CorelMate'
    if (-not (Test-Path $uninstRegPath)) { New-Item -Path $uninstRegPath -Force | Out-Null }
    Set-ItemProperty -Path $uninstRegPath -Name 'DisplayName' -Value 'CorelMate for CorelDRAW (v19-v28)'
    Set-ItemProperty -Path $uninstRegPath -Name 'DisplayVersion' -Value '1.18.1'
    Set-ItemProperty -Path $uninstRegPath -Name 'Publisher' -Value 'CorelMate'
    Set-ItemProperty -Path $uninstRegPath -Name 'InstallLocation' -Value $localModalDir
    Set-ItemProperty -Path $uninstRegPath -Name 'UninstallString' -Value "powershell.exe -NoProfile -ExecutionPolicy Bypass -File `"$(Join-Path $localModalDir 'Uninstall-CorelMate.ps1')`""
    Set-ItemProperty -Path $uninstRegPath -Name 'NoModify' -Value 1 -Type DWord
    Set-ItemProperty -Path $uninstRegPath -Name 'NoRepair' -Value 1 -Type DWord
} catch {}

# 6. Patch all active user .cdws workspaces (v19 - v28)
Write-Host 'Patching CorelDRAW workspaces (.cdws) with Tools, IDCard & Hindi Dockers...' -ForegroundColor Cyan
$patchMsg = ''
[bool]$patched = [CorelMate.Core.CorelWorkspacePatcher]::PatchAllUserWorkspaces('', [ref]$patchMsg)
Write-Host "  $patchMsg" -ForegroundColor $(if ($patched) { 'Green' } else { 'Yellow' })

# 7. If CorelDRAW is running right now, register Dockers & import VBA live
try {
    $app = [System.Runtime.InteropServices.Marshal]::GetActiveObject('CorelDRAW.Application')
    if ($app) {
        if (Test-Path $srcBas) {
            try {
                $app.InitializeVBA()
                foreach ($vp in $app.VBE.VBProjects) {
                    if ($vp.Name -eq 'GlobalMacros' -or $vp.Name -eq 'CorelMate') {
                        foreach ($c in $vp.VBComponents) {
                            if ($c.Name -eq 'CorelMate' -or $c.Name -eq 'Workflows') {
                                $vp.VBComponents.Remove($c)
                                break
                            }
                        }
                        $vp.VBComponents.Import($srcBas) | Out-Null
                    }
                }
            } catch {}
        }

        $legacyGuids = @(
            '{A63F9C4C-64A3-4E91-9AC9-3A15C783D5D7}',
            '{A63F9C4C-64A3-4E91-9AC9-3A15C783D5E6}'
        )
        foreach ($dg in $legacyGuids) {
            try {
                if ($app.FrameWork.IsDockerVisible($dg)) { $app.FrameWork.HideDocker($dg) }
                $app.FrameWork.RemoveDocker($dg)
            } catch {}
        }

        $toolsGuid = [CorelMate.Core.CorelWorkspacePatcher]::ToolsDockerGuid
        $idCardGuid = [CorelMate.Core.CorelWorkspacePatcher]::IdCardDockerGuid
        $hindiGuid = [CorelMate.Core.CorelWorkspacePatcher]::HindiDockerGuid
        foreach ($dg in @($toolsGuid, $idCardGuid, $hindiGuid)) {
            try { $app.FrameWork.RemoveDocker($dg) } catch {}
        }

        if (Test-Path $firstDeployedUi) {
            $app.FrameWork.AddDocker($toolsGuid, [CorelMate.Core.CorelWorkspacePatcher]::ToolsDockerClassName, $firstDeployedUi)
            $app.FrameWork.AddDocker($idCardGuid, [CorelMate.Core.CorelWorkspacePatcher]::IdCardDockerClassName, $firstDeployedUi)
            $app.FrameWork.AddDocker($hindiGuid, [CorelMate.Core.CorelWorkspacePatcher]::HindiDockerClassName, $firstDeployedUi)
            Write-Host '  [OK] Tools, IDCard, and Hindi Dockers registered on active CorelDRAW instance.' -ForegroundColor Green
        }
    }
} catch {}

Write-Host "`n=== CorelMate Installation Complete! ===" -ForegroundColor Green
Write-Host 'CorelMate Navbar menu (before Help) + right-side Dockers:' -ForegroundColor Cyan
Write-Host '  CorelMate -> Tools  (Curves | Export | Color)' -ForegroundColor White
Write-Host '  CorelMate -> IDCard (Template | Split Cards)' -ForegroundColor White
Write-Host '  CorelMate -> Hindi  (Font Map | English <-> Hindi)' -ForegroundColor White
Write-Host 'Restart CorelDRAW if it was open to load all updated menus and Dockers.' -ForegroundColor Gray
