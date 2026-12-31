Attribute VB_Name = "Workflows"
Option Explicit

' =========================================================================
' CORELMATE PRODUCTIVITY SUITE - NATIVE NAVBAR WORKFLOWS + MODERN MODALS
' 1. Curves: Current Page, All Pages, Selected Objects
' 2. Export: ID Card Template (JSON + Editable PDF), Print PDF (Curves + CMYK)
' 3. Color:  Convert to CMYK, Convert to RGB
' =========================================================================

Private Const HINDI_DOCKER_GUID As String = "{A63F9C4C-64A3-4E91-9AC9-3A15C783D5E4}"
Private Const HINDI_DOCKER_CLASS As String = "CorelMate.UI.HindiDockerPanel"
Private Const IDCARD_DOCKER_GUID As String = "{A63F9C4C-64A3-4E91-9AC9-3A15C783D5E5}"
Private Const IDCARD_DOCKER_CLASS As String = "CorelMate.UI.IdCardDockerPanel"
Private Const TOOLS_DOCKER_GUID As String = "{A63F9C4C-64A3-4E91-9AC9-3A15C783D5E7}"
Private Const TOOLS_DOCKER_CLASS As String = "CorelMate.UI.ToolsDockerPanel"

' -------------------------------------------------------------------------
' MODERN MODAL & DOCKER ENTRYPOINTS (Bound to CorelMate Navbar Menu)
' -------------------------------------------------------------------------
Public Sub OpenCurvesModal()
    If TryOpenToolsDockerTab("curves") Then Exit Sub

    If ActiveDocument Is Nothing Then
        ShowResultModal "warning", "No Document Open", "CorelMate Curves", _
            "Please open or create a CorelDRAW document before converting text to curves.", "", "", "", "", ""
        Exit Sub
    End If

    Dim confirmed As Boolean, actionKey As String, scopeKey As String, outDir As String
    If Not ShowActionModal("curves", confirmed, actionKey, scopeKey, outDir) Then
        ' Fallback if modal helper executable is missing
        CurveCurrentPage
        Exit Sub
    End If

    If Not confirmed Then Exit Sub

    Select Case LCase$(actionKey)
        Case "curve_all_pages"
            ExecuteCurveAllPages True
        Case "curve_selection"
            ExecuteCurveSelection True
        Case Else
            ExecuteCurveCurrentPage True
    End Select
End Sub

Public Sub OpenExportModal()
    If TryOpenToolsDockerTab("export") Then Exit Sub

    If ActiveDocument Is Nothing Then
        ShowResultModal "warning", "No Document Open", "CorelMate Export", _
            "Please open or create a CorelDRAW document before exporting.", "", "", "", "", ""
        Exit Sub
    End If

    Dim confirmed As Boolean, actionKey As String, scopeKey As String, outDir As String
    If Not ShowActionModal("export", confirmed, actionKey, scopeKey, outDir) Then
        ExportAsPrint
        Exit Sub
    End If

    If Not confirmed Then Exit Sub

    Select Case LCase$(actionKey)
        Case "export_id_card"
            ExecuteExportIdCard outDir, True
        Case Else
            ExecuteExportPrint outDir, True
    End Select
End Sub

Public Sub OpenColorModal()
    If TryOpenToolsDockerTab("color") Then Exit Sub

    If ActiveDocument Is Nothing Then
        ShowResultModal "warning", "No Document Open", "CorelMate Color", _
            "Please open or create a CorelDRAW document before converting colors.", "", "", "", "", ""
        Exit Sub
    End If

    Dim confirmed As Boolean, actionKey As String, scopeKey As String, outDir As String
    If Not ShowActionModal("color", confirmed, actionKey, scopeKey, outDir) Then
        ConvertToCmyk
        Exit Sub
    End If

    If Not confirmed Then Exit Sub

    Dim useSelection As Boolean
    useSelection = (LCase$(scopeKey) = "selection")

    Select Case LCase$(actionKey)
        Case "color_rgb"
            ExecuteColorConversion cdrColorRGB, cdrRGBColorImage, "RGB", useSelection, True
        Case Else
            ExecuteColorConversion cdrColorCMYK, cdrCMYKColorImage, "CMYK", useSelection, True
    End Select
End Sub

Public Sub ToggleToolsDocker()
    ToggleNativeDocker TOOLS_DOCKER_GUID, TOOLS_DOCKER_CLASS, "Tools"
End Sub

Public Sub ToggleHindiDocker()
    ToggleNativeDocker HINDI_DOCKER_GUID, HINDI_DOCKER_CLASS, "Hindi"
End Sub

Public Sub ToggleIdCardDocker()
    ToggleNativeDocker IDCARD_DOCKER_GUID, IDCARD_DOCKER_CLASS, "Template"
End Sub

Private Function TryOpenToolsDockerTab(tabKey As String) As Boolean
    Dim uiPath As String
    uiPath = FindAddonFile("CorelMate.UI.dll")
    If Len(uiPath) = 0 Then
        TryOpenToolsDockerTab = False
        Exit Function
    End If

    On Error Resume Next
    Dim fso As Object, localDir As String
    Set fso = CreateObject("Scripting.FileSystemObject")
    localDir = Environ$("LOCALAPPDATA") & "\CorelMate"
    If Not fso.FolderExists(localDir) Then fso.CreateFolder localDir
    WriteTextFile fso, localDir & "\tools_requested_tab.txt", tabKey
    On Error GoTo 0

    ShowNativeDocker TOOLS_DOCKER_GUID, TOOLS_DOCKER_CLASS, "Tools"
    TryOpenToolsDockerTab = True
End Function

Private Sub ShowNativeDocker(dockerGuid As String, className As String, dockerTitle As String)
    On Error GoTo Docker_Show_Err
    On Error Resume Next
    FrameWork.ShowDocker dockerGuid
    If Err.Number <> 0 Or Not FrameWork.IsDockerVisible(dockerGuid) Then
        Err.Clear
        Dim uiPath As String
        uiPath = FindAddonFile("CorelMate.UI.dll")
        If Len(uiPath) > 0 Then
            FrameWork.AddDocker dockerGuid, className, uiPath
            FrameWork.ShowDocker dockerGuid
        End If
    End If
    Exit Sub

Docker_Show_Err:
    MsgBox "Could not open CorelMate " & dockerTitle & " Docker: " & Err.Description, vbExclamation, "CorelMate"
End Sub

Public Sub OpenHindiConverterModal()
    Dim uiPath As String
    uiPath = FindAddonFile("CorelMate.UI.dll")
    If Len(uiPath) > 0 Then
        ToggleNativeDocker HINDI_DOCKER_GUID, HINDI_DOCKER_CLASS, "Hindi"
        Exit Sub
    End If

    Dim exePath As String
    exePath = FindDialogsExe()
    If Len(exePath) = 0 Then
        MsgBox "CorelMate Hindi Text Converter Docker (CorelMate.UI.dll) was not found. Please re-run the CorelMate installer.", vbExclamation, "CorelMate Hindi"
        Exit Sub
    End If

    Dim shellObj As Object, cmd As String
    Set shellObj = CreateObject("WScript.Shell")
    cmd = """" & exePath & """ --mode hindi --owner " & GetOwnerHwndString()
    shellObj.Run cmd, 1, False
End Sub

Private Sub ToggleNativeDocker(dockerGuid As String, className As String, dockerTitle As String)
    On Error GoTo Docker_Toggle_Err
    If FrameWork.IsDockerVisible(dockerGuid) Then
        FrameWork.HideDocker dockerGuid
        Exit Sub
    End If

    On Error Resume Next
    FrameWork.ShowDocker dockerGuid
    If Err.Number <> 0 Or Not FrameWork.IsDockerVisible(dockerGuid) Then
        Err.Clear
        Dim uiPath As String
        uiPath = FindAddonFile("CorelMate.UI.dll")
        If Len(uiPath) > 0 Then
            FrameWork.AddDocker dockerGuid, className, uiPath
            FrameWork.ShowDocker dockerGuid
        End If
    End If
    Exit Sub

Docker_Toggle_Err:
    MsgBox "Could not open CorelMate " & dockerTitle & " Docker: " & Err.Description, vbExclamation, "CorelMate"
End Sub

' -------------------------------------------------------------------------
' DIRECT WORKFLOW SUBS (Retained for direct macro invocation compatibility)
' -------------------------------------------------------------------------
Public Sub CurveCurrentPage()
    If ActiveDocument Is Nothing Then
        MsgBox "No document is open in CorelDRAW.", vbExclamation, "CorelMate Curves"
        Exit Sub
    End If
    If MsgBox("Convert all text on Current Page to curves?", vbYesNo + vbQuestion, "CorelMate Curves") <> vbYes Then Exit Sub
    ExecuteCurveCurrentPage False
End Sub

Public Sub CurveAllPages()
    If ActiveDocument Is Nothing Then
        MsgBox "No document is open in CorelDRAW.", vbExclamation, "CorelMate Curves"
        Exit Sub
    End If
    If MsgBox("Convert all text across ALL pages in the document to curves?", vbYesNo + vbQuestion, "CorelMate Curves") <> vbYes Then Exit Sub
    ExecuteCurveAllPages False
End Sub

Public Sub CurveSelection()
    If ActiveDocument Is Nothing Then
        MsgBox "No document is open in CorelDRAW.", vbExclamation, "CorelMate Curves"
        Exit Sub
    End If
    If ActiveSelectionRange.Count = 0 Then
        MsgBox "Please select one or more text objects first.", vbExclamation, "CorelMate Curves"
        Exit Sub
    End If
    If MsgBox("Convert selected text objects to curves?", vbYesNo + vbQuestion, "CorelMate Curves") <> vbYes Then Exit Sub
    ExecuteCurveSelection False
End Sub

Public Sub ExportAsIdCard()
    If ActiveDocument Is Nothing Then
        MsgBox "No document is open in CorelDRAW.", vbExclamation, "CorelMate Export"
        Exit Sub
    End If
    If MsgBox("Export ID Card template (metadata JSON + editable PDF)?", vbYesNo + vbQuestion, "CorelMate Export") <> vbYes Then Exit Sub
    ExecuteExportIdCard GetDefaultOutputDir(), False
End Sub

Public Sub ExportAsPrint()
    If ActiveDocument Is Nothing Then
        MsgBox "No document is open in CorelDRAW.", vbExclamation, "CorelMate Export"
        Exit Sub
    End If
    If MsgBox("Export high-quality Print PDF (curving all text & converting all colors to CMYK)?", vbYesNo + vbQuestion, "CorelMate Export") <> vbYes Then Exit Sub
    ExecuteExportPrint GetDefaultOutputDir(), False
End Sub

Public Sub ConvertToCmyk()
    If ActiveDocument Is Nothing Then
        MsgBox "No document is open in CorelDRAW.", vbExclamation, "CorelMate Color"
        Exit Sub
    End If
    If MsgBox("Convert all vector colors and bitmap images to CMYK?", vbYesNo + vbQuestion, "CorelMate Color") <> vbYes Then Exit Sub
    ExecuteColorConversion cdrColorCMYK, cdrCMYKColorImage, "CMYK", (ActiveSelectionRange.Count > 0), False
End Sub

Public Sub ConvertToRgb()
    If ActiveDocument Is Nothing Then
        MsgBox "No document is open in CorelDRAW.", vbExclamation, "CorelMate Color"
        Exit Sub
    End If
    If MsgBox("Convert all vector colors and bitmap images to RGB?", vbYesNo + vbQuestion, "CorelMate Color") <> vbYes Then Exit Sub
    ExecuteColorConversion cdrColorRGB, cdrRGBColorImage, "RGB", (ActiveSelectionRange.Count > 0), False
End Sub

' -------------------------------------------------------------------------
' CORE EXECUTION IMPLEMENTATIONS
' -------------------------------------------------------------------------
Private Sub ExecuteCurveCurrentPage(useModernResult As Boolean)
    Dim count As Long, docName As String, pageIdx As Long
    docName = GetDocumentDisplayName()
    pageIdx = ActivePage.Index

    ActiveDocument.BeginCommandGroup "CorelMate: Curve Current Page"
    On Error Resume Next
    ActivePage.UnlockAllShapes
    count = ProcessCurvesInRange(ActivePage.Shapes.All)
    ActiveDocument.EndCommandGroup
    Application.CorelScript.RedrawScreen

    If useModernResult Then
        If count > 0 Then
            ShowResultModal "success", "Curves Conversion Complete", "CorelMate Curves", _
                "All text objects on the active page have been converted to curves.", _
                "Document|" & docName, _
                "Scope|Current Page (Page " & pageIdx & ")", _
                "Converted|" & count & " text object(s)", _
                "", ""
        Else
            ShowResultModal "warning", "No Text Objects Found", "CorelMate Curves", _
                "No editable text objects were found on Page " & pageIdx & ".", _
                "Document|" & docName, _
                "Scope|Current Page (Page " & pageIdx & ")", _
                "Converted|0 text objects", _
                "", ""
        End If
    Else
        MsgBox "Curve conversion complete!" & vbCrLf & "Converted: " & count & " text object(s) on current page.", vbInformation, "CorelMate Curves"
    End If
End Sub

Private Sub ExecuteCurveAllPages(useModernResult As Boolean)
    Dim count As Long, p As Page, docName As String, totalPages As Long
    docName = GetDocumentDisplayName()
    totalPages = ActiveDocument.Pages.Count

    ActiveDocument.BeginCommandGroup "CorelMate: Curve All Pages"
    On Error Resume Next
    For Each p In ActiveDocument.Pages
        p.UnlockAllShapes
        count = count + ProcessCurvesInRange(p.Shapes.All)
    Next p
    ActiveDocument.EndCommandGroup
    Application.CorelScript.RedrawScreen

    If useModernResult Then
        If count > 0 Then
            ShowResultModal "success", "Curves Conversion Complete", "CorelMate Curves", _
                "All text objects across every page have been converted to curves.", _
                "Document|" & docName, _
                "Scope|All Pages (" & totalPages & " page(s))", _
                "Converted|" & count & " text object(s)", _
                "", ""
        Else
            ShowResultModal "warning", "No Text Objects Found", "CorelMate Curves", _
                "No editable text objects were found across " & totalPages & " page(s).", _
                "Document|" & docName, _
                "Scope|All Pages (" & totalPages & " page(s))", _
                "Converted|0 text objects", _
                "", ""
        End If
    Else
        MsgBox "Curve conversion complete!" & vbCrLf & "Converted: " & count & " text object(s) across " & totalPages & " page(s).", vbInformation, "CorelMate Curves"
    End If
End Sub

Private Sub ExecuteCurveSelection(useModernResult As Boolean)
    Dim docName As String
    docName = GetDocumentDisplayName()

    If ActiveSelectionRange.Count = 0 Then
        If useModernResult Then
            ShowResultModal "warning", "Nothing Selected", "CorelMate Curves", _
                "Please select one or more objects in CorelDRAW first.", _
                "Document|" & docName, "", "", "", ""
        Else
            MsgBox "Please select one or more text objects first.", vbExclamation, "CorelMate Curves"
        End If
        Exit Sub
    End If

    Dim count As Long, selCount As Long
    selCount = ActiveSelectionRange.Count

    ActiveDocument.BeginCommandGroup "CorelMate: Curve Selection"
    On Error Resume Next
    ActiveDocument.Selection.Unlock
    count = ProcessCurvesInRange(ActiveSelectionRange)
    ActiveDocument.EndCommandGroup
    Application.CorelScript.RedrawScreen

    If useModernResult Then
        If count > 0 Then
            ShowResultModal "success", "Curves Conversion Complete", "CorelMate Curves", _
                "Selected text objects have been converted to curves.", _
                "Document|" & docName, _
                "Scope|Selected Objects (" & selCount & " selected)", _
                "Converted|" & count & " text object(s)", _
                "", ""
        Else
            ShowResultModal "warning", "No Text In Selection", "CorelMate Curves", _
                "No editable text objects were found inside the current selection.", _
                "Document|" & docName, _
                "Scope|Selected Objects (" & selCount & " selected)", _
                "Converted|0 text objects", _
                "", ""
        End If
    Else
        MsgBox "Curve conversion complete!" & vbCrLf & "Converted: " & count & " selected text object(s).", vbInformation, "CorelMate Curves"
    End If
End Sub

Private Function ProcessCurvesInRange(sr As ShapeRange) As Long
    Dim col As New Collection, s As Shape, c As Long, i As Long
    CollectTextShapes sr, col
    c = 0
    On Error Resume Next
    For i = col.Count To 1 Step -1
        Set s = col(i)
        If s.Locked Then s.Locked = False
        s.ConvertToCurves
        c = c + 1
    Next i
    ProcessCurvesInRange = c
End Function

Private Sub CollectTextShapes(sr As ShapeRange, ByRef col As Collection)
    Dim s As Shape
    On Error Resume Next
    For Each s In sr
        If s.Type = cdrGroupShape Then
            CollectTextShapes s.Shapes.All, col
        ElseIf s.Type = cdrTextShape Then
            col.Add s
        End If
        If Not s.PowerClip Is Nothing Then
            CollectTextShapes s.PowerClip.Shapes.All, col
        End If
    Next s
End Sub

Private Sub ExecuteExportIdCard(customOutDir As String, useModernResult As Boolean)
    On Error GoTo ExportIdCard_Err
    Dim baseName As String, outDir As String
    outDir = Trim$(customOutDir)
    If Len(outDir) = 0 Then outDir = GetDefaultOutputDir()
    If Right$(outDir, 1) <> "\" Then outDir = outDir & "\"

    baseName = GetDocumentBaseName("Untitled_IDCard")

    Dim pdfName As String, jsonName As String
    pdfName = baseName & "_Template.pdf"
    jsonName = baseName & "_Fields.json"

    Dim pdfPath As String, jsonPath As String
    pdfPath = outDir & pdfName
    jsonPath = outDir & jsonName

    Dim json As String, s As Shape, fCount As Long
    json = "{" & vbCrLf & "  ""document"": """ & baseName & """," & vbCrLf
    json = json & "  ""pageWidthMm"": " & FormatNumber(ActivePage.SizeWidth, 2) & "," & vbCrLf
    json = json & "  ""pageHeightMm"": " & FormatNumber(ActivePage.SizeHeight, 2) & "," & vbCrLf
    json = json & "  ""fields"": [" & vbCrLf

    Dim first As Boolean: first = True
    fCount = 0
    Dim col As New Collection, i As Long
    CollectTextShapes ActivePage.Shapes.All, col
    For i = 1 To col.Count
        Set s = col(i)
        If Not first Then json = json & "," & vbCrLf
        first = False
        fCount = fCount + 1

        Dim clrHex As String: clrHex = "#000000"
        If s.Fill.Type = cdrUniformFill Then
            Dim c As Color: Set c = s.Fill.UniformColor
            clrHex = Right$("000000" & Hex(RGB(c.RGBRed, c.RGBGreen, c.RGBBlue)), 6)
        End If

        Dim cleanText As String
        cleanText = Replace(Replace(s.Text.Story.Text, vbCrLf, " "), vbLf, " ")
        cleanText = Replace(Replace(cleanText, Chr(34), "\" & Chr(34)), vbCr, "")

        json = json & "    {" & vbCrLf
        json = json & "      ""name"": """ & s.Name & """," & vbCrLf
        json = json & "      ""text"": """ & cleanText & """," & vbCrLf
        json = json & "      ""font"": """ & s.Text.Story.Font & """," & vbCrLf
        json = json & "      ""sizePt"": " & FormatNumber(s.Text.Story.Size, 1) & "," & vbCrLf
        json = json & "      ""xMm"": " & FormatNumber(s.PositionX, 2) & "," & vbCrLf
        json = json & "      ""yMm"": " & FormatNumber(s.PositionY, 2) & "," & vbCrLf
        json = json & "      ""widthMm"": " & FormatNumber(s.SizeWidth, 2) & "," & vbCrLf
        json = json & "      ""heightMm"": " & FormatNumber(s.SizeHeight, 2) & "," & vbCrLf
        json = json & "      ""color"": """ & clrHex & """" & vbCrLf
        json = json & "    }"
    Next i
    json = json & vbCrLf & "  ]" & vbCrLf & "}"

    Dim fso As Object, ts As Object
    Set fso = CreateObject("Scripting.FileSystemObject")
    Set ts = fso.CreateTextFile(jsonPath, True, False)
    ts.Write json
    ts.Close

    With ActiveDocument.PDFSettings
        .Reset
        .PublishRange = cdrCurrentPage
        .PageRange = CStr(ActivePage.Index)
        .ColorMode = cdrPDFColorModeNative
        .TextAsCurves = False
        .EmbedBaseFonts = True
        .EmbedFonts = True
        .Linearize = False
    End With
    ActiveDocument.PublishToPDF pdfPath

    If useModernResult Then
        ShowResultModal "success", "ID Card Export Complete", "CorelMate Export", _
            "Your editable PDF template and JSON field metadata are ready.", _
            "PDF File|" & pdfName, _
            "Data File|" & jsonName, _
            "Fields|" & fCount & " text field(s) captured", _
            "Saved In|" & outDir, _
            outDir
    Else
        MsgBox "ID Card template successfully exported!" & vbCrLf & vbCrLf & "PDF: " & pdfPath & vbCrLf & "Data: " & jsonPath & vbCrLf & "Fields Captured: " & fCount, vbInformation, "CorelMate Export"
    End If
    Exit Sub

ExportIdCard_Err:
    If useModernResult Then
        ShowResultModal "error", "ID Card Export Failed", "CorelMate Export", _
            Err.Description, "Target Folder|" & outDir, "", "", "", ""
    Else
        MsgBox "ID Card export failed: " & Err.Description, vbCritical, "CorelMate Export"
    End If
End Sub

Private Sub ExecuteExportPrint(customOutDir As String, useModernResult As Boolean)
    On Error GoTo ExportPrint_Err
    Dim baseName As String, outDir As String
    outDir = Trim$(customOutDir)
    If Len(outDir) = 0 Then outDir = GetDefaultOutputDir()
    If Right$(outDir, 1) <> "\" Then outDir = outDir & "\"

    baseName = GetDocumentBaseName("Untitled_Print")

    Dim pdfName As String, pdfPath As String
    pdfName = baseName & "_Print_CMYK.pdf"
    pdfPath = outDir & pdfName

    With ActiveDocument.PDFSettings
        .Reset
        .PublishRange = cdrCurrentPage
        .PageRange = CStr(ActivePage.Index)
        .ColorMode = cdrPDFColorModeCMYK
        .TextAsCurves = True
        .BitmapCompression = cdrPDFCompressionNone
        .DownsampleColor = False
        .DownsampleGray = False
        .DownsampleMono = False
        .ColorResolution = 600
        .GrayResolution = 600
        .MonoResolution = 1200
        .Linearize = False
    End With
    ActiveDocument.PublishToPDF pdfPath

    If useModernResult Then
        ShowResultModal "success", "Print PDF Export Complete", "CorelMate Export", _
            "High-resolution CMYK PDF with curved text was exported successfully.", _
            "PDF File|" & pdfName, _
            "Settings|CMYK, Text as Curves, 600 DPI", _
            "Page|Page " & ActivePage.Index, _
            "Saved In|" & outDir, _
            outDir
    Else
        MsgBox "Print-ready CMYK PDF exported successfully!" & vbCrLf & vbCrLf & "Destination: " & pdfPath, vbInformation, "CorelMate Export"
    End If
    Exit Sub

ExportPrint_Err:
    If useModernResult Then
        ShowResultModal "error", "Print Export Failed", "CorelMate Export", _
            Err.Description, "Target Folder|" & outDir, "", "", "", ""
    Else
        MsgBox "Print PDF export failed: " & Err.Description, vbCritical, "CorelMate Export"
    End If
End Sub

Private Sub ExecuteColorConversion(targetColorType As cdrColorType, targetImgType As cdrImageType, labelName As String, useSelection As Boolean, useModernResult As Boolean)
    Dim sr As ShapeRange, scopeLabel As String, docName As String
    docName = GetDocumentDisplayName()

    If useSelection And ActiveSelectionRange.Count > 0 Then
        Set sr = ActiveSelectionRange
        scopeLabel = "Selected Objects (" & sr.Count & ")"
    Else
        Set sr = ActivePage.Shapes.All
        scopeLabel = "Current Page (Page " & ActivePage.Index & ")"
    End If

    If sr.Count = 0 Then
        If useModernResult Then
            ShowResultModal "warning", "No Objects Found", "CorelMate Color", _
                "There are no shapes or bitmaps to convert in the chosen scope.", _
                "Document|" & docName, "Scope|" & scopeLabel, "", "", ""
        Else
            MsgBox "No shapes found to convert.", vbInformation, "CorelMate Color"
        End If
        Exit Sub
    End If

    Dim processedCount As Long
    ActiveDocument.BeginCommandGroup "CorelMate: Convert to " & labelName
    On Error Resume Next
    processedCount = ProcessColorRange(sr, targetColorType, targetImgType)
    ActiveDocument.EndCommandGroup
    Application.CorelScript.RedrawScreen

    If useModernResult Then
        ShowResultModal "success", "Converted to " & labelName, "CorelMate Color", _
            "Vector colors, outlines, gradients, and bitmaps have been updated.", _
            "Document|" & docName, _
            "Target Mode|" & labelName, _
            "Scope|" & scopeLabel, _
            "Processed|" & processedCount & " object(s)", _
            ""
    Else
        MsgBox "Color conversion to " & labelName & " complete!", vbInformation, "CorelMate Color"
    End If
End Sub

Private Function ProcessColorRange(sr As ShapeRange, targetColorType As cdrColorType, targetImgType As cdrImageType) As Long
    Dim s As Shape, fc As FountainColor, count As Long
    count = 0
    On Error Resume Next
    For Each s In sr
        If s.Type = cdrGroupShape Then
            count = count + ProcessColorRange(s.Shapes.All, targetColorType, targetImgType)
        ElseIf s.Type = cdrBitmapShape Then
            If s.Bitmap.Mode <> targetImgType Then s.Bitmap.ConvertTo targetImgType
            count = count + 1
        Else
            If s.CanHaveFill Then
                Select Case s.Fill.Type
                    Case cdrUniformFill
                        ConvertColorVal s.Fill.UniformColor, targetColorType
                    Case cdrFountainFill
                        For Each fc In s.Fill.Fountain.Colors
                            ConvertColorVal fc.Color, targetColorType
                        Next fc
                End Select
            End If
            If s.CanHaveOutline Then
                If s.Outline.Type <> cdrNoOutline Then
                    ConvertColorVal s.Outline.Color, targetColorType
                End If
            End If
            count = count + 1
        End If
        If Not s.PowerClip Is Nothing Then
            count = count + ProcessColorRange(s.PowerClip.Shapes.All, targetColorType, targetImgType)
        End If
    Next s
    ProcessColorRange = count
End Function

Private Sub ConvertColorVal(c As Color, targetType As cdrColorType)
    On Error Resume Next
    If c.Type <> targetType Then
        If targetType = cdrColorRGB Then
            c.ConvertToRGB
        ElseIf targetType = cdrColorCMYK Then
            If c.Type = cdrColorPantone Or c.Type = cdrColorSpot Then
                c.ConvertToRGB
                c.ConvertToCMYK
            Else
                c.ConvertToCMYK
            End If
        End If
    End If
End Sub

' -------------------------------------------------------------------------
' MODERN WPF MODAL BRIDGE HELPERS
' -------------------------------------------------------------------------
Private Function ShowActionModal(toolName As String, ByRef confirmed As Boolean, ByRef actionKey As String, ByRef scopeKey As String, ByRef outDir As String) As Boolean
    confirmed = False
    actionKey = ""
    scopeKey = ""
    outDir = ""

    Dim exePath As String
    exePath = FindDialogsExe()
    If Len(exePath) = 0 Then
        ShowActionModal = False
        Exit Function
    End If

    Dim fso As Object, tempDir As String, stamp As String
    Set fso = CreateObject("Scripting.FileSystemObject")
    tempDir = fso.GetSpecialFolder(2)
    If Right$(tempDir, 1) <> "\" Then tempDir = tempDir & "\"
    stamp = CStr(CLng(Timer * 1000))

    Dim reqPath As String, resPath As String
    reqPath = tempDir & "corelmate_req_" & stamp & ".txt"
    resPath = tempDir & "corelmate_res_" & stamp & ".txt"

    Dim reqContent As String
    reqContent = "mode=action" & vbCrLf & _
                 "tool=" & toolName & vbCrLf & _
                 "docName=" & SanitizeIniValue(GetDocumentDisplayName()) & vbCrLf & _
                 "pageIndex=" & CStr(ActivePage.Index) & vbCrLf & _
                 "pageCount=" & CStr(ActiveDocument.Pages.Count) & vbCrLf & _
                 "selCount=" & CStr(ActiveSelectionRange.Count) & vbCrLf & _
                 "outDir=" & SanitizeIniValue(GetDefaultOutputDir()) & vbCrLf & _
                 "ownerHwnd=" & GetOwnerHwndString() & vbCrLf

    WriteTextFile fso, reqPath, reqContent

    Dim shellObj As Object, cmd As String
    Set shellObj = CreateObject("WScript.Shell")
    cmd = """" & exePath & """ --req """ & reqPath & """ --out """ & resPath & """"
    shellObj.Run cmd, 0, True

    If fso.FileExists(resPath) Then
        Dim resText As String
        resText = ReadTextFile(fso, resPath)
        confirmed = (LCase$(GetKeyValue(resText, "confirmed")) = "true")
        actionKey = GetKeyValue(resText, "action")
        scopeKey = GetKeyValue(resText, "scope")
        outDir = GetKeyValue(resText, "outDir")
    End If

    On Error Resume Next
    If fso.FileExists(reqPath) Then fso.DeleteFile reqPath, True
    If fso.FileExists(resPath) Then fso.DeleteFile resPath, True
    On Error GoTo 0

    ShowActionModal = True
End Function

Private Sub ShowResultModal(status As String, title As String, subtitle As String, message As String, _
                            detail1 As String, detail2 As String, detail3 As String, detail4 As String, openFolderPath As String)
    Dim exePath As String
    exePath = FindDialogsExe()
    If Len(exePath) = 0 Then
        Dim style As VbMsgBoxStyle
        If status = "error" Then
            style = vbCritical
        ElseIf status = "warning" Then
            style = vbExclamation
        Else
            style = vbInformation
        End If
        MsgBox message, style, title
        Exit Sub
    End If

    Dim fso As Object, tempDir As String, stamp As String, reqPath As String
    Set fso = CreateObject("Scripting.FileSystemObject")
    tempDir = fso.GetSpecialFolder(2)
    If Right$(tempDir, 1) <> "\" Then tempDir = tempDir & "\"
    stamp = CStr(CLng(Timer * 1000))
    reqPath = tempDir & "corelmate_msg_" & stamp & ".txt"

    Dim reqContent As String
    reqContent = "mode=result" & vbCrLf & _
                 "status=" & status & vbCrLf & _
                 "title=" & SanitizeIniValue(title) & vbCrLf & _
                 "subtitle=" & SanitizeIniValue(subtitle) & vbCrLf & _
                 "message=" & SanitizeIniValue(message) & vbCrLf & _
                 "ownerHwnd=" & GetOwnerHwndString() & vbCrLf

    If Len(detail1) > 0 Then reqContent = reqContent & "detail1=" & SanitizeIniValue(detail1) & vbCrLf
    If Len(detail2) > 0 Then reqContent = reqContent & "detail2=" & SanitizeIniValue(detail2) & vbCrLf
    If Len(detail3) > 0 Then reqContent = reqContent & "detail3=" & SanitizeIniValue(detail3) & vbCrLf
    If Len(detail4) > 0 Then reqContent = reqContent & "detail4=" & SanitizeIniValue(detail4) & vbCrLf
    If Len(openFolderPath) > 0 Then reqContent = reqContent & "openFolder=" & SanitizeIniValue(openFolderPath) & vbCrLf

    WriteTextFile fso, reqPath, reqContent

    Dim shellObj As Object, cmd As String
    Set shellObj = CreateObject("WScript.Shell")
    cmd = """" & exePath & """ --req """ & reqPath & """"
    shellObj.Run cmd, 0, True

    On Error Resume Next
    If fso.FileExists(reqPath) Then fso.DeleteFile reqPath, True
    On Error GoTo 0
End Sub

Private Function FindDialogsExe() As String
    FindDialogsExe = FindAddonFile("CorelMate.Dialogs.exe")
End Function

Private Function FindAddonFile(fileName As String) As String
    Dim fso As Object, candidate As String, baseDir As String
    Set fso = CreateObject("Scripting.FileSystemObject")

    On Error Resume Next
    baseDir = Application.UserDataPath
    If Len(baseDir) > 0 Then
        If Right$(baseDir, 1) <> "\" Then baseDir = baseDir & "\"
        candidate = baseDir & "Addons\CorelMate\" & fileName
        If fso.FileExists(candidate) Then FindAddonFile = candidate: Exit Function
        candidate = baseDir & "GMS\" & fileName
        If fso.FileExists(candidate) Then FindAddonFile = candidate: Exit Function
    End If

    baseDir = Application.GMSManager.UserGMSPath
    If Len(baseDir) > 0 Then
        If Right$(baseDir, 1) <> "\" Then baseDir = baseDir & "\"
        candidate = baseDir & fileName
        If fso.FileExists(candidate) Then FindAddonFile = candidate: Exit Function
    End If

    baseDir = Application.Path
    If Len(baseDir) > 0 Then
        If Right$(baseDir, 1) <> "\" Then baseDir = baseDir & "\"
        candidate = baseDir & "Addons\CorelMate\" & fileName
        If fso.FileExists(candidate) Then FindAddonFile = candidate: Exit Function
    End If

    candidate = Environ$("LOCALAPPDATA") & "\CorelMate\" & fileName
    If fso.FileExists(candidate) Then FindAddonFile = candidate: Exit Function
    On Error GoTo 0

    FindAddonFile = ""
End Function

Private Function GetOwnerHwndString() As String
    Dim h As Variant
    On Error Resume Next
    h = Application.AppWindow.Handle
    If IsNumeric(h) Then
        GetOwnerHwndString = CStr(h)
    Else
        GetOwnerHwndString = "0"
    End If
End Function

Private Function GetDocumentDisplayName() As String
    On Error Resume Next
    If Len(ActiveDocument.FileName) > 0 Then
        GetDocumentDisplayName = ActiveDocument.FileName
    Else
        GetDocumentDisplayName = "Untitled Document"
    End If
End Function

Private Function GetDocumentBaseName(fallbackName As String) As String
    Dim docPath As String, fileName As String, dotPos As Long
    On Error Resume Next
    docPath = ActiveDocument.FullFileName
    fileName = ActiveDocument.FileName
    If Len(docPath) > 0 And Len(fileName) > 0 Then
        dotPos = InStrRev(fileName, ".")
        If dotPos > 1 Then
            GetDocumentBaseName = Left$(fileName, dotPos - 1)
        Else
            GetDocumentBaseName = fileName
        End If
    Else
        GetDocumentBaseName = fallbackName
    End If
End Function

Private Function GetDefaultOutputDir() As String
    Dim docPath As String, outDir As String
    On Error Resume Next
    docPath = ActiveDocument.FullFileName
    If Len(docPath) > 0 Then
        outDir = ActiveDocument.FilePath
    Else
        outDir = CreateObject("WScript.Shell").SpecialFolders("MyDocuments")
    End If
    If Right$(outDir, 1) = "\" And Len(outDir) > 3 Then
        outDir = Left$(outDir, Len(outDir) - 1)
    End If
    GetDefaultOutputDir = outDir
End Function

Private Function SanitizeIniValue(val As String) As String
    Dim clean As String
    clean = Replace(val, vbCrLf, "\n")
    clean = Replace(clean, vbCr, "\n")
    clean = Replace(clean, vbLf, "\n")
    SanitizeIniValue = clean
End Function

Private Sub WriteTextFile(fso As Object, filePath As String, content As String)
    Dim ts As Object
    Set ts = fso.CreateTextFile(filePath, True, True)
    ts.Write content
    ts.Close
End Sub

Private Function ReadTextFile(fso As Object, filePath As String) As String
    Dim ts As Object
    Set ts = fso.OpenTextFile(filePath, 1, False, -1)
    If Not ts.AtEndOfStream Then
        ReadTextFile = ts.ReadAll
    End If
    ts.Close
End Function

Private Function GetKeyValue(textContent As String, keyName As String) As String
    Dim lines() As String, i As Long, line As String, eqPos As Long, k As String
    lines = Split(Replace(textContent, vbCrLf, vbLf), vbLf)
    For i = LBound(lines) To UBound(lines)
        line = Trim$(lines(i))
        eqPos = InStr(line, "=")
        If eqPos > 1 Then
            k = Trim$(Left$(line, eqPos - 1))
            If LCase$(k) = LCase$(keyName) Then
                GetKeyValue = Trim$(Mid$(line, eqPos + 1))
                Exit Function
            End If
        End If
    Next i
    GetKeyValue = ""
End Function
