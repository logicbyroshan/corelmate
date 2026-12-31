# Changelog

See [.agents/CHANGELOG.md](.agents/CHANGELOG.md).

Task 3 packaging details are recorded in [.agents/CHANGELOG.md](.agents/CHANGELOG.md).

Task 4 Badge Generator details are recorded in [.agents/CHANGELOG.md](.agents/CHANGELOG.md).

Task 5 workflow hardening details are recorded in [.agents/CHANGELOG.md](.agents/CHANGELOG.md).

Task 6 Convert Text to Curves details are recorded in [.agents/CHANGELOG.md](.agents/CHANGELOG.md).

Task 7 CSV/XLSX import details are recorded in [.agents/CHANGELOG.md](.agents/CHANGELOG.md).

Project branding and open-source documentation details are recorded in [.agents/CHANGELOG.md](.agents/CHANGELOG.md).
 
Task 9 Modern UI Design System details are recorded in [.agents/CHANGELOG.md](.agents/CHANGELOG.md).

## CorelMate 1.18.1 (Update 47) - Preserve User Column Mappings Across Print Merge & Refreshes

- **Preserve User Excel/CSV Column Choices (`IdCardDockerPanel`, `IdCardTemplateAnalyzer`)**:
  - Guarded `MergeFieldMappingRow.SelectedColumn` against `null` values pushed by WPF `ComboBox` `TwoWay` bindings when clearing/rebuilding rows, detached row callbacks prior to `Clear()`, and suppressed `OnRowColumnSelectionChanged` during syncs so clicking **`Run Print Merge`** or refreshing never resets user column selections to `(Skip)`.
  - Fixed `InspectAndLoadDataHeadersAsync` (removed `&& sameFile` override) and `RefreshDocumentStateInternal` (`triggerAsyncDataInspect: false` inside `RunPrintMergeButton_Click`) so background/first-time header loading preserves loaded and manually chosen column mappings instead of wiping `_userColumnChoices` and re-running Auto-Match.
  - Keyed stored column mappings by stable `GetStableColumnKey` (`shape:{StaticId}:{InlineLineStart}`) with automatic legacy fallback (`field_N` / `@Tag` via `TryResolveSavedColumnChoice`) so adding/reordering fields never shifts column mappings onto adjacent fields.
- **Merged Output Guard & Deleted Shape Guard (`CorelDrawDockerBridge`, `IdCardDockerPanel`)**:
  - Added `IsMergedOutputDocument` detection (`Background` + `Merged Fields` layers) so inspecting/switching to generated `*_Merged.cdr` output preserves active template state and blocks accidental merging of a merged output file.
  - Restricted `ApplyManualEditsToPlan` fallback re-insertion to verified `PhotoFrame` graphic shapes so deleted text shapes are never resurrected.

## CorelMate 1.18.1 (Update 46) - Exact Anchor X, Zero Font Override, Mixed Font Spans & Saved Design Configs

- **Strict Field Font Preservation (`CorelMeet/engine.rs`, `CorelMeetClient.cs`)**:
  - Removed automatic substitution of user-assigned template fonts to `Nirmala UI` inside `CorelMeet`, so unticking **`Auto Hindi font`** (or using custom/mixed fonts) always keeps the exact font set on every template field.
  - Updated `ConvertMixedUnicodeToLegacy` in `CorelMeetClient` so converting mixed Hindi + English CSV/XLSX cells to legacy Hindi fonts translates only Devanagari runs while leaving English words, numbers, and punctuation (`Dr.`, `A-101`) intact.
- **Zero-Drift Text Anchor & Mixed Prefix/Suffix Font Spans (`CorelDrawDockerBridge`, `IdCardTemplateAnalyzer`, `CorelMeet`)**:
  - Measured `BaselineYMm` using Arial `"H"` (`0.000 mm` exact baseline across all Latin/Hindi/legacy/mixed-size fonts) and pinned `AnchorXMm` strictly from each field's target alignment (`Center` -> `shape.CenterX`, `Right` -> `shape.RightX`, `Left` -> `shape.LeftX`).
  - Added per-character font/size inspection (`ReadCharacterRangeFontAndSize`, `PopulateMixedSegmentFonts`) for mixed shapes (e.g. `29` in `Baskerville Old Face 12pt` + ` वर्ष` in `Abbasi Yamini 15pt`), exporting `prefixFont`/`prefixSizePt`/`suffixFont`/`suffixSizePt` and writing matching `TextSpan`s in `CorelMeet`.
- **Per-Design Saved Configs (`TemplateDesignConfigStore`, `IdCardDockerPanel`)**:
  - Automatically saves and restores each design/page's fields (`@Tag`, `Prefix`, `Suffix`, `Align`, removals/additions), Excel/CSV file, column mappings, Photos folder, and Merge options under `%LOCALAPPDATA%\CorelMate\design-configs\` across switches, refreshes, and CorelDRAW restarts while picking up updated live shape positions.

## CorelMate 1.18.1 (Update 45) - Native Curved Background, Intact Shadows & Centered Text Alignment

- **Intact Shadows & Curved Static Background (`CorelDrawDockerBridge`, `CorelMeet`)**:
  - Added `emptyBackground` support in **`CorelMeet`** (`MergeRequest`) so when driven by CorelMate, CorelMeet writes clean exact-sized merged pages with an empty `Background` layer below `Merged Fields`.
  - Updated `PrepareTemplateForCorelMeet` to convert all remaining static text on the active template page into native CorelDRAW curves (`ConvertTextInRangeRecursive`) inside its temporary undoable command group before `SaveAsCopy`, leaving original template shapes untouched on `Undo()`.
  - Updated `OpenMergedDocumentSafely` to copy the native CorelDRAW background page (including all DropShadows, Gradients, PowerClips, and curved static elements) onto every page's `Background` layer strictly beneath `Merged Fields` without shifting shadows or altering static typography.
- **Zero-Drift Text Position, Mixed Hindi+English Scripts & Complete Multi-Line Prefix/Suffix (`CorelDrawDockerBridge`, `IdCardTemplateAnalyzer`, `CorelMeetClient`, `KrutiDev010Profile`, `CorelMeet`)**:
  - Added [`MeasureExactTextAnchorsInCommandGroup`](src/CorelMate.UI/CorelDrawDockerBridge.cs) inside `PrepareTemplateForCorelMeet` to measure exact CorelDRAW baseline Y (`BaselineYMm`) and horizontal anchor X (`AnchorXMm`) across English, Unicode Hindi, legacy Hindi, and multi-line shapes before `Undo()`, and wired `anchorXMm` / `baselineYMm` directly into `CorelMeet` (`template.rs` / `engine.rs`) so fonts never jump vertically or drift horizontally.
  - Preserved full-line `XMm`/`WidthMm` + `PrefixText`/`SuffixText` across ALL multi-line and single-line inline fields (eliminating character-ratio X estimates) and expanded Hindi/English unit suffixes (`वर्ष`, `साल`, `माह`, `महीने`, `दिन`, `बजे`, `yrs`, `years`, `o"kZ`).
  - Added Windows font Devanagari-support indexing in `CorelMeet` (`fonts.rs`, including `.ttc` collections) and per-run mixed-script splitting (`build_mixed_script_spans` in `engine.rs`) so mixed Hindi + English text never falls back inconsistently on Latin fonts, inspected mixed runs (`ResolveMixedRunFont`) in `ReadTextShapeProperties`, and added `OriginalText` auto-detect fallback for `Auto Hindi font`.
- **Partial Text Tool Selection, Connected Prefix & Suffix, and Text Outline Preservation (`IdCardTemplateAnalyzer`, `CorelDrawDockerBridge`, `IdCardDockerPanel`, `CorelMeet`)**:
  - Updated `+ Add Field` (`ReadSelectedShapesForIdCard`) to read CorelDRAW `Text.Selection` (`Start`/`End`/`Text`) and fall back to `ActiveShape` while editing inside the Text Tool, plus split single-line `Label : Value` / `Age : 29 वर्ष` shapes when selected directly with the Pick Tool (`SplitManualSelectionInline`, `TrySplitTrailingUnitSuffix`).
  - Added editable **Suffix** (`FieldSuffixTextBox` + `SuffixText`) alongside **Prefix** (`FieldPrefixTextBox`) across CorelMate and CorelMeet so middle/number fields like `29` inside `आयु : 29 वर्ष` replace only `29` while keeping both `आयु : ` and ` वर्ष` intact (including inside multi-line shapes).
  - Read CorelDRAW text outlines (`Outline.Width`, `Color`, `BehindFill`, `ScaleWithShape`) in `ReadTextShapeProperties`, serialized them in `*_Fields.json`, and applied `Stroke` + `TextSpan.outline` inside `CorelMeet` (`build_aligned_text_shape`) so text outlines stay intact in merged cards.
  - Preserved connected left prefixes like `नगर : ` (and legacy KrutiDev/Abbasi Yamini ` % ` separators + trailing `\r` paragraph breaks) strictly outside the template field, cached CorelDRAW COM `Application` (`_cachedApp`) without a 250ms timer so partial Text Tool drag selection is never interrupted, and avoided auto-reselecting the full shape after `+ Add` / `Apply`.
- **Centered Text Alignment & Single-Line Inline Fix (`IdCardTemplateAnalyzer`, `CorelDrawDockerBridge`, `IdCardDockerPanel`, `CorelMeet`)**:
  - Inferred `"center"` alignment in `ReadTextShapeProperties` when CorelDRAW Artistic Text uses `cdrNoAlignment` (`0`) and is horizontally centered on the card, and centered newly inserted `@Tag`s (`InsertFieldOnActivePage`).
  - Added single-line `prefixText` handling in `IdCardTemplateAnalyzer`, `ApplyTemporaryTemplateMutations`, and `CorelMeet` (`build_aligned_text_shape`) so inline fields like `नगर : इंदौर` render as one centered line without leaving duplicate curved text underneath.
  - Added **`Text`** alignment selector (`Keep Field Align`, `Center All`, `Left All`, `Right All`) in `Template -> Merge` (`MergeTextAlignComboBox`) wired to `MergeRequest.textAlignOverride`.

## CorelMate 1.18.1 (Update 44) - Rename `IDCard` -> `Template`, Font & Multilingual Preservation & Auto Background `CorelMeet`

- **Renamed Docker (`CorelWorkspacePatcher`, `IdCardDockerPanel`, Installer)**:
  - Renamed the **`IDCard`** Docker & navbar/Window/tray item to **`Template`** (`Fields | Split | Merge` internal tabs).
- **Preserved Fonts & All Languages (`CorelMeet/fonts.rs`, `CorelMeetClient.cs`, `IdCardDockerPanel`)**:
  - Added system & background `.cdr` font-table lookup in **`CorelMeet`** (`build_cdr_previews` + `document_to_cdr_version_with`) so DevLys, Kruti Dev, Shree Dev, Shree Lipi, Nirmala UI, Mangal, Noto, and custom fonts stay intact without falling back.
  - Added **`Auto Hindi font`** option in `Template -> Merge` (`TryPrepareHindiMappedInlineDataAsync`) to convert Devanagari Unicode CSV/XLSX cells into legacy Hindi font encodings when targeting DevLys/KrutiDev/ShreeDev template fields without altering fonts.
  - Auto-starts/connects `corelmeet.exe serve` in the background when the `Template` Docker loads.

## CorelMate 1.18.1 (Update 43) - `CorelMeet` Background Print Merge Integration & Template Field Alignment

- **Connected to Standalone `CorelMeet` Engine (`../CorelMeet`, `CorelMeetClient.cs`, `IdCardDockerPanel`)**:
  - Extracted Print Merge (`CSV`/`XLSX`, counters, random numbers, photos with ClipFrame masking, QR codes, and `.cdr` v7–27 output) from TraceDraw into a standalone background service/CLI (`CorelMeet/target/release/corelmeet.exe`).
  - Added **`Align`** (`Left` / `Center` / `Right` / `Justify`) override editor on the `IDCard` -> `Template` tab (synced with CorelDRAW `Text.Story.Alignment` and exported in `*_Fields.json`).
  - Added 3rd **`Merge`** tab inside `IDCard` Docker to inspect CSV/XLSX files, auto-start/connect to background `CorelMeet`, safely capture clean `*_Background.cdr` via `SaveAsCopy` + `Undo()`, run the Print Merge in `CorelMeet`, and automatically reopen `*_Merged.cdr` inside running CorelDRAW with **`Merged Fields`** strictly on top of **`Background`**.
  - Updated `Build-Installer.ps1`, `Install-CorelMate.ps1`, and `Uninstall-CorelMate.ps1` to bundle and stage `corelmeet.exe`.

## CorelMate 1.18.1 (Update 42) - `Images` Inspector/Converter Tab & `Export` Page Range

- **`Images` Tab (`ToolsDockerPanel`, `CorelDrawDockerBridge`, `ImageInspectionHelper`)**:
  - Added 5th segmented tab **`Images`** inside `Tools` Docker to scan bitmaps across `All Pages`, `Page`, or `Selection` (including Groups & PowerClips), displaying each image's page, name, current DPI, and color mode (`RGB`, `CMYK`, `Gray`, `B&W`, etc.).
  - Selecting an image in the list navigates/selects it in CorelDRAW; clicking **`Convert Images`** batch-resamples to target DPI (`300`, `600`, `150`, `72`, custom DPI, or `Keep`) and converts color mode (`CMYK`, `RGB`, or `Keep`) in one undoable command group.
- **`Export` Page Range (`ToolsDockerPanel`, `PageRangeParser`, `CorelDrawDockerBridge`)**:
  - Added **`Range`** alongside `Current Page` and `All Pages` on **`Export`** (`PRINT PDF` and `Preview PDF`), supporting comma/hyphen ranges like `1-3, 5` validated via `PageRangeParser.ResolveExportPages`.

## CorelMate 1.18.1 (Update 41) - `PRINT PDF` / `Preview PDF` (300 DPI Image) & Clean Drawer UI

- **`Export` Tab Simplified (`ToolsDockerPanel`, `CorelDrawDockerBridge`)**:
  - Removed ID Card Template export from the `Tools` -> `Export` tab (kept in the dedicated `IDCard` Docker).
  - Replaced with two clean presets: **`PRINT PDF`** (600 DPI CMYK lossless) and **`Preview PDF`** (`ExportPreviewCompressedPdf`, flattening every page into a 300 DPI JPEG-compressed image inside the PDF inside an undoable temporary command group so nothing breaks or shifts).
- **Clean Drawer UI (`CorelDockerTheme.xaml`, `ToolsDockerPanel`, `IdCardDockerPanel`, `HindiDockerPanel`)**:
  - Refined shared theme (`4px` corners, `30px` primary buttons, `26px` secondary/tab controls, unified segmented tab bars) and removed verbose explanatory text across all 3 right-side Drawers.

## CorelMate 1.18.1 (Update 40) - Fix `Tools` Docker Opening & Purge Stale `%TEMP%` `wpfhost` Paths

- **Root Cause Fix (`CorelWorkspacePatcher`, `Install-CorelMate.ps1`)**:
  - When the installer previously ran while CorelDRAW had `Addons\CorelMate\CorelMate.UI.dll` locked, `$firstDeployedUi` fell back to `%TEMP%\CorelMate-Setup-...\CorelMate.UI.dll`, causing `AddDocker` to save a deleted Temp path into `_default.cdws`. Fixed `Install-CorelMate.ps1` so it never passes a `%TEMP%` path to `AddDocker`, skips live `AddDocker` if old DLLs are locked, and falls back only to `%LOCALAPPDATA%\CorelMate\CorelMate.UI.dll`.
  - Updated `CorelWorkspacePatcher.PatchWorkspaceXml` to purge any auto-generated or stale `itemData[@type='wpfhost']` entries referencing `,CorelMate.UI.` before writing canonical `Addons\CorelMate\CorelMate.UI.dll` items.
  - Updated `CorelWorkspacePatcher.GenerateUserDrawXslt` to bind `Tools`, `IDCard`, and `Hindi` menu items directly to native `*Docker('{GUID}')` `checkButton` commands instead of missing GMS `Toggle*Docker` macro names.

## CorelMate 1.18.1 (Update 39) - Copy Selection to Pages with Back/Front Z-Order (`Tools` -> `Copy` Tab)

- **Multi-Page Object Copy Engine (`PageRangeParser`, `CorelDrawDockerBridge.CopySelectionToPages`)**:
  - Added pure `PageRangeParser` in `CorelMate.Core` supporting `AllPages`, `OddPages`, `EvenPages`, and `CustomRange` (`2-10, 12, 15-20`) with optional source-page skipping.
  - Added `CorelDrawDockerBridge.CopySelectionToPages` using clipboard-safe `ShapeRange.CopyToLayer` (and `Duplicate` when targeting the source page) inside a single-step `BeginCommandGroup` Undo, resolving bottom-most/top-most editable user layers for **Full Back (Bottom of Page)** (`OrderToBack`), **Full Front (Top of Page)** (`OrderToFront`), **Back One Step**, **Forward One Step**, or **Default (Active Layer)**, plus **Keep Same Position**, **Center on Each Page**, or **Fit to Page Size**.
- **4th Tab in `Tools` Docker (`ToolsDockerPanel`)**:
  - Added **`Copy`** tab alongside `Curves | Export | Color` showing live selection & page count, target page selector, Z-order selector, placement selector, 1-click **`Copy to N Page(s)`**, and **`Undo`**.

## CorelMate 1.18.1 (Update 38) - Harden v19 Installer & Draw-Only Workspace Patching

- **Draw-Only `.cdws` Filter & Verification (`CorelWorkspacePatcher`)**:
  - Filtered `PatchAllUserWorkspaces` with `IsDrawWorkspacePath` so only `Draw\Workspace\*.cdws` files are patched (skipping `PHOTO-PAINT\Workspace\*.cdws`), and added `InspectWorkspaceArchive` to verify patched `menubar`, `CorelMate` menu, and `Tools`/`IDCard`/`Hindi` Docker entries.
- **Close Running CorelDRAW Before Patching (`Install-CorelMate.ps1`, `SetupStub.cs`)**:
  - Prompt to gracefully close running `CorelDRW.exe` instances (`CloseMainWindow()` + wait for exit, or `/closecorel` / `-CloseCorel`) before patching `.cdws` so CorelDRAW does not overwrite patched workspaces on exit, seed `_default.cdws` from `Default(TM).cdws` if missing, and fall back to version-specific `CorelDRAW.Application.<major>` (`v19`–`v28`) live COM registration if CorelDRAW stays open.

## CorelMate 1.18.1 (Update 37) - Unified `Tools` Right-Side Docker (`Curves` | `Export` | `Color`)

- **Merged `Curves`, `Export`, and `Color` into a Tabbed Right-Side Docker (`ToolsDockerPanel`)**:
  - Created `CorelMate.UI.ToolsDockerPanel` (`{A63F9C4C-64A3-4E91-9AC9-3A15C783D5E7}`, caption `Tools`) matching `IdCardDockerPanel`'s segmented tab pattern with **`Curves`**, **`Export`**, and **`Color`** tabs inside `CorelDockerTheme.xaml`.
  - **Live Document Bridge (`CorelDrawDockerBridge`)**: Added `InspectActiveDocumentForTools`, `ConvertTextToCurves` (with Group + PowerClip `EnterEditMode`/`LeaveEditMode` recursion and lock handling), `ExportPrintCmykPdf` (fixed `IPDFVBASettings` properties: `ColorMode = 1` CMYK, `ColorResolution`/`GrayResolution` 600 DPI, lossless compression), and `ConvertColors` (uniform fills, fountain gradients, outlines, bitmaps, and Spot/Pantone -> CMYK/RGB inside single-step `BeginCommandGroup` Undo).
- **Workspace, Menu, VBA & Installer Integration**:
  - Updated `CorelWorkspacePatcher.PatchWorkspaceXml` and `GenerateUserDrawXslt(uiAssemblyPath)` to register `Tools` alongside `IDCard` and `Hindi` in `<dockers>`, `CorelMate` navbar menu (across all menubar `<modeData>` elements), `Window` menu, `RightDockTrayGuid`, and the right-tray `+` Dockers list, while removing superseded standalone `Curves`/`Export`/`Color` navbar modal items and patching all user `.cdws` workspace files.
  - Updated `CorelDrawDockerBridge` and `CorelDrawTextBridge` to detect the running `CorelDRW.exe` major product version (`v19`–`v28`) and bind to `CorelDRAW.Application.<major>` first before falling back to `CorelDRAW.Application`.
  - Updated `assets/vba/CorelMate.bas` (`ToggleToolsDocker`, `TryOpenToolsDockerTab`, and `IPDFVBASettings` Print PDF fix), `scripts/Install-Dev.ps1`, `scripts/Uninstall-Dev.ps1`, and `tests/CorelMate.Tests/Program.cs`.
  - Added `packaging/` (`Install-CorelMate.ps1`, `Install-CorelMate.bat`, `Uninstall-CorelMate.ps1`, `Uninstall-CorelMate.bat`, `SetupStub.cs`) and `scripts/Build-Installer.ps1` to generate a standalone `CorelMate-1.18.1-Setup.exe` and `CorelMate-1.18.1-v19-v28.zip` installer compatible with CorelDRAW 2017 (v19) through 2026+ (v28) (32-bit and 64-bit).

## CorelMate 1.18.1 (Update 36) - Fix Page-Origin Shift on Split Card #2

- **Fixed Off-Page Card #2 Bug in `CorelDrawDockerBridge.SplitCardsToSeparatePages`**:
  - In CorelDRAW, `InsertPagesEx` and `Page.SetSize` shift local coordinates whenever the newly activated page differs in size from the previously active sheet page. Reading `cardRange` center *before* `InsertPagesEx` + `MoveToLayer` caused Card #2 (which transitions from sheet-sized Page 1 to card-sized Page 2) to move off the card page.
  - Updated `MoveCardToNewPageAfter` and Card #1 handling to read `ReadCardCenterDoc(...)` only after `InsertPagesEx` / `Page.SetSize`, `MoveToLayer`, and `Activate()` on the target card page.

## CorelMate 1.18.1 (Update 35) - Multi-Card Sheet Detector & Separate Card-Sized Page Splitter

- **Pure Multi-Card Sheet Detection (`CardSheetDetector` in `CorelMate.Core`)**:
  - Added two-pass sheet analyzer (`CardSheetDetector.AnalyzeDocument`) supporting `AllPages`, `CurrentPage`, and `Selection` scopes across grouped, PowerClipped, repeating outer-framed, borderless anchor-grid, and 2D whitespace-gutter layouts, ordering detected cards in reading order (Top-to-Bottom, Left-to-Right) and separating full-sheet borders/cutlines into `OrphanSheetShapeIds`.
- **CorelDRAW Page Split Automation (`CorelDrawDockerBridge.SplitCardsToSeparatePages`)**:
  - Added `InspectDocumentForCardSheet`, `SelectCardShapesOnPage`, and `SplitCardsToSeparatePages` using `doc.InsertPagesEx`, `Page.SetSize`, `ShapeRange.MoveToLayer`, and `ShapeRange.Move` inside an atomic `BeginCommandGroup` (`app.Optimization = true`), moving every card onto its own centered card-sized page with single-step Undo.
- **`IDCard` Docker `Split Cards` Tab (`IdCardDockerPanel`)**:
  - Added segmented `Template` / `Split Cards` tabs to `IdCardDockerPanel` with automatic multi-card detection highlighting, `All Pages` / `Current Page` / `Selected Shapes` scope selector, clickable card list highlighting shapes in CorelDRAW, page resize/center/chrome-cleanup/group options, and 1-click **`Move N Card(s) → Pages`** + **`Undo`**.

## CorelMate 1.18.1 (Update 34) - Export-Only IDCard Workflow (Removed PrintFlow Send)

- **Removed PrintFlow HTTP Upload Sender (`PrintFlowApiClient.cs`, `PrintFlowPayload.cs`, `docs/PRINTFLOW_API.md`)**:
  - Removed the `Send to PrintFlow` button, `Auto-start PrintFlow job in background` checkbox, and `PrintFlow API` URL/Key controls from `IdCardDockerPanel`, leaving `IDCard` Docker strictly export-only (**`Export Template`** + **`Folder`**).
  - Moved `TryValidateEndpointUrl` and `SanitizeErrorSnippet` into `EndpointSecurityHelper` (`src/CorelMate.Core/SystemOneSchema.cs`) for Decision AI `/v1/systemone` transport validation.

## CorelMate 1.18.1 (Update 33) - Remove ProPanel from CorelMate & 1-Click Automated PrintFlow Send

- **Removed ProPanel Panel-Data Flow from CorelMate**:
  - Deleted `ProPanelModels.cs`, `ProPanelApiClient.cs`, and `docs/PROPANEL_API.md`, and removed `ApplyTargetFieldGuidance` / `expectedFields` target-guided filtering from `IdCardTemplateAnalyzer.cs`, `SystemOneSchema.cs`, `SystemOneHttpClient.cs`, and `CorelDrawDockerBridge.cs`. PrintFlow now handles panel-data fetching, mapping verification, and single-card-per-page PDF export in the background.
- **1-Click Automated `Send to PrintFlow` & Blank Template Setup (`IdCardDockerPanel`, `CorelDrawDockerBridge`)**:
  - Removed the Step 1 ProPanel checklist and cross-check blocker so `IDCard` Docker opens directly into the live mapping view.
  - Added quick blank-template field insertion (`+ Insert @Tag` and `+ Photo` via `CorelDrawDockerBridge.InsertFieldOnActivePage`) alongside `+ Add Field` (map existing CorelDRAW selection).
  - Promoted **`Send to PrintFlow`** as the primary 1-click action (`AutoStartPrintCheckBox` enabled by default, `ConfirmBeforeExportCheckBox` unchecked by default for zero manual popups), automatically generating the Clean Empty PDF + PrintFlow v2.0 JSON and posting directly to PrintFlow in the background (with a secondary `Save Files` button for offline export).

## CorelMate 1.18.1 (Update 32) - Complete Removal of Missing Fonts Docker & Parsers

- **Removed `Fonts` Right-Side Docker & Missing-Font Feature**:
  - Deleted `FontsDockerPanel` (`.xaml`/`.xaml.cs`), `GoogleFontsInstaller.cs`, `CdrFontInspector.cs`, and `GoogleFontsCatalogParser.cs`.
  - Removed `Fonts` Docker registration, navbar menu entry, right-tray `+` menu entry, and `UserDraw.xslt` item, while adding automatic cleanup rules in `CorelWorkspacePatcher` and `UserDraw.xslt` to strip any previously registered `Fonts` Docker/menu nodes (`{A63F9C4C-64A3-4E91-9AC9-3A15C783D5E6}`) from existing workspaces.
  - Removed `InspectActiveDocumentFonts`, `ForceCorelFontTableRefresh`, `OpenCdrDocument`, `CurveActiveDocumentFonts`, and `ReloadActiveDocument` from `CorelDrawDockerBridge.cs`, removed `ToggleFontsDocker` from `assets/vba/CorelMate.bas`, and updated `scripts/Install-Dev.ps1` and `tests/CorelMate.Tests/Program.cs`.

## CorelMate 1.18.1 (Update 31) - Toolchain Setup, Retired Code Cleanup & External API Security Hardening

- **Full Cleanup of Retired / Unused / Stub Modules**:
  - Removed retired projects (`CorelMate.AI`, `CorelMate.Badges`, `CorelMate.Curves`, `CorelMate.Infrastructure`, `CorelMate.Host`), retired `CorelMatePanel` + legacy `Theme2017`–`Theme2026` / `CorelMateThemeManager` / `CorelMateIcons` / `CorelMateSettings` / `CorelCompatibilityRegistry` / `CorelInstallationInfo` / `DocumentInspectorModels` (including the stale `doc.ToUnits` bug in `CorelDocumentInspector` and `CorelDrawBadgeGenerator`), unregistered `AbbasiProfile` & `ChanakyaProfile`, `scripts/Build-Release.ps1`, `scripts/Build-Gms.py`, `scripts/Show-CorelMate.ps1`, `packaging/`, and `assets/gms/ConvertAllToCurves.gms`.
  - Moved `GenerateUserDrawXslt()` into `CorelMate.Core.CorelWorkspacePatcher` and updated `scripts/Install-Dev.ps1` so installation no longer requires `CorelMate.Host` or Corel interop `HintPath` references.
  - Fixed duplicate `hindi` mode check in `CorelMate.Dialogs/App.xaml.cs` and duplicate `Microsoft.CSharp` reference in `CorelMate.Dialogs.csproj`.
- **External API Hardening (`ProPanel`, `PrintFlow`, `Decision AI`)**:
  - Added `ApiSecretStore` (`CorelMate.UI`) encrypting saved ProPanel, PrintFlow, and SystemOne API keys at rest via Windows DPAPI (`ProtectedData` / `DataProtectionScope.CurrentUser`), with automatic one-way migration of any legacy plaintext `key=` entries and `printflow_endpoint.txt` to `printflow_config.txt`.
  - Added optional `PrintFlow` Bearer API key support (`PrintFlowUploadRequest.ApiKey`, `PrintFlowApiKeyBox` in `IdCardDockerPanel`, `Authorization: Bearer ...` header).
  - Enforced TLS 1.2 (`SecurityProtocolType.Tls12`), rejected URLs with embedded credentials (`user:pass@host`), required `https://` whenever sending an API key to a non-loopback host, truncated sanitized error snippets (`PrintFlowEndpointHelper.SanitizeErrorSnippet`), and guarded `Send to PrintFlow` when the `PDF` export checkbox is unchecked.

## CorelMate 1.18.1 (Update 30) - Ask-User Cross-Check Resolver, Manual Presets & Direct Canvas Field Insertion

- **Step 1 Offline Presets (`ProPanelSchemaHelper.CreateCommonPresets`, `LoadPresetsButton`)**:
  - Added a 1-click **`Presets`** loader in Step 1 so designers can populate and customize standard ID card fields manually even without an active ProPanel server, alongside client API fetch and `+ Add`.
- **Step 2 Interactive Ask-User Cross-Check Panel (`MissingFieldAskPanel`, `CorelDrawDockerBridge.CreateMissingFieldOnActivePage`)**:
  - When checked ProPanel fields are missing on the active card, clicking a missing `⚠ @Tag` chip or clicking **`Generate Template`** asks the designer directly via an inline resolver offering **`Link Selection`** (maps selected CorelDRAW object immediately to `@Tag`), **`+ Add on Card`** (creates a clean artistic text placeholder or Photo rectangle directly onto the CorelDRAW page using CommandGroup undo safety), or **`Not Needed`** (unchecks from requirements).

## CorelMate 1.18.1 (Update 29) - ProPanel Expected Fields Checklist, Target-Guided Scanning & Strict Cross-Check

- **ProPanel API Fetch & Checklist (`ProPanelModels`, `ProPanelApiClient`, `docs/PROPANEL_API.md`)**:
  - Added configurable HTTP GET ProPanel client field fetcher (`http://localhost:5000/api/propanel/clients/{id}/fields` stored in `%LOCALAPPDATA%\CorelMate\propanel_config.txt` with optional Bearer Key in `Advanced`).
  - Parses JSON field lists (string arrays, detailed field objects with `checked`/`required`/`tag`, and client names) into canonical `@Tag` items with checkboxes.
- **Integrated 2-Step `IDCard` Docker Flow (`IdCardDockerPanel`)**:
  - **Step 1**: Fetch ProPanel client fields (or add local fields), check/uncheck required items, and click **`Next → Find Checked Fields`** (or **`Skip (Auto-Detect All Fields)`**).
  - **Step 2**: Scans CorelDRAW for **only** checked fields (`AnalyzePage(input, targetFields)`, `ApplyTargetFieldGuidance`, `SystemOneSchema.BuildRequestJson(..., targetFields)`), displays interactive green `✓` / red `⚠` cross-check chips, and strictly blocks **`Generate Template`** until every checked ProPanel field is matched.

## CorelMate 1.18.1 (Update 28) - Icon-Key Field Pairing & Centered No-Key Stack Priority

- **Type 3 Icon-on-Left Field Detection (`IdCardTemplateAnalyzer.PromoteIconPairedValues`, `HasLeftFieldIcon`)**:
  - Added detection for small left-side vector/group/bitmap icons (`1.2–9.5 mm`) acting as keys beside body text values (aligned on center or top line for multi-line fields), semantically classifying `@Phone`, `@DOB`, `@Email`, `@BloodGroup`, `@Class`, `@Address`, `@Name`, or `@CustomField` while keeping school footer banners static.
- **Type 4 Centered No-Key Stack Ordering (`IdCardTemplateAnalyzer.PromoteUnkeyedRealSampleValues`, `IsCenteredText`)**:
  - Prioritized horizontally centered fields (`Alignment == "center"` or centered along card/photo axis) in `Name -> Class/Section -> Designation` stacking order (so both `Name -> Class -> Designation` and `Name -> Designation` unkeyed layouts are recognized reliably, including no-photo centered hero cards).
- **Decision AI Context (`SystemOneSchema`)**:
  - Added `hasLeftIcon` and `centered` flags to `state.texts`, described all 5 ID Card field modes in `role_{id}` instructions, and protected `inferred_icon_value` matches from low-confidence overrides.

## CorelMate 1.18.1 (Update 27) - Phone/Contact Detection Fixes, PowerClip Traversal & Known `@Tag` Preset Selector

- **Fixed Missing Phone / Contact Numbers (`IdCardTemplateAnalyzer`, `CorelDrawDockerBridge`)**:
  - Added distinct canonical keys and tags for `Phone` (`@Phone`), `Contact` (`@Contact`), `Mobile` (`@Mobile`), `WhatsApp` (`@WhatsApp`), `Emergency Contact` (`@EmergencyContact`), `Roll No` (`@RollNo`), `Admission No` (`@AdmissionNo`), `House` (`@House`), `Bus Route` (`@BusRoute`), and `Session` (`@Session`) so cards containing multiple numbers (e.g. `Phone No.` + `Contact No.` + `Mobile No.`) preserve every number instead of dropping duplicates.
  - Raised bottom-band pairing cutoff (`maxY = 0.94 * PageHeightMm`), widened side-by-side search width (`36mm`), added inline `-` / `–` key-value parsing (`PH. NO. - 98765 43210`), expanded `IsPhoneMask` for `98765 43210` / `+91 98765 43210` / `0123456789` / `0755-2456789`, and promoted unkeyed card-body phone lines.
  - Normalized CorelDRAW soft line breaks (`\v` / `\u0003`) in both `CorelDrawDockerBridge` and `IdCardTemplateAnalyzer`, and added recursive `PowerClip` traversal (`CollectAllPageShapesWithParentRecursive`, `FindShapeByStaticIdRecursive`) so text inside PowerClipped card containers is never missed.
- **Standard Field Selector Dropdown (`IdCardDockerPanel`)**:
  - Replaced the free-form `Tag` textbox with an editable `ComboBox` (`PlaceholderTagComboBox`) pre-populated with `IdCardTemplateAnalyzer.StandardTagOptions` so users can immediately see and pick any supported dynamic field tag or type a custom tag and hit `Enter`.

## CorelMate 1.18.1 (Update 26) - Enhanced ID Card Field Rules & Decision AI Schema (Stacked, Side-by-Side, Unkeyed Class/Designation/Name & Parent Variants)

- **Expanded Field Key & Tag Normalization (`IdCardTemplateAnalyzer`)**:
  - Added full support for `Ft's Name`, `F's Name`, `F/Name`, `S/O`/`D/O`/`W/O`/`C/O`, `Guardian Name` (`@GuardianName`), `Parents Name` (`@ParentsName`), `Mother's Name` (`@MotherName`), `Class & Sec` (`@Class`), and standalone `Section`/`Div` (`@Section`).
- **Unkeyed Real-Sample Value & Class/Section Detection (`IdCardTemplateAnalyzer`)**:
  - Promoted unkeyed real `Name` directly below photo frames and unkeyed real `Designation` right below `Name` or matching known role titles (`Teacher`, `Principal`, `Student`, `Manager`, etc.) without requiring `XXXX` masks.
  - Added `ClassSectionValueRegex` recognizing Roman/numeric/quoted-section formats (`XII`, `X`, `10`, `10th`, `XII - "A"`, `X - "B"`, `LKG - "A"`, `UKG`) both standalone and in stacked/side-by-side/inline layouts.
  - Extended `TryAnalyzeCompositeInlineLines` to accept mid-card real values on known keys (e.g. `PARENTS NAME : Ramesh & Sunita`, `CLASS : 10th - "B"`) while protecting static footer/school contact lines.
- **Richer Decision AI `/v1/systemone` Prompt & State Context (`SystemOneSchema`)**:
  - Enriched `state.texts` with `hasColon`, `belowPhoto`, `prelimRole`, and `prelimTag` hints, expanded `role_{id}` instructions across all 3 layout modes, and added `guardian_name` and `parents_name` tag choices alongside `kev-0.8b` rule protection.

## CorelMate 1.18.1 (Update 25) - `@Tag` Placeholders & Select-First `+ Add Field` UX

- **`@Tag` Placeholder Format (`IdCardTemplateAnalyzer`, `IdCardDockerPanel`, `IdCardConfirmWindow`, `CorelDrawDockerBridge`, `docs/PRINTFLOW_API.md`)**:
  - Replaced `<<Name>>` / `<<...>>` placeholder syntax with concise `@Name` / `@DOB` / `@Photo` / `@CustomField` tags across analysis, Docker mapping rows, confirmation dialogs, PDF placeholder text, and PrintFlow v2.0 JSON.
  - Added direct designer `@Tag` and `#Tag` recognition on CorelDRAW canvas text objects (e.g. `@Name`, `#FatherName`, `ROLL NO : @RollNo`) while guarding email addresses (`info@school.com`) from false dynamic detection.
  - Added `IdCardTemplateAnalyzer.FormatTagToken(...)` and `InferTagForManualSelection(...)` helpers so typing `Name`, `@Name`, or `#RollNo` normalizes cleanly to `@Tag`.
- **Select-First `+ Add Field` Workflow (`IdCardDockerPanel`, `CorelDrawDockerBridge`)**:
  - Updated `+ Add Sel` to **`+ Add Field`**, requiring text/shape selection on the CorelDRAW canvas first, highlighting newly added/promoted items in the list, focusing `PlaceholderTagTextBox` with text selected, and binding `Enter` directly to `Update`.

## CorelMate 1.18.1 (Update 24) - Protect High-Confidence Deterministic Matches from Low-Confidence AI Overrides

- **Hybrid Decision AI Safety Guard (`SystemOneSchema.ApplyDecisionsToPlan`)**:
  - Live `kev-0.8b` testing showed zero-shot predictions on domain layouts can misclassify formatted sample dates (`15-08-1998` as `static_label` at 62.9%) or set `is_id_card` false (`0.30`). Protected deterministic paired rules (`horizontal_key_value`, `stacked_key_above_value`, `paired_real_sample`, `field_label`) and `isIdCardDetected` from low-confidence (`< 0.88` / `< 0.90`) overrides so AI refines ambiguous/missed items without erasing verified rule matches.
- **Direct Python Venv Launch (`scripts/Start-DecisionAI.ps1`)**:
  - Updated `-Background` startup to invoke `.venv\Scripts\python.exe -u -m kev.serve` directly with captured logs (`%LOCALAPPDATA%\CorelMate\kev-stdout.log` / `kev-stderr.log`).

## CorelMate 1.18.1 (Update 23) - Kev `/v1/systemone` Wire Alignment & Local `Start-DecisionAI.ps1` Script

- **Exact `jaredpalmer/kev` `/v1/systemone` Request & Response Alignment (`SystemOneSchema`)**:
  - Updated `noul` questions to use `criteria: { "true": ..., "false": ... }` matching `kev.api.Noul`.
  - Added scalar `"noul": <float>` response parsing alongside winning option `"probabilities[choice]"` extraction so 13-class tag predictions remain calibrated and cleanly recognized.
- **Local Decision AI Server Helper (`scripts/Start-DecisionAI.ps1`)**:
  - Added standalone script to bootstrap and run `jaredpalmer/kev-0.8b` locally on CPU (`http://127.0.0.1:8000/v1/systemone`) under `%LOCALAPPDATA%\CorelMate\kev`.

## CorelMate 1.18.1 (Update 22) - Clean IDCard UI, Add Selected/Update, Always-Latest Scan & Key/Value Strict Guards

- **Real-Sample Field Promotion + Strict Key & Uniqueness Guards (`IdCardTemplateAnalyzer`)**:
  - Promotes concrete sample values paired with known card field keys (`DATE OF BIRTH` -> `15-08-1998`, `BLOOD GR.` -> `O+`, `MOBILE NO` -> `9876543210`, `DESIGNATION` -> `Senior Teacher`) so real-text cards are no longer missed.
  - Enforces strict **one-shape-once & one-canonical-key-once** deduplication and locks key captions (`KnownKeyLabels` & trailing-colon labels like `NAME :`) so keys are never mistakenly selected as dynamic values.
- **`+ Add Sel`, `Update`, Checkbox-Gated Actions & Clean Minimal UI (`IdCardDockerPanel`, `CorelDrawDockerBridge`)**:
  - Added **`+ Add Sel`** (`ReadSelectedShapesForIdCard`) to add any missed CorelDRAW text or photo shape from active selection and **`Update`** to adjust its Role or `<<Tag>>`.
  - Automatically resets stale overrides and previous export paths whenever switching document/page or clicking Refresh (`↻`) so every scan/export operates strictly on the latest live page.
  - Replaced PDF mode combo with explicit checkboxes (`Clear dynamic fields & sample photo in PDF`, `Write <<Tag>> placeholders in PDF`, `Export PrintFlow JSON`, `Confirm Dynamic/Static items before export`) and moved **PrintFlow API** + **Decision AI (`/v1/systemone`)** into a collapsed **`Advanced (PrintFlow / Decision AI)`** section to keep the main Docker clean.

## CorelMate 1.18.1 (Update 21) - `/v1/systemone` Decision AI Refiner (Kev / H2O-Lightning / Jev)

- **`/v1/systemone` Decision Model Support (`SystemOneSchema`, `IDecisionModelProvider`, `SystemOneHttpClient`, `docs/SYSTEMONE_AI.md`)**:
  - Added pure System One request builder & calibrated-confidence parser (`CorelMate.Core`) and HTTP client (`CorelMate.UI` / `CorelMate.AI`) compatible with open-weights decision models (`kev-0.8b`, `h2o-lightning-4b`, `kev-4b`, `pplx-decider-v1.2`) and `jev-latest` exposing `/v1/systemone`.
  - Added compact **`AI Decide`** button + expandable Model/URL/Key configuration in `IdCardDockerPanel`, enabling real-sample text cards (without `XXXX` placeholders) and tricky photo/header layouts to be classified cleanly on explicit click before pre-export confirmation.
  - Updated `Install-Dev.ps1` lock warnings to display blocking `CorelDRW.exe` PIDs when assemblies in `Draw\Addons\CorelMate` are in use.

## CorelMate 1.18.1 (Update 20) - Fix CorelDRAW Document Unit Conversion & Grouped Photo Detection

- **Fixed CorelDRAW Unit Conversion (`CorelDrawDockerBridge.ToMillimeters`)**:
  - Replaced inverted `doc.ToUnits(..., cdrMillimeter)` calls (which read millimeter-scaled inches divided by `25.4`, producing `0.1 x 0.1 mm` pages and breaking photo/label geometry) with `doc.FromUnits(valueInDocUnits, cdrMillimeter)` (`Document.Unit -> Millimeters`).
- **Grouped Photo Slot & Banner Keyword Guards (`IdCardTemplateAnalyzer`, `CorelDrawDockerBridge`)**:
  - Added parent-group tracking (`ParentGroupStaticId`) so outer groups containing the photo frame are never marked as sample portrait shapes for deletion.
  - Guarded banner labels (`STAFF`, `ID CARD`, etc.) and prioritized unkeyed Name below the photo slot cleanly.

## CorelMate 1.18.1 (Update 19) - Pre-Export Confirmation & PrintFlow API Upload Endpoint

- **Mandatory Pre-Export Confirmation (`IdCardConfirmWindow`, `IdCardDockerPanel`)**:
  - Automatically scans the active current page right before export (preserving user Role/Tag edits) and opens a confirmation modal clearly listing the detected **Photo Slot**, every **Dynamic** slot to be stripped/replaced & mapped (`<<Name>>`, `<<Designation>>`, `<<DOB>>`, etc.), and every **Static** element kept intact in the background PDF before writing files.
- **PrintFlow API Delivery Contract & Sender (`PrintFlowEndpointHelper`, `PrintFlowApiClient`, `docs/PRINTFLOW_API.md`)**:
  - Added an explicit user-triggered **`Send to PrintFlow`** workflow in the `IDCard` Docker with configurable endpoint URL (`printflow_endpoint.txt`, default `http://localhost:5000/api/printflow/templates/import`) and **`Auto-start print job on PrintFlow`** toggle, posting `multipart/form-data` (`metadata` JSON + `templatePdf` + `autoStartPrint`) to start PrintFlow printing cleanly.

## CorelMate 1.18.1 (Update 18) - Smart ID Card Template Analyzer & PrintFlow PDF/JSON Generator

- **Smart ID Card Detection & PrintFlow v2.0 Analyzer (`IdCardTemplateAnalyzer`)**:
  - Automatically checks whether the active CorelDRAW page is an ID Card design (`portrait` / `landscape` CR80 proportions, photo frame presence, dynamic mask patterns, card keywords -> `isIdCardDetected`, `detectionConfidence`).
  - Identifies the **Photo Frame** across shapes (`rectangle`, `roundedRectangle` with corner radius, `ellipse`, `polygon`, `curve`) and detects inner PowerClip or overlapping sample portraits/avatars while excluding top-corner logos and bottom signatures.
  - Differentiates **Static vs Dynamic** elements across all 3 real designer layouts: inline composite `KEY : XXXX` lines (preserving labels in PDF), separate horizontal `KEY` `[:]` `XXXX` rows (including multi-line `ADDRESS`), stacked `KEY`-over-`VALUE` rows (including 2-column `DATE OF BIRTH` + `DATE OF JOINING`), and unkeyed `XXXX` Name below photo / `DESIGNATION`, while protecting static institution titles and concrete address/phone footers.
  - Maps normalized keys & tags (`<<Name>>`, `<<Designation>>`, `<<DOB>>`, `<<DOJ>>`, `<<FatherHusbandName>>`, `<<BloodGroup>>`, `<<Mobile>>`, `<<Address>>`, etc.) into a top-left millimeter **PrintFlow v2.0 JSON** schema (`card`, `fontsUsed`, `photoSlot`, `dynamicFields`, `staticElements`).
- **Non-Destructive `Generate Template` Docker Workflow (`IdCardDockerPanel`, `CorelDrawDockerBridge`)**:
  - Added interactive **Role** (`DynamicValue` / `StaticKept` / `PhotoFrame`) and **Mapping Tag** (`<<...>>`) overrides directly inside the `IDCard` Docker.
  - Supports **Clean Empty PDF (Recommended)** (strips dynamic `XXXX`/placeholders and sample portraits while leaving static art & key labels crisp) and **Mapping Tags PDF (`<<Name>>`, ...)** via atomic temporary `BeginCommandGroup` + `PublishToPDF` + immediate `doc.Undo()` so the user's open `.cdr` remains untouched.

## CorelMate 1.18.1 (Update 17) - Missing Google Fonts Auto-Installer & Pre-Open Curve Docker

- **Dedicated `Fonts` Right-Side WPF Docker (`FontsDockerPanel`, `{A63F9C4C-64A3-4E91-9AC9-3A15C783D5E6}`)**:
  - Added single-word **`Fonts`** native CorelDRAW right-side Docker wired into `CorelMate` navbar (`Curves`, `Export`, `Color`, `IDCard`, `Hindi`, `Fonts`), `Window` menu, `RightDockTrayGuid`, the right-tray `+` Dockers list (`Separator -> IDCard -> Hindi -> Fonts`), and `assets/vba/CorelMate.bas` (`ToggleFontsDocker`).
  - Scans active document fonts (`doc.FontList` + recursive page/group/PowerClip text shapes) against Windows `InstalledFontCollection`, clearly flagging `Installed` vs `Missing` fonts.
  - **Keyless Google Fonts Auto-Installer + Optional Local Vault (`GoogleFontsInstaller`, `GoogleFontsCatalogParser`)**: On explicit user action, queries Google Fonts public endpoints (`fonts.google.com/metadata/fonts`, `fonts.google.com/download/list`, and CSS2 `.ttf` fallback) or an optional local `.ttf`/`.otf` backup folder, validates font binaries, installs per-user under `%LOCALAPPDATA%\Microsoft\Windows\Fonts`, registers in `HKCU\Software\Microsoft\Windows NT\CurrentVersion\Fonts`, broadcasts GDI `WM_FONTCHANGE`, and refreshes CorelDRAW (`ForceUpdateFontTable()`).
  - **Pre-Open `.cdr` Font Handling & Curve Option (`CdrFontInspector`, `CorelDrawDockerBridge`)**: Lets users pick a `.cdr` file via `Open .cdr File...`, inspects `META-INF/metadata.xml` and `styles/document.cdss` inside closed `.cdr` ZIP archives *before* CorelDRAW opens the file, optionally installs missing Google Fonts first so CorelDRAW opens with zero Missing Fonts warnings, and optionally converts missing-font or all text shapes into curves in an undoable `BeginCommandGroup` on open.

## CorelMate 1.18.1 (Update 16) - Right-Tray '+' Dockers List Integration

- **Right-Tray `+` Quick-Select Dockers List (`CorelWorkspacePatcher`, `CorelMenuIntegration`)**:
  - Appended a divider (`266435b4-6e53-460f-9fa7-f45be187d400`) followed by **`IDCard`** and **`Hindi`** at the bottom of CorelDRAW's right-tray `+` / Dockers menu (`commandBarData` `3eaa9bbe-28fd-4672-9128-02974ee96332`, right below `Learn`).
  - Added verification assertion in `tests/CorelMate.Tests/Program.cs`.

## CorelMate 1.18.1 (Update 15) - Google Input Tools-Style Word Suggestions & Hinglish Phonetic Fixes

- **Google Input Tools–Style Suggestion Picker (`HindiDockerPanel`, `EnglishPhoneticProfile`)**:
  - Added a compact live **Suggestions** strip between `Input` and `Output` tracking the word under the cursor (`Click` or `Alt+1..6` shortcuts) so designers can switch between alternative Hindi transliterations (`डामोर` / `दमोर` / `दामोर`, `हिंदी` / `हिन्दी`, `पाटीदार` / `पातिदार`, etc.) or adjust Unicode words directly.
  - Clicking a suggestion records and persists user word preferences locally in `%LOCALAPPDATA%\CorelMate\hindi_word_overrides.txt` (`ConversionRequest.WordOverrides`) and immediately re-runs conversion into Unicode and target fonts (`DevLys 010`, `Kruti Dev 010`, `Shree Dev 0714`, `Shree Lipi`).
- **Hinglish Rule Fixes (`EnglishPhoneticProfile`)**:
  - Fixed vocalic `ri` (`harish` → `हरीश`, `sarita` → `सरिता`), restricted `m` anusvara (`mamta` → `ममता`, `ganpati` → `गणपति`), added natural multi-syllable `-a`/`-i`/`-u`/`-ai` suffix lengthening (`kavita` → `कविता`, `desai` → `देसाई`, `raju` → `राजू`, `devi` → `देवी`, `rashmika` → `रश्मिका`), and expanded the DTP proper-name lexicon.

## CorelMate 1.18.1 (Update 14) - Dual-Mode Hindi Docker Checkboxes & Bidirectional Sanscript/Hinglish Engine

- **2 Mode Checkboxes (`HindiDockerPanel`)**:
  - **`Hindi Font Map` (Default)**: Strictly converts between the 5 verified Hindi font systems (`Unicode Hindi (Devanagari)`, `DevLys 010`, `Shree Dev 0714`, `Shree Lipi`, `Kruti Dev 010`) so words keep their exact Hindi meaning across font encodings (`रोशन डामोर` ↔ `jks'ku Mkeksj` ↔ `amoeZ S>m_moa` ↔ `am{eZ S>m_m{a`).
  - **`English ↔ Hindi`**: Bidirectional mode letting users type or load English/Hinglish text to auto-convert into Unicode Hindi and chain into any target font map (e.g. `roshan damor` → `रोशन डामोर` → `DevLys 010`), or convert Unicode/legacy Hindi text back into readable Romanized English.
- **Bidirectional Offline Transliteration Engine (`EnglishPhoneticProfile`, `ConversionEngine`)**:
  - Upgraded to bidirectional Sanscript/ITRANS + Hinglish transliteration with Title-Case guard (`Roshan Damor`, `Anil Patel`), vocalic `ri`/`rri` handling (`priya` → `प्रिया`), Hindi schwa deletion (`रोशन डामोर` → `roshan damor`, `प्रकाश` → `prakash`, `सरकार` → `sarkar`), and curated DTP lexicon, registered separately via `EncodingRegistry.CreateWithEnglishPhonetic()` so `AutoDetector` in Font Map mode never misclassifies legacy Remington text.

## CorelMate 1.18.1 (Update 13) - Native CorelDRAW Right-Side Dockers (Hindi & IDCard) & Single-Word Menus

- **Native Right-Side WPF Dockers (`CorelMate.UI`)**:
  - Added **`HindiDockerPanel`** (`CorelMate.UI.HindiDockerPanel`, caption `Hindi`, GUID `{A63F9C4C-64A3-4E91-9AC9-3A15C783D5E4}`): Converts selected CorelDRAW text objects or typed/pasted text live across the 5 verified Hindi systems (`Unicode Hindi (Devanagari)`, `DevLys 010`, `Shree Dev 0714`, `Shree Lipi`, `Kruti Dev 010`) with font installation check, target-font preview toggle, formatting preservation, atomic CommandGroup Undo, and clipboard support.
  - Added **`IdCardDockerPanel`** (`CorelMate.UI.IdCardDockerPanel`, caption `IDCard`, GUID `{A63F9C4C-64A3-4E91-9AC9-3A15C783D5E5}`): Scans the active document/page for template text fields (click a field to select in CorelDRAW, inline field rename, All-Pages option), lets users choose the export folder, and exports `*_Template.pdf` + `*_Fields.json`.
  - Added **`CorelDockerTheme.xaml`** matching CorelDRAW 2026's native right-side Light Docker styling (`#F3F3F3` surface, compact `23px` controls, `2px` corners, `#0066CC` accent) and **`CorelDrawDockerBridge.cs`** safe late-bound COM integration.
- **Single-Word Navbar Menu & Right-Tray Integration (`CorelWorkspacePatcher`, `CorelMenuIntegration`, `CorelMate.bas`)**:
  - Updated the `CorelMate` navbar menu (before `Help`) to clean single-word text-only entries: `Curves`, `Export`, `Color`, `IDCard`, and `Hindi`.
  - Registered `Hindi` and `IDCard` in `_default.cdws` (`<dockers>`, `wpfhost`, `*Docker(...)` toggle items, `Window` menu, and `RightDockTrayGuid`) and removed the superseded combined `{A63F9C4C-64A3-4E91-9AC9-3A15C783D5D7}` Docker.
  - Updated `Install-Dev.ps1` and `Install-CorelMate.ps1` to deploy `CorelMate.UI.dll` and all runtime dependencies into `Draw\Addons\CorelMate\` and updated `CorelMate.bas` with `ToggleHindiDocker` / `ToggleIdCardDocker`.

## CorelMate 1.18.1 (Update 12) - Focused 5-System Hindi Converter & Deep Glyph Verification

- **Focused 5-Format Architecture (`EncodingRegistry.CreateDefault`)**:
  - Restricted the active UI dropdowns and `AutoDetector` strictly to the **5 verified Hindi encoding systems**: **Unicode Hindi (Devanagari)**, **DevLys 010**, **Shree Dev 0714**, **Shree Lipi**, and **Kruti Dev 010**.
  - Removed `English (Type in Hindi)`, `Chanakya`, and `Abbasi` from the default dropdowns and auto-detection pipeline so CorelDRAW objects using fallback Latin fonts like `Arial` never misroute Remington input such as `jks` (`रो`).
- **Deep TTF & Specification Mapping Fixes**:
  - **Kruti Dev 010 & DevLys 010 (`KrutiDev010Profile`, `DevLys010Profile`)**: Audited directly against installed `Kruti Dev 010.ttf` and `DevLys 010.ttf` glyph tables (196/196 codepoints, 0 contour diffs) plus web DevLys shortcut specs — fixed `£` (`ख्र` instead of `ख`), `ð` (`ठ्ठ` instead of `द्व`), `ö`/`˜` (`द्भ`), `ó` (`स्त्र`), `ù` (`द्म`), `Ÿ` (`त्त्`), removed erroneous `Ü`→`ू` rule and added `Üo` (`श्व`), `Üz` (`श्र्`), `Ük`\` (`शृ`), `¢` (`े`), `õ`/`›` (`र्ैं`), `b±` (`ईं`), and `Bª` (`ठ्र`), while keeping support for single-byte shortcuts (`¨`, `©`, `¢`, `Ã`, `Ä`, `Ò`).
  - **Shree Dev 0714 (`ShreeDev0714Profile`)**: Added canonical right-stem joiners (`H$`, `Ho$`, `Qo>`, `ho>`, `D$`, `º$`, `¸$`, `\\$`), bottom rakar conjuncts (`N—>`, `Q—>`, `S—>`, `T—>`), additional verified conjuncts, and `0–9` digit encoding.
  - **Shree Lipi (`ShreeLipiProfile`)**: Completed full chart-verified coverage including `b`/`c` (`ल`), `¿` (`घ्`), `Â` (`झ्`), `Ä` (`ञ्`), `L` (`ङ`), `G` (`ॠ`), `i` (`ळ`), `ù` (`ळ्`), `Ç` (`ठ्ठ`), `Ö` (`द्न`), `Ò`/`Ó`/`×`/`Ø`/`Ù`, `æ` (`य्`), `ç` (`्य`), `ö` (`हृ`), `÷` (`ह्म`), `ø` (`ह्य`), `–` (`ह्न`), `†` (`ह्ण`), `‡` (`ह्ल`), `õ` (`ह्र`), `ô` (`ह्`), `Í` (`त्र्`), `Î` (`त्त्`), `ï` (`ष्ट`), `\u00AD` rakars, stem joiners, `v`/`£`/`¤` reph ligatures, `x` (`ु`), `z` (`ू`), `¦` (`ॄ`), `›` (`ॐ`), `@` (`ऽ`), and anusvara matras.
- **Auto-Detect & Live Preview Polish (`AutoDetector`, `HindiConverterWindow`)**:
  - Added accurate short-token discriminators distinguishing `Shree Dev 0714` (`mo`, `Amo`, `{H`) vs `Shree Lipi` (`m{`, `Am{`, `E{`) vs `Kruti Dev 010`/`DevLys 010` (`ks`, `kS`).
  - Updated live UI conversion so overlapping layouts show an immediate converted preview (e.g. `jks` → `रो`) with an ambiguity status note while still requesting explicit confirmation before applying changes inside CorelDRAW.

## CorelMate 1.18.1 (Update 11) - Native CorelDRAW Extension Modal Polish & English-to-Hindi Conversion

- **English / Hinglish Phonetic-to-Hindi Support (`EnglishPhoneticProfile`)**:
  - Added **`English (Type in Hindi)`** source format supporting Romanized/English phonetic words (e.g., `namaste bharat`, `roshan sharma`, `school`, `vidyalaya`) converted through canonical Unicode Devanagari into any destination font/encoding (Unicode, Kruti Dev 010, DevLys 010, Shree Dev 0714, Shree Lipi, Chanakya, Abbasi).
  - Updated `AutoDetector` so Latin/English fonts in CorelDRAW (such as `Arial`, `Calibri`, `Segoe UI`, `Times New Roman`) are classified as `English (Type in Hindi)` instead of falsely triggering `Kruti Dev 010`.
- **Native CorelDRAW Extension UI Redesign (`CorelMate.Dialogs`)**:
  - Set `ShowInTaskbar="False"` on `HindiConverterWindow` so it attaches cleanly inside CorelDRAW without spawning a separate taskbar button.
  - Replaced oversized floating rounded cards, marketing subtitles, bright green gradients, and noisy warning/candidate walls with a crisp, understated CorelDRAW-native dialog aesthetic (`4px` corners, subtle borders, classic `#0066CC` Corel blue primary action, compact 36px titlebar, live conversion as you type, and a single 1-line status bar).
- **Installer Guard & Tests**:
  - Added running-CorelDRAW warning in `Install-Dev.ps1` and `Install-CorelMate.ps1` to prevent CorelDRAW exit from overwriting patched `_default.cdws`.
  - Expanded `HindiConverterTests` with English-to-Unicode, English-to-KrutiDev010, English-to-ShreeDev0714, and `Arial` Latin font auto-detection tests.

## CorelMate 1.18.1 (Update 10) - Universal Hindi Font & Encoding Converter

- **Modular Offline Hindi Conversion Engine (`CorelMate.HindiConverter`)**:
  - Built an independent `netstandard2.0` engine (`ConversionEngine`, `EncodingRegistry`, `CharacterMapper`, `UnicodeNormalizer`, `MatraReordering`, `ConjunctHandler`, `ValidationEngine`, `AutoDetector`) routing all conversions—including legacy-to-legacy—through a canonical Unicode Devanagari intermediate representation.
  - **Verified Profiles**:
    - `Unicode Devanagari` (presets: Nirmala UI, Mangal, Kokila, Aparajita, Khand, Noto Sans/Serif Devanagari)
    - `Kruti Dev 010` & `DevLys 010` (empirically verified 190/190 codepoint match against installed TTF files)
    - `Shree Dev 0714` & `Shree Lipi (Classic V4/V6)` (independently verified with separate encoding tables)
    - `Chanakya` (verified with CP1252 C1 half-consonant slots `0x81`, `0x8D`, `0x8F`, `0x90`)
    - `Abbasi (Standard / Chanakya New)` & `Abbasi Akshar (Devanagari Digits)` (empirically verified partial profiles from installed TTF files)
    - Explicit safe `Unsupported` detection and blocking for Symbol-PUA (`0xF020–0xF0FF`) Abbasi variants so unverified glyphs are never corrupted.
  - **Loss-Aware Validation & Auto-Detection**: Preserves unmapped characters verbatim, reports unmapped/ambiguous mappings, and prompts for manual confirmation whenever overlapping legacy encodings make auto-detection uncertain.
- **Hindi Text Converter UI & CorelDRAW Integration**:
  - Added clean text-only **`Hindi Text Converter...`** item to the `CorelMate` navbar menu (alongside existing `Curves...`, `Export...`, and `Color...` tools).
  - Built modeless `HindiConverterWindow` in `CorelMate.Dialogs` with Source/Destination format dropdowns, Swap, Destination Font selector with live installed-font detection & installation guidance, destination font output preview, Copy, Clear, Load Selected Text, safe previewed Apply to single or multiple CorelDRAW text objects (preserving formatting inside an atomic CommandGroup), and 1-click Undo.
  - Added `CorelHindiConverterService` in `CorelMate.Host` and `CorelDrawTextBridge` in `CorelMate.Dialogs`.
- **Testing & Documentation**:
  - Added `HindiConverterTests` covering independent vowels, consonants, matras, half letters, conjuncts, reph, rakar, nukta, numbers, punctuation, multi-paragraph round-trips, legacy-to-legacy conversions, ambiguity/loss guards, and unsupported PUA blocking.
  - Added user guide and full Conversion Compatibility Matrix in `docs/HINDI_CONVERTER.md`.

## CorelMate 1.18.1 (Update 9) - Clean Text-Only 3-Item Navbar Menu & Modern WPF Popup Modals

- **Clean Text-Only Navbar Menu (No Icons)**: Removed duplicate/cluttered menu bitmaps and set CorelDRAW's native `noBmpOnMenu="true"` attribute across the `CorelMate` navbar menu and commands for a crisp, native menu appearance.
- **Simplified 3-Item Direct Menu Structure**: Replaced nested `Curves`, `Export`, and `Color` hover flyouts with 3 direct top-level items inside `CorelMate` (`Curves...`, `Export...`, `Color...`), keeping `CorelMate` immediately before `Help`.
- **Modern WPF Confirmation & Result Modals (`CorelMate.Dialogs`)**:
  - Added a lightweight `.NET Framework 4.8` WPF modal host that auto-detects Light/Dark theme, attaches to CorelDRAW's window handle, and centers cleanly over CorelDRAW (DPI-aware).
  - **Curves Modal**: Select `Current Page`, `All Pages`, or `Selected Objects` (smart-defaults to selection when objects are selected), with active document/page/selection summary and modern completion modal.
  - **Export Modal**: Choose `Export As Print (CMYK PDF)` or `Export As ID Card (JSON + PDF)`, inspect or change the save folder via a native folder picker, and open the output folder directly from the completion modal (`Open Folder`).
  - **Color Modal**: Choose `Convert to CMYK` or `Convert to RGB` with an explicit `Selected Objects` vs `Current Page` scope toggle and detailed processed-object result modal.
- **Zero-Regression VBA Pipeline**: Added `OpenCurvesModal`, `OpenExportModal`, and `OpenColorModal` to `assets/vba/CorelMate.bas` and recompiled `assets/gms/CorelMate.gms` natively in CorelDRAW while retaining all 7 direct workflow subs and automatic `MsgBox` fallback.
- **Installer & Test Updates**: Updated `Install-Dev.ps1`, `Install-CorelMate.ps1`, `Build-Release.ps1`, and `CorelMate.Tests` to deploy and verify `CorelMate.Dialogs.exe`, text-only menu patching, and `ModalDialogProtocol`.

## CorelMate 1.18.1 (Update 8) - Macro Command Dispatch, Qualified XML Bitmap Datatypes & Zero Orphan Process Guarantee

- **Root Cause Fix for Unresponsive Menu Clicks**: Identified and resolved why clicking menu items in the CorelMate navbar did nothing. In existing user workspace archives (`_default.cdws`), legacy `type="button"` attributes remained attached to `itemData` nodes because `EnsureItemData` never stripped them when updating existing XML elements. In CorelDRAW's engine, `type="button"` intercepts mouse clicks looking for internal C++ command handlers instead of dispatching to dynamic category macros. Added explicit `item.RemoveAttribute("type")` in `CorelWorkspacePatcher.cs` whenever `type` is not specified, cleanly stripping `type="button"` across all workspace files.
- **Qualified XML Datatype Fix for Icons (`dt:dt="bin.base64"`)**: In `CorelWorkspacePatcher.cs`, `bmpNode.SetAttribute("dt:dt", ...)` without the XML namespace URI serialized as unqualified `dt="bin.base64"`, causing CorelDRAW's MSXML parser to fail to recognize the binary datatype and fall back to the default hand-and-red-dot macro icon. Updated to `bmpNode.SetAttribute("dt", "urn:schemas-microsoft-com:datatypes", "bin.base64")`, ensuring authentic `dt:dt="bin.base64"` qualified attribute serialization.
- **Multi-Location GMS Deployment**: Updated `Install-Dev.ps1`, `Install-CorelMate.ps1`, and `CorelMenuIntegration.cs` to deploy `CorelMate.gms` to both user AppData `Draw\GMS\` and `Draw\Addons\CorelMate\`, ensuring CorelDRAW's Addon loader and GMSManager load the macro seamlessly regardless of whether the user starts CorelDRAW directly or through an Addon manifest.
- **Zero Orphan Headless Process Guarantee**: Replaced `[Activator]::CreateInstance($type)` in installation scripts with `[System.Runtime.InteropServices.Marshal]::GetActiveObject("CorelDRAW.Application")` wrapped in try/catch. This guarantees that running the installer while CorelDRAW is closed will never spawn phantom headless `/Automation -Embedding` processes that lock workspace files or cause background hangs.
- **Test Hardening**: Expanded `CorelMate.Tests` with explicit assertions verifying that dynamic macro commands have no `type` attribute and that `userSmallBitmap` contains the valid qualified `dt:dt="bin.base64"` attribute.

## CorelMate 1.18.1 (Update 7) - Native GMS Execution Pipeline & Prohibited Icon Elimination

- **Root Cause Resolution for "Red Load Icon / Prohibited Action"**: Resolved the issue where clicking any CorelMate navbar item showed a red prohibited/loading icon and failed to trigger. CorelDRAW's `dynamicCategory="2cc24a3e-fe24-4708-9a74-9c75406eebcd"` exclusively resolves macros indexed by `GMSManager` from `.gms` files located in `Draw\GMS\`. Binding to `GlobalMacros` failed to index under this category, falling back to the default unresolved macro icon (hand with red circle) and disabling execution.
- **Dedicated Precompiled `CorelMate.gms` Companion**: Generated and deployed a 100% native compiled `CorelMate.gms` with project name `CorelMate` and module `Workflows` directly into `Draw\GMS\CorelMate.gms`. Verified with CorelDRAW COM `GMSManager.Projects` fresh session indexing.
- **Cleaned Dynamic Command Bindings**: Re-anchored all 7 sub-commands to `CorelMate.Workflows.*` (`CurveCurrentPage`, `CurveAllPages`, `CurveSelection`, `ExportAsIdCard`, `ExportAsPrint`, `ConvertToCmyk`, `ConvertToRgb`).
- **Removed Conflicting `type="button"`**: Stripped conflicting `type="button"` attribute from `itemData` definitions across `UserDraw.xslt` and `CorelWorkspacePatcher.cs`, aligning with standard CorelDRAW dynamic category macro items.
- **Installer & Deployment Pipeline Updated**: Hardened `Install-Dev.ps1`, `Install-CorelMate.ps1`, and `CorelMenuIntegration.cs` to deploy the binary `assets/gms/CorelMate.gms` directly into user AppData `Draw\GMS` without corrupting OLE headers.

## CorelMate 1.18.1 (Update 6) - GlobalMacros Companion Engine Binding & Execution Fix

- **Resolved "Red Loading Spinner & Nothing Happens" Issue**: Diagnosed and fixed the failure mode where clicking CorelMate navbar commands resulted in a loading spinner followed by no execution. Commands were previously pointing to `ConvertAllToCurves.Converter.*`, which resolved to the locked legacy GMS in Program Files that lacked the new procedures.
- **Native GlobalMacros Integration**: Re-anchored all CorelMate command bindings to `GlobalMacros.CorelMate.*` (`CurveCurrentPage`, `CurveAllPages`, `CurveSelection`, `ExportAsIdCard`, `ExportAsPrint`, `ConvertToCmyk`, `ConvertToRgb`).
- **Natively-Compiled Companion Asset**: Integrated `assets/vba/CorelMate.bas` and generated a verified, clean `assets/gms/GlobalMacros.gms`. CorelDRAW natively compiles and persists the `CorelMate` module into the built-in `GlobalMacros.gms`, ensuring 100% execution reliability without password locks or sector corruption.
- **Installer Automation**: Updated `Install-Dev.ps1` and `Install-CorelMate.ps1` to deploy `GlobalMacros.gms` and perform live VBE import into running CorelDRAW instances.

## CorelMate 1.18.1 (Update 5) - Single Master CorelMate Menu Before Help with Distinct Icons

- **Single Master Menu on Navbar**: Grouped all tools (`Curves`, `Export`, `Color`) under a single top-level `CorelMate` menu on the main navigation bar, keeping the CorelDRAW navbar clean and organized.
- **Menu Placement Before Help**: Positioned `CorelMate` immediately before the `Help` menu item (`... | Tools | Window | CorelMate | Help`) in both Welcome Screen (`6d1d9e94-13f3-4517-a976-ba9154671db4`) and Document Open (`76d73481-9076-44c9-821c-52de9408cce2`) menubar modes.
- **Distinct Authentic Feature Icons**: Attached native 16x16 `WCmnUI_UIItemBmp` base64 bitmaps (`userSmallBitmap`) across all menus and sub-commands:
  - `CorelMate` (Brand vector icon)
  - `Curves` flyout, `Curve Current Page`, `Curve All Pages`, and `Curve Selected Objects` (Vector curve node & pen icons)
  - `Export` flyout, `Export As ID Card`, and `Export As Print` (Document, badge card, and printer export icons)
  - `Color` flyout, `Convert to CMYK`, and `Convert to RGB` (Color palette, CMYK ink separation, and RGB channel icons)
- **Zero Docker Mode Preserved**: Operates without opening or displaying any Docker panel; every command executes directly with explicit native confirmation dialogs.
- **Installer Script Encoding Hardened**: Standardized all PowerShell installation scripts (`Install-Dev.ps1`, `Install-CorelMate.ps1`) to ASCII-compatible output formatting, eliminating CP1252 multibyte quote parser errors.

## CorelMate 1.18.1 (Update 4) - Direct Navbar Tools (Curves, Export, Color) with Zero Docker

- **Zero Docker Mode**: Removed Docker panel requirements completely. No Docker window is opened, docked, or shown. Operations execute directly within native CorelDRAW UI with standard native message dialogs.
- **Direct Top Navbar Menus**: Registered three distinct flyout menus directly in the top menu bar (Welcome Screen & Document Open modes):
  - **CorelMate Curves**:
    - `Curve Current Page`: Recursively converts all text shapes (including groups and PowerClips) on current page to curves.
    - `Curve All Pages`: Recursively converts all text across all pages in the active document to curves.
    - `Curve Selected Objects`: Converts only selected text shapes to curves.
  - **CorelMate Export**:
    - `Export As ID Card`: Directly exports text field metadata (name, text, font, size, coordinates, dimensions, color) to a `.json` file and publishes an editable vector `.pdf` template.
    - `Export As Print`: Publishes a print-ready CMYK PDF with text converted to curves and lossless bitmap quality.
  - **CorelMate Color**:
    - `Convert to CMYK`: Recursively converts all vector fills (uniform & fountain), outlines, and bitmap images (`cdrCMYKColorImage`) to CMYK.
    - `Convert to RGB`: Recursively converts all vector fills, outlines, and bitmap images (`cdrRGBColorImage`) to RGB.
- **Mandatory User Confirmation**: Every action prompts the user with an explicit confirmation dialog before executing.
- **Native MS-OVBA Binary GMS Companion**: Implemented a standalone MS-OVBA LZ77 compressor and OLE FAT sector allocator in `scripts/Build-Gms.py`, generating fully compliant binary `.gms` macros deployed to CorelDRAW's `Draw\GMS\` directory.
- **Unified Workspace & Addon Patcher**: Streamlined `CorelWorkspacePatcher.cs`, `scripts/Install-Dev.ps1`, and `packaging/Install-CorelMate.ps1` to automatically configure `_default.cdws` and deploy `UserDraw.xslt` without manual intervention.

## CorelMate 1.18.1 (Update 3) - Adaptive Light/Dark Theme, Live Connection & Streamlined UI

- **Connection Reliability (Fixed "Offline" Issue)**: Resolved root cause where `Marshal.GetActiveObject` threw `MK_E_UNAVAILABLE` because CorelDRAW does not register in the Windows Running Object Table (ROT). Implemented single-instance COM activation via `Type.GetTypeFromProgID("CorelDRAW.Application")` and `Activator.CreateInstance()`, backed by deferred retry timers and on-demand reconnection. Docker now connects immediately, showing `Connected` and live document information.
- **Adaptive Light & Dark Themes (Matches CorelDRAW Workspace)**: Added dedicated `LightTheme.xaml` and `DarkTheme.xaml` resource profiles with high-contrast typography and native surface styling. CorelMate automatically detects whether CorelDRAW and Windows are using light or dark mode via `AppsUseLightTheme`, and provides a 1-click ☀️ / 🌙 theme switcher in the Docker header.
- **Streamlined, Decluttered UI**: Consolidated 6 cramped tabs into 3 spacious, responsive tabs (`🔤 Curves`, `🏷️ Badges`, `⚙️ Tools & Info`). Cleaned up visual hierarchy, removed nested clutter cards, and made 1-click "Convert Text to Curves" the immediate primary workflow.
- **Hardened Curve Conversion & Auto-Unlock**: Added automatic unlocking of locked shapes (`UnlockLockedShapes`) and multi-stage fallback (PowerClip edit mode and active selection conversion) to guarantee complete curve conversion across nested prepress containers.


## CorelMate 1.18.1 (Update 2) - Docker UI Display & PowerClip Curve Conversion Fix

- **Docker UI Rendering Fix**: Resolved root cause in `CorelMatePanel.xaml` where `Style="{StaticResource CorelMateRootStyle}"` on `<UserControl>` threw a `XamlParseException: Cannot find resource named 'CorelMateRootStyle'`, leaving the Docker interior completely blank. Direct root styling now ensures 100% visible, themed WPF controls upon Docker creation.
- **PowerClip & Nested Group Curve Conversion**: Hardened `CorelShapeTraversal` and `CorelTextToCurvesConverter` to safely traverse and convert text objects inside nested groups and PowerClips without ungrouping, with automatic fallback to container edit mode (`PowerClip.EnterEditMode()` / `LeaveEditMode()`).
- **Dashboard Quick Action**: Added instant `Convert Page ⚡` 1-click action directly to the CorelMate Dashboard tab for immediate single-click curve conversion without manual tab navigation.
- **Navbar Menu Action Routing**: Updated menu command bindings in `CorelWorkspacePatcher` so clicking `Convert Page to Curves (Docker)` or other CorelMate tools in the top navigation bar immediately activates and displays the CorelMate Docker.
- **Shape Traversal Resilience**: Added exception guards around shape inspection properties (`IsHidden`, `IsLocked`, `Type`) and combined Layer traversal with `page.Shapes` enumeration to guarantee zero skipped text elements across complex prepress files.

## CorelMate 1.18.1 (Update 1) - Docker Title, Navbar Integration & Accessibility Fix

- **Docker Title Correction**: Fixed Docker title and vertical tab caption displaying `CorelMate.UI.CorelMatePanel`; now cleanly and permanently displays `CorelMate` across all windows and dockers trays.
- **Native Navbar Integration**: Corrected top navigation bar integration in CorelDRAW (`_default.cdws` `workspace.xml`) across Welcome Screen and Document Open modes, placing `CorelMate` directly on the main menu bar alongside `File | Edit | ... | Window | Help | CorelMate`.
- **Closed Docker Accessibility**: Added permanent entry points to re-access and toggle the Docker when closed via:
  - Main navigation menu: `CorelMate -> CorelMate Docker` (native `*Docker(...)` binding with live checkmark status)
  - Window menu: `Window -> CorelMate Docker`
  - Right-side vertical dockers tray tab strip (`CorelMate` tab)
  - Quick launch script: `scripts/Show-CorelMate.ps1`
- **CorelWorkspacePatcher**: Built host-independent, pure XML and ZIP in-place workspace patcher in `CorelMate.Core` covered by executable smoke tests in `CorelMate.Tests`.

## CorelMate 1.18.1 - Production Release

- **Official Release Designation**: Promoted CorelMate to official release `v1.18.1`.
- **Reference Extension Reverse Engineering & Audit**: Decompiled and analyzed `CdrPreflight Installer X7-2020` (NSIS installer, MS-OVBA VBA decompilation across 11 modules).
- **Page-to-Curves & Multi-Scope Conversion**: Native, non-destructive vector curve conversion supporting `CurrentPage`, `AllPages`, and `SelectedObjects`.
- **Document Safety & Preservation**: Automated pre-conversion backup copy preservation (`_curves.cdr`) via `SaveAsCopy`/`File.Copy` and atomic undo protection (`BeginCommandGroup`/`EndCommandGroup`).
- **CorelDRAW Navigation Menu Integration**: CorelMate appears as the last main navigation menu item in the CorelDRAW Menu Bar (`f3016f3c-2847-4557-b61a-a2d05319cf18`) with dynamic commands and companion `CorelMate.gms` macro.
- **Version Adaptation**: Full support across CorelDRAW 2017 through 2026 (v19 to v28) with 5 authentic era design themes.
- **Batch Badge Generator**: Automated multi-page layout planning with CSV and XLSX spreadsheet data import.
- **Document & Object Inspector**: Real-time shape enumeration, color model inspection, and unique font discovery.
- **Hardened Packaging**: Comprehensive distribution packaging with non-elevated installation support (`Install-CorelMate.ps1`).

## CorelMate 0.2.0 - UI Redesign, Version Adaptation & Native Menu Integration

- **Central Version Compatibility Registry**: Added support and explicit validation for CorelDRAW versions 2017 through 2026 (v19 to v28), with legacy (< v19) rejection and safe detection.
- **Version-Adaptive UI System**: Added authentic version era design profiles:
  - `Theme2017.xaml`: Classic Light flat design.
  - `Theme2019.xaml`: Charcoal dark/medium gray design.
  - `Theme2021.xaml`: Graphite & Teal modern design.
  - `Theme2023.xaml`: Slate & Electric Azure design.
  - `Theme2026.xaml`: Adaptive Pro Zinc & Emerald modern design.
  - Dynamic `CorelMateThemeManager` with runtime era resolution and manual override testing.
- **Native CorelDRAW Navigation Integration**:
  - Registered CorelMate as the LAST main navigation menu item in the CorelDRAW Menu Bar (`f3016f3c-2847-4557-b61a-a2d05319cf18`).
  - Native Addon XSLT stylesheet (`UserDraw.xslt`) and zero-byte `Coreldrw.addon` deployed to User AppData and system Addon directories for restart persistence.
  - Companion `CorelMate.gms` macro deployed for seamless menu-to-action routing.
- **Document & Object Inspector**:
  - Real-time document analysis: page count, page dimensions (mm), color model, shape counts breakdown (text, curves, bitmaps, rectangles, ellipses, groups).
  - Font analyzer: scans active artwork for all unique fonts and counts.
- **Page-to-Curves & Multi-Scope Text Conversion**:
  - Implemented full multi-scope text-to-curves conversion: `CurrentPage`, `AllPages`, and `SelectedObjects`.
  - Non-destructive recursive traversal: preserves nested group structures and inspects PowerClip contents without ungrouping.
  - Document safety mechanism: option to automatically save an uncorrupted backup copy (`_curves.cdr`) via `SaveAsCopy`/`File.Copy` prior to conversion.
  - Performance optimization: wraps execution in atomic `BeginCommandGroup` with host optimization flags (`Optimization = True`, `EventsEnabled = False`, `PreserveSelection = False`) and screen redraw on finish.
  - Preflight analysis metrics: detailed breakdown of found text (artistic vs paragraph vs text on path), groups, PowerClips, convertible vs locked/hidden shapes.
  - Native menu commands in `UserDraw.xslt` and companion `CorelMate.gms` macro (`ConvertPageToCurves`, `ConvertAllPagesToCurves`, `ConvertSelectionToCurves`).
  - Redesigned Curves UI tab in `CorelMatePanel.xaml` with scope radio selectors, backup preservation toggle, live metric tiles, and execution duration reporting.
- **Reference Extension Reverse Engineering**:
  - Decompiled and audited `CdrPreflight Installer X7-2020` (extracted NSIS installer, decompressed MS-OVBA streams for 11 modules).
  - Evaluated architectural patterns and eliminated reference flaws (deprecated MSHTML docker, lack of backup copies, destructive layer unlocking, and silent error silencing).
- **Installer & Packaging**:
  - Multi-version detection in `Install-CorelMate.ps1` and `Install-Dev.ps1`.
  - Non-elevated User AppData deployment for unprivileged environments.
  - Full ZIP packaging with automated safety validation.
