param(
    [string]$Configuration = 'Release',
    [string]$Version = '1.18.1'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$solution = Join-Path $root 'CorelMate.sln'
$outputRoot = Join-Path $root 'artifacts'
$staging = Join-Path $outputRoot "CorelMate-$Version-v19-v28"
$zipPackage = Join-Path $outputRoot "CorelMate-$Version-v19-v28.zip"
$setupExe = Join-Path $outputRoot "CorelMate-$Version-Setup.exe"

$uiOutputDir = Join-Path $root "src\CorelMate.UI\bin\$Configuration\net48"
$coreDll = Join-Path $root "src\CorelMate.Core\bin\$Configuration\netstandard2.0\CorelMate.Core.dll"
$hindiDll = Join-Path $root "src\CorelMate.HindiConverter\bin\$Configuration\netstandard2.0\CorelMate.HindiConverter.dll"
$dialogsExe = Join-Path $root "src\CorelMate.Dialogs\bin\$Configuration\net48\CorelMate.Dialogs.exe"

if (Test-Path $outputRoot) { Remove-Item $outputRoot -Recurse -Force }
New-Item $staging -ItemType Directory -Force | Out-Null

Write-Host "Building CorelMate ($Configuration) with zero debug symbols..." -ForegroundColor Cyan
dotnet restore $solution
if ($LASTEXITCODE -ne 0) { throw 'CorelMate restore failed.' }

dotnet build $solution -c $Configuration --no-restore -p:DebugType=None -p:DebugSymbols=false
if ($LASTEXITCODE -ne 0) { throw 'CorelMate build failed.' }

dotnet run --project (Join-Path $root 'tests\CorelMate.Tests\CorelMate.Tests.csproj') -c $Configuration --no-build
if ($LASTEXITCODE -ne 0) { throw 'CorelMate tests failed.' }

$corelMeetRoot = Join-Path (Split-Path -Parent $root) 'CorelMeet'
$corelMeetCargo = Join-Path $corelMeetRoot 'Cargo.toml'
$corelMeetExe = Join-Path $corelMeetRoot 'target\release\corelmeet.exe'
if (Test-Path $corelMeetCargo) {
    Write-Host 'Building CorelMeet background print-merge worker (Release)...' -ForegroundColor Cyan
    cargo build --release --manifest-path $corelMeetCargo --bin corelmeet
    if ($LASTEXITCODE -ne 0) { throw 'CorelMeet build failed.' }
}

$requiredFiles = @(
    (Join-Path $uiOutputDir 'CorelMate.UI.dll'),
    $coreDll,
    $hindiDll,
    $dialogsExe,
    (Join-Path $root 'assets\gms\CorelMate.gms'),
    (Join-Path $root 'assets\gms\GlobalMacros.gms'),
    (Join-Path $root 'assets\vba\CorelMate.bas'),
    (Join-Path $root 'packaging\Install-CorelMate.ps1'),
    (Join-Path $root 'packaging\Install-CorelMate.bat'),
    (Join-Path $root 'packaging\Uninstall-CorelMate.ps1'),
    (Join-Path $root 'packaging\Uninstall-CorelMate.bat')
)

foreach ($file in $requiredFiles) {
    if (-not (Test-Path $file -PathType Leaf)) {
        throw "Required package file missing: $file"
    }
    Copy-Item $file (Join-Path $staging (Split-Path $file -Leaf)) -Force
}
if (Test-Path $corelMeetExe -PathType Leaf) {
    Copy-Item $corelMeetExe (Join-Path $staging 'corelmeet.exe') -Force
}

@"
CorelMate $Version Installer Package
Supported Hosts: CorelDRAW Graphics Suite 2017 (v19) through 2026+ (v28) (32-bit & 64-bit)
Requirement: Windows 10/11 with .NET Framework 4.8+

Included Tools:
- Tools Docker    (Curves | Export | Color | Copy | Images tabs)
- Template Docker (Fields | Split | Merge powered by CorelMeet)
- Hindi Docker    (Unicode / DevLys 010 / Shree Dev 0714 / Shree Lipi / Kruti Dev 010 + English <-> Hindi)

Install:
  Double-click Install-CorelMate.bat (or run CorelMate-$Version-Setup.exe)
  Command line: powershell -ExecutionPolicy Bypass -File .\Install-CorelMate.ps1

Uninstall:
  Double-click Uninstall-CorelMate.bat (or use Windows Installed Apps -> CorelMate)
  Command line: powershell -ExecutionPolicy Bypass -File .\Uninstall-CorelMate.ps1

CorelMate intentionally excludes Corel-owned interop assemblies; CorelDRAW provides them at runtime.
"@ | Set-Content (Join-Path $staging 'README.txt') -Encoding ASCII

# Package safety checks (no Corel interop DLLs, no PDBs/secrets, no developer paths)
$stagedFiles = @(Get-ChildItem $staging -File)
if ($stagedFiles.Name -contains 'Corel.Interop.CorelDRAW.dll' -or $stagedFiles.Name -contains 'Corel.Interop.VGCore.dll') {
    throw 'Corel-owned interop assemblies must not be packaged.'
}
if ($stagedFiles.Name | Where-Object { $_ -match '\.pdb$|\.user$|\.secret|appsettings|local' }) {
    throw 'Development-only or local files detected in package.'
}
$textFiles = $stagedFiles | Where-Object { $_.Extension -in @('.ps1', '.bat', '.txt', '.bas') }
foreach ($tf in $textFiles) {
    $raw = Get-Content $tf.FullName -Raw -ErrorAction Stop
    if ($raw -match 'C:\\Users\\|C:\\Program Files\\') {
        throw "Absolute developer path detected in packaged text file: $($tf.Name)"
    }
}

Compress-Archive -Path (Join-Path $staging '*') -DestinationPath $zipPackage -CompressionLevel Optimal
Write-Host "[OK] Created portable installer ZIP: $zipPackage" -ForegroundColor Green

# Build standalone Setup.exe wrapping the ZIP payload using .NET Framework 4.x csc.exe
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) {
    $csc = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
}

if (Test-Path $csc) {
    $stubCs = Join-Path $root 'packaging\SetupStub.cs'
    & $csc /nologo /target:exe /platform:anycpu /optimize+ "/out:$setupExe" /reference:System.dll /reference:System.IO.Compression.FileSystem.dll "/resource:$zipPackage,CorelMate.Package.zip" $stubCs
    if ($LASTEXITCODE -ne 0) {
        throw 'Failed to compile CorelMate Setup.exe stub.'
    }
    Write-Host "[OK] Created standalone installer EXE: $setupExe" -ForegroundColor Green
} else {
    Write-Warning 'csc.exe not found; skipped Setup.exe creation (ZIP installer is ready).'
}
