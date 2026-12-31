param(
    [string]$TargetVersion = '',
    [switch]$Silent,
    [switch]$CloseCorel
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
        $suiteRoot = Split-Path $cleanDir -Parent
        $script:installations += [PSCustomObject]@{
            Major = $major
            Version = if ($verString) { $verString } else { "$major.0" }
            ProgramsDir = $cleanDir
            SuiteRoot = $suiteRoot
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

# 2. Ensure CorelDRAW is closed before patching .cdws (otherwise CorelDRAW overwrites _default.cdws on exit!)
$runningCorel = @(Get-Process -Name 'CorelDRW' -ErrorAction SilentlyContinue)
if ($runningCorel.Count -gt 0) {
    $pids = ($runningCorel | Select-Object -ExpandProperty Id) -join ', '
    $shouldClose = $CloseCorel.IsPresent
    if (-not $Silent -and -not $shouldClose) {
        Write-Host ''
        Write-Host "CorelDRAW is currently running (PIDs: $pids)." -ForegroundColor Yellow
        Write-Host 'CorelDRAW MUST be closed before installing, otherwise it will overwrite the CorelMate menu when it exits.' -ForegroundColor Yellow
        $ans = Read-Host 'Close CorelDRAW cleanly now? [Y/n]'
        $shouldClose = ([string]::IsNullOrWhiteSpace($ans) -or $ans.Trim().ToLowerInvariant().StartsWith('y'))
    }

    if ($shouldClose) {
        Write-Host 'Closing CorelDRAW cleanly...' -ForegroundColor Cyan
        foreach ($p in $runningCorel) {
            try { [void]$p.CloseMainWindow() } catch {}
        }
        $deadline = (Get-Date).AddSeconds(20)
        while ((Get-Date) -lt $deadline) {
            Start-Sleep -Milliseconds 400
            $still = @(Get-Process -Name 'CorelDRW' -ErrorAction SilentlyContinue)
            if ($still.Count -eq 0) { break }
        }
        $runningCorel = @(Get-Process -Name 'CorelDRW' -ErrorAction SilentlyContinue)
        if ($runningCorel.Count -eq 0) {
            Write-Host '  [OK] CorelDRAW closed cleanly.' -ForegroundColor Green
        } else {
            Write-Warning 'CorelDRAW is still open (save any open work and close CorelDRAW).'
            if (-not $Silent) {
                Read-Host 'Press Enter once CorelDRAW has closed (or Ctrl+C to cancel)' | Out-Null
                $runningCorel = @(Get-Process -Name 'CorelDRW' -ErrorAction SilentlyContinue)
            }
        }
    }
}

# 3. Stop running CorelMeet worker (if any) and load CorelWorkspacePatcher
Get-Process -Name 'corelmeet' -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue

$coreDll = Join-Path $rootPath 'CorelMate.Core.dll'
$uiDll = Join-Path $rootPath 'CorelMate.UI.dll'
$hindiDll = Join-Path $rootPath 'CorelMate.HindiConverter.dll'
$dialogsExe = Join-Path $rootPath 'CorelMate.Dialogs.exe'
$corelMeetExe = Join-Path $rootPath 'corelmeet.exe'
$srcGms = Join-Path $rootPath 'CorelMate.gms'
$srcGlobalGms = Join-Path $rootPath 'GlobalMacros.gms'
$srcBas = Join-Path $rootPath 'CorelMate.bas'

if (-not (Test-Path $coreDll) -or -not (Test-Path $uiDll)) {
    throw "Missing required CorelMate assemblies in '$rootPath'."
}

Add-Type -Path $coreDll
$runtimePayload = @($uiDll, $coreDll, $hindiDll, $dialogsExe, $corelMeetExe) | Where-Object { Test-Path $_ }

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

# 4. Deploy to User AppData Draw roots (covers v19 / 2017 through v28 / 2026+)
$firstDeployedUi = ''
$hadLockedFiles = $false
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

        # Ensure _default.cdws exists if user has not customized workspace yet
        $wsFolder = Join-Path $dRoot.FullName 'Workspace'
        if (-not (Test-Path $wsFolder)) { New-Item -ItemType Directory -Path $wsFolder -Force | Out-Null }
        $defaultCdws = Join-Path $wsFolder '_default.cdws'
        if (-not (Test-Path $defaultCdws)) {
            foreach ($inst in $supportedInstalls) {
                $seedCdws = Join-Path $inst.SuiteRoot 'Draw\Workspace\Default(TM).cdws'
                if (Test-Path $seedCdws) {
                    Copy-Item -Path $seedCdws -Destination $defaultCdws -Force
                    break
                }
            }
        }

        Write-Host "  [OK] Deployed User Addon + GMS to: $($dRoot.FullName)" -ForegroundColor Green
    } catch {
        $hadLockedFiles = $true
        Write-Warning "Failed to update '$($dRoot.FullName)': $($_.Exception.Message)"
    }
}

# 5. Deploy to Programs\Addons\CorelMate (if writable) so fresh v19-v28 profiles also receive UserDraw.xslt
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

# 6. Deploy fallback runtime + uninstaller to LocalAppData\CorelMate (and CorelMeet background worker)
$localModalDir = Join-Path $localAppData 'CorelMate'
if (-not (Test-Path $localModalDir)) { New-Item -ItemType Directory -Path $localModalDir -Force | Out-Null }
foreach ($f in $runtimePayload) {
    Copy-Item -Path $f -Destination (Join-Path $localModalDir (Split-Path $f -Leaf)) -Force
}
if (Test-Path $corelMeetExe) {
    $localMeetDir = Join-Path $localAppData 'CorelMeet'
    if (-not (Test-Path $localMeetDir)) { New-Item -ItemType Directory -Path $localMeetDir -Force | Out-Null }
    Copy-Item -Path $corelMeetExe -Destination (Join-Path $localMeetDir 'corelmeet.exe') -Force
    Write-Host "  [OK] CorelMeet worker staged in: $localMeetDir" -ForegroundColor Green
}
if (-not $firstDeployedUi) {
    $permanentFallbackUi = Join-Path $localModalDir 'CorelMate.UI.dll'
    if (Test-Path $permanentFallbackUi) { $firstDeployedUi = $permanentFallbackUi }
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

# 7. Patch all active Draw .cdws workspaces (v19 - v28) and verify
Write-Host 'Patching CorelDRAW Draw workspaces (.cdws) with Tools, Template & Hindi Dockers...' -ForegroundColor Cyan
$patchMsg = ''
[bool]$patched = [CorelMate.Core.CorelWorkspacePatcher]::PatchAllUserWorkspaces('', [ref]$patchMsg)
Write-Host "  $patchMsg" -ForegroundColor $(if ($patched) { 'Green' } else { 'Yellow' })

foreach ($dRoot in $existingDrawRoots) {
    $defCdws = Join-Path $dRoot.FullName 'Workspace\_default.cdws'
    if (Test-Path $defCdws) {
        $verify = [CorelMate.Core.CorelWorkspacePatcher]::InspectWorkspaceArchive($defCdws)
        Write-Host "  [Verify] $($dRoot.Parent.Name): $verify" -ForegroundColor Cyan
    }
}

# 8. If CorelDRAW is STILL running, try version-specific live COM Docker registration + warn user
$stillRunning = @(Get-Process -Name 'CorelDRW' -ErrorAction SilentlyContinue)
if ($stillRunning.Count -gt 0) {
    $liveRegistered = $false
    $progIds = @()
    try {
        $maj = [int]$stillRunning[0].MainModule.FileVersionInfo.ProductMajorPart
        if ($maj -ge 19) { $progIds += "CorelDRAW.Application.$maj" }
    } catch {}
    $progIds += 'CorelDRAW.Application'

    $app = $null
    foreach ($pidName in $progIds) {
        try {
            $app = [System.Runtime.InteropServices.Marshal]::GetActiveObject($pidName)
            if ($app) { break }
        } catch {}
    }
    if (-not $app) {
        foreach ($pidName in $progIds) {
            try {
                $comType = [Type]::GetTypeFromProgID($pidName)
                if ($comType) {
                    $app = [Activator]::CreateInstance($comType)
                    if ($app) { break }
                }
            } catch {}
        }
    }

    if ($app) {
        try {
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

            if (-not $hadLockedFiles -and $firstDeployedUi -and (Test-Path $firstDeployedUi)) {
                $app.FrameWork.AddDocker($toolsGuid, [CorelMate.Core.CorelWorkspacePatcher]::ToolsDockerClassName, $firstDeployedUi)
                $app.FrameWork.AddDocker($idCardGuid, [CorelMate.Core.CorelWorkspacePatcher]::IdCardDockerClassName, $firstDeployedUi)
                $app.FrameWork.AddDocker($hindiGuid, [CorelMate.Core.CorelWorkspacePatcher]::HindiDockerClassName, $firstDeployedUi)
                $liveRegistered = $true
                Write-Host '  [OK] Tools, Template, and Hindi Dockers registered on active CorelDRAW instance.' -ForegroundColor Green
            } elseif ($hadLockedFiles) {
                Write-Warning 'Skipped live AddDocker because old CorelMate.UI.dll is still locked in memory. Close CorelDRAW and re-run installer.'
            }
        } catch {
            Write-Warning "Live CorelDRAW Docker registration failed: $($_.Exception.Message)"
        }
    }

    if (-not $liveRegistered) {
        Write-Warning 'IMPORTANT: CorelDRAW remained open during setup. Close CorelDRAW completely and re-run this installer once so your workspace saves CorelMate.'
    }
}

Write-Host "`n=== CorelMate Installation Complete! ===" -ForegroundColor Green
Write-Host 'CorelMate Navbar menu (before Help) + right-side Dockers:' -ForegroundColor Cyan
Write-Host '  CorelMate -> Tools    (Curves | Export | Color | Copy | Images)' -ForegroundColor White
Write-Host '  CorelMate -> Template (Fields | Split | Merge via CorelMeet)' -ForegroundColor White
Write-Host '  CorelMate -> Hindi    (Font Map | English <-> Hindi)' -ForegroundColor White
Write-Host 'Open CorelDRAW now (or look under Window -> Dockers -> Tools / Template / Hindi).' -ForegroundColor Gray
