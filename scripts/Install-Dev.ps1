param(
    [string]$Configuration = 'Release',
    [string]$TargetVersion = ''
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$solution = Join-Path $root 'CorelMate.sln'
$uiOutputDir = Join-Path $root "src\CorelMate.UI\bin\$Configuration\net48"
$uiAssembly = Join-Path $uiOutputDir "CorelMate.UI.dll"
$coreAssembly = Join-Path $root "src\CorelMate.Core\bin\$Configuration\netstandard2.0\CorelMate.Core.dll"
$hindiAssembly = Join-Path $root "src\CorelMate.HindiConverter\bin\$Configuration\netstandard2.0\CorelMate.HindiConverter.dll"
$dialogsOutputDir = Join-Path $root "src\CorelMate.Dialogs\bin\$Configuration\net48"
$dialogsExe = Join-Path $dialogsOutputDir "CorelMate.Dialogs.exe"

Write-Host "Building CorelMate ($Configuration)..." -ForegroundColor Cyan
dotnet build $solution -c $Configuration
if ($LASTEXITCODE -ne 0) { throw "CorelMate build failed." }

Write-Host "Detecting installed CorelDRAW suites (2017 to 2026)..." -ForegroundColor Cyan
$installations = @()
$regPaths = @(
    "Registry::HKEY_LOCAL_MACHINE\SOFTWARE\Corel\CorelDRAW\*",
    "Registry::HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Corel\CorelDRAW\*"
)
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
                    Executable = Join-Path $progDir "CorelDRW.exe"
                }
            }
        }
    }
}

if ($installations.Count -eq 0) {
    $progFiles = [Environment]::GetFolderPath([Environment+SpecialFolder]::ProgramFiles)
    $defaultProgDir = Join-Path $progFiles "Corel\CorelDRAW Graphics Suite\27\Programs64"
    if (Test-Path $defaultProgDir) {
        $installations += [PSCustomObject]@{
            Major = 27
            Version = "27.0"
            ProgramsDir = $defaultProgDir
            Executable = Join-Path $defaultProgDir "CorelDRW.exe"
        }
    }
}

if ($installations.Count -eq 0) {
    throw "No supported CorelDRAW installation found. CorelMate requires CorelDRAW 2017 (v19) or newer."
}

# Select target installation
$selected = $installations | Sort-Object Major -Descending | Select-Object -First 1
if ($TargetVersion) {
    $match = $installations | Where-Object { $_.Major -eq $TargetVersion -or $_.Version -like "*$TargetVersion*" } | Select-Object -First 1
    if ($match) { $selected = $match }
}

Write-Host "Targeting CorelDRAW v$($selected.Major) at '$($selected.ProgramsDir)'" -ForegroundColor Green

# 1. Deploy CorelMate.gms and companion macros
Write-Host "Deploying CorelMate native companion macros into Draw\GMS and GlobalMacros..." -ForegroundColor Cyan
$appData = [Environment]::GetFolderPath([Environment+SpecialFolder]::ApplicationData)

# Deploy precompiled CorelMate.gms directly into all Draw\GMS folders
$srcCorelMateGms = Join-Path $root "assets\gms\CorelMate.gms"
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
$srcGlobalMacros = Join-Path $root "assets\gms\GlobalMacros.gms"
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
        $basFile = Join-Path $root "assets\vba\CorelMate.bas"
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
Write-Host "Deploying CorelMate native UI Addon (UserDraw.xslt), WPF Dockers, and modal UI host..." -ForegroundColor Cyan
Add-Type -Path $coreAssembly
$xsltContent = [CorelMate.Core.CorelWorkspacePatcher]::GenerateUserDrawXslt()

$appData = [Environment]::GetFolderPath([Environment+SpecialFolder]::ApplicationData)
$localAppData = [Environment]::GetFolderPath([Environment+SpecialFolder]::LocalApplicationData)
$userAddonRoots = Get-ChildItem -Path (Join-Path $appData "Corel") -Filter "Draw" -Recurse -Depth 4 -ErrorAction SilentlyContinue
$firstDeployedUi = $uiAssembly
foreach ($dRoot in $userAddonRoots) {
    try {
        $uAddon = Join-Path $dRoot.FullName "Addons\CorelMate"
        if (-not (Test-Path $uAddon)) { New-Item -ItemType Directory -Path $uAddon -Force | Out-Null }
        $deployedUi = Join-Path $uAddon "CorelMate.UI.dll"
        $userXslt = [CorelMate.Core.CorelWorkspacePatcher]::GenerateUserDrawXslt($deployedUi)
        [System.IO.File]::WriteAllBytes((Join-Path $uAddon "Coreldrw.addon"), @())
        [System.IO.File]::WriteAllText((Join-Path $uAddon "UserDraw.xslt"), $userXslt, [System.Text.Encoding]::UTF8)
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
        if (Test-Path $dialogsExe) {
            Copy-Item -Path $dialogsExe -Destination (Join-Path $uAddon "CorelMate.Dialogs.exe") -Force
            Copy-Item -Path $coreAssembly -Destination (Join-Path $uAddon "CorelMate.Core.dll") -Force
            if (Test-Path $hindiAssembly) { Copy-Item -Path $hindiAssembly -Destination (Join-Path $uAddon "CorelMate.HindiConverter.dll") -Force }
            $gmsFolder = Join-Path $dRoot.FullName "GMS"
            if (Test-Path $gmsFolder) {
                Copy-Item -Path $dialogsExe -Destination (Join-Path $gmsFolder "CorelMate.Dialogs.exe") -Force
                Copy-Item -Path $coreAssembly -Destination (Join-Path $gmsFolder "CorelMate.Core.dll") -Force
                if (Test-Path $hindiAssembly) { Copy-Item -Path $hindiAssembly -Destination (Join-Path $gmsFolder "CorelMate.HindiConverter.dll") -Force }
            }
        }
        Write-Host "  [OK] CorelMate Addon, Dockers & modal host deployed to User AppData: $uAddon" -ForegroundColor Green
    } catch {
        $pids = (Get-Process -Name "CorelDRW" -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Id) -join ", "
        Write-Warning "Failed to update '$uAddon': $($_.Exception.Message). Close ALL CorelDRW.exe processes (PIDs: $pids) and re-run Install-Dev.ps1 so updated DLLs take effect."
    }
}

# Fallback assembly location in LocalAppData
try {
    $localModalDir = Join-Path $localAppData "CorelMate"
    if (-not (Test-Path $localModalDir)) { New-Item -ItemType Directory -Path $localModalDir -Force | Out-Null }
    if (Test-Path $uiOutputDir) {
        Get-ChildItem -Path $uiOutputDir -Filter "*.dll" | Where-Object { $_.Name -notlike "Corel.Interop.*" } | ForEach-Object {
            Copy-Item -Path $_.FullName -Destination (Join-Path $localModalDir $_.Name) -Force
        }
    }
    if (Test-Path $dialogsExe) {
        Copy-Item -Path $dialogsExe -Destination (Join-Path $localModalDir "CorelMate.Dialogs.exe") -Force
        Copy-Item -Path $coreAssembly -Destination (Join-Path $localModalDir "CorelMate.Core.dll") -Force
        if (Test-Path $hindiAssembly) { Copy-Item -Path $hindiAssembly -Destination (Join-Path $localModalDir "CorelMate.HindiConverter.dll") -Force }
    }
    Write-Host "  [OK] CorelMate runtime deployed to: $localModalDir" -ForegroundColor Green
} catch {}

# 3. Patch active user workspaces (.cdws) with single-word Navbar menu + Tools, IDCard & Hindi Dockers
$runningCorel = Get-Process -Name "CorelDRW" -ErrorAction SilentlyContinue
if ($runningCorel) {
    Write-Warning "CorelDRAW is currently running! Close CorelDRAW BEFORE patching if workspace changes are not persisted on exit."
}
Write-Host "Patching CorelDRAW workspaces (single-word menus, Tools, IDCard & Hindi Dockers)..." -ForegroundColor Cyan
$patchMsg = ""
[bool]$patched = [CorelMate.Core.CorelWorkspacePatcher]::PatchAllUserWorkspaces("", [ref]$patchMsg)
Write-Host "  $patchMsg" -ForegroundColor $(if ($patched) { "Green" } else { "Yellow" })

# System Addon (if permissions allow)
$addonDir = Join-Path $selected.ProgramsDir "Addons\CorelMate"
try {
    if (-not (Test-Path $addonDir)) { New-Item -ItemType Directory -Path $addonDir -Force | Out-Null }
    $marker = Join-Path $addonDir "Coreldrw.addon"
    if (-not (Test-Path $marker)) { [System.IO.File]::WriteAllBytes($marker, @()) }
    $progXslt = [CorelMate.Core.CorelWorkspacePatcher]::GenerateUserDrawXslt((Join-Path $addonDir "CorelMate.UI.dll"))
    $xslt = Join-Path $addonDir "UserDraw.xslt"
    [System.IO.File]::WriteAllText($xslt, $progXslt, [System.Text.Encoding]::UTF8)
    Write-Host "  [OK] CorelMate Addon deployed to Programs: $addonDir" -ForegroundColor Green
} catch {}

# 4. Update Docker registrations in active CorelDRAW instance if running
try {
    $app = [System.Runtime.InteropServices.Marshal]::GetActiveObject('CorelDRAW.Application')
    if ($app) {
        $legacyDockerGuids = @(
            '{A63F9C4C-64A3-4E91-9AC9-3A15C783D5D7}',
            '{A63F9C4C-64A3-4E91-9AC9-3A15C783D5E6}'
        )
        foreach ($dg in $legacyDockerGuids) {
            try {
                if ($app.FrameWork.IsDockerVisible($dg)) { $app.FrameWork.HideDocker($dg) }
                $app.FrameWork.RemoveDocker($dg)
            } catch {}
        }

        $toolsGuid = [CorelMate.Core.CorelWorkspacePatcher]::ToolsDockerGuid
        $hindiGuid = [CorelMate.Core.CorelWorkspacePatcher]::HindiDockerGuid
        $idCardGuid = [CorelMate.Core.CorelWorkspacePatcher]::IdCardDockerGuid
        try { $app.FrameWork.RemoveDocker($toolsGuid) } catch {}
        try { $app.FrameWork.RemoveDocker($hindiGuid) } catch {}
        try { $app.FrameWork.RemoveDocker($idCardGuid) } catch {}
        if (Test-Path $firstDeployedUi) {
            $app.FrameWork.AddDocker($toolsGuid, [CorelMate.Core.CorelWorkspacePatcher]::ToolsDockerClassName, $firstDeployedUi)
            $app.FrameWork.AddDocker($idCardGuid, [CorelMate.Core.CorelWorkspacePatcher]::IdCardDockerClassName, $firstDeployedUi)
            $app.FrameWork.AddDocker($hindiGuid, [CorelMate.Core.CorelWorkspacePatcher]::HindiDockerClassName, $firstDeployedUi)
            Write-Host "  [OK] Tools, IDCard, and Hindi Dockers registered on active CorelDRAW instance." -ForegroundColor Green
        }
    }
} catch {
    # CorelDRAW not currently running; workspace and addon changes take effect on launch
}

Write-Host "`n=== Installation Complete! ===" -ForegroundColor Green
Write-Host "CorelMate single-word Navbar menu + right-side Dockers installed:" -ForegroundColor Cyan
Write-Host "  CorelMate (Navbar before Help, text-only)" -ForegroundColor White
Write-Host "    -> Tools   (Right-side native Docker: Curves | Export | Color | Copy | Images | Split)" -ForegroundColor White
Write-Host "    -> Template(Right-side native Docker: Fields | Merge via CorelMeet)" -ForegroundColor White
Write-Host "    -> Hindi   (Right-side native Docker: Font Map | English <-> Hindi)" -ForegroundColor White
Write-Host "  (Restart CorelDRAW to load updated workspace Dockers & menus)`n" -ForegroundColor Gray
