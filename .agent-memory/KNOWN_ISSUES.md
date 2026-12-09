# Known Issues And Risks

- Automatic `.addon` startup loading for `.NET` assemblies on CorelDRAW v27.1 remains unverified; installation uses `_default.cdws` workspace patching, `UserDraw.xslt`, and `CorelMate.gms`.
- Precompiled `assets/gms/CorelMate.gms` has `OpenCurvesModal`, `OpenExportModal`, `OpenColorModal`, and `OpenHindiConverterModal`, while `ToggleIdCardDocker`, `ToggleHindiDocker`, and `ToggleFontsDocker` (present in `assets/vba/CorelMate.bas`) have not been re-saved inside CorelDRAW VBE; navbar/tray toggles work directly via `*Docker(...)` bindings instead.
- Foreground CorelDRAW click-by-click UI integration cannot be replaced by `CorelMate.Tests` and must be verified inside a live CorelDRAW session when changing COM or XAML behavior.
- Special CorelDRAW containers/symbols/text-on-path edge cases still require live-host verification on complex documents.
