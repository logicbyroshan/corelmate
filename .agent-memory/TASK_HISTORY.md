# Task History

## 2026-12-31: Preserve User Column Mappings Across Print Merge & Refreshes

Task: Fix bug where clicking Run Print Merge cleared manually mapped Excel/CSV columns, triggered unwanted Auto-Match, and changed/scrambled field mappings.

Files/areas affected: Updated `src/CorelMate.Core/IdCardTemplateAnalyzer.cs`, `src/CorelMate.UI/CorelDrawDockerBridge.cs`, `src/CorelMate.UI/IdCardDockerPanel.xaml.cs`, `tests/CorelMate.Tests/Program.cs`, `CHANGELOG.md`, `.agent-memory/CURRENT_STATE.md`, `.agent-memory/TASK_HISTORY.md`.

What changed:
1. Prevented `MergeFieldMappingRow.SelectedColumn` (`TwoWay` binding teardown `null` -> `(Skip)`), row callback teardown, and `SyncMergeMappingRows` sync events from overwriting `_userColumnChoices` or saving `(Skip)` to disk.
2. Fixed `InspectAndLoadDataHeadersAsync` (`preserveUserChoices` parameter honored instead of `&& sameFile`), cleared stale choices cleanly on doc context change before loading saved config, and eliminated the async inspect race inside `RunPrintMergeButton_Click` via `triggerAsyncDataInspect: false`.
3. Switched persisted/in-memory column choice keys to `IdCardTemplateAnalyzer.GetStableColumnKey` (`shape:{StaticId}:{InlineLineStart}`) with legacy migration (`TryResolveSavedColumnChoice`), added `IsMergedOutputDocument` (`Background` + `Merged Fields`) guard so opening merged `.cdr` files preserves template state, and prevented resurrecting deleted text shapes in `ApplyManualEditsToPlan`.

## 2026-12-31: Exact Baseline/Anchor Position, Mixed Hindi+English Scripts & Complete Prefix/Suffix Support

Task: Fix fonts losing vertical/horizontal position (especially Hindi and English mixed text), ensure Prefix/Suffix works across single-line and multi-line shapes, ensure mixed Hindi/English conversion/rendering works cleanly, and install cleanly.

Files/areas affected: Updated `../CorelMeet/crates/print-merge/src/fonts.rs`, `src/template.rs`, `src/engine.rs`, `tests/merge_tests.rs`; updated `src/CorelMate.Core/IdCardTemplateAnalyzer.cs`, `src/CorelMate.HindiConverter/Profiles/KrutiDev010Profile.cs`, `src/CorelMate.UI/CorelDrawDockerBridge.cs`, `src/CorelMate.UI/CorelMeetClient.cs`, `src/CorelMate.UI/IdCardDockerPanel.xaml.cs`, `tests/CorelMate.Tests/Program.cs`, `CHANGELOG.md`, `.agent-memory/CURRENT_STATE.md`, `.agent-memory/TASK_HISTORY.md`.

What changed:
1. Fixed `MeasureExactTextAnchorsInCommandGroup` to probe exact baseline with Arial `"H"` (`0.000mm`) and align `AnchorXMm` strictly with each field's target `Alignment` (`shape.CenterX` / `shape.RightX` / `shape.LeftX`).
2. Removed automatic `Nirmala UI` substitution in `CorelMeet` (`engine.rs`) so user field fonts stay untouched even when `Auto Hindi font` is unchecked; added `ConvertMixedUnicodeToLegacy` for mixed Hindi+English cells and `PrefixFont`/`SuffixFont` per-span rendering for mixed-font Prefix/Value/Suffix fields.
3. Added per-design persistent config storage (`TemplateDesignConfigStore`) auto-saving and restoring fields, Prefix/Suffix, alignments, Excel/CSV path, column mappings, and Merge options across refreshes, tab switches, and restarts.

## 2026-12-31: Native Curved Background, Intact Shadows & Centered Text Alignment

Task: Fix CorelMeet Print Merge defects where drop shadows separated/shifted, static Hindi text changed instead of staying curved in the background, and dynamic text drifted off-center.

Files/areas affected: Updated `../CorelMeet/crates/print-merge/src/template.rs`, `src/engine.rs`, `tests/merge_tests.rs`; updated `src/CorelMate.Core/IdCardTemplateAnalyzer.cs`, `src/CorelMate.UI/CorelDrawDockerBridge.cs`, `src/CorelMate.UI/CorelMeetClient.cs`, `src/CorelMate.UI/IdCardDockerPanel.xaml`, `src/CorelMate.UI/IdCardDockerPanel.xaml.cs`, `tests/CorelMate.Tests/Program.cs`, `CHANGELOG.md`, `.agent-memory/CURRENT_STATE.md`, `.agent-memory/TASK_HISTORY.md`.

What changed:
1. Added `emptyBackground`, `textAlignOverride`, and `prefixText` in `CorelMeet` (`template.rs`, `engine.rs`).
2. Converted remaining static template text to curves inside `PrepareTemplateForCorelMeet` before `SaveAsCopy`, and pasted native CorelDRAW background shapes (`DropShadow` + curved static artwork) onto every merged page's `Background` layer below `Merged Fields` inside `OpenMergedDocumentSafely`.
3. Added horizontal center inference for `cdrNoAlignment` text in `ReadTextShapeProperties`, centered `@Tag` insertion, `prefixText`/`suffixText` (`FieldPrefixTextBox` + `FieldSuffixTextBox` UI, age unit `29 वर्ष` auto-split, multi-line spacer preservation), text `Outline` (`Width`/`Color`/`BehindFill`/`ScaleWithShape`) end-to-end preservation into `CorelMeet` `Stroke`/`TextSpan.outline`, `MergeTextAlignComboBox`, cached COM `_cachedApp`, and trailing-`\r` + KrutiDev/Abbasi ` % ` separator parsing.

## 2026-12-29: Rename `IDCard` -> `Template`, Font Preservation & Auto Background `CorelMeet`

Task: Rename `IDCard` to `Template`, ensure `CorelMeet` preserves all existing fonts (DevLys/KrutiDev/ShreeDev/ShreeLipi/Nirmala UI/custom) across all languages, auto-map Unicode Hindi CSV/XLSX cells to legacy Hindi template fonts when needed, auto-run `CorelMeet` in the background from CorelMate, and install both on PC.

Files/areas affected: Created `../CorelMeet/crates/print-merge/src/fonts.rs`; updated `../CorelMeet/crates/print-merge/Cargo.toml`, `src/engine.rs`, `src/template.rs`, `src/lib.rs`, `tests/merge_tests.rs`, `../CorelMeet/app/src/main.rs`; updated `src/CorelMate.Core/CorelWorkspacePatcher.cs`, `src/CorelMate.UI/CorelDrawDockerBridge.cs`, `src/CorelMate.UI/CorelMeetClient.cs`, `src/CorelMate.UI/IdCardDockerPanel.xaml`, `src/CorelMate.UI/IdCardDockerPanel.xaml.cs`, `assets/vba/CorelMate.bas`, `packaging/Install-CorelMate.ps1`, `scripts/Build-Installer.ps1`, `tests/CorelMate.Tests/Program.cs`, `README.md`, `CHANGELOG.md`, `.agent-memory/CURRENT_STATE.md`, `.agent-memory/TASK_HISTORY.md`.

What changed:
1. Added Windows font directory & background `.cdr` font scanner (`fonts::build_cdr_previews`) wired to `document_to_cdr_version_with` in `CorelMeet`.
2. Renamed user-facing `IDCard` Docker/menu/tray labels to **`Template`** (`Fields | Split | Merge`).
3. Added `TryPrepareHindiMappedInlineDataAsync` + `AutoHindiFontMapCheckBox` and auto-started `corelmeet.exe serve` when the `Template` Docker loads.

## 2026-12-29: `CorelMeet` Background Print Merge & Field Alignment

Task: Extract Print Merge from TraceDraw into a standalone background engine (`../CorelMeet`), connect it to CorelMate (`IDCard` Docker), preserve Left/Center/Right template field alignment, capture clean backgrounds safely, and reopen merged `.cdr` files in CorelDRAW with generated text on top and the background behind.

Files/areas affected: Created `../CorelMeet` workspace (`crates/print-merge`, `app/`); created `src/CorelMate.UI/CorelMeetClient.cs`; updated `src/CorelMate.UI/CorelDrawDockerBridge.cs`, `src/CorelMate.UI/IdCardDockerPanel.xaml`, `src/CorelMate.UI/IdCardDockerPanel.xaml.cs`, `scripts/Build-Installer.ps1`, `packaging/Install-CorelMate.ps1`, `packaging/Uninstall-CorelMate.ps1`, `README.md`, `CHANGELOG.md`, `.agent-memory/CURRENT_STATE.md`, `.agent-memory/TASK_HISTORY.md`.

What changed:

1. Built standalone `CorelMeet` workspace (`corelmeet.exe` localhost HTTP daemon + CLI) extracting CSV/XLSX parsing, counters/random fields, ClipFrame photo placement, QR paths, and v7..=27 `.cdr` writer (`Background` layer behind `Merged Fields` layer).
2. Added `Align` (`Left`/`Center`/`Right`/`Justify`) override editor in `IDCard -> Template` tab (synced via `Text.Story.Alignment`) and 3rd **`Merge`** tab wired via `CorelMeetClient`.
3. Added `PrepareTemplateForCorelMeet` (`SaveAsCopy` + `Undo()`) and `OpenMergedDocumentSafely` (`OpenDocument` + layer Z-order check) + bundled `corelmeet.exe` in `Build-Installer.ps1` / `Install-CorelMate.ps1`.

## 2026-12-29: `Images` Inspector/Converter Tab & `Export` Page Range

Task: Add a `Tools` feature to scan whole document / current page / selection bitmaps (showing DPI & RGB/CMYK mode) and batch-convert their DPI and color mode, plus add custom page `Range` alongside `Current Page` and `All Pages` in `Export`.

Files/areas affected: Created `src/CorelMate.Core/ImageInspectionHelper.cs`; updated `src/CorelMate.Core/PageRangeParser.cs`, `src/CorelMate.UI/CorelDrawDockerBridge.cs`, `src/CorelMate.UI/Themes/CorelDockerTheme.xaml`, `src/CorelMate.UI/ToolsDockerPanel.xaml`, `src/CorelMate.UI/ToolsDockerPanel.xaml.cs`, `tests/CorelMate.Tests/Program.cs`, `README.md`, `CHANGELOG.md`, `.agent-memory/CURRENT_STATE.md`, `.agent-memory/TASK_HISTORY.md`.

What changed:

1. Added `ImageInspectionHelper` (`CorelMate.Core`) and `ScanImagesForTools` / `ConvertImagesDpiAndColor` / `FocusShapeByStaticId` (`CorelDrawDockerBridge`) to recursively inspect bitmaps (including Groups & PowerClips) and batch `Resample(0, 0, true, dpi, dpi)` + `ConvertTo(cdrImageType)` in an atomic command group.
2. Added the 5th **`Images`** tab to `ToolsDockerPanel` with scope selector (`All Pages`, `Page`, `Selection`), click-to-focus scanned image list, editable DPI selector (`300`, `600`, `150`, `72`, custom, `Keep`), and color mode selector (`CMYK`, `RGB`, `Keep`).
3. Added `ExportPageScope` and `ResolveExportPages` / `FormatPageRange` to `PageRangeParser`, wired `Range` radio + textbox into `Export` for both `PRINT PDF` and `Preview PDF`, and added unit tests `#25` and `#26` in `CorelMate.Tests`.

## 2026-12-29: `PRINT PDF` / 300 DPI `Preview PDF` & Clean Drawer UI

Task: Remove ID Card Template from `Tools` -> `Export`, add `PRINT PDF` and compressed 300 DPI image-flattened `Preview PDF`, and simplify/polish all 3 Docker drawers with concise text and cleaner buttons.

Files/areas affected: `src/CorelMate.UI/Themes/CorelDockerTheme.xaml`, `src/CorelMate.UI/ToolsDockerPanel.xaml`, `src/CorelMate.UI/ToolsDockerPanel.xaml.cs`, `src/CorelMate.UI/IdCardDockerPanel.xaml`, `src/CorelMate.UI/IdCardDockerPanel.xaml.cs`, `src/CorelMate.UI/HindiDockerPanel.xaml`, `src/CorelMate.UI/CorelDrawDockerBridge.cs`, `README.md`, `CHANGELOG.md`, `.agent-memory/CURRENT_STATE.md`, `.agent-memory/TASK_HISTORY.md`.

What changed:

1. Added `CorelDrawDockerBridge.ExportPreviewCompressedPdf` using `ConvertToBitmapEx` (300 DPI RGB) + `PDFSettings` (`pdfJPEG`, quality 75, 300 DPI) inside an undo-restored command group so all elements export as compressed images.
2. Removed ID Card Template from `Tools` -> `Export` and renamed options to **`PRINT PDF`** and **`Preview PDF`**.
3. Updated `CorelDockerTheme.xaml` (`30px` primary buttons, `26px` secondary/tab buttons, `4px` corners, `DockerTabTrackStyle`) and tightened copy/labels across `ToolsDockerPanel`, `IdCardDockerPanel`, and `HindiDockerPanel`.

## 2026-12-29: Fix `Tools` Docker Opening & Live-Verify on CorelDRAW 2026

Task: Diagnose and fix why `Tools` Docker failed to open, install cleanly on the current PC, and verify it live in CorelDRAW.

Files/areas affected: `src/CorelMate.Core/CorelWorkspacePatcher.cs`, `packaging/Install-CorelMate.ps1`, `tests/CorelMate.Tests/Program.cs`, `CHANGELOG.md`, `.agent-memory/TASK_HISTORY.md`.

What changed:

1. Diagnosed `_default.cdws` containing a deleted `%TEMP%\CorelMate-Setup-...\CorelMate.UI.dll` path (from running `AddDocker` when `Addons\CorelMate\CorelMate.UI.dll` was locked) and `UserDraw.xslt` referencing non-compiled `ToggleToolsDocker` GMS commands.
2. Purged stale `,CorelMate.UI.` `wpfhost` items in `CorelWorkspacePatcher.PatchWorkspaceXml`, switched `GenerateUserDrawXslt` menu items to native `*Docker('{GUID}')` `checkButton` bindings, and prevented `Install-CorelMate.ps1` from ever passing a `%TEMP%` path to `AddDocker`.
3. Built installer, installed cleanly on this PC, and verified live CorelDRAW `ShowDocker` / `IsDockerVisible` + multi-page `CopySelectionToPages` / `Curves` / `Color` / `Export` execution.

## 2026-12-29: Copy Selection to Pages (`Tools` -> `Copy` Tab)

Task: Add a 1-click feature to copy any selected object/shape to multiple pages in the active file and set its Z-order (full back of page, full front/top, or step order).

Files/areas affected: Created `src/CorelMate.Core/PageRangeParser.cs`; updated `src/CorelMate.UI/CorelDrawDockerBridge.cs`, `src/CorelMate.UI/ToolsDockerPanel.xaml`, `src/CorelMate.UI/ToolsDockerPanel.xaml.cs`, `tests/CorelMate.Tests/Program.cs`, `README.md`, `AGENTS.md`, `CHANGELOG.md`, `.agent-memory/CURRENT_STATE.md`, `.agent-memory/TASK_HISTORY.md`.

What changed:

1. Added `PageRangeParser` supporting `AllPages`, `OddPages`, `EvenPages`, and `CustomRange` (`2-10, 12`) with source-page skip and unit tests.
2. Added `CorelDrawDockerBridge.CopySelectionToPages` using `CopyToLayer` (clipboard-safe) + `ResolveTargetLayerForCopy` + `OrderToBack`/`OrderToFront`/`OrderBackOne`/`OrderForwardOne` + `KeepPosition`/`CenterOnPage`/`FitToPageSize` inside a single `BeginCommandGroup`.
3. Added the **`Copy`** tab to `ToolsDockerPanel` (`Curves | Export | Color | Copy`), rebuilt the v19–v28 installer, and verified build, tests, and STA WPF checks.

## 2026-12-29: Harden v19 Installer & Draw-Only Workspace Patching

Task: Fix v19 installation failure when CorelDRAW is already running (overwriting `_default.cdws` on exit and failing ROT `CorelDRAW.Application` lookup) and stop patching `PHOTO-PAINT\Workspace\*.cdws`.

Files/areas affected: `src/CorelMate.Core/CorelWorkspacePatcher.cs`, `packaging/Install-CorelMate.ps1`, `packaging/SetupStub.cs`, `tests/CorelMate.Tests/Program.cs`, `CHANGELOG.md`, `.agent-memory/TASK_HISTORY.md`.

What changed:

1. Added `IsDrawWorkspacePath` and `InspectWorkspaceArchive` in `CorelWorkspacePatcher` so only `Draw\Workspace\*.cdws` files are patched and verified.
2. Updated `Install-CorelMate.ps1` and `SetupStub.cs` to offer/perform graceful CorelDRAW shutdown (`CloseMainWindow`) before patching, seed `_default.cdws` if missing, print `InspectWorkspaceArchive` diagnostics, and fall back to `CorelDRAW.Application.<major>` live COM registration.
3. Rebuilt `CorelMate-1.18.1-Setup.exe` & `CorelMate-1.18.1-v19-v28.zip` and verified tests + local install.

## 2026-12-26: Unified `Tools` Right-Side Docker (`Curves` | `Export` | `Color`)

Task: Merge `Curves`, `Export`, and `Color` together as segmented tabs inside a dedicated right-side Docker drawer (`Tools`) matching `IDCard` and `Hindi`.

Files/areas affected: Created `src/CorelMate.UI/ToolsDockerPanel.xaml`, `src/CorelMate.UI/ToolsDockerPanel.xaml.cs`, `packaging/Install-CorelMate.ps1`, `packaging/Install-CorelMate.bat`, `packaging/Uninstall-CorelMate.ps1`, `packaging/Uninstall-CorelMate.bat`, `packaging/SetupStub.cs`, `scripts/Build-Installer.ps1`; updated `src/CorelMate.Core/CorelWorkspacePatcher.cs`, `src/CorelMate.UI/CorelDrawDockerBridge.cs`, `src/CorelMate.Dialogs/CorelDrawTextBridge.cs`, `assets/vba/CorelMate.bas`, `scripts/Install-Dev.ps1`, `scripts/Uninstall-Dev.ps1`, `tests/CorelMate.Tests/Program.cs`, `AGENTS.md`, `README.md`, `CHANGELOG.md`, `.agent-memory/CURRENT_STATE.md`, `.agent-memory/TASK_HISTORY.md`.

What changed:

1. Built `ToolsDockerPanel` with 3 segmented tabs (`Curves`, `Export`, `Color`), live CorelDRAW document/page/selection/text counts, contextual options, folder picker, and 1-click Undo.
2. Added `InspectActiveDocumentForTools`, `ConvertTextToCurves`, `ExportPrintCmykPdf` (using verified `IPDFVBASettings` properties), and `ConvertColors` in `CorelDrawDockerBridge`, plus version-specific `CorelDRAW.Application.<major>` resolution for v19–v28.
3. Registered `Tools` Docker (`{A63F9C4C-64A3-4E91-9AC9-3A15C783D5E7}`) alongside `IDCard` and `Hindi` in `CorelWorkspacePatcher` (patching all menubar modes, all user `.cdws` files, and `UserDraw.xslt`), `CorelMate.bas`, `Install-Dev.ps1`, and `Uninstall-Dev.ps1`.
4. Added standalone installer pipeline (`scripts/Build-Installer.ps1` + `packaging/*`) building `CorelMate-1.18.1-Setup.exe` and `CorelMate-1.18.1-v19-v28.zip` supporting CorelDRAW v19 (2017) through v28 (2026+) 32-bit/64-bit.
5. Verified Release build (0 warnings, 0 errors), `CorelMate.Tests` + `HindiConverterTests`, STA WPF checks, and installer package creation.

## 2026-12-26: Fix Off-Page Coordinate Origin Shift During Card Split

Task: Fix the bug reported after live testing where 1 card (Page 2) was shifted off the card page after splitting a 2×6 multi-card sheet.

Files/areas affected: `src/CorelMate.UI/CorelDrawDockerBridge.cs`, `CHANGELOG.md`, `.agent-memory/TASK_HISTORY.md`.

What changed:

1. Reproduced live in CorelDRAW: changing `ActivePage` from sheet size (`210×420 mm`) to card size (`87×57 mm`) via `InsertPagesEx` shifts CorelDRAW's local origin (`(-61.5, -181.5)`), so pre-move center coordinates became stale on Page 2.
2. Refactored `MoveCardToNewPageAfter` and Card #1 placement in `SplitCardsToSeparatePages` to call `ReadCardCenterDoc` only after `InsertPagesEx`/`SetSize`, `MoveToLayer`, and target page activation.
3. Verified in live CorelDRAW across isolated 12-card single-sheet (`0/12` bad pages) and 10-card multi-sheet (`0/10` bad pages) splits.

## 2026-12-26: Multi-Card Sheet Detector & Card-Sized Page Splitter

Task: Add a feature inside CorelMate's `IDCard` Docker that detects how many repeating ID cards / outpasses sit across one or multiple sheet pages and, on button click, moves each detected card cleanly onto its own card-sized page, then build and install onto the current PC.

Files/areas affected: Created `src/CorelMate.Core/CardSheetDetector.cs`; updated `src/CorelMate.UI/CorelDrawDockerBridge.cs`, `src/CorelMate.UI/IdCardDockerPanel.xaml`, `src/CorelMate.UI/IdCardDockerPanel.xaml.cs`, `tests/CorelMate.Tests/Program.cs`, `CHANGELOG.md`, `.agent-memory/`.

What changed:

1. Added `CardSheetDetector` in `CorelMate.Core` with two-pass size-hinted card slot detection (`group`, repeating `frame`, `repeating-anchor grid`, 2D whitespace gutter `grid`, and connected-component fallback), reading-order sorting, and sheet-chrome/cutline isolation.
2. Added `InspectDocumentForCardSheet`, `SelectCardShapesOnPage`, and `SplitCardsToSeparatePages` in `CorelDrawDockerBridge` using `doc.InsertPagesEx`, `Page.SetSize`, `ShapeRange.MoveToLayer`, and `ShapeRange.Move` wrapped in `doc.BeginCommandGroup` and `app.Optimization`.
3. Added a `Template` | `Split Cards` segmented switcher in `IdCardDockerPanel` that auto-highlights multi-card sheets, lets users inspect detected cards in CorelDRAW on click, and splits cards onto separate card-sized pages with 1-click Undo.

## 2026-12-10: Export-Only IDCard Workflow (Remove PrintFlow Send)

Task: Remove the 1-click PrintFlow API sender so `IDCard` Docker only exports PDF + JSON locally, and cleanly uninstall the old installation before installing the latest build on the user's PC.

Files/areas affected: Deleted `src/CorelMate.UI/PrintFlowApiClient.cs`, `src/CorelMate.Core/PrintFlowPayload.cs`, `docs/PRINTFLOW_API.md`; updated `SystemOneSchema.cs`, `SystemOneHttpClient.cs`, `IdCardDockerPanel.xaml`, `IdCardDockerPanel.xaml.cs`, `tests/CorelMate.Tests/Program.cs`, `README.md`, `AGENTS.md`, `CHANGELOG.md`, `.agent-memory/`.

What changed:

1. Removed `PrintFlowApiClient`, `PrintFlowUploadRequest`, `Send to PrintFlow` button, `AutoStartPrint`, and PrintFlow URL/Key settings; promoted `Export Template` + `Folder` as the primary export-only UI.
2. Moved `TryValidateEndpointUrl` and `SanitizeErrorSnippet` to `EndpointSecurityHelper` in `SystemOneSchema.cs`.

## 2026-12-09: Remove ProPanel from CorelMate & Enable 1-Click Automated PrintFlow Send

Task: Remove ProPanel client-field fetching from CorelMate (PrintFlow handles panel data and card-per-page PDF generation in the background) and make `IDCard` Docker support blank-template `@Tag`/`@Photo` setup plus 1-click automated `Send to PrintFlow`.

Files/areas affected: Deleted `src/CorelMate.Core/ProPanelModels.cs`, `src/CorelMate.UI/ProPanelApiClient.cs`, `docs/PROPANEL_API.md`; updated `IdCardTemplateAnalyzer.cs`, `SystemOneSchema.cs`, `SystemOneHttpClient.cs`, `CorelDrawDockerBridge.cs`, `IdCardDockerPanel.xaml`, `IdCardDockerPanel.xaml.cs`, `tests/CorelMate.Tests/Program.cs`, `docs/PRINTFLOW_API.md`, `README.md`, `AGENTS.md`, `CHANGELOG.md`, `.agent-memory/`.

What changed:

1. Removed all ProPanel models, HTTP client, Step 1 checklist UI, and target-guided cross-check gating.
2. Added `CorelDrawDockerBridge.InsertFieldOnActivePage` (`+ Insert @Tag`, `+ Photo`) for blank/background-only card setup alongside `+ Add Field` (map existing selection).
3. Made `Send to PrintFlow` the primary 1-click button (`AutoStartPrint` on, `ConfirmBeforeExport` off by default) to auto-generate Clean Empty PDF + PrintFlow v2.0 JSON and send straight to PrintFlow in the background.

## 2026-12-09: Remove `Fonts` Docker & Missing-Font Feature

Task: Completely remove the missing-font / Google Fonts Docker feature as requested by the user.

Files/areas affected: Deleted `FontsDockerPanel.xaml`, `FontsDockerPanel.xaml.cs`, `GoogleFontsInstaller.cs`, `CdrFontInspector.cs`, `GoogleFontsCatalogParser.cs`; updated `CorelWorkspacePatcher.cs`, `CorelDrawDockerBridge.cs`, `assets/vba/CorelMate.bas`, `scripts/Install-Dev.ps1`, `tests/CorelMate.Tests/Program.cs`, `README.md`, `AGENTS.md`, `CHANGELOG.md`, `.agent-memory/`.

What changed:

1. Deleted `FontsDockerPanel`, `GoogleFontsInstaller`, `CdrFontInspector`, and `GoogleFontsCatalogParser`.
2. Removed `Fonts` Docker / menu / tray / `+` menu entries from `CorelWorkspacePatcher.cs`, `GenerateUserDrawXslt()`, `CorelMate.bas`, and `Install-Dev.ps1`, and added cleanup rules so existing `_default.cdws` workspaces drop any prior `Fonts` entries.
3. Removed document font scanning / `.cdr` open-and-curve helpers from `CorelDrawDockerBridge.cs` and updated `CorelMate.Tests` to verify `Fonts` removal.

## 2026-12-09: Install .NET Toolchain, Remove Unused/Stub Modules & Harden External APIs

Task: Install .NET 10 SDK & .NET Framework 4.8.1 Developer Pack, remove all unused/retired/stub modules and release ZIP/precompiled extras, fix minor code/project duplicates, and harden ProPanel, PrintFlow, and Decision AI endpoints and key storage.

Files/areas affected: `CorelMate.sln`, `src/CorelMate.Core/`, `src/CorelMate.UI/`, `src/CorelMate.Dialogs/`, `src/CorelMate.HindiConverter/`, `scripts/Install-Dev.ps1`, `tests/CorelMate.Tests/`, `docs/`, `README.md`, `AGENTS.md`, `CHANGELOG.md`, `.agent-memory/`.

What changed:

1. Installed `Microsoft.DotNet.SDK.10` (`10.0.405`) and `Microsoft.DotNet.Framework.DeveloperPack_4` (`4.8.1`) via `winget`.
2. Removed retired projects (`CorelMate.AI`, `CorelMate.Badges`, `CorelMate.Curves`, `CorelMate.Infrastructure`, `CorelMate.Host`), retired `CorelMatePanel` and unused theme/icon/settings/profile files, `scripts/Build-Release.ps1`, `scripts/Build-Gms.py`, `scripts/Show-CorelMate.ps1`, `packaging/`, and `assets/gms/ConvertAllToCurves.gms` (keeping `CorelMate.gms` + `GlobalMacros.gms` + `CorelMate.bas` for navbar macro execution).
3. Moved `GenerateUserDrawXslt()` into `CorelWorkspacePatcher`, fixed duplicate code/references in `CorelMate.Dialogs`, added `ApiSecretStore` (Windows DPAPI `CurrentUser` encryption + plaintext migration), added `PrintFlow` API key support, and enforced TLS 1.2 + URL/HTTPS transport checks across all 3 API clients.

## 2026-12-04: Verified Live `kev-0.8b` Local Server & Hardened Hybrid Rule Protection

Task: Start and verify `jaredpalmer/kev-0.8b` live on `http://127.0.0.1:8000/v1/systemone`, inspect its real predictions, protect high-confidence deterministic rules against false low-confidence AI demotions, and prepare for user's full key/value combinations list.

Files/areas affected: `src/CorelMate.Core/SystemOneSchema.cs`, `scripts/Start-DecisionAI.ps1`, `CHANGELOG.md`, `.agent-memory/`.

What changed:

1. Verified `jaredpalmer/kev-0.8b` + `Qwen/Qwen3.5-0.8B-Base` running live on CPU (`127.0.0.1:8000`, `16.3s` per pass) and tested real ID Card `/v1/systemone` inference end-to-end.
2. Protected deterministic matches (`horizontal_key_value`, `stacked_key_above_value`, `paired_real_sample`, `field_label`) and `IsIdCardDetected` from being overturned by low-confidence AI predictions (`< 0.88` / `< 0.90`).
3. Fixed `Start-DecisionAI.ps1 -Background` to launch `.venv\Scripts\python.exe -u -m kev.serve` directly with log redirection.

## 2026-12-04: Align `/v1/systemone` Schema with `jaredpalmer/kev` & Add `Start-DecisionAI.ps1`

Task: Set up local Decision AI (`jaredpalmer/kev-0.8b`) on this PC and align `SystemOneSchema` wire format with `kev/api.py` and `kev/serve.py`.

Files/areas affected: `src/CorelMate.Core/SystemOneSchema.cs`, `scripts/Start-DecisionAI.ps1`, `tests/CorelMate.Tests/Program.cs`, `CHANGELOG.md`, `.agent-memory/`.

What changed:

1. Updated `SystemOneSchema` `noul` payload to `criteria` and added scalar `"noul"` + winning option `probabilities[choice]` extraction matching `kev/api.py`.
2. Cloned `jaredpalmer/kev` into `%LOCALAPPDATA%\CorelMate\kev` and added `scripts/Start-DecisionAI.ps1` to launch local CPU inference on port `8000`.

## 2026-12-04: IDCard Predictability, Clean UI (Hidden Advanced), `+ Add Sel` / `Update`, Always-Latest Reset

Task: Fix missed real-sample fields, prevent keys from ever being classified as dynamic values or fields appearing twice, add `+ Add Sel` and `Update`, clear stale state so the Docker always works on the latest page, gate actions cleanly behind checkboxes, and declutter the main IDCard UI by tucking API/Decision AI settings under a collapsed `Advanced` expander.

Files/areas affected: `src/CorelMate.Core/IdCardTemplateAnalyzer.cs`, `src/CorelMate.UI/CorelDrawDockerBridge.cs`, `src/CorelMate.UI/IdCardDockerPanel.xaml`, `src/CorelMate.UI/IdCardDockerPanel.xaml.cs`, `tests/CorelMate.Tests/Program.cs`, `CHANGELOG.md`, `.agent-memory/`.

What changed:

1. Added `IsDefinitelyKeyLabel`, `PromotePairedRealValuesForUnpairedKeys`, and `EnforceStrictFieldUniqueness` + uniqueness enforcement in `RebalanceAfterOverrides`.
2. Added `CorelDrawDockerBridge.ReadSelectedShapesForIdCard` (`+ Add Sel`) and `stripDynamicInPdf` + `useMappingTagsInPdf` checkbox flags in `GenerateIdCardTemplate`.
3. Decluttered `IdCardDockerPanel` by moving PrintFlow API and SystemOne AI controls into a collapsed `Advanced` expander, making actions checkbox-driven, and clearing stale state automatically across document/page changes or Refresh.

## 2026-12-04: `/v1/systemone` Decision AI Refiner (Kev / H2O-Lightning / Jev) + Lock Diagnostics

Task: Add optional small decision model (`/v1/systemone`) integration as requested (`Kev-0.8B`, `H2O-Lightning-4B`, `Jev`, `Mammoth-1`, `pplx-decider`) to refine ID Card classification predictably, and diagnose why prior `FromUnits` build had not yet loaded into CorelDRAW (locked `17:44` `CorelMate.Core.dll` / `CorelMate.UI.dll` held by running `CorelDRW.exe` processes + Intel UHD 630 iGPU hardware check).

Files/areas affected: `src/CorelMate.Core/SystemOneSchema.cs`, `src/CorelMate.AI/DecisionModelProvider.cs`, `src/CorelMate.UI/SystemOneHttpClient.cs`, `src/CorelMate.UI/CorelMate.UI.csproj`, `src/CorelMate.UI/CorelDrawDockerBridge.cs`, `src/CorelMate.UI/IdCardDockerPanel.xaml`, `src/CorelMate.UI/IdCardDockerPanel.xaml.cs`, `scripts/Install-Dev.ps1`, `docs/SYSTEMONE_AI.md`, `tests/CorelMate.Tests/Program.cs`, `CHANGELOG.md`, `.agent-memory/`.

What changed:

1. Added `SystemOneSchema` (`BuildRequestJson`, `ParseResponseDecisions`, `ApplyDecisionsToPlan`) and `IDecisionModelProvider` / `SystemOneHttpClient` supporting `/v1/systemone` choice/noul decisions with configurable URL, model (`kev-0.8b` default), and optional Bearer key stored in `%LOCALAPPDATA%\CorelMate\systemone_config.txt`.
2. Added compact `AI Decide` button + collapsible settings inside `IdCardDockerPanel`, saving AI-refined roles/tags into active overrides ahead of `IdCardConfirmWindow`.
3. Updated `Install-Dev.ps1` lock warning to print active `CorelDRW.exe` PIDs when DLLs are locked during copy.

## 2026-12-04: Fix CorelDRAW Unit Conversion (`FromUnits`) & Grouped Photo / Banner Guards

Task: Diagnose and fix screenshot bug where `IDCard` Docker displayed `0.1 x 0.1 mm`, failed to detect the photo slot, and mispaired `STAFF` with `<<Name>>`.

Files/areas affected: `src/CorelMate.UI/CorelDrawDockerBridge.cs`, `src/CorelMate.Core/IdCardTemplateAnalyzer.cs`, `tests/CorelMate.Tests/Program.cs`, `CHANGELOG.md`, `.agent-memory/CURRENT_STATE.md`, `.agent-memory/TASK_HISTORY.md`.

What changed:

1. Inspected `IVGDocument.ToUnits(Value, FromUnit)` vs `IVGDocument.FromUnits(Value, ToUnit)` in `Corel.Interop.VGCore.dll`: `ToUnits` converts millimeters->inches (`2.126 / 25.4 = 0.0837`), causing `0.1 x 0.1 mm` coordinates. Updated `CorelDrawDockerBridge.ToMillimeters` to call `doc.FromUnits(valueInDocUnits, CdrMillimeter)`.
2. Added `ParentGroupStaticId` tracking so ancestor groups containing `bestFrame` are excluded from `SampleContentShapeIds`.
3. Added `StaticBannerIndicators` (`STAFF`, `ID CARD`, etc.) guard and prioritized `<<Name>>` below photo slot before stacked-above search.

## 2026-12-04: IDCard Pre-Export Dynamic/Static Confirmation & PrintFlow API Sender

Task: Ensure IDCard analysis works automatically on the active current page, shows the user a clear Dynamic vs Static confirmation dialog before generating PDF/JSON files, and provides an API endpoint integration to automatically send the PDF + JSON metadata to PrintFlow and start printing on click.

Files/areas affected: `src/CorelMate.Core/PrintFlowPayload.cs`, `src/CorelMate.UI/PrintFlowApiClient.cs`, `src/CorelMate.UI/IdCardConfirmWindow.xaml`, `src/CorelMate.UI/IdCardConfirmWindow.xaml.cs`, `src/CorelMate.UI/IdCardDockerPanel.xaml`, `src/CorelMate.UI/IdCardDockerPanel.xaml.cs`, `docs/PRINTFLOW_API.md`, `tests/CorelMate.Tests/Program.cs`, `CHANGELOG.md`, `.agent-memory/CURRENT_STATE.md`, `.agent-memory/TASK_HISTORY.md`.

What changed:

1. Added `IdCardConfirmWindow` showing Photo slot geometry, side-by-side lists of **Dynamic** fields (to be stripped/mapped) vs **Static** items (kept in background PDF), and Cancel / Confirm & Generate buttons, invoked automatically on `Generate Template...` after re-scanning the active page.
2. Added `PrintFlowEndpointHelper` and `PrintFlowApiClient` sending `multipart/form-data` (`metadata`, `documentName`, `autoStartPrint`, `templatePdf`) on explicit user click to PrintFlow's configurable URL, documented in `docs/PRINTFLOW_API.md`.
3. Added endpoint validation and API envelope JSON unit tests in `tests/CorelMate.Tests/Program.cs`.

## 2026-12-04: Smart ID Card Template Analyzer & Non-Destructive PrintFlow PDF/JSON Generator

Task: Upgrade `IDCard` Docker so it checks if the active page has an ID Card design, identifies the photo frame (box/rounded/oval/curve + inner/PowerClip sample image) and fonts, differentiates static elements from dynamic placeholders across inline, horizontal, stacked key-over-value, and unkeyed layouts, maps `<<Name>>`/`<<DOB>>`/etc. into PrintFlow v2.0 JSON, and exports either Clean Empty PDF or Mapping Tags PDF via `Generate Template` without mutating the designer's working `.cdr`. (Per user answer, row/column gap adjustment was skipped for now.)

Files/areas affected: `src/CorelMate.Core/IdCardTemplateAnalyzer.cs`, `src/CorelMate.UI/CorelDrawDockerBridge.cs`, `src/CorelMate.UI/IdCardDockerPanel.xaml`, `src/CorelMate.UI/IdCardDockerPanel.xaml.cs`, `tests/CorelMate.Tests/Program.cs`, `CHANGELOG.md`, `.agent-memory/CURRENT_STATE.md`, `.agent-memory/TASK_HISTORY.md`.

What changed:

1. Added pure `IdCardTemplateAnalyzer` in `CorelMate.Core` covering ID Card dimension/signal scoring, photo frame scoring (Rectangle/RoundedRectangle/Ellipse/Polygon/Curve + PowerClip/overlapping sample portrait extraction), inline/horizontal/stacked/below-photo dynamic-vs-static classification, label typo normalization (`DATE OF BITH`, `FATHER/HUS.`, `BLOOD GR.`), and PrintFlow v2.0 JSON generation with top-left mm coordinates.
2. Updated `CorelDrawDockerBridge` to inspect text & graphic shape bounds/radii/alignment/colors and implement non-destructive `GenerateIdCardTemplate` (`BeginCommandGroup` -> strip/tag -> `PublishToPDF` -> immediate `doc.Undo()`).
3. Updated `IdCardDockerPanel` UI with detection & photo banner, `Dynamic`/`Photo`/`Static` filterable list, interactive Role & `<<Tag>>` editor, Clean Empty vs Mapping Tags PDF mode selector, and `Generate Template` primary action.

## 2026-12-04: Dedicated `Fonts` Right-Side Docker with Google Fonts Auto-Install & Pre-Open Curve Option

Task: Implement Google Fonts auto-download/install for missing fonts in CorelDRAW documents plus a pre-open `.cdr` workflow with an option to curve text on open, exposed through a matching right-side single-word `Fonts` Docker.

Files/areas affected: `src/CorelMate.Core/CdrFontInspector.cs`, `src/CorelMate.Core/GoogleFontsCatalogParser.cs`, `src/CorelMate.Core/CorelWorkspacePatcher.cs`, `src/CorelMate.UI/GoogleFontsInstaller.cs`, `src/CorelMate.UI/CorelDrawDockerBridge.cs`, `src/CorelMate.UI/FontsDockerPanel.xaml`, `src/CorelMate.UI/FontsDockerPanel.xaml.cs`, `src/CorelMate.UI/CorelMate.UI.csproj`, `src/CorelMate.Host/CorelMenuIntegration.cs`, `assets/vba/CorelMate.bas`, `scripts/Install-Dev.ps1`, `scripts/Uninstall-Dev.ps1`, `packaging/Install-CorelMate.ps1`, `tests/CorelMate.Tests/Program.cs`, `CHANGELOG.md`, `.agent-memory/CURRENT_STATE.md`, `.agent-memory/TASK_HISTORY.md`.

What changed:

1. Added `CdrFontInspector` in `CorelMate.Core` to read font lists directly from closed `.cdr` ZIP containers (`META-INF/metadata.xml` and `styles/document.cdss`) and normalize CorelDRAW font names into Google Font family candidates, plus `GoogleFontsCatalogParser` for keyless Google Fonts `metadata/fonts`, `download/list`, and CSS2 `.ttf` responses.
2. Added `GoogleFontsInstaller` in `CorelMate.UI` (`net48`) supporting per-user installation (`%LOCALAPPDATA%\Microsoft\Windows\Fonts`, `HKCU\Software\Microsoft\Windows NT\CurrentVersion\Fonts`, `AddFontResourceW`, `WM_FONTCHANGE`) from Google Fonts or an optional local font backup folder (`Vault Dir`).
3. Extended `CorelDrawDockerBridge` with active document font inventory (`doc.FontList` + recursive page/group/PowerClip text shapes), `ForceUpdateFontTable()`, `OpenCdrDocument` with optional post-open curving (`Missing / unresolved fonts only` or `All text shapes`), active-doc `Curve Missing`, and safe clean `Reload`.
4. Added `FontsDockerPanel` (`Title="Fonts"`, `Caption="Fonts"`) styled with `CorelDockerTheme.xaml` and wired it into `CorelWorkspacePatcher`, `UserDraw.xslt`, `CorelMate.bas`, installers, and uninstaller.

## 2026-12-04: Focused 5-System Hindi Converter & Deep Glyph Table Verification

Task: Limit Hindi Text Converter to the 5 requested systems (Unicode, DevLys 010, Shree Dev 0714, Shree Lipi, Kruti Dev 010), remove English/Chanakya/Abbasi from active flow, deep-audit real TTF/spec mappings, fix `jks`->`रो` live preview & CorelDRAW selection handling, and deploy locally.

Files/areas affected: `src/CorelMate.HindiConverter/Core/EncodingRegistry.cs`, `src/CorelMate.HindiConverter/Core/AutoDetector.cs`, `src/CorelMate.HindiConverter/Profiles/KrutiDev010Profile.cs`, `src/CorelMate.HindiConverter/Profiles/ShreeDev0714Profile.cs`, `src/CorelMate.HindiConverter/Profiles/ShreeLipiProfile.cs`, `src/CorelMate.Dialogs/HindiConverterWindow.xaml`, `src/CorelMate.Dialogs/HindiConverterWindow.xaml.cs`, `tests/CorelMate.Tests/HindiConverterTests.cs`, `docs/HINDI_CONVERTER.md`, `.agent-memory/`, `CHANGELOG.md`.

What changed:

1. Restricted `EncodingRegistry.CreateDefault()` to strictly the 5 requested profiles (`UnicodeDevanagariProfile`, `DevLys010Profile`, `ShreeDev0714Profile`, `ShreeLipiProfile`, `KrutiDev010Profile`).
2. Fixed visual TTF-verified mapping errors in `KrutiDev010Profile` (shared by `DevLys010Profile`): `£`=`ख्र`, `ð`=`ठ्ठ`, `ö`/`˜`=`द्भ`, `ó`=`स्त्र`, `ù`=`द्म`, removed false `Ü`->`ू` rule and added `Üo`=`श्व`, `Üz`=`श्र्`, `Ük\``=`शृ`, `¢`=`े`, `õ`/`›`=`र्ैं`, `b±`=`ईं`, `Bª`=`ठ्र`.
3. Added complete right-stem joiners (`H$`, `Ho$`, `Qo>`, `ho>`, `D$`, `º$`, `¸$`, `\\$`) and rakar conjuncts (`N—>`, `Q—>`, `S—>`, `T—>`) plus digit encoding (`0–9`) to `ShreeDev0714Profile`; completed full Shree-Dev-Lipi keyboard/Alt-code coverage in `ShreeLipiProfile` (`¿`, `Â`, `Ä`, `Ç`, `Ö`, `æ`, `ç`, `ö`, `÷`, `ø`, `†`, `‡`, `L`, `G`, `i`, `ù`, `v`, `£`, `¤`, `x`, `z`, `›`, `@`, etc.) and added `Ÿ` (`त्त्`) + verified 0/196 contour diffs between installed `DevLys 010.ttf` & `Kruti Dev 010.ttf`.
4. Refined `AutoDetector` and updated `HindiConverterWindow` so `Auto Detect` renders live previews immediately (e.g. `jks` -> `रो`) even when KrutiDev/DevLys layouts overlap, while keeping explicit confirmation before modifying CorelDRAW objects.

Testing performed:

- Release build passed cleanly (`0 Warning(s)`, `0 Error(s)`).
- Full `CorelMate.Tests` and `HindiConverterTests` passed after all edits.
- STA WPF smoke check verified `SourceFormatCombo`, `DestinationFormatCombo`, and live `jks` -> `रो` conversion.
- Deployed updated Release binaries cleanly onto local CorelDRAW AppData/LocalAppData paths.

## 2026-11-17: Fix Docker Connection ("Offline" State), Light/Dark Auto-Theme & Declutter UI

Task: Fix 3 reported issues in live CorelDRAW 2026 UI:

1. Docker status showed "Offline" / "CorelDRAW is not connected" because connection failed on load.
2. UI was dark while CorelDRAW was in light theme — theme must match CorelDRAW automatically.
3. UI was cluttered with 6 squeezed tabs and nested cards — streamline to clean, spacious, easy-to-use interface.
4. Hardened page-to-curves conversion with shape auto-unlocking and secondary PowerClip fallbacks.

Reason: User testing showed "Offline" warning, dark color mismatch with light CorelDRAW theme, and cluttered interface.

Files/areas affected: `src/CorelMate.Host/ICorelDrawHost.cs`, `src/CorelMate.Host/CorelTextToCurvesConverter.cs`, `src/CorelMate.Host/CorelShapeTraversal.cs`, `src/CorelMate.UI/CorelMatePanel.cs`, `src/CorelMate.UI/CorelMatePanel.xaml`, `src/CorelMate.UI/Themes/CorelMateThemeManager.cs`, `src/CorelMate.UI/Themes/LightTheme.xaml`, `src/CorelMate.UI/Themes/DarkTheme.xaml`, `tests/CorelMate.Tests/Program.cs`, `.agent-memory/`, `CHANGELOG.md`.

What changed:

1. Fixed Connection Root Cause: `Marshal.GetActiveObject("CorelDRAW.Application")` failed with `MK_E_UNAVAILABLE` (0x800401E3) because CorelDRAW does not register in the Running Object Table (ROT). Replaced with single-instance COM activation via `Type.GetTypeFromProgID("CorelDRAW.Application")` and `Activator.CreateInstance()`, which connects instantly to the running CorelDRAW process without launching another instance.
2. Connection Resilience & Auto-Reconnect: Added a deferred retry timer (up to 10 attempts) for graceful Docker initialization, plus on-demand reconnection on every user action button click.
3. Adaptive Light/Dark Theme: Added `LightTheme.xaml` and `DarkTheme.xaml` palettes. Implemented `DetectSystemTheme()` in `CorelMateThemeManager` reading `AppsUseLightTheme` from Windows registry. Added a 1-click ☀️ / 🌙 theme toggle in the Docker header.
4. Streamlined 3-Tab UI Redesign: Consolidated 6 cramped tabs into 3 spacious tabs (`🔤 Curves`, `🏷️ Badges`, `⚙️ Tools & Info`), bringing the 1-click "Convert Text to Curves" to the immediate foreground.
5. Hardened Curve Conversion: Added `UnlockLockedShapes` option to `CorelTextToCurvesConverter` and `CorelShapeTraversal` to automatically unlock locked text, plus secondary selection conversion fallback for deeply nested PowerClip elements.

Testing performed:

- Live COM connection test with running CorelDRAW v27.2.0.135 passed immediately.
- System theme detection returned `Light` as expected.
- All unit and smoke tests passed in `CorelMate.Tests`.
- Dev installation script `Install-Dev.ps1` completed cleanly.
- Release build passed with 0 warnings, 0 errors.

Follow-up: Merge via PR to `main`.

## 2026-11-17: Fix Docker UI Rendering & PowerClip/Group Curve Conversion Workflow

Task: Fix 2 reported issues:

1. Docker inside showing no UI (blank gray screen inside Docker panel).
2. Clicking Convert Page to Curves did not convert text on page / inside PowerClips / groups.

Reason: Address user testing feedback with real prepress artwork (`academic heights public school.cdr`).

Files/areas affected: `src/CorelMate.UI/CorelMatePanel.xaml`, `src/CorelMate.UI/CorelMatePanel.cs`, `src/CorelMate.Host/CorelShapeTraversal.cs`, `src/CorelMate.Host/CorelTextToCurvesConverter.cs`, `src/CorelMate.Core/CorelWorkspacePatcher.cs`, `packaging/Install-CorelMate.ps1`, `scripts/Install-Dev.ps1`, `tests/CorelMate.Tests/Program.cs`, `.agent-memory/`, `CHANGELOG.md`.

What changed:

1. Identified root cause for blank Docker: `CorelMatePanel.xaml` had `Style="{StaticResource CorelMateRootStyle}"` on root `<UserControl>`, which threw `XamlParseException: Cannot find resource named 'CorelMateRootStyle'` because the resource dictionary is defined within the UserControl itself. Replaced with direct property setters on UserControl. Instantiation now verified 100% clean.
2. Identified root cause for menu click doing nothing: In `_default.cdws`, `ItemConvertPageCurvesGuid` was declared as an unattached `type="button"` with no command binding. Changed to `check="*Docker('{A63F9C4C-64A3-4E91-9AC9-3A15C783D5D7}')"` and bound native macro `ConvertAllToCurves.Converter.ConvertAllToCurves` to `ItemConvertAllCurvesGuid`.
3. Added 1-click `Convert Page ⚡` button directly on the CorelMate Dashboard tab for instant active page conversion without having to navigate tabs.
4. Hardened `CorelShapeTraversal.FlattenPage` to traverse both Layers and `page.Shapes` with a visited static ID set to ensure no text shapes are missed.
5. Hardened `CorelTextToCurvesConverter.Convert` to convert text inside PowerClip containers with automatic fallback to `PowerClip.EnterEditMode()` / `LeaveEditMode()`.
6. Verified conversion against real user artwork (`academic heights public school.cdr`): Converted all 2 text objects on Page 1 in 123ms with 0 errors and 0 remaining text shapes.

Testing performed:

- Standalone WPF instantiation test passed (Grid content, background #FF18181B, all tabs and buttons found).
- All unit and smoke tests passed in `CorelMate.Tests`.
- Real document conversion test on `academic heights public school.cdr` passed cleanly.
- Release build passed with 0 warnings, 0 errors.

Follow-up: Merge via PR to `main`.

## 2026-11-17: Fix Docker Title Caption, Main Navbar Integration & Closed Docker Accessibility

Task: Fix 3 reported issues in live CorelDRAW 2026 UI:

1. Docker title and tab strip displaying full C# class name `CorelMate.UI.CorelMatePanel` instead of `CorelMate`.
2. CorelMate missing from top navigation bar (navbar: `File | Edit | ... | Window | Help | CorelMate`).
3. Re-accessing Docker when closed: provide seamless UI entry points (navbar, Window menu, dockers tab tray, and helper script).

Reason: Address user testing feedback and screenshots showing Docker header and missing navbar menu.

Files/areas affected: `src/CorelMate.Core/CorelWorkspacePatcher.cs`, `src/CorelMate.UI/CorelMatePanel.cs`, `src/CorelMate.Host/CorelMenuIntegration.cs`, `src/CorelMate.Host/CorelMate.Host.csproj`, `scripts/Install-Dev.ps1`, `scripts/Show-CorelMate.ps1`, `packaging/Install-CorelMate.ps1`, `tests/CorelMate.Tests/Program.cs`, `.agent-memory/`, `CHANGELOG.md`.

What changed:

1. Identified root cause in CorelDRAW active workspace `_default.cdws` (`content/workspace.xml`) where `AddDocker` generated `userCaption="CorelMate.UI.CorelMatePanel"`.
2. Created `CorelWorkspacePatcher` in `CorelMate.Core` to safely patch active workspaces in-place:
   - Sets `userCaption="CorelMate"` and `caption="CorelMate"` on `<dockerData guid="{A63F9C4C-64A3-4E91-9AC9-3A15C783D5D7}" ...>`.
   - Injects `CorelMate` top-level flyout menu item into menubar `modeData` (`6d1d9e94...` Welcome & `76d73481...` Doc Open).
   - Injects `CorelMate Docker` toggle checkButton into Window menu and CorelMate menu using native `*Docker('{A63F9C4C-64A3-4E91-9AC9-3A15C783D5D7}')`.
   - Configures right-side dockHost viewHost `bf2668a0-d25d-4eb8-97c6-c0f9fe6e7516` with the CorelMate tab.
   - Populates full submenu items (Curves, Inspector, Badges, About).
3. Exposed `Title => "CorelMate"` and `Caption => "CorelMate"` in `CorelMatePanel.cs`.
4. Added `scripts/Show-CorelMate.ps1` for rapid one-command Docker launch.
5. Added unit tests for workspace XML and in-place zip archive patching in `CorelMate.Tests`.
6. Updated `Install-Dev.ps1` and `packaging/Install-CorelMate.ps1` with safe timeout background COM execution.
7. Verified live installation in CorelDRAW 2026 (v27.2.0.135).

Testing performed:

- All unit and smoke tests passed in `CorelMate.Tests` (including XML and zip archive tests).
- Release build passed with 0 warnings and 0 errors.
- Package build via `Build-Release.ps1` succeeded and validated.
- Real-host installation via `Install-Dev.ps1` succeeded on CorelDRAW 2026 v27.2.0.135.

Follow-up: Merge through GitHub PR workflow to `main`.

## 2026-11-17: Master Engineering Audit, UI Redesign, Version Adaptation & Menu Integration

Task: Complete engineering audit, redesign the UI, integrate into the CorelDRAW application navigation menu, implement version-aware UI adaptation (2017–2026), and verify all features.

Reason: Fulfill Master Engineering Prompt requirements to transition CorelMate into a stable, version-adaptive, natively integrated CorelDRAW productivity companion.

Files/areas affected: `CorelMate.Core`, `CorelMate.Host`, `CorelMate.UI`, `CorelMate.Infrastructure`, `tests/CorelMate.Tests`, `scripts/`, `packaging/`, `.agent-memory/`, `CHANGELOG.md`.

What changed:

1. Created `CorelVersion`, `CorelInstallationInfo`, and `CorelCompatibilityRegistry` supporting CorelDRAW 2017 through 2026 (v19–v28).
2. Built `CorelVersionDetector` for multi-version registry and COM inspection.
3. Designed and added 5 authentic version design profiles (`Theme2017.xaml`, `Theme2019.xaml`, `Theme2021.xaml`, `Theme2023.xaml`, `Theme2026.xaml`) managed dynamically by `CorelMateThemeManager`.
4. Implemented native CorelDRAW main navigation menu integration via Addon XSLT (`UserDraw.xslt` + `Coreldrw.addon`) and companion GMS macro (`CorelMate.gms`).
5. Implemented `CorelDocumentInspector` measuring active document metrics, shapes breakdown, and unique font analysis.
6. Redesigned `CorelMatePanel.xaml` into a compact, professional dashboard with 6 segmented views (Dashboard, Badges, Curves, Inspect, Compat, Settings).
7. Expanded `CorelMate.Tests` covering version compatibility, major version parsing, document metrics, file logging, badge engine math, placeholder replacement, and CSV/XLSX imports.
8. Enhanced `Install-CorelMate.ps1` and `Install-Dev.ps1` with multi-version detection, non-elevated user AppData deployment, and clean uninstallation.
9. Validated complete release packaging with `Build-Release.ps1` producing `artifacts/CorelMate-0.2.0-docker.zip`.

Important decisions: Modular boundary preserved; CorelDRAW COM types strictly isolated in `CorelMate.Host`; UI communicates via abstracted host properties; User AppData used for unprivileged installation.

Testing performed:

- All unit and smoke tests passed in `CorelMate.Tests`.
- Release build passed with 0 warnings and 0 errors.
- Real-host installation and Docker display in CorelDRAW 27.2.0.135 passed.
- Package build and packaging safety validation passed.

Follow-up: Merge through GitHub PR workflow to `main`.

Task: Audit the existing CorelMate repository and establish persistent agent memory.

Reason: Create a reliable operating system for future coding sessions without changing application code.

Files/areas affected: New `AGENTS.md` and `.agent-memory/` only. Existing application files were read, not modified.

What changed: Documented the actual modular .NET/CorelDRAW architecture, WPF Docker path, commands, conventions, risks, security boundaries, and mandatory GitHub PR workflow.

Important decisions: Preserve the existing host boundary; never change `main` directly; every future change must be pushed on a branch and merged through a PR.

Testing performed: Read-only audit. Existing recorded validation remains Release build passed, smoke test passed, and real CorelDRAW Docker lifecycle passed.

Follow-up: Publish the complete baseline from a non-main branch through `https://github.com/logicbyroshan/CorelMate.git`; then verify the merged repository state.

## 2026-09-16: Bootstrap Publication

Task: Publish the audited baseline and bootstrap memory through the required GitHub workflow.

Reason: Establish the first reviewable repository history without direct application changes on `main`.

Files/areas affected: Git metadata and remote publication; no application source changes.

What changed: Created `origin`, published `chore/bootstrap-agent-memory`, created PR #1, passed the GitGuardian check, squash-merged it into `main`, and deleted the feature branch.

Important decisions: Created an empty metadata-only main base because the new GitHub repository had no base branch; all application files entered `main` through PR #1.

Testing performed: Verified clean local `main`, `origin/main` alignment, and merged PR state.

Follow-up: For every future change, use a non-main branch, push it, create a PR with `gh`, pass checks/review, merge the PR, and clean up the branch.

## 2026-09-16: Task 3 Packaging

Task: Determine the supported production packaging/startup path.

Reason: Separate reproducible release packaging from the verified developer COM bootstrap.

Files/areas affected: `scripts/Build-Release.ps1`, `packaging/`, `.gitignore`, README, and project documentation.

What changed: Added a clean/test/validate ZIP release process and package-local session install/remove scripts. The package contains only the WPF Docker assembly and required session tooling.

Important decisions: Do not invent a `.addon` schema or automatic .NET startup mechanism. Core-owned interop assemblies are not redistributed.

Testing performed: Release package build passed; extracted package install made the Docker visible in CorelDRAW 27.1.0.129; package uninstall removed it. A subsequent fresh-launch visibility query returned true, but rendered/functioning automatic startup was not confirmed.

Follow-up: Resolve whether the fresh-launch state is supported CorelDRAW workspace persistence or an official addon mechanism before claiming automatic startup.

## 2026-09-16: Task 4 Badge Generator

Task: Implement generic badge planning and the first CorelDRAW generation adapter.

Reason: Start the first product feature while preserving the verified WPF/host boundary.

Files/areas affected: `CorelMate.Badges`, `CorelMate.Host`, `CorelMate.UI`, tests, and documentation.

What changed: Added strict generic placeholders, dictionary-backed data rows, millimeter layout/page planning, recursive grouped-shape inspection, native duplicate/move, Corel text replacement, page creation, command grouping, and manual WPF controls.

Important decisions: Keep calculations pure; use native Corel object-model duplication instead of clipboard; preserve the selected master; use Corel's text replacement API for formatting preservation.

Testing performed: Pure smoke tests passed. Real CorelDRAW 27.1 temporary-document test generated three copies from a grouped master with two placeholders.

Follow-up: Test the WPF workflow interactively, overflow pages, undo/redo, formatting preservation, and rerun release packaging with all managed dependencies.

## 2026-09-16: Task 5 Workflow Hardening

Task: Harden the real Badge Generator user workflow.

Reason: Task 4 had a functional engine but only a pipe-delimited input area and no preview/reset/busy-state protection.

Files/areas affected: `CorelMate.UI`, `CorelMate.Host`, and Task 5 documentation.

What changed: Added dynamic variable-derived row editors, row-level validation, preview stats, reset, friendly error mapping, duplicate-submit protection, and captured-document validation.

Important decisions: Keep Corel mutations synchronous and preview pure; do not introduce MVVM/dependency frameworks or background COM work.

Testing performed: Build/tests passed. Real CorelDRAW 27.1 generated 100 badges over 5 pages in about 9 seconds; missing-value preflight rejected; grouped generation undo/redo restored shape counts.

Follow-up: Manually verify the WPF buttons and formatting/large-quantity behavior in a foreground CorelDRAW session.

## 2026-09-16: Task 6 Convert Text to Curves

Task: Implement selection-scoped Convert Text to Curves.

Reason: Add the second major CorelMate feature using CorelDRAW's native object model without flattening unrelated artwork.

Files/areas affected: `CorelMate.Curves`, `CorelMate.Host`, `CorelMate.UI`, tests, packaging, and documentation.

What changed: Added shared planned traversal, preflight summary, locked/hidden classification, native `Shape.ConvertToCurves()`, command grouping, WPF confirmation/result controls, and Curves regression coverage.

Testing performed: Build/tests passed. CorelDRAW 27.1 verified grouped artistic conversion, paragraph conversion, non-text preservation, locked/hidden counts, and Undo/Redo.

Follow-up: Verify WPF confirmation clicks and special containers/text-on-path before claiming full feature coverage.

## 2026-09-16: Task 7 CSV/XLSX Import

Task: Add local spreadsheet import to Badge Generator without creating a second generation pipeline.

Reason: Allow CSV/XLSX data to feed the existing validated `BadgeDataRow` and CorelDRAW generation path.

Files/areas affected: `CorelMate.Badges`, `CorelMate.UI`, tests, packaging documentation, and agent memory.

What changed: Added standards-aware CSV parsing, direct first-worksheet XLSX ZIP/XML reading, header normalization/mapping, duplicate/missing/extra-column handling, row/quantity validation, Unicode support, and WPF file import.

Testing performed: Synthetic CSV/XLSX import tests and full solution regression tests pass. No Excel COM or clipboard automation was used.

Follow-up: Perform foreground CorelDRAW file-picker/import and imported-data generation verification.

## 2026-10-05: Task 9 Modern UI Design System

Task: Modernize the CorelMate WPF Docker UI with an Adaptive Pro design system and segmented tabbed layout.

Reason: Transform the initial prototype UI into a visually polished, professional, and intuitive user experience matching modern CorelDRAW standards.

Files/areas affected: `src/CorelMate.UI/Themes/CorelMateTheme.xaml`, `src/CorelMate.UI/CorelMatePanel.xaml`, `src/CorelMate.UI/CorelMatePanel.cs`, `src/CorelMate.UI/CorelMate.UI.csproj`, and agent documentation.

What changed:

- Created an Adaptive Pro WPF theme resource dictionary with modern typography, dark slate surfaces, emerald gradients, card borders, and refined control templates.
- Added segmented tab navigation for Badges (`🏷️ Badges`), Text to Curves (`🔤 Curves`), and System Info (`⚙️ Info`).
- Added live host connection indicator pill with color-coded status dot.
- Added dynamic rounded variable pill badges (`{{VARIABLE}}`) in the master capture card.
- Implemented a 4-tile live layout metrics grid (`TOTAL`, `COLUMNS`, `PER PAGE`, `PAGES`).
- Restyled data entry table, layout form inputs, and buttons with primary/secondary hierarchy and interactive hover states.

Testing performed: Release solution build passed with 0 warnings/errors; smoke tests passed; release packaging succeeded.

## 2026-11-17: Reference Extension Reverse Engineering & Page-To-Curves Implementation

Task: Reverse-engineer reference extension `CdrPreflight Installer X7-2020` and implement a native, version-compatible Page-to-Curves, All-Pages-to-Curves, and Selection-to-Curves feature in CorelMate.

Reason: Fulfill user requirement to evaluate reference extension architecture, understand its curve conversion mechanisms, address its shortcomings, and build an independent, robust, non-destructive text-to-curves solution with document preservation.

Files/areas affected: `src/CorelMate.Curves/ConvertTextToCurvesService.cs`, `src/CorelMate.Host/CorelShapeTraversal.cs`, `src/CorelMate.Host/CorelTextToCurvesConverter.cs`, `src/CorelMate.Host/CorelMenuIntegration.cs`, `src/CorelMate.UI/CorelMatePanel.xaml`, `src/CorelMate.UI/CorelMatePanel.cs`, `tests/CorelMate.Tests/Program.cs`, `.agent-memory/`, `CHANGELOG.md`.

What changed:

- Extracted and reverse-engineered `CdrPreflight Installer X7-2020` (NSIS-3 extraction, MS-OVBA decompression of 11 VBA modules).
- Analyzed technical structure: IE MSHTML browser docker, GMS automation, recursive `s.Shapes.All` and `s.PowerClip.Shapes.All` traversal, `BeginCommandGroup` + optimization flag boosting.
- Enhanced `CorelMate.Curves`: Added `CurveConversionScope` (`SelectedObjects`, `CurrentPage`, `AllPages`), `CurveConversionOptions`, and extended `CurveConversionSummary` with detailed preflight/execution metrics.
- Enhanced `CorelMate.Host`: Upgraded `CorelShapeTraversal` to support Page and Document traversal, recursive group preservation without destructive ungrouping, PowerClip inspection, and layer lock/visibility tracking.
- Upgraded `CorelTextToCurvesConverter`: Added multi-scope preflight, document copy preservation (`SaveAsCopy`/`File.Copy` with `_curves.cdr` suffix), atomic undo command grouping, performance optimization toggling, and verification.
- Updated `CorelMenuIntegration`: Added native menu commands in `UserDraw.xslt` and companion macro subs in `CorelMate.gms` (`ConvertPageToCurves`, `ConvertAllPagesToCurves`, `ConvertSelectionToCurves`).
- Updated `CorelMate.UI`: Redesigned Curves tab with target scope selector, backup copy checkbox, preflight analysis breakdown, and conversion results.
- Expanded `CorelMate.Tests`: Added tests for scope resolution, preflight models, options, and summary metrics.

Testing performed: Solution build passed (0 warnings, 0 errors); smoke test suite passed; release packaging succeeded.

## 2026-11-17: Official Release CorelMate v1.18.1

Task: Package and publish the official production release CorelMate v1.18.1.

Reason: User request to establish and publish the latest official release designated as `CorelMate v1.18.1`.

Files/areas affected: `Directory.Build.props`, `scripts/Build-Release.ps1`, `src/CorelMate.UI/CorelMatePanel.xaml`, `README.md`, `CHANGELOG.md`, `.agent-memory/CURRENT_STATE.md`, `.agent-memory/TASK_HISTORY.md`.

What changed:

- Promoted solution version from 0.2.0 to 1.18.1 in `Directory.Build.props`.
- Updated release build script `Build-Release.ps1` to produce `CorelMate-1.18.1-docker.zip`.
- Updated WPF Docker UI version label to `1.18.1 (Production Release)`.
- Updated documentation and changelog with full release notes.

Testing performed: Solution build passed (0 warnings, 0 errors); smoke tests passed; release distribution package created and validated.

## 2026-11-17: Native GMS Execution Pipeline & Prohibited Icon Elimination

Task: Fix menu actions failing with "red loading spinner / prohibited icon and nothing happens" when clicking CorelMate navbar items.

Reason: User reported clicking navbar items showed a red loading/prohibited icon and nothing happened.

Files/areas affected: `src/CorelMate.Core/CorelWorkspacePatcher.cs`, `src/CorelMate.Host/CorelMenuIntegration.cs`, `tests/CorelMate.Tests/Program.cs`, `assets/gms/CorelMate.gms`, `assets/vba/CorelMate.bas`, `scripts/Install-Dev.ps1`, `packaging/Install-CorelMate.ps1`, `CHANGELOG.md`, `.agent-memory/CURRENT_STATE.md`, `.agent-memory/TASK_HISTORY.md`.

What changed:

- Diagnosed root cause: CorelDRAW's `dynamicCategory="2cc24a3e-fe24-4708-9a74-9c75406eebcd"` exclusively resolves macros indexed by `GMSManager` from `.gms` files in `Draw\GMS\`. CorelDRAW displayed the default unresolved macro icon (a hand with a red circle, interpreted as a "red load icon") and disabled execution.
- Generated and verified precompiled `CorelMate.gms` (Project: `CorelMate`, Module: `Workflows`) deploying all 7 macros directly into `Draw\GMS\`.
- Re-anchored dynamic commands across `CorelWorkspacePatcher.cs`, `CorelMenuIntegration.cs`, and `UserDraw.xslt` to `CorelMate.Workflows.*`.
- Removed conflicting `type="button"` attribute from macro `itemData` definitions.
- Hardened `Install-Dev.ps1` and `Install-CorelMate.ps1` to deploy `assets/gms/CorelMate.gms` directly into user AppData `Draw\GMS`.
- Updated smoke tests in `tests/CorelMate.Tests/Program.cs`.

Testing performed: Solution Release build passed (0 warnings, 0 errors); CorelMate.Tests smoke tests passed; verified fresh CorelDRAW session indexing of all 7 macros under `CorelMate.Workflows.*` in `GMSManager.Projects`; deployed via `Install-Dev.ps1`.

## 2026-12-04: Clean Text-Only 3-Item Navbar & Modern WPF Popup Modals

Task: Improve CorelMate UI in CorelDRAW while keeping all working navbar features functioning reliably: remove cluttered/duplicate menu icons, simplify steps via 3 direct menu items, and upgrade VBA `MsgBox` popups to modern WPF confirmation and result modals.

Reason: User requested cleaner navbar UX (no icons), easier steps from the nav menu, and modern popup modals without breaking existing working workflows.

Files/areas affected: `src/CorelMate.Core/ModalDialogProtocol.cs`, `src/CorelMate.Core/CorelWorkspacePatcher.cs`, `src/CorelMate.Host/CorelMenuIntegration.cs`, `src/CorelMate.Dialogs/*`, `CorelMate.sln`, `assets/vba/CorelMate.bas`, `assets/gms/CorelMate.gms`, `scripts/Install-Dev.ps1`, `scripts/Build-Release.ps1`, `packaging/Install-CorelMate.ps1`, `tests/CorelMate.Tests/Program.cs`, `.agent-memory/`, `CHANGELOG.md`.

What changed:

- Flattened the `CorelMate` navbar menu (before `Help`) to 3 clean text-only items (`Curves...`, `Export...`, `Color...`) using `noBmpOnMenu="true"` and removing `userSmallBitmap` elements and legacy nested submenus.
- Added `CorelMate.Dialogs` (`net48` WPF `WinExe`) providing modern auto Light/Dark themed Confirmation/Options modals (`ActionModalWindow`) and Result modals (`ResultModalWindow` with structured details card and `Open Folder` action), centered on CorelDRAW's window handle.
- Added `ModalDialogProtocol` in `CorelMate.Core` for UTF-16 Unicode-safe key-value communication between VBA and WPF modals.
- Added `OpenCurvesModal`, `OpenExportModal`, and `OpenColorModal` to `assets/vba/CorelMate.bas` while preserving all 7 direct workflow subs and automatic `MsgBox` fallback; natively recompiled `assets/gms/CorelMate.gms`.
- Updated `Install-Dev.ps1`, `Install-CorelMate.ps1`, `Build-Release.ps1`, and `CorelMate.Tests`.

Testing performed: Release solution build (0 warnings, 0 errors); `CorelMate.Tests` passed; native CorelDRAW GMS compilation verified 10 indexed macros; `Install-Dev.ps1` deployed cleanly to CorelDRAW 2026 workspace and Addons/GMS directories.

Follow-up: Merge via mandatory GitHub PR workflow to `main`.

## 2026-12-04: Universal Hindi Font & Encoding Converter

Task: Implement the Universal Hindi Converter (`Hindi Text Converter`) feature inside CorelMate with modular offline conversion engine, verified legacy & Unicode profiles, CorelDRAW text object integration (single/multi-object, formatting preservation, preview, atomic Undo), automated test suite, and Conversion Compatibility Matrix.

Reason: Enable CorelDRAW users to accurately convert Hindi text across Kruti Dev 010, DevLys 010, Shree Dev 0714, Shree Lipi Classic, Chanakya, Abbasi (Standard & Akshar), and Unicode Devanagari without manual retyping or risking document damage.

Files/areas affected: `src/CorelMate.HindiConverter/*`, `src/CorelMate.Host/CorelHindiConverterService.cs`, `src/CorelMate.Host/CorelMenuIntegration.cs`, `src/CorelMate.Core/CorelWorkspacePatcher.cs`, `src/CorelMate.Dialogs/HindiConverterWindow.*`, `src/CorelMate.Dialogs/CorelDrawTextBridge.cs`, `src/CorelMate.Dialogs/App.xaml.cs`, `assets/vba/CorelMate.bas`, `assets/gms/CorelMate.gms`, `scripts/Install-Dev.ps1`, `scripts/Build-Release.ps1`, `packaging/Install-CorelMate.ps1`, `tests/CorelMate.Tests/HindiConverterTests.cs`, `tests/CorelMate.Tests/Program.cs`, `docs/HINDI_CONVERTER.md`, `.agent-memory/`, `CHANGELOG.md`.

What changed:

- Built offline `CorelMate.HindiConverter` (`netstandard2.0`) routing every conversion through canonical Unicode Devanagari (`ConversionEngine`, `EncodingRegistry`, `CharacterMapper`, `UnicodeNormalizer`, `MatraReordering`, `ConjunctHandler`, `ValidationEngine`, `AutoDetector`).
- Empirically verified `Kruti Dev 010.ttf`, `DevLys 010.ttf` (190/190 match), `Abbasi Chanakya New Normal.TTF`, `Abbasi Akshar Bold.TTF`, and Symbol PUA `ABBASI72/96.TTF` (safely blocked as unsupported). Verified `Shree Dev 0714`, `Shree Lipi (Classic V4/V6)`, and `Chanakya` (including CP1252 C1 half-consonant slots 0x81/0x8D/0x8F/0x90).
- Integrated `Hindi Text Converter...` as a clean text-only item in the `CorelMate` navbar menu (`OpenHindiConverterModal`) launching modeless `HindiConverterWindow` with live CorelDRAW selection read, preview, formatting-preserving atomic CommandGroup apply, and Undo.
- Added automated test suite (`HindiConverterTests`) and `docs/HINDI_CONVERTER.md` with full Conversion Compatibility Matrix.

Testing performed: Release solution build (0 warnings, 0 errors); full `CorelMate.Tests` + `HindiConverterTests` passed; native CorelDRAW GMS compilation (11 macros indexed); STA WPF smoke test of `HindiConverterWindow`; live deployment via `Install-Dev.ps1` and workspace XML verification.

Follow-up: Merge via mandatory GitHub PR workflow to `main`.

## 2026-12-04: Native CorelDRAW Extension UI Polish & English-to-Hindi Support

Task: Simplify CorelMate modal UI to feel like a built-in CorelDRAW extension (`ShowInTaskbar="False"`, less cluttered layout, subtle native styling) and add English-to-Hindi phonetic conversion so English text (`Arial`, etc.) converts cleanly into any target Hindi font.

Reason: User screenshot showed `Arial` text misclassified as Kruti Dev, separate taskbar window styling, and overly designed/cluttered alert cards.

Files/areas affected: `src/CorelMate.HindiConverter/Profiles/EnglishPhoneticProfile.cs`, `src/CorelMate.HindiConverter/Core/EncodingRegistry.cs`, `src/CorelMate.HindiConverter/Core/ConversionEngine.cs`, `src/CorelMate.HindiConverter/Core/AutoDetector.cs`, `src/CorelMate.Dialogs/*`, `scripts/Install-Dev.ps1`, `packaging/Install-CorelMate.ps1`, `tests/CorelMate.Tests/HindiConverterTests.cs`, `docs/HINDI_CONVERTER.md`, `.agent-memory/`, `CHANGELOG.md`.

What changed:

- Added `EnglishPhoneticProfile` (`English (Type in Hindi)`) + Latin font guard in `AutoDetector`.
- Redesigned `HindiConverterWindow`, `ActionModalWindow`, `ResultModalWindow`, and themes to crisp CorelDRAW-native extension UI (`ShowInTaskbar="False"`, 4px corners, `#0066CC` accent, live conversion, single-line status bar).
- Added running-CorelDRAW warning in install scripts and added English-to-Hindi tests.

Testing performed: Full Release build (0 warnings, 0 errors), all `CorelMate.Tests` + `HindiConverterTests` passed, STA WPF smoke test of all 3 modal windows, and clean local install via `Install-Dev.ps1`.

Follow-up: Merge via mandatory GitHub PR workflow to `main`.

## 2026-12-04: Native Right-Side CorelDRAW Dockers (Hindi & IDCard) & Single-Word Menus

Task: Convert Hindi Converter and ID Card Export into native right-side CorelDRAW Dockers matching CorelDRAW 2026's native Docker UI, and shorten all CorelMate menu item captions to single words.

Reason: Designers need Hindi conversion and ID Card field inspection/export open side-by-side in the right dock tray (like CorelDRAW's `Text` docker) without blocking modals, and requested single-word menu item names.

Files/areas affected: `src/CorelMate.UI/CorelMate.UI.csproj`, `src/CorelMate.UI/Themes/CorelDockerTheme.xaml`, `src/CorelMate.UI/CorelDrawDockerBridge.cs`, `src/CorelMate.UI/HindiDockerPanel.*`, `src/CorelMate.UI/IdCardDockerPanel.*`, `src/CorelMate.Core/CorelWorkspacePatcher.cs`, `src/CorelMate.Host/CorelMenuIntegration.cs`, `assets/vba/CorelMate.bas`, `scripts/Install-Dev.ps1`, `packaging/Install-CorelMate.ps1`, `tests/CorelMate.Tests/Program.cs`, `CHANGELOG.md`, `.agent-memory/`.

What changed:

- Created `HindiDockerPanel` (`Hindi`) and `IdCardDockerPanel` (`IDCard`) public parameterless WPF `UserControl`s styled with `CorelDockerTheme.xaml` (`#F3F3F3` surface, compact `23px` controls, `2px` radius, `#0066CC` Corel accent).
- Built `CorelDrawDockerBridge` providing late-bound COM support for Hindi selection read/apply/undo and ID Card field scanning/selection/renaming/PDF+JSON export.
- Updated `CorelWorkspacePatcher` and `CorelMenuIntegration` with single-word menu items (`Curves`, `Export`, `Color`, `IDCard`, `Hindi`) and native `*Docker` / `wpfhost` / `RightDockTrayGuid` registrations, removing the old combined Docker.
- Updated `Install-Dev.ps1`, `Install-CorelMate.ps1`, `CorelMate.bas`, and `CorelMate.Tests`.

Testing performed: Release build passed (0 warnings, 0 errors); `CorelMate.Tests` + `HindiConverterTests` passed; STA WPF smoke test passed for `HindiDockerPanel` and `IdCardDockerPanel`; `Install-Dev.ps1` deployed runtime binaries and patched workspace XML. Live CorelDRAW visual/COM test deferred until user closes and restarts running CorelDRAW.

Follow-up: Re-run `scripts\Install-Dev.ps1` with CorelDRAW closed if CorelDRAW overwrites `_default.cdws` on exit, verify visually in CorelDRAW 2026, and re-save `assets/gms/CorelMate.gms` if GMS fallback macro needs `ToggleHindiDocker`/`ToggleIdCardDocker`.

## 2026-12-04: Dual-Mode Hindi Docker Checkboxes & Bidirectional English-Hindi Transliteration

Task: Add 2 mode checkboxes in the Hindi Docker (`Hindi Font Map` as default + `English ↔ Hindi` bidirectional mode) backed by a lightweight open-source-style Sanscript/ITRANS + Hindi schwa-deletion engine working cleanly for both typed text and CorelDRAW selection.

Reason: Designers need Font Map mode by default so legacy Hindi conversions retain exact meaning across DevLys/Kruti/Shree fonts without Arial misdetection, plus an explicit mode to convert English/Hinglish -> Unicode Hindi -> DevLys/etc. and Hindi -> English.

Files/areas affected: `src/CorelMate.HindiConverter/Profiles/EnglishPhoneticProfile.cs`, `src/CorelMate.HindiConverter/Core/EncodingRegistry.cs`, `src/CorelMate.HindiConverter/Core/ConversionEngine.cs`, `src/CorelMate.HindiConverter/Core/AutoDetector.cs`, `src/CorelMate.UI/HindiDockerPanel.*`, `tests/CorelMate.Tests/HindiConverterTests.cs`, `CHANGELOG.md`, `.agent-memory/`.

What changed:

- Upgraded `EnglishPhoneticProfile` with bidirectional Sanscript/ITRANS + natural Hinglish transliteration, Title-Case handling, vocalic `ri` context fix, DTP lexicon, and Devanagari -> Roman Hindi schwa deletion (`SupportsDecode = true`, `SupportsEncode = true`).
- Added `EncodingRegistry.CreateWithEnglishPhonetic()` and excluded `english_phonetic` from `AutoDetector` font/legacy guessing so `Hindi Font Map` auto-detection remains pure.
- Added `FontMapModeCheckBox` (default checked) and `EnglishHindiModeCheckBox` to `HindiDockerPanel` supporting both typed input and selected CorelDRAW objects.
- Added automated round-trip and bilingual tests in `HindiConverterTests.cs`.

Testing performed: Release solution build, `CorelMate.Tests` + `HindiConverterTests`, STA WPF smoke check, and local deployment via `Install-Dev.ps1`.

Follow-up: Re-run `scripts\Install-Dev.ps1` with CorelDRAW closed if CorelDRAW is currently running, then merge via PR.

## 2026-12-04: Google Input Tools-Style Word Suggestions & Hinglish Phonetic Fixes

Task: Add interactive Google Input Tools–style word alternative selection to the Hindi Docker and fix real-world Hinglish conversion mistakes spotted across common Indian names/words.

Reason: Rule-based transliteration needs user-selectable word alternatives (short/long vowels, dental/retroflex, sibilants, anusvara) that update both Unicode and legacy font targets and remember user choices.

Files/areas affected: `src/CorelMate.HindiConverter/Core/Models.cs`, `src/CorelMate.HindiConverter/Core/ConversionEngine.cs`, `src/CorelMate.HindiConverter/Profiles/EnglishPhoneticProfile.cs`, `src/CorelMate.UI/CorelDrawDockerBridge.cs`, `src/CorelMate.UI/HindiDockerPanel.*`, `tests/CorelMate.Tests/HindiConverterTests.cs`, `CHANGELOG.md`, `.agent-memory/`.

What changed:

- Fixed `ri` vocalic trigger after vowels (`harish` -> `हरीश`), `m` anusvara overtriggering (`mamta` -> `ममता`), `-a`/`-i`/`-u`/`-ai` ending rules (`kavita` -> `कविता`, `desai` -> `देसाई`, `raju` -> `राजू`), and expanded lexicon.
- Implemented `GetCandidatesForWord` and `GetUnicodeWordVariants` in `EnglishPhoneticProfile` plus `ConversionRequest.WordOverrides`.
- Added cursor-tracking suggestion pill bar (`Click` + `Alt+1..6` shortcuts) in `HindiDockerPanel` with local persistence in `%LOCALAPPDATA%\CorelMate\hindi_word_overrides.txt` and override propagation into `DevLys`/`Kruti`/`Shree` and CorelDRAW selection apply.
- Expanded `HindiConverterTests.cs` with real-word assertions, suggestion generation checks, and override chaining tests.

Testing performed: Release build, full `CorelMate.Tests` + `HindiConverterTests`, STA WPF suggestion bar E2E test, and local deployment via `Install-Dev.ps1`.

Follow-up: Re-run `Install-Dev.ps1` with CorelDRAW closed if CorelDRAW is open, then merge via PR.

## 2026-12-04: Right-Tray '+' Dockers Menu Divider + Entries

Task: Add a separator divider followed by `IDCard` and `Hindi` at the bottom of CorelDRAW's right-tray `+` Dockers popup list.

Reason: Screenshot `media_1796381403131_b1352fa3.jpg` showed `Hindi` active on the right tray while the `+` popup list did not yet list `IDCard` and `Hindi` after `Learn`.

Files/areas affected: `src/CorelMate.Core/CorelWorkspacePatcher.cs`, `src/CorelMate.Host/CorelMenuIntegration.cs`, `tests/CorelMate.Tests/Program.cs`, `CHANGELOG.md`, `.agent-memory/`.

What changed:

- Identified CorelDRAW's `+` Dockers commandBar GUID `3eaa9bbe-28fd-4672-9128-02974ee96332` (`nonLocalizableName="Dockers"`) from `DrawUI.xml` and `_default.cdws`.
- Appended `SeparatorItemGuid` (`266435b4-6e53-460f-9fa7-f45be187d400`) + `CmdIdCardDockerGuid` (`IDCard`) + `CmdHindiConverterModalGuid` (`Hindi`) at the bottom of `3eaa9bbe-28fd-4672-9128-02974ee96332` in both `CorelWorkspacePatcher` and `CorelMenuIntegration` (`UserDraw.xslt`).
- Updated XML assertions in `tests/CorelMate.Tests/Program.cs`.

Testing performed: Release build, full `CorelMate.Tests` + `HindiConverterTests`, and local installation via `Install-Dev.ps1`.

Follow-up: Re-run `Install-Dev.ps1` with CorelDRAW closed if running CorelDRAW held DLL/workspace locks, then merge via PR.

## 2026-12-04: IDCard `@Tag` Placeholders & Select-First `+ Add Field` Workflow

Task: Replace `<<...>>` placeholder syntax with `@Tag` (`@Name`, `@DOB`, `@Photo`, `@CustomField`) and enforce select-first custom field creation (`select text/shape on CorelDRAW design -> click + Add Field`).

Reason: User requested cleaner `@`/`#` placeholder naming on designs and mapping fields, plus an unmistakable flow where selecting an object in CorelDRAW first lets `+ Add Field` promote/tag it immediately.

Files/areas affected: `src/CorelMate.Core/IdCardTemplateAnalyzer.cs`, `src/CorelMate.UI/CorelDrawDockerBridge.cs`, `src/CorelMate.UI/IdCardDockerPanel.xaml`, `src/CorelMate.UI/IdCardDockerPanel.xaml.cs`, `src/CorelMate.UI/IdCardConfirmWindow.xaml.cs`, `docs/PRINTFLOW_API.md`, `tests/CorelMate.Tests/Program.cs`, `CHANGELOG.md`, `.agent-memory/`.

What changed:

- Replaced `<<...>>` defaults and regex outputs in `IdCardTemplateAnalyzer` with `@Name`, `@DOB`, `@Photo`, `@Field` and added `@Tag` / `#Tag` recognition on CorelDRAW canvas text (e.g. `@Name`, `#FatherName`, `ROLL NO : @RollNo`) with negative lookbehind guarding email addresses (`info@school.com`).
- Added `IdCardTemplateAnalyzer.FormatTagToken` and `InferTagForManualSelection` helpers.
- Updated `CorelDrawDockerBridge`, `IdCardConfirmWindow`, `IdCardDockerPanel`, and `PRINTFLOW_API.md` to `@Tag` formatting, renamed `+ Add Sel` to `+ Add Field` with clear select-first messaging, auto-focused `PlaceholderTagTextBox`, and added Enter key handler to trigger `Update`.
- Updated existing ID Card test assertions in `tests/CorelMate.Tests/Program.cs` to `@Tag` format and added case #18 verifying `@`/`#` tag parsing and manual selection inference.

Testing performed: Release build (`0 Warnings, 0 Errors`), full `CorelMate.Tests` + `HindiConverterTests`, STA WPF instantiation smoke test (`IdCardDockerPanel`, `IdCardConfirmWindow`), and `scripts\Install-Dev.ps1`.

Follow-up: Merge through GitHub PR workflow to `main`.

## 2026-12-04: Expand IDCard Field Heuristics & Decision AI Context (Class/Section, Unkeyed Name/Designation, Parent Variants)

Task: Improve both deterministic field rules and local `kev-0.8b` `/v1/systemone` decision accuracy across stacked, side-by-side, inline real-sample, and unkeyed ID Card layouts (especially Indian school Class & Section patterns like `XII - "A"`, `X`, `10`, `10th` and `Ft's` / `Guardian` / `Parents` / `Mother` name labels).

Reason: Real cards often omit `XXXX` masks or omit keys completely on Name, Designation, and Class - "Section", and mix stacked, side-by-side, and inline formats.

Files/areas affected: `src/CorelMate.Core/IdCardTemplateAnalyzer.cs`, `src/CorelMate.Core/SystemOneSchema.cs`, `tests/CorelMate.Tests/Program.cs`, `CHANGELOG.md`, `.agent-memory/`.

What changed:

- Expanded `KnownKeyLabels` and `NormalizePlaceholderFromLabel` with `@GuardianName`, `@ParentsName`, `@MotherName`, `Ft's Name` / `F's Name` -> `@FatherHusbandName`, and separate `Section` (`@Section`) vs `Class & Sec` (`@Class`).
- Added `PromoteUnkeyedRealSampleValues` promoting real unkeyed Name below Photo and real Designation below Name or matching `StandaloneDesignationTitles`.
- Added `ClassSectionValueRegex` and `IsUnkeyedClassOrSectionShape` recognizing `XII`, `X`, `10`, `10th`, `XII - "A"`, `LKG - "A"`, `UKG` both standalone and paired.
- Updated `TryAnalyzeCompositeInlineLines` to accept mid-card real values on known keys (`CLASS : 10th - "B"`, `PARENTS NAME : Ramesh & Sunita`) while guarding school/footer contact lines.
- Enriched `SystemOneSchema` `state.texts` (`hasColon`, `belowPhoto`, `prelimRole`, `prelimTag`), expanded `role_{id}` / `tag_{id}` criteria, and protected new unkeyed rule inferences against low-confidence AI flips.

Testing performed: Release build, full `CorelMate.Tests` + `HindiConverterTests`, and local deployment via `scripts\Install-Dev.ps1`.

Follow-up: Merge through GitHub PR workflow to `main`.

## 2026-12-05: Fix Missing Phone/Contact Numbers, PowerClip Text Traversal & Known `@Tag` Preset Selector

Task: Deep-dive and fix why Phone No. / Contact No. fields were missed on CorelDRAW ID cards, plus expose all supported dynamic `@Tag` field names in the IDCard Docker editor.

Reason: Multiple real causes combined to hide phone/contact numbers: `Phone`+`Contact`+`Mobile` collided onto one `mobile` key and dropped the second one in `EnforceStrictFieldUniqueness`; bottom-band cards (`>= 86%` Y) clipped Phone/Contact rows; spaced/hyphenated phone masks (`98765 43210`, `0123456789`, `PH. NO. - ...`), `\v` soft line breaks, and `PowerClip` containers were not traversed; and the Docker `Tag` box gave no list of known fields.

Files/areas affected: `src/CorelMate.Core/IdCardTemplateAnalyzer.cs`, `src/CorelMate.Core/SystemOneSchema.cs`, `src/CorelMate.UI/CorelDrawDockerBridge.cs`, `src/CorelMate.UI/IdCardDockerPanel.xaml`, `src/CorelMate.UI/IdCardDockerPanel.xaml.cs`, `tests/CorelMate.Tests/Program.cs`, `CHANGELOG.md`, `.agent-memory/`.

What changed:

- Separated `@Phone`, `@Contact`, `@Mobile`, `@WhatsApp`, `@EmergencyContact`, `@RollNo`, `@AdmissionNo`, `@House`, `@BusRoute`, `@Session` and allowed multiple phone-type fields per card.
- Raised `PromotePairedRealValuesForUnpairedKeys` bottom threshold to `0.94 * PageHeightMm`, widened right-side gap to `36mm`, added `InlineDashLineRegex` (`-` / `–`), expanded `IsPhoneMask`, and promoted unkeyed card-body phone lines.
- Normalized CorelDRAW `\u000b`/`\u0003` soft returns and added `PowerClip.Shapes.All()` traversal to `CollectAllPageShapesWithParentRecursive` and `FindShapeByStaticIdRecursive`.
- Replaced `PlaceholderTagTextBox` with editable `PlaceholderTagComboBox` bound to `IdCardTemplateAnalyzer.StandardTagOptions` (`+` Enter to apply).

Testing performed: Release build (`0 Warnings, 0 Errors`), full `CorelMate.Tests` + `HindiConverterTests` (including new multi-phone/bottom-band/soft-break test #20), STA WPF instantiation smoke check for `IdCardDockerPanel`, and local deploy via `scripts\Install-Dev.ps1`.

Follow-up: Merge through GitHub PR workflow to `main`.

## 2026-12-05: Left-Icon Key Pairing & Centered No-Key Stack Priority (5 ID Card Field Modes)

Task: Implement full detection for all 5 user-described ID card field types: stacked key-above-value, left-key right-value, left-icon right-value, centered no-key stacks (`Name` -> `Class/Section` -> `Designation`), and inline key:value.

Reason: Many modern ID card designs replace text captions (`Phone:`, `Email:`, `Address:`, `DOB:`) with small vector/group icons to the left of the text box, and unkeyed center-aligned designs stack `Name`, then `Class/Section`, then `Designation`.

Files/areas affected: `src/CorelMate.Core/IdCardTemplateAnalyzer.cs`, `src/CorelMate.Core/SystemOneSchema.cs`, `tests/CorelMate.Tests/Program.cs`, `CHANGELOG.md`, `.agent-memory/`.

What changed:

- Added `HasLeftFieldIcon` and `PromoteIconPairedValues` + `ClassifyIconPairedValue` detecting `1.2–9.5 mm` icon graphics immediately left of body text (center or top-line aligned for multi-line address boxes) while guarding static footer banners.
- Added `IsCenteredText` and updated `PromoteUnkeyedRealSampleValues` so centered fields rank above off-center text and `Designation` resolves right below `Name` or directly below `Class` when `Name -> Class -> Designation` are stacked cleanly.
- Updated `SystemOneSchema` `state.texts` (`hasLeftIcon`, `centered`), `role_{id}` 5-mode instructions, and `inferred_icon_value` confidence guard.
- Added Test 21 in `tests/CorelMate.Tests/Program.cs` covering icon-paired Phone/DOB/Email/multi-line Address, footer guard, and centered `Name -> Class -> Designation`.

Testing performed: Release build (`0 Warnings, 0 Errors`), full `CorelMate.Tests` + `HindiConverterTests`, and local deployment via `scripts\Install-Dev.ps1`.

Follow-up: Merge through GitHub PR workflow to `main`.

## 2026-12-05: ProPanel Client Fields API, 2-Step Checklist, Target-Guided Scan & Strict Cross-Check

Task: Connect `IDCard` Docker to ProPanel API to fetch a client's expected ID card fields in Step 1 (check/uncheck), scan the card for ONLY checked fields in Step 2, and enforce strict cross-checking so missing fields block template generation until resolved.

Reason: Knowing the exact expected client fields ahead of time prevents missed/wrong guesses on complex cards and guarantees designers never export a partial template missing required client fields.

Files/areas affected: `src/CorelMate.Core/ProPanelModels.cs`, `src/CorelMate.Core/IdCardTemplateAnalyzer.cs`, `src/CorelMate.Core/SystemOneSchema.cs`, `src/CorelMate.UI/ProPanelApiClient.cs`, `src/CorelMate.UI/CorelDrawDockerBridge.cs`, `src/CorelMate.UI/SystemOneHttpClient.cs`, `src/CorelMate.UI/IdCardDockerPanel.xaml`, `src/CorelMate.UI/IdCardDockerPanel.xaml.cs`, `docs/PROPANEL_API.md`, `tests/CorelMate.Tests/Program.cs`, `CHANGELOG.md`, `.agent-memory/`.

What changed:

- Added `ProPanelExpectedField`, `ProPanelClientProfile`, `ProPanelCrossCheckResult`, and `ProPanelSchemaHelper` (`TryBuildFetchUri`, `ParseClientFieldsResponse`, `EvaluateCrossCheck`) plus `ProPanelApiClient`.
- Added target-guided `AnalyzePage(input, targetFields)` + `ApplyTargetFieldGuidance` (matching compatible targets like Phone/Mobile, rescuing missing targets via semantic rules, and demoting unchecked guesses) and `expectedFields` hints in `SystemOneSchema`.
- Redesigned `IdCardDockerPanel` into an integrated 2-step flow: Step 1 Client ID Fetch + checkboxes + Next/Skip, Step 2 Cross-Check chip bar (`✓ @Tag` / `⚠ @Tag`), pre-filling first missing tag on `+ Add Field`, and strict `ExportButton` gating until all checked ProPanel fields match.
- Documented endpoint contract in `docs/PROPANEL_API.md` and added Test 22 in `tests/CorelMate.Tests/Program.cs`.

Testing performed: Release build (`0 Warnings, 0 Errors`), full `CorelMate.Tests` + `HindiConverterTests`, STA WPF instantiation smoke check for `IdCardDockerPanel` 2-step UI, and local deployment via `scripts\Install-Dev.ps1`.

Follow-up: Merge through GitHub PR workflow to `main`.

## 2026-12-05: Interactive Ask-User Missing Field Resolver, Step 1 Presets & Direct Canvas Field Insertion

Task: Ensure designers can populate/customize expected fields manually in Step 1 when needed, and in Step 2 actively ask the designer how to resolve any missing field (`Link Selection`, `+ Add on Card`, or `Not Needed`).

Reason: User requested that if ProPanel fields are missing or offline, CorelMate should prompt the designer directly so they can request/add fields manually on the card rather than hitting a passive disabled state.

Files/areas affected: `src/CorelMate.Core/ProPanelModels.cs`, `src/CorelMate.UI/CorelDrawDockerBridge.cs`, `src/CorelMate.UI/IdCardDockerPanel.xaml`, `src/CorelMate.UI/IdCardDockerPanel.xaml.cs`, `tests/CorelMate.Tests/Program.cs`, `CHANGELOG.md`, `.agent-memory/`.

What changed:

- Added `ProPanelSchemaHelper.CreateCommonPresets()` and Step 1 `Presets` button alongside `Fetch` and `+ Add`.
- Added `CorelDrawDockerBridge.FromMillimeters` and `CreateMissingFieldOnActivePage(...)` using `Layer.CreateRectangle` / `Layer.CreateArtisticText` wrapped in `doc.BeginCommandGroup(...)`.
- Added `MissingFieldAskPanel` in `IdCardDockerPanel` with `Link Selection`, `+ Add on Card`, and `Not Needed`, plus an interactive cross-check prompt when `Generate Template` is clicked with missing fields.
- Added Test 23 in `tests/CorelMate.Tests/Program.cs`.

Testing performed: Release build (`0 Warnings, 0 Errors`), full `CorelMate.Tests` + `HindiConverterTests`, STA WPF smoke check verifying `MissingFieldAskPanel` / `LoadPresetsButton`, and local deployment via `scripts\Install-Dev.ps1`.

Follow-up: Merge through GitHub PR workflow to `main`.
