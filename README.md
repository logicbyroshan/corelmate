<p align="center">
	<img src="assets/brand/corelmate-logo.png" alt="CorelMate logo" width="180">
</p>

<h1 align="center">CorelMate</h1>

<p align="center">A Windows-first productivity extension for CorelDRAW.</p>

<p align="center">
	<a href="https://github.com/logicbyroshan/CorelMate"><img src="https://img.shields.io/github/stars/logicbyroshan/CorelMate?style=flat" alt="GitHub stars"></a>
	<a href="https://github.com/logicbyroshan/CorelMate/releases"><img src="https://img.shields.io/github/v/release/logicbyroshan/CorelMate?include_prereleases&label=version" alt="Release version"></a>
	<a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-green.svg" alt="MIT license"></a>
	<a href="https://github.com/logicbyroshan/CorelMate/issues"><img src="https://img.shields.io/github/issues/logicbyroshan/CorelMate" alt="Open issues"></a>
</p>

CorelMate adds focused workflow tools to CorelDRAW while keeping CorelDRAW as the host application. It is built around a streamlined .NET architecture and three native right-side WPF Dockers (`Tools`, `IDCard`, `Hindi`).

## Current Status

CorelMate targets CorelDRAW Graphics Suite 2026 (v27.x) and supports CorelDRAW 2017–2026+ workspace integration.

Currently available:

- **Top Navbar Menu (`CorelMate` before `Help`)**: Single-word `Tools`, `Template`, and `Hindi` Docker toggles (also available in `Window` menu and the right-tray `+` Dockers list).
- **Native Right-Side WPF Dockers (`CorelMate.UI.dll`)**:
  - **`Tools`**: Merged 5-tab Docker (`Curves` | `Export` | `Color` | `Copy` | `Images`) for text-to-curves conversion (Current Page / All Pages / Selection with Group & PowerClip support), **`PRINT PDF`** (600 DPI CMYK) and **`Preview PDF`** (300 DPI image-flattened compressed PDF) with `Current Page`, `All Pages`, or custom **`Range`**, CMYK/RGB conversion (fills, gradients, outlines, bitmaps), 1-click copying of selected shapes/groups across pages (`All`, `Odd`, `Even`, or custom page ranges) with **Full Back**, **Full Front**, or step Z-order, and document/page bitmap inspection (**`Images`**) to inspect DPI + RGB/CMYK modes and batch-resample/convert images.
  - **`Template`**: Template mapping pipeline (`Fields` tab with Left/Center/Right alignment + `@Tag`/`@Photo` controls), multi-card sheet page splitter (`Split` tab), and background **Print Merge (`Merge` tab)** powered by sibling **`CorelMeet`** (`corelmeet.exe`) that preserves all existing template fonts across all languages (including Unicode & DevLys/KrutiDev/ShreeDev Hindi font auto-mapping), reads CSV/XLSX + photos, and opens a multi-page `.cdr` in CorelDRAW with generated text/photos on top (`Merged Fields`) and the template design safely behind (`Background`).
  - **`Hindi`**: Offline bidirectional Hindi font & encoding converter (`Unicode Devanagari`, `DevLys 010`, `Shree Dev 0714`, `Shree Lipi`, `Kruti Dev 010`) plus `English ↔ Hindi` phonetic/Hinglish transliteration with word suggestions and atomic undoable CorelDRAW replacement.
- **Fallback Modal Workflows (`CorelMate.Dialogs.exe` + `CorelMate.gms`)**: Retained for environments without `CorelMate.UI.dll` loaded.
- **Security**: Saved Decision AI API keys are encrypted per-user via Windows DPAPI, TLS 1.2 is enforced, and non-loopback endpoints with API keys require `https://`.

Still limited or unverified:

- Automatic `.addon` startup registration is not verified for `.NET` assemblies on v27.1 (installation patches `_default.cdws` + `UserDraw.xslt` + `CorelMate.gms`).
- Full click-by-click Docker UI validation requires a foreground CorelDRAW session.

## Architecture

```text
CorelDRAW 2026
	|-- Navbar Macros (CorelMate.gms) --> CorelMate.Dialogs.exe --> CorelMate.Core / HindiConverter
	`-- Right-Side Dockers (CorelMate.UI.dll) --------------------> CorelMate.Core / HindiConverter
```

| Project | Responsibility |
|---|---|
| `CorelMate.Core` | Workspace patching, ID Card analyzer, SystemOne schemas & URL validators, modal protocol |
| `CorelMate.HindiConverter` | Offline Hindi encoding converter (`Unicode`, `DevLys 010`, `Shree Dev 0714`, `Shree Lipi`, `Kruti Dev 010`) and `English ↔ Hindi` phonetic engine |
| `CorelMate.UI` | Right-side WPF Dockers (`Tools`, `IDCard`, `Hindi`), late-bound COM bridge, DPAPI secret store, API clients |
| `CorelMate.Dialogs` | Standalone WPF modal dialogs for `Curves`, `Export`, `Color`, and fallback `Hindi` |
| `CorelMate.Tests` | Dependency-free `.NET 10` test suite |

## Requirements

- Windows 10/11 x64
- CorelDRAW Graphics Suite 2026 (v27.1.0.129 tested locally)
- .NET Framework 4.8.1 Developer Pack
- .NET SDK 10.0 or compatible SDK
- PowerShell 5.1 or later

## Build And Test

```powershell
dotnet build .\CorelMate.sln -c Release
dotnet run --project .\tests\CorelMate.Tests\CorelMate.Tests.csproj -c Release
```

## Development Install / Uninstall

```powershell
dotnet build .\CorelMate.sln -c Release
powershell -ExecutionPolicy Bypass -File .\scripts\Install-Dev.ps1
powershell -ExecutionPolicy Bypass -File .\scripts\Uninstall-Dev.ps1
```

## Build Standalone Installer (CorelDRAW v19 / 2017 – v28 / 2026+)

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\Build-Installer.ps1
```

This creates `artifacts\CorelMate-1.18.1-Setup.exe` and `artifacts\CorelMate-1.18.1-v19-v28.zip` supporting both 32-bit and 64-bit CorelDRAW installations from v19 (2017) through v28 (2026+).

Close CorelDRAW before rebuilding/installing if `CorelDRW.exe` has loaded `CorelMate.UI.dll` and locks files in AppData.

## Documentation

- [Development guide and agent rules](AGENTS.md)
- [Contribution guide](CONTRIBUTING.md)
- [Hindi converter matrix](docs/HINDI_CONVERTER.md)
- [Decision AI `/v1/systemone` integration](docs/SYSTEMONE_AI.md)
- [Change history](CHANGELOG.md)

Read the relevant `.agents/` and `.agent-memory/` files before making changes.

## Contributing

Contributions are welcome. Read [CONTRIBUTING.md](CONTRIBUTING.md) first. Never push directly to `main`; use a focused branch, push it, open a PR with `gh pr create`, pass checks/review, and merge through the PR.

## Security

Never commit API keys, credentials, tokens, private keys, local configuration, or user artwork. Report security concerns privately as described in [SECURITY.md](SECURITY.md).

## License

CorelMate is released under the [MIT License](LICENSE). CorelDRAW and its interop assemblies remain property of Corel Corporation; CorelMate does not redistribute Corel-owned interop assemblies.

## Links

- Repository: https://github.com/logicbyroshan/CorelMate
- Issues: https://github.com/logicbyroshan/CorelMate/issues
- Pull requests: https://github.com/logicbyroshan/CorelMate/pulls