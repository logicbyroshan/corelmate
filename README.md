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

CorelMate adds focused workflow tools to CorelDRAW while keeping CorelDRAW as the host application. It is built around a streamlined .NET architecture, three native right-side WPF Dockers (`IDCard`, `Hindi`, `Fonts`), and native `CorelMate` navbar modal workflows (`Curves`, `Export`, `Color`).

## Current Status

CorelMate targets CorelDRAW Graphics Suite 2026 (v27.x) and supports CorelDRAW 2017–2026+ workspace integration.

Currently available:

- **Top Navbar Menu (`CorelMate` before `Help`)**: Single-word `Curves`, `Export`, `Color`, `IDCard`, `Hindi`, and `Fonts` entries.
- **Native Right-Side WPF Dockers (`CorelMate.UI.dll`)**:
  - **`IDCard`**: 2-step ID Card template pipeline with ProPanel client field checklist / offline presets, smart layout & photo-slot analyzer, optional `/v1/systemone` Decision AI refinement, interactive missing-field cross-check & canvas insertion, non-destructive Clean/Tagged PDF + PrintFlow v2.0 JSON export, and PrintFlow API upload.
  - **`Hindi`**: Offline bidirectional Hindi font & encoding converter (`Unicode Devanagari`, `DevLys 010`, `Shree Dev 0714`, `Shree Lipi`, `Kruti Dev 010`) plus `English ↔ Hindi` phonetic/Hinglish transliteration with word suggestions and atomic undoable CorelDRAW replacement.
  - **`Fonts`**: Active-document font inventory, pre-open `.cdr` ZIP font scanning, keyless Google Fonts / local folder font installer, and missing-font curving.
- **Modern Modal Workflows (`CorelMate.Dialogs.exe` + `CorelMate.gms`)**: `Curves` (Page / All Pages / Selection), `Export` (CMYK Print PDF / ID Card JSON+PDF), and `Color` (CMYK / RGB).
- **Security**: Saved external API keys (ProPanel, PrintFlow, Decision AI) are encrypted per-user via Windows DPAPI, TLS 1.2 is enforced, and non-loopback endpoints with API keys require `https://`.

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
| `CorelMate.Core` | Workspace patching, ID Card analyzer, ProPanel/PrintFlow/SystemOne schemas & URL validators, `.cdr` font inspector, Google Fonts parser, modal protocol |
| `CorelMate.HindiConverter` | Offline Hindi encoding converter (`Unicode`, `DevLys 010`, `Shree Dev 0714`, `Shree Lipi`, `Kruti Dev 010`) and `English ↔ Hindi` phonetic engine |
| `CorelMate.UI` | Right-side WPF Dockers (`IDCard`, `Hindi`, `Fonts`), late-bound COM bridge, DPAPI secret store, API clients, and Google Fonts installer |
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

Close CorelDRAW before rebuilding/installing if `CorelDRW.exe` has loaded `CorelMate.UI.dll` and locks files in AppData.

## Documentation

- [Development guide and agent rules](AGENTS.md)
- [Contribution guide](CONTRIBUTING.md)
- [Hindi converter matrix](docs/HINDI_CONVERTER.md)
- [ProPanel API contract](docs/PROPANEL_API.md)
- [PrintFlow API contract](docs/PRINTFLOW_API.md)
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