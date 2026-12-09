# Architecture Memory

## Modules

- `CorelMate.Core` (`netstandard2.0`): Workspace patching (`CorelWorkspacePatcher` + `GenerateUserDrawXslt`), ID Card template analyzer (`IdCardTemplateAnalyzer`), ProPanel/PrintFlow/SystemOne models & URL validators, `.cdr` ZIP font inspector (`CdrFontInspector`), Google Fonts parser (`GoogleFontsCatalogParser`), and VBA/WPF modal protocol (`ModalDialogProtocol`).
- `CorelMate.HindiConverter` (`netstandard2.0`): Offline Devanagari conversion engine (`Unicode`, `DevLys 010`, `Shree Dev 0714`, `Shree Lipi`, `Kruti Dev 010`) plus bidirectional `English ↔ Hindi` phonetic/Hinglish transliteration.
- `CorelMate.UI` (`net48`): Three native right-side WPF Dockers (`IdCardDockerPanel`, `HindiDockerPanel`, `FontsDockerPanel`), late-bound COM bridge (`CorelDrawDockerBridge`), DPAPI secret store (`ApiSecretStore`), HTTP API clients (`ProPanelApiClient`, `PrintFlowApiClient`, `SystemOneHttpClient`), and `GoogleFontsInstaller`.
- `CorelMate.Dialogs` (`net48` WinExe): Standalone DPI-aware WPF modal dialogs (`ActionModalWindow`, `ResultModalWindow`, `HindiConverterWindow` fallback) launched by `CorelMate.gms` VBA macros.
- `CorelMate.Tests` (`net10.0` Exe): Dependency-free executable test suite covering workspace patching, font inspection, ID card layout analysis, ProPanel/PrintFlow/SystemOne schemas & URL security, modal protocol, and Hindi converter vectors.

## Runtime Flow

`scripts/Install-Dev.ps1` builds the solution, deploys `CorelMate.gms` + `CorelMate.UI.dll` + `CorelMate.Dialogs.exe` + `UserDraw.xslt` into user AppData `Corel\...\Draw\`, and patches `_default.cdws` via `CorelWorkspacePatcher`. The `CorelMate` navbar menu invokes `CorelMate.gms` macros for `Curves`, `Export`, and `Color` modals and native `*Docker` toggles for `IDCard`, `Hindi`, and `Fonts`.
