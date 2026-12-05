using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using CorelMate.Badges;
using CorelMate.Core;
using CorelMate.Curves;
using CorelMate.Infrastructure;

// 1. Badge Grid calculation
var grid = BadgeGrid.ForQuantity(5, 2);
if (grid.Rows != 3 || grid.Capacity != 6) throw new InvalidOperationException("Badge grid calculation failed.");

// 2. Placeholder parser & replacement
var placeholders = PlaceholderParser.Parse("{{title}} - {{STANDARD}} - {{TITLE}}");
if (placeholders.Count != 3 || placeholders[0].Name != "TITLE") throw new InvalidOperationException("Placeholder parsing failed.");
var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["TITLE"] = "MONITOR", ["STANDARD"] = "NURSERY" };
if (PlaceholderParser.Replace("{{TITLE}} / {{STANDARD}}", values) != "MONITOR / NURSERY") throw new InvalidOperationException("Placeholder replacement failed.");

// 3. Badge Layout Engine planning
var settings = new BadgeLayoutSettings
{
	PageWidthMillimeters = 210,
	PageHeightMillimeters = 297,
	BadgeWidthMillimeters = 80,
	BadgeHeightMillimeters = 25,
	HorizontalGapMillimeters = 3,
	VerticalGapMillimeters = 3,
	LeftMarginMillimeters = 5,
	RightMarginMillimeters = 5,
	TopMarginMillimeters = 5,
	BottomMarginMillimeters = 5
};
var layout = BadgeLayoutEngine.Plan(settings, 18);
if (layout.Columns != 2 || layout.RowsPerPage != 10 || layout.Pages.Count != 1 || layout.Pages[0].Positions.Count != 18) throw new InvalidOperationException("Badge layout calculation failed.");

var multiPage = BadgeLayoutEngine.Plan(settings, 21);
if (multiPage.Pages.Count != 2 || multiPage.Pages[1].Positions.Count != 1) throw new InvalidOperationException("Multi-page layout calculation failed.");

try { PlaceholderParser.Parse("{{student name}}"); throw new InvalidOperationException("Invalid placeholder was accepted."); } catch (FormatException) { }
try { new BadgeDataRow(values, -1); throw new InvalidOperationException("Negative quantity was accepted."); } catch (ArgumentOutOfRangeException) { }

// 4. Text to Curves Preflight & Scope Models
var curveSummary = new CurveConversionSummary
{
	Scope = CurveConversionScope.CurrentPage,
	PagesProcessed = 1,
	FoundTextObjects = 12,
	ArtisticTextCount = 7,
	ParagraphTextCount = 5,
	TextOnPathCount = 2,
	GroupsInspected = 4,
	PowerClipsInspected = 2,
	ConvertibleTextObjects = 9,
	LockedTextObjects = 2,
	HiddenTextObjects = 1,
	UnsupportedTextObjects = 0,
	ConvertedTextObjects = 9,
	FailedTextObjects = 0,
	SavedCopyPath = @"C:\Artwork\Doc_curves.cdr",
	ExecutionDurationMs = 120
};
if (curveSummary.SkippedTextObjects != 3) throw new InvalidOperationException("Curve conversion skipped count failed.");
if (!curveSummary.HasTargets) throw new InvalidOperationException("Curve conversion HasTargets failed.");
if (curveSummary.Scope != CurveConversionScope.CurrentPage) throw new InvalidOperationException("Curve conversion scope failed.");

var options = new CurveConversionOptions
{
	Scope = CurveConversionScope.AllPages,
	SaveConvertedCopy = true,
	CopySuffix = "_backup",
	UnlockLockedShapes = true
};
if (options.Scope != CurveConversionScope.AllPages || !options.SaveConvertedCopy || options.CopySuffix != "_backup" || !options.UnlockLockedShapes)
{
	throw new InvalidOperationException("Curve conversion options initialization failed.");
}

var emptySummary = new CurveConversionSummary();
if (emptySummary.HasTargets || emptySummary.SkippedTextObjects != 0) throw new InvalidOperationException("Empty curve summary state failed.");

// 5. Version Compatibility Registry & Version Extraction Tests
if (CorelCompatibilityRegistry.ExtractMajorVersion("Version 27.1.0.129") != 27) throw new InvalidOperationException("Version extraction failed for v27.1.");
if (CorelCompatibilityRegistry.ExtractMajorVersion("CorelDRAW Graphics Suite 2024 v26.0") != 26) throw new InvalidOperationException("Version extraction failed for v26.");
if (CorelCompatibilityRegistry.ExtractMajorVersion("19.1.0.448") != 19) throw new InvalidOperationException("Version extraction failed for v19.");
if (CorelCompatibilityRegistry.ExtractMajorVersion("unknown") != 0) throw new InvalidOperationException("Version extraction should return 0 for unknown string.");

// Evaluate 2017 (v19) through 2026 (v27/v28)
for (var ver = 19; ver <= 28; ver++)
{
	var eval = CorelCompatibilityRegistry.Evaluate(ver);
	if (!eval.CanRun || eval.Status != CompatibilityStatus.Supported) throw new InvalidOperationException($"Supported version v{ver} was rejected.");
}

// Evaluate legacy (< 19)
var legacy = CorelCompatibilityRegistry.Evaluate(18);
if (legacy.CanRun || legacy.Status != CompatibilityStatus.UnsupportedLegacy) throw new InvalidOperationException("Legacy version v18 was unexpectedly supported.");

// Evaluate future (> 28)
var future = CorelCompatibilityRegistry.Evaluate(29);
if (future.CanRun || future.Status != CompatibilityStatus.UnsupportedFuture) throw new InvalidOperationException("Future version v29 was unexpectedly supported without compatibility update.");

// Era resolution
if (CorelCompatibilityRegistry.GetEraForVersion(19) != CorelEra.Classic2017) throw new InvalidOperationException("v19 era resolution failed.");
if (CorelCompatibilityRegistry.GetEraForVersion(21) != CorelEra.Charcoal2019) throw new InvalidOperationException("v21 era resolution failed.");
if (CorelCompatibilityRegistry.GetEraForVersion(23) != CorelEra.Teal2021) throw new InvalidOperationException("v23 era resolution failed.");
if (CorelCompatibilityRegistry.GetEraForVersion(25) != CorelEra.Azure2023) throw new InvalidOperationException("v25 era resolution failed.");
if (CorelCompatibilityRegistry.GetEraForVersion(27) != CorelEra.AdaptivePro2026) throw new InvalidOperationException("v27 era resolution failed.");

// 6. Document Metrics model tests
var metrics = new DocumentMetrics(
	"TestDoc.cdr",
	@"C:\Docs\TestDoc.cdr",
	3,
	210.0,
	297.0,
	"CMYK",
	45,
	12,
	20,
	5,
	3,
	5,
	2,
	4,
	new[] { "Arial", "Impact", "Segoe UI" });
if (metrics.TotalShapes != 45 || metrics.UniqueFonts.Count != 3 || !metrics.DimensionsString.Contains("210")) throw new InvalidOperationException("Document metrics failed.");

// 7. Logger tests
var tempRoot = Path.Combine(Path.GetTempPath(), "CorelMate-tests-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(tempRoot);
try
{
	var logFile = Path.Combine(tempRoot, "test.log");
	var logger = new FileCorelMateLogger(logFile);
	logger.Info("Test info message");
	logger.Error("Test error message", new InvalidOperationException("Sample failure"));
	if (!File.Exists(logFile)) throw new InvalidOperationException("Log file was not created.");
	var logText = File.ReadAllText(logFile);
	if (!logText.Contains("Test info message") || !logText.Contains("Sample failure")) throw new InvalidOperationException("Log contents verification failed.");

	// 8. CSV & XLSX Import Tests
	var csvPath = Path.Combine(tempRoot, "badges.csv");
	File.WriteAllText(csvPath, "TITLE,STANDARD,QUANTITY,EXTRA\r\n\"Senior, Monitor\",\"वरिष्ठ मॉनिटर\",2,ignored\r\n\"Monitor\",Monitor,8,ignored\r\n\r\n\"Say \"\"Hi\"\"\",Test,1,ignored\r\n", new UTF8Encoding(false));
	var csv = CsvImportSource.Read(csvPath);
	var csvValidation = BadgeImportMapper.Validate(csv, new[] { "TITLE", "STANDARD" });
	if (!csvValidation.IsValid || csvValidation.Rows.Count != 3 || csvValidation.Rows[0].GetValue("TITLE") != "Senior, Monitor" || csvValidation.Rows[0].GetValue("STANDARD") != "वरिष्ठ मॉनिटर" || csvValidation.UnusedColumns.Count != 1) throw new InvalidOperationException("CSV import failed.");

	var duplicatePath = Path.Combine(tempRoot, "duplicate.csv");
	File.WriteAllText(duplicatePath, "TITLE,TITLE,QUANTITY\r\nA,B,1\r\n", new UTF8Encoding(false));
	var duplicateValidation = BadgeImportMapper.Validate(CsvImportSource.Read(duplicatePath), new[] { "TITLE" });
	if (duplicateValidation.IsValid || duplicateValidation.Errors.Count == 0) throw new InvalidOperationException("Duplicate CSV header validation failed.");

	var invalidPath = Path.Combine(tempRoot, "invalid.csv");
	File.WriteAllText(invalidPath, "TITLE,STANDARD,QUANTITY\nA,,2.5\n", new UTF8Encoding(false));
	var invalidValidation = BadgeImportMapper.Validate(CsvImportSource.Read(invalidPath), new[] { "TITLE", "STANDARD" });
	if (invalidValidation.IsValid || invalidValidation.Errors.Count != 2) throw new InvalidOperationException("CSV row validation failed.");

	var xlsxPath = Path.Combine(tempRoot, "badges.xlsx");
	CreateSyntheticXlsx(xlsxPath);
	var xlsx = XlsxImportSource.Read(xlsxPath);
	var xlsxValidation = BadgeImportMapper.Validate(xlsx, new[] { "TITLE", "STANDARD" });
	if (!xlsxValidation.IsValid || xlsx.WorksheetName != "Badges" || xlsxValidation.Rows.Count != 2 || xlsxValidation.Rows[1].GetValue("TITLE") != "मॉनिटर") throw new InvalidOperationException("XLSX import failed.");

	// 9. Workspace Patcher XML & Archive Tests
	var rawWsXml = @"<uiConfig>
	<commandBars>
		<commandBarData guid=""f3016f3c-2847-4557-b61a-a2d05319cf18"">
			<menubar>
				<modeData guid=""6d1d9e94-13f3-4517-a976-ba9154671db4""><item guidRef=""7aa80134-8e64-42d1-be0a-c7ec7f6c441f"" /><item guidRef=""71f8ffd6-46bd-43a3-8256-5412bc2d7741"" /></modeData>
				<modeData guid=""76d73481-9076-44c9-821c-52de9408cce2""><item guidRef=""7aa80134-8e64-42d1-be0a-c7ec7f6c441f"" /><item guidRef=""71f8ffd6-46bd-43a3-8256-5412bc2d7741"" /></modeData>
			</menubar>
		</commandBarData>
		<commandBarData guid=""3eaa9bbe-28fd-4672-9128-02974ee96332"">
			<menu><item guidRef=""ffae5e25-4896-4e19-b7a9-d423cd3de14c"" /></menu>
		</commandBarData>
	</commandBars>
	<commandBars><modeData guid=""6c91d5ab-d648-4364-96fb-3e71bcfaf70d""><item guidRef=""existing-win"" /></modeData></commandBars>
	<layout><dockHost><viewHost guid=""bf2668a0-d25d-4eb8-97c6-c0f9fe6e7516"" category=""view+docker"" /></dockHost></layout>
	<dockers><dockerData guid=""{A63F9C4C-64A3-4E91-9AC9-3A15C783D5D7}"" userCaption=""CorelMate.UI.CorelMatePanel"" dock=""fill"" /></dockers>
	<items><itemData guid=""eaa2648a-69d1-46dd-8527-9cd9a00c467f"" type=""wpfhost"" /></items>
</uiConfig>";
	var wsXmlDoc = new System.Xml.XmlDocument();
	wsXmlDoc.LoadXml(rawWsXml);
	CorelWorkspacePatcher.PatchWorkspaceXml(wsXmlDoc, @"C:\CorelMate\CorelMate.UI.dll");

	var legacyDockerNode = wsXmlDoc.SelectSingleNode($"//dockers/dockerData[@guid='{CorelWorkspacePatcher.DockerGuid}']") as System.Xml.XmlElement;
	if (legacyDockerNode != null) throw new InvalidOperationException("Legacy combined CorelMate dockerData should be removed.");

	var hindiDockerNode = wsXmlDoc.SelectSingleNode($"//dockers/dockerData[@guid='{CorelWorkspacePatcher.HindiDockerGuid}']") as System.Xml.XmlElement;
	if (hindiDockerNode == null || hindiDockerNode.GetAttribute("userCaption") != "Hindi" || hindiDockerNode.GetAttribute("caption") != "Hindi")
	{
		throw new InvalidOperationException("Hindi Docker registration failed or caption is not 'Hindi'.");
	}

	var idCardDockerNode = wsXmlDoc.SelectSingleNode($"//dockers/dockerData[@guid='{CorelWorkspacePatcher.IdCardDockerGuid}']") as System.Xml.XmlElement;
	if (idCardDockerNode == null || idCardDockerNode.GetAttribute("userCaption") != "IDCard" || idCardDockerNode.GetAttribute("caption") != "IDCard")
	{
		throw new InvalidOperationException("IDCard Docker registration failed or caption is not 'IDCard'.");
	}

	var fontsDockerNode = wsXmlDoc.SelectSingleNode($"//dockers/dockerData[@guid='{CorelWorkspacePatcher.FontsDockerGuid}']") as System.Xml.XmlElement;
	if (fontsDockerNode == null || fontsDockerNode.GetAttribute("userCaption") != "Fonts" || fontsDockerNode.GetAttribute("caption") != "Fonts")
	{
		throw new InvalidOperationException("Fonts Docker registration failed or caption is not 'Fonts'.");
	}

	var hindiHostItem = wsXmlDoc.SelectSingleNode($"//items/itemData[@guid='{CorelWorkspacePatcher.HindiDockerHostedItemGuid}']") as System.Xml.XmlElement;
	var idCardHostItem = wsXmlDoc.SelectSingleNode($"//items/itemData[@guid='{CorelWorkspacePatcher.IdCardDockerHostedItemGuid}']") as System.Xml.XmlElement;
	var fontsHostItem = wsXmlDoc.SelectSingleNode($"//items/itemData[@guid='{CorelWorkspacePatcher.FontsDockerHostedItemGuid}']") as System.Xml.XmlElement;
	if (hindiHostItem == null || hindiHostItem.GetAttribute("type") != "wpfhost" || hindiHostItem.GetAttribute("hostedType") != @"C:\CorelMate\CorelMate.UI.dll,CorelMate.UI.HindiDockerPanel" ||
		idCardHostItem == null || idCardHostItem.GetAttribute("type") != "wpfhost" || idCardHostItem.GetAttribute("hostedType") != @"C:\CorelMate\CorelMate.UI.dll,CorelMate.UI.IdCardDockerPanel" ||
		fontsHostItem == null || fontsHostItem.GetAttribute("type") != "wpfhost" || fontsHostItem.GetAttribute("hostedType") != @"C:\CorelMate\CorelMate.UI.dll,CorelMate.UI.FontsDockerPanel")
	{
		throw new InvalidOperationException("WPF Docker hosted items were not configured properly.");
	}

	var trayHindiRef = wsXmlDoc.SelectSingleNode($"//viewHost[@guid='{CorelWorkspacePatcher.RightDockTrayGuid}']/dockerData[@guidRef='{CorelWorkspacePatcher.HindiDockerGuid}']");
	var trayIdCardRef = wsXmlDoc.SelectSingleNode($"//viewHost[@guid='{CorelWorkspacePatcher.RightDockTrayGuid}']/dockerData[@guidRef='{CorelWorkspacePatcher.IdCardDockerGuid}']");
	var trayFontsRef = wsXmlDoc.SelectSingleNode($"//viewHost[@guid='{CorelWorkspacePatcher.RightDockTrayGuid}']/dockerData[@guidRef='{CorelWorkspacePatcher.FontsDockerGuid}']");
	if (trayHindiRef == null || trayIdCardRef == null || trayFontsRef == null)
	{
		throw new InvalidOperationException("IDCard, Hindi, and Fonts Dockers must be pinned in RightDockTrayGuid.");
	}

	// Verify separator + IDCard + Hindi + Fonts were appended cleanly at the bottom of the right-tray '+' Dockers list (3eaa9bbe...)
	var dockersListMenu = wsXmlDoc.SelectSingleNode($"//commandBars/commandBarData[@guid='{CorelWorkspacePatcher.DockersListCommandBarGuid}']/menu");
	if (dockersListMenu == null || dockersListMenu.ChildNodes.Count != 5 ||
		(dockersListMenu.ChildNodes[1] as System.Xml.XmlElement)?.GetAttribute("guidRef") != CorelWorkspacePatcher.SeparatorItemGuid ||
		(dockersListMenu.ChildNodes[2] as System.Xml.XmlElement)?.GetAttribute("guidRef") != CorelWorkspacePatcher.CmdIdCardDockerGuid ||
		(dockersListMenu.ChildNodes[3] as System.Xml.XmlElement)?.GetAttribute("guidRef") != CorelWorkspacePatcher.CmdHindiConverterModalGuid ||
		(dockersListMenu.ChildNodes[4] as System.Xml.XmlElement)?.GetAttribute("guidRef") != CorelWorkspacePatcher.CmdFontsDockerGuid)
	{
		throw new InvalidOperationException("Right-tray '+' Dockers list must end with Separator + IDCard + Hindi + Fonts.");
	}

	var menubarMaster = wsXmlDoc.SelectSingleNode($"//commandBarData[@guid='{CorelWorkspacePatcher.MenuBarGuid}']/menubar/modeData[@guid='{CorelWorkspacePatcher.ModeDocOpenGuid}']/item[@guidRef='{CorelWorkspacePatcher.CorelMateMenuFlyoutGuid}']") as System.Xml.XmlElement;
	if (menubarMaster == null) throw new InvalidOperationException("Workspace menubar CorelMate master flyout item patch failed.");

	// Verify CorelMate is placed BEFORE Help
	var nextSibling = menubarMaster.NextSibling as System.Xml.XmlElement;
	if (nextSibling == null || nextSibling.GetAttribute("guidRef") != CorelWorkspacePatcher.HelpItemGuid)
	{
		throw new InvalidOperationException("CorelMate master menu item must be placed immediately before Help.");
	}

	// Verify master command bar contains the 6 single-word items (Curves, Export, Color, IDCard, Hindi, Fonts)
	var masterCb = wsXmlDoc.SelectSingleNode($"//commandBars/commandBarData[@guid='{CorelWorkspacePatcher.CorelMateCommandBarGuid}']/menu");
	if (masterCb == null || masterCb.ChildNodes.Count != 6)
	{
		throw new InvalidOperationException("Master CorelMate command bar must contain the 6 single-word items (Curves, Export, Color, IDCard, Hindi, Fonts).");
	}

	var firstChildRef = (masterCb.ChildNodes[0] as System.Xml.XmlElement)?.GetAttribute("guidRef");
	var secondChildRef = (masterCb.ChildNodes[1] as System.Xml.XmlElement)?.GetAttribute("guidRef");
	var thirdChildRef = (masterCb.ChildNodes[2] as System.Xml.XmlElement)?.GetAttribute("guidRef");
	var fourthChildRef = (masterCb.ChildNodes[3] as System.Xml.XmlElement)?.GetAttribute("guidRef");
	var fifthChildRef = (masterCb.ChildNodes[4] as System.Xml.XmlElement)?.GetAttribute("guidRef");
	var sixthChildRef = (masterCb.ChildNodes[5] as System.Xml.XmlElement)?.GetAttribute("guidRef");
	if (firstChildRef != CorelWorkspacePatcher.CmdCurvesModalGuid ||
		secondChildRef != CorelWorkspacePatcher.CmdExportModalGuid ||
		thirdChildRef != CorelWorkspacePatcher.CmdColorModalGuid ||
		fourthChildRef != CorelWorkspacePatcher.CmdIdCardDockerGuid ||
		fifthChildRef != CorelWorkspacePatcher.CmdHindiConverterModalGuid ||
		sixthChildRef != CorelWorkspacePatcher.CmdFontsDockerGuid)
	{
		throw new InvalidOperationException("Master CorelMate menu items do not match the 6 single-word commands/dockers.");
	}

	var hindiItem = wsXmlDoc.SelectSingleNode($"//items/itemData[@guid='{CorelWorkspacePatcher.CmdHindiConverterModalGuid}']") as System.Xml.XmlElement;
	if (hindiItem == null || hindiItem.GetAttribute("type") != "checkButton" || hindiItem.GetAttribute("check") != $"*Docker('{CorelWorkspacePatcher.HindiDockerGuid}')" || hindiItem.GetAttribute("userCaption") != "Hindi" || hindiItem.GetAttribute("noBmpOnMenu") != "true" || hindiItem.SelectSingleNode("userSmallBitmap") != null)
	{
		throw new InvalidOperationException("Hindi menu item must be single-word text-only checkButton bound to Hindi Docker.");
	}

	var idCardItem = wsXmlDoc.SelectSingleNode($"//items/itemData[@guid='{CorelWorkspacePatcher.CmdIdCardDockerGuid}']") as System.Xml.XmlElement;
	if (idCardItem == null || idCardItem.GetAttribute("type") != "checkButton" || idCardItem.GetAttribute("check") != $"*Docker('{CorelWorkspacePatcher.IdCardDockerGuid}')" || idCardItem.GetAttribute("userCaption") != "IDCard" || idCardItem.GetAttribute("noBmpOnMenu") != "true" || idCardItem.SelectSingleNode("userSmallBitmap") != null)
	{
		throw new InvalidOperationException("IDCard menu item must be single-word text-only checkButton bound to IDCard Docker.");
	}

	var fontsItem = wsXmlDoc.SelectSingleNode($"//items/itemData[@guid='{CorelWorkspacePatcher.CmdFontsDockerGuid}']") as System.Xml.XmlElement;
	if (fontsItem == null || fontsItem.GetAttribute("type") != "checkButton" || fontsItem.GetAttribute("check") != $"*Docker('{CorelWorkspacePatcher.FontsDockerGuid}')" || fontsItem.GetAttribute("userCaption") != "Fonts" || fontsItem.GetAttribute("noBmpOnMenu") != "true" || fontsItem.SelectSingleNode("userSmallBitmap") != null)
	{
		throw new InvalidOperationException("Fonts menu item must be single-word text-only checkButton bound to Fonts Docker.");
	}

	// Verify legacy nested flyouts and sub-command bars were removed
	if (wsXmlDoc.SelectSingleNode($"//commandBars/commandBarData[@guid='{CorelWorkspacePatcher.CBarCurvesGuid}']") != null)
	{
		throw new InvalidOperationException("Legacy nested Curves commandBar should be removed.");
	}

	var cmdItem = wsXmlDoc.SelectSingleNode($"//items/itemData[@guid='{CorelWorkspacePatcher.CmdCurvesModalGuid}']") as System.Xml.XmlElement;
	if (cmdItem == null || cmdItem.GetAttribute("dynamicCommand") != "CorelMate.Workflows.OpenCurvesModal" || cmdItem.GetAttribute("userCaption") != "Curves")
	{
		throw new InvalidOperationException("Workspace Curves single-word dynamic macro command item patch failed.");
	}

	if (!string.IsNullOrEmpty(cmdItem.GetAttribute("type")))
	{
		throw new InvalidOperationException("Workspace dynamic macro command item must not have a 'type' attribute.");
	}

	// Verify text-only menu: noBmpOnMenu="true" and no userSmallBitmap element
	if (cmdItem.GetAttribute("noBmpOnMenu") != "true")
	{
		throw new InvalidOperationException("Text-only CorelMate menu item must set noBmpOnMenu='true'.");
	}
	if (cmdItem.SelectSingleNode("userSmallBitmap") != null)
	{
		throw new InvalidOperationException("Text-only CorelMate menu item must not attach userSmallBitmap.");
	}

	var masterItemData = wsXmlDoc.SelectSingleNode($"//items/itemData[@guid='{CorelWorkspacePatcher.CorelMateMenuFlyoutGuid}']") as System.Xml.XmlElement;
	if (masterItemData == null || masterItemData.GetAttribute("noBmpOnMenu") != "true" || masterItemData.SelectSingleNode("userSmallBitmap") != null)
	{
		throw new InvalidOperationException("Master CorelMate flyout item must be text-only with noBmpOnMenu='true'.");
	}

	// 11. Modal Dialog Protocol Serialization & Parsing Tests
	var reqRaw = "mode=result\r\nstatus=success\r\ntitle=Export Complete\r\nsubtitle=CorelMate Export\r\nmessage=Line1\\nLine2\r\ndetail1=PDF File|Card_Print.pdf\r\ndetail2=Saved In|E:\\डिज़ाइन\\Cards\\\r\nopenFolder=E:\\डिज़ाइन\\Cards\\\r\nownerHwnd=123456\r\n";
	var parsedReq = ModalDialogProtocol.ParseRequest(reqRaw);
	if (parsedReq.Mode != "result" || parsedReq.Status != "success" || parsedReq.Title != "Export Complete" ||
		parsedReq.OwnerHwnd != 123456 || parsedReq.Details.Count != 2 ||
		parsedReq.Details[0].Label != "PDF File" || parsedReq.Details[0].Value != "Card_Print.pdf" ||
		parsedReq.OpenFolderPath != @"E:\डिज़ाइन\Cards\")
	{
		throw new InvalidOperationException("ModalDialogProtocol request parsing failed.");
	}

	var formattedRes = ModalDialogProtocol.FormatResponse(new ModalResponse
	{
		Confirmed = true,
		Action = "export_print",
		Scope = "page",
		OutputDirectory = @"E:\डिज़ाइन\Cards"
	});
	var parsedRes = ModalDialogProtocol.ParseResponse(formattedRes);
	if (!parsedRes.Confirmed || parsedRes.Action != "export_print" || parsedRes.Scope != "page" || parsedRes.OutputDirectory != @"E:\डिज़ाइन\Cards")
	{
		throw new InvalidOperationException("ModalDialogProtocol response round-trip failed.");
	}

	// 10. Workspace Archive .cdws In-Place Patch Test
	var syntheticCdws = Path.Combine(tempRoot, "test_ws.cdws");
	using (var arch = ZipFile.Open(syntheticCdws, ZipArchiveMode.Create))
	{
		AddEntry(arch, "mimetype", "application/vnd.corel.draw.workspace");
		AddEntry(arch, "content/workspace.xml", rawWsXml);
	}
	if (!CorelWorkspacePatcher.PatchWorkspaceArchive(syntheticCdws, @"C:\CorelMate\CorelMate.UI.dll", out var patchMsg))
	{
		throw new InvalidOperationException("Workspace archive patch returned false: " + patchMsg);
	}

	using (var readArch = ZipFile.OpenRead(syntheticCdws))
	{
		var entry = readArch.GetEntry("content/workspace.xml");
		if (entry == null) throw new InvalidOperationException("Patched archive missing content/workspace.xml");
		using var reader = new StreamReader(entry.Open(), Encoding.UTF8);
		var patchedContent = reader.ReadToEnd();
		if (!patchedContent.Contains(CorelWorkspacePatcher.CorelMateMenuFlyoutGuid))
		{
			throw new InvalidOperationException("Patched archive content verification failed.");
		}
	}

	// 12. CdrFontInspector & GoogleFontsCatalogParser Tests
	var syntheticCdr = Path.Combine(tempRoot, "sample_design.cdr");
	using (var arch = ZipFile.Open(syntheticCdr, ZipArchiveMode.Create))
	{
		AddEntry(arch, "META-INF/metadata.xml", "<?xml version=\"1.0\" encoding=\"UTF-8\"?><rdf:RDF xmlns:rdf=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#\" xmlns:cdrinfo=\"http://www.corel.com/cdrinfo/\"><rdf:Description><cdrinfo:FontsUsed><rdf:Bag><rdf:li>Poppins SemiBold</rdf:li><rdf:li>Roboto</rdf:li></rdf:Bag></cdrinfo:FontsUsed></rdf:Description></rdf:RDF>");
		AddEntry(arch, "styles/document.cdss", "{\"styles\":[{\"font\":\"Poppins SemiBold\"},{\"font\":\"Noto Sans Devanagari\"}]}");
	}
	var cdrInspect = CdrFontInspector.InspectCdrFile(syntheticCdr);
	if (!cdrInspect.FileExists || !cdrInspect.IsZipContainer || cdrInspect.FontsUsed.Count != 3 ||
		cdrInspect.FontsUsed[0] != "Poppins SemiBold" || cdrInspect.FontsUsed[1] != "Roboto" || cdrInspect.FontsUsed[2] != "Noto Sans Devanagari")
	{
		throw new InvalidOperationException("CdrFontInspector failed to extract distinct fonts from .cdr archive.");
	}

	var binaryCdr = Path.Combine(tempRoot, "legacy_binary.cdr");
	File.WriteAllBytes(binaryCdr, Encoding.ASCII.GetBytes("RIFF0000CDRCvrsn"));
	var binaryInspect = CdrFontInspector.InspectCdrFile(binaryCdr);
	if (binaryInspect.IsZipContainer || binaryInspect.FontsUsed.Count != 0)
	{
		throw new InvalidOperationException("Legacy non-ZIP .cdr should fail gracefully with IsZipContainer = false.");
	}

	var candidates = CdrFontInspector.BuildGoogleFontQueryCandidates("Poppins-SemiBoldItalic");
	if (!candidates.Contains("Poppins"))
	{
		throw new InvalidOperationException("Google font candidate normalization failed to extract base family 'Poppins'.");
	}

	var rawDownloadList = ")]}'\n{\"manifest\":{\"fileRefs\":[{\"filename\":\"Poppins-Regular.ttf\",\"url\":\"https://fonts.gstatic.com/s/poppins/v24/pxiEyp8kv8JHgFVrFJA.ttf\",\"date\":{\"seconds\":1758066371,\"nanos\":998000000}},{\"filename\":\"OFL.txt\",\"url\":\"https://fonts.gstatic.com/s/poppins/OFL.txt\"}]}}";
	var parsedRefs = GoogleFontsCatalogParser.ParseDownloadListJson(rawDownloadList);
	if (parsedRefs.Count != 1 || parsedRefs[0].FileName != "Poppins-Regular.ttf")
	{
		throw new InvalidOperationException("GoogleFontsCatalogParser download/list parsing failed.");
	}

	var css2Sample = "@font-face { font-family: 'Roboto'; src: url(https://fonts.gstatic.com/s/roboto/v32/KFOmCnqEu92Fr1Me5Q.ttf) format('truetype'); }";
	var cssRefs = GoogleFontsCatalogParser.ParseCss2FontFaceUrls(css2Sample, "Roboto");
	if (cssRefs.Count != 1 || !cssRefs[0].Url.Contains("KFOmCnqEu92Fr1Me5Q.ttf"))
	{
		throw new InvalidOperationException("GoogleFontsCatalogParser CSS2 fallback parsing failed.");
	}

	var metaSample = ")]}'\n{\"familyMetadataList\":[{\"family\":\"Poppins\"},{\"family\":\"Noto Sans Devanagari\"}]}";
	var metaFamilies = GoogleFontsCatalogParser.ParseMetadataCatalogFamilies(metaSample);
	if (!metaFamilies.Contains("Poppins") || !metaFamilies.Contains("Noto Sans Devanagari"))
	{
		throw new InvalidOperationException("GoogleFontsCatalogParser metadata family extraction failed.");
	}

	// 13. IdCardTemplateAnalyzer Tests (Horizontal Key-Value + Stacked Key-Over-Value + Photo Shapes + Static Protection)
	// Case A: Jainam Play School style (horizontal KEY : VALUE + unkeyed Name below photo + DESIGNATION + static address footer)
	var jainamInput = new IdCardPageAnalysisInput
	{
		DocumentName = "Jainam_Staff_Card",
		PageIndex = 1,
		PageWidthMm = 54.0,
		PageHeightMm = 86.0
	};
	jainamInput.GraphicShapes.Add(new IdCardGraphicShapeInput { StaticId = 1, ShapeType = "rectangle", XMm = 0, YMm = 0, WidthMm = 54.0, HeightMm = 86.0, HasFill = true }); // background
	jainamInput.GraphicShapes.Add(new IdCardGraphicShapeInput { StaticId = 2, ShapeType = "rectangle", XMm = 17.0, YMm = 23.0, WidthMm = 20.0, HeightMm = 24.0, HasOutline = true, BorderWidthMm = 0.35 }); // photo box
	jainamInput.GraphicShapes.Add(new IdCardGraphicShapeInput { StaticId = 3, ShapeType = "group", XMm = 18.0, YMm = 24.0, WidthMm = 18.0, HeightMm = 22.0 }); // cartoon portrait inside photo box
	jainamInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 10, Text = "Jainam PLAY SCHOOL", Font = "Bauhaus 93", SizePt = 16, XMm = 10, YMm = 8, WidthMm = 34, HeightMm = 12 });
	jainamInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 11, Text = "STAFF", Font = "Arial", SizePt = 9, XMm = 5, YMm = 29, WidthMm = 10, HeightMm = 3.5 });
	jainamInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 12, Text = "ID CARD", Font = "Arial", SizePt = 9, XMm = 39, YMm = 29, WidthMm = 11, HeightMm = 3.5 });
	jainamInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 13, Text = "XXXXXXXXXXXXXXXXX", Font = "Arial", SizePt = 11, Bold = true, Alignment = "center", ColorHex = "#CC0000", XMm = 6, YMm = 49, WidthMm = 42, HeightMm = 4.0 });
	jainamInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 14, Text = "DESIGNATION", Font = "Arial", SizePt = 9.5, Alignment = "center", XMm = 12, YMm = 54, WidthMm = 30, HeightMm = 3.5 });
	jainamInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 15, Text = "DATE OF BITH", Font = "Arial", SizePt = 7.5, XMm = 5, YMm = 60, WidthMm = 16, HeightMm = 3.0 });
	jainamInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 16, Text = "XXXXXXXXXXXXXXXXXXXXX", Font = "Arial", SizePt = 7.5, XMm = 23, YMm = 60, WidthMm = 26, HeightMm = 3.0 });
	jainamInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 17, Text = "FATHER/HUS.", Font = "Arial", SizePt = 7.5, XMm = 5, YMm = 64, WidthMm = 16, HeightMm = 3.0 });
	jainamInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 18, Text = "XXXXXXXXXXXXXXXXXXXXX", Font = "Arial", SizePt = 7.5, XMm = 23, YMm = 64, WidthMm = 26, HeightMm = 3.0 });
	jainamInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 19, Text = "BLOOD GR.", Font = "Arial", SizePt = 7.5, XMm = 5, YMm = 68, WidthMm = 16, HeightMm = 3.0 });
	jainamInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 20, Text = "XXXXXXXXXXXXXXXXXXXXX", Font = "Arial", SizePt = 7.5, XMm = 23, YMm = 68, WidthMm = 26, HeightMm = 3.0 });
	jainamInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 21, Text = "ADDRESS", Font = "Arial", SizePt = 7.5, XMm = 5, YMm = 72, WidthMm = 16, HeightMm = 3.0 });
	jainamInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 22, Text = "XXXXXXXXXXXXXXXXXXXXX\rXXXXXXXXXXXXXXXXXXXXX", Font = "Arial", SizePt = 7.5, XMm = 23, YMm = 72, WidthMm = 26, HeightMm = 7.5 });
	jainamInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 23, Text = "Address : Dm-33/101 IBD Hallmark Citi, Kolar Road, Bhopal | +91 9713265491", Font = "Arial", SizePt = 6.5, XMm = 4, YMm = 80, WidthMm = 46, HeightMm = 5.0 });

	var jainamPlan = IdCardTemplateAnalyzer.AnalyzePage(jainamInput);
	if (!jainamPlan.IsIdCardDetected || !jainamPlan.PhotoSlot.Found || jainamPlan.PhotoSlot.ShapeStaticId != 2 ||
		!jainamPlan.PhotoSlot.SampleContentShapeIds.Contains(3) ||
		jainamPlan.DynamicFields.Count != 6 ||
		jainamPlan.DynamicFields[0].Placeholder != "@Name" ||
		jainamPlan.DynamicFields[1].Placeholder != "@Designation" ||
		jainamPlan.DynamicFields[2].Placeholder != "@DOB" ||
		jainamPlan.DynamicFields[3].Placeholder != "@FatherHusbandName" ||
		jainamPlan.DynamicFields[4].Placeholder != "@BloodGroup" ||
		jainamPlan.DynamicFields[5].Placeholder != "@Address" ||
		!jainamPlan.DynamicFields[5].MultiLine ||
		!jainamPlan.StaticElements.Exists(s => s.ShapeStaticId == 23))
	{
		throw new InvalidOperationException("IdCardTemplateAnalyzer failed on horizontal Jainam-style ID Card template.");
	}

	// Case B: Manan Child Care style (stacked Key-above-Value, 2-column DOB + DOJ, multi-line Mobile + static footer & signature)
	var mananInput = new IdCardPageAnalysisInput
	{
		DocumentName = "Manan_Hospital_Card",
		PageIndex = 1,
		PageWidthMm = 54.0,
		PageHeightMm = 86.0
	};
	mananInput.GraphicShapes.Add(new IdCardGraphicShapeInput { StaticId = 1, ShapeType = "ellipse", XMm = 4, YMm = 4, WidthMm = 12, HeightMm = 12, HasOutline = true }); // top-left circular hospital logo (must NOT win over photo frame!)
	mananInput.GraphicShapes.Add(new IdCardGraphicShapeInput { StaticId = 2, ShapeType = "ellipse", XMm = 16.5, YMm = 21.0, WidthMm = 21.0, HeightMm = 24.0, HasOutline = true }); // oval photo frame!
	mananInput.GraphicShapes.Add(new IdCardGraphicShapeInput { StaticId = 3, ShapeType = "bitmap", XMm = 32, YMm = 74, WidthMm = 14, HeightMm = 6 }); // signature stamp bottom-right (must NOT hijack photo!)
	mananInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 10, Text = "MANAN CHILD CARE & MULTI SPECIALITY HOSPITAL", Font = "Impact", SizePt = 11, XMm = 18, YMm = 5, WidthMm = 32, HeightMm = 10 });
	mananInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 11, Text = "Plot No. 2, Aditya Avenue, Bhopal - 462030", Font = "Arial", SizePt = 6.5, XMm = 5, YMm = 15, WidthMm = 44, HeightMm = 4 });
	mananInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 12, Text = "XXXXXXXXXXXXXXXXXX", Font = "Arial", SizePt = 10.5, Bold = true, ColorHex = "#CC0000", Alignment = "center", XMm = 6, YMm = 47, WidthMm = 42, HeightMm = 3.8 });
	mananInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 13, Text = "DESIGNATION", Font = "Arial", SizePt = 9, Alignment = "center", XMm = 12, YMm = 51.5, WidthMm = 30, HeightMm = 3.2 });
	mananInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 14, Text = "DATE OF BIRTH", Font = "Arial", SizePt = 7, XMm = 5, YMm = 56, WidthMm = 19, HeightMm = 2.5 });
	mananInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 15, Text = "XX-XX-XXXX", Font = "Arial", SizePt = 7.5, XMm = 5, YMm = 58.8, WidthMm = 17, HeightMm = 2.8 });
	mananInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 16, Text = "DATE OF JOINING", Font = "Arial", SizePt = 7, XMm = 28, YMm = 56, WidthMm = 21, HeightMm = 2.5 });
	mananInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 17, Text = "XX-XX-XXXX", Font = "Arial", SizePt = 7.5, XMm = 28, YMm = 58.8, WidthMm = 17, HeightMm = 2.8 });
	mananInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 18, Text = "FATHER HUSB NAME", Font = "Arial", SizePt = 7, XMm = 5, YMm = 63, WidthMm = 25, HeightMm = 2.5 });
	mananInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 19, Text = "XXXXXXXXXX XXXXXXXXXXXXX", Font = "Arial", SizePt = 7.5, XMm = 5, YMm = 65.8, WidthMm = 38, HeightMm = 2.8 });
	mananInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 20, Text = "MOBILE NO", Font = "Arial", SizePt = 7, XMm = 5, YMm = 74, WidthMm = 16, HeightMm = 2.5 });
	mananInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 21, Text = "XXXXXXXXXXXX\rXXXXXXXXXXXX", Font = "Arial", SizePt = 7.5, XMm = 5, YMm = 76.8, WidthMm = 20, HeightMm = 5.2 });
	mananInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 22, Text = "AUTHORIZED SIGNATORY", Font = "Arial", SizePt = 6.5, XMm = 29, YMm = 80, WidthMm = 21, HeightMm = 2.5 });

	var mananPlan = IdCardTemplateAnalyzer.AnalyzePage(mananInput);
	if (!mananPlan.IsIdCardDetected || !mananPlan.PhotoSlot.Found || mananPlan.PhotoSlot.ShapeStaticId != 2 || mananPlan.PhotoSlot.ShapeType != "ellipse" ||
		mananPlan.DynamicFields.Count != 6 ||
		mananPlan.DynamicFields[0].Placeholder != "@Name" ||
		mananPlan.DynamicFields[1].Placeholder != "@Designation" ||
		mananPlan.DynamicFields[2].Placeholder != "@DOB" ||
		mananPlan.DynamicFields[3].Placeholder != "@DOJ" ||
		mananPlan.DynamicFields[4].Placeholder != "@FatherHusbandName" ||
		mananPlan.DynamicFields[5].Placeholder != "@Mobile" ||
		!mananPlan.DynamicFields[5].MultiLine)
	{
		throw new InvalidOperationException("IdCardTemplateAnalyzer failed on stacked Key-over-Value Manan-style ID Card template.");
	}

	// Case C: Single composite text shape ("DOB : XXXX\rBLOOD GR. : XXXX") + PrintFlow v2 JSON serialization
	var compositeInput = new IdCardPageAnalysisInput { DocumentName = "InlineCompositeCard", PageIndex = 1, PageWidthMm = 86.0, PageHeightMm = 54.0 };
	compositeInput.GraphicShapes.Add(new IdCardGraphicShapeInput { StaticId = 1, ShapeType = "roundedRectangle", CornerRadiusMm = 2.5, XMm = 6, YMm = 14, WidthMm = 20, HeightMm = 25, HasPowerClip = true, HasOutline = true });
	compositeInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 2, Text = "DOB : XX-XX-XXXX\rBLOOD GR. : XXXXX", Font = "Calibri", SizePt = 8.5, XMm = 30, YMm = 22, WidthMm = 48, HeightMm = 12 });
	var compPlan = IdCardTemplateAnalyzer.AnalyzePage(compositeInput);
	if (!compPlan.IsIdCardDetected || compPlan.PhotoSlot.ShapeType != "roundedRectangle" || compPlan.PhotoSlot.CornerRadiusMm != 2.5 ||
		compPlan.DynamicFields.Count != 2 || !compPlan.DynamicFields[0].IsInlineKeyValuePart || compPlan.DynamicFields[0].Placeholder != "@DOB" || compPlan.DynamicFields[1].Placeholder != "@BloodGroup")
	{
		throw new InvalidOperationException("IdCardTemplateAnalyzer failed on inline composite key:value lines or roundedRectangle PowerClip.");
	}

	var printFlowJson = IdCardTemplateAnalyzer.BuildPrintFlowTemplateJson(compPlan);
	if (!printFlowJson.Contains("\"schemaVersion\": \"2.0\"") || !printFlowJson.Contains("\"shapeType\": \"roundedRectangle\"") || !printFlowJson.Contains("\"placeholder\": \"@DOB\""))
	{
		throw new InvalidOperationException("PrintFlow v2.0 JSON output validation failed.");
	}

	// 14. PrintFlow API Payload & URL Validation Tests
	if (!PrintFlowEndpointHelper.TryValidateEndpointUrl("http://localhost:5000/api/printflow/templates/import", out var pfUri, out _) || pfUri == null)
	{
		throw new InvalidOperationException("Valid PrintFlow endpoint URL was rejected.");
	}
	if (PrintFlowEndpointHelper.TryValidateEndpointUrl("ftp://invalid-scheme/upload", out _, out _))
	{
		throw new InvalidOperationException("Non-HTTP scheme should be rejected for PrintFlow API endpoint.");
	}

	var apiEnvelope = PrintFlowEndpointHelper.BuildApiEnvelopeJson(new PrintFlowUploadRequest
	{
		DocumentName = "InlineCompositeCard",
		AutoStartPrint = true,
		TemplateJsonContent = printFlowJson
	}, compPlan);
	if (!apiEnvelope.Contains("\"autoStartPrint\": true") || !apiEnvelope.Contains("\"template\": {"))
	{
		throw new InvalidOperationException("PrintFlow API envelope JSON construction failed.");
	}

	// 15. Regression Tests: Photo Frame inside Group (Ancestor Exclusion) + STAFF Banner Protection
	var groupedPhotoInput = new IdCardPageAnalysisInput { DocumentName = "GroupedPhotoTest", PageIndex = 1, PageWidthMm = 54.0, PageHeightMm = 86.0 };
	groupedPhotoInput.GraphicShapes.Add(new IdCardGraphicShapeInput { StaticId = 100, ParentGroupStaticId = 0, ShapeType = "group", XMm = 17, YMm = 23, WidthMm = 20, HeightMm = 24 });
	groupedPhotoInput.GraphicShapes.Add(new IdCardGraphicShapeInput { StaticId = 101, ParentGroupStaticId = 100, ShapeType = "rectangle", XMm = 17, YMm = 23, WidthMm = 20, HeightMm = 24, HasOutline = true });
	groupedPhotoInput.GraphicShapes.Add(new IdCardGraphicShapeInput { StaticId = 102, ParentGroupStaticId = 100, ShapeType = "group", XMm = 18, YMm = 24, WidthMm = 18, HeightMm = 22 });
	groupedPhotoInput.GraphicShapes.Add(new IdCardGraphicShapeInput { StaticId = 103, ParentGroupStaticId = 102, ShapeType = "curve", XMm = 19, YMm = 25, WidthMm = 16, HeightMm = 20 });
	groupedPhotoInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 201, Text = "STAFF", XMm = 5, YMm = 30, WidthMm = 10, HeightMm = 3.5 });
	groupedPhotoInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 202, Text = "XXXXXXXXXXXXXXXXX", XMm = 6, YMm = 49, WidthMm = 42, HeightMm = 4.0 });
	var groupedPlan = IdCardTemplateAnalyzer.AnalyzePage(groupedPhotoInput);
	if (!groupedPlan.PhotoSlot.Found || groupedPlan.PhotoSlot.ShapeStaticId != 101 ||
		groupedPlan.PhotoSlot.SampleContentShapeIds.Contains(100) ||
		!groupedPlan.PhotoSlot.SampleContentShapeIds.Contains(102) ||
		groupedPlan.DynamicFields.Count != 1 || groupedPlan.DynamicFields[0].Placeholder != "@Name")
	{
		throw new InvalidOperationException("Grouped photo ancestor exclusion or STAFF banner guard failed.");
	}

	// 16. SystemOne (/v1/systemone) Decision Model Request Builder & Response Refinement Tests
	var realTextCardInput = new IdCardPageAnalysisInput
	{
		DocumentName = "RealSampleCard",
		PageIndex = 1,
		PageWidthMm = 54.0,
		PageHeightMm = 86.0
	};
	realTextCardInput.GraphicShapes.Add(new IdCardGraphicShapeInput { StaticId = 301, ShapeType = "rectangle", XMm = 17, YMm = 23, WidthMm = 20, HeightMm = 24, HasOutline = true });
	realTextCardInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 310, Text = "Sunrise Public School", XMm = 6, YMm = 8, WidthMm = 42, HeightMm = 8, SizePt = 14 });
	realTextCardInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 311, Text = "Rohan Verma", XMm = 8, YMm = 49, WidthMm = 38, HeightMm = 4, SizePt = 11 });
	realTextCardInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 312, Text = "Senior Teacher", XMm = 10, YMm = 54, WidthMm = 34, HeightMm = 3.5, SizePt = 9 });
	realTextCardInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 313, Text = "Red House", XMm = 12, YMm = 61, WidthMm = 30, HeightMm = 3.5, SizePt = 9 });

	var initialRealPlan = IdCardTemplateAnalyzer.AnalyzePage(realTextCardInput);
	var sysOneReqJson = SystemOneSchema.BuildRequestJson(realTextCardInput, initialRealPlan, "kev-0.8b");
	if (!sysOneReqJson.Contains("\"model\": \"kev-0.8b\"") || !sysOneReqJson.Contains("\"role_311\"") || !sysOneReqJson.Contains("\"tag_313\"") ||
		!sysOneReqJson.Contains("\"guardian_name\"") || !sysOneReqJson.Contains("\"parents_name\""))
	{
		throw new InvalidOperationException("SystemOne request JSON construction failed.");
	}

	var mockSysOneResponse = @"{
		""model"": ""kev-latest"",
		""answers"": {
			""is_id_card"": { ""type"": ""noul"", ""noul"": 0.96 },
			""photo_frame_id"": { ""type"": ""choice"", ""choice"": ""id_301"", ""confidence"": 0.91, ""probabilities"": { ""id_301"": 0.94, ""none"": 0.06 } },
			""role_310"": { ""type"": ""choice"", ""choice"": ""static_header_or_footer"", ""confidence"": 0.97, ""probabilities"": { ""static_header_or_footer"": 0.98 } },
			""role_311"": { ""type"": ""choice"", ""choice"": ""dynamic_value"", ""confidence"": 0.90, ""probabilities"": { ""dynamic_value"": 0.93 } },
			""tag_311"": { ""type"": ""choice"", ""choice"": ""name"", ""confidence"": 0.35, ""probabilities"": { ""name"": 0.42 } },
			""role_312"": { ""type"": ""choice"", ""choice"": ""dynamic_value"", ""confidence"": 0.85, ""probabilities"": { ""dynamic_value"": 0.89 } },
			""tag_312"": { ""type"": ""choice"", ""choice"": ""designation"", ""confidence"": 0.84, ""probabilities"": { ""designation"": 0.88 } },
			""role_313"": { ""type"": ""choice"", ""choice"": ""dynamic_value"", ""confidence"": 0.86, ""probabilities"": { ""dynamic_value"": 0.90 } },
			""tag_313"": { ""type"": ""choice"", ""choice"": ""department"", ""confidence"": 0.85, ""probabilities"": { ""department"": 0.88 } }
		}
	}";
	var parsedDecisions = SystemOneSchema.ParseResponseDecisions(mockSysOneResponse);
	var aiUpdated = SystemOneSchema.ApplyDecisionsToPlan(realTextCardInput, initialRealPlan, parsedDecisions);
	if (aiUpdated < 1 || initialRealPlan.DynamicFields.Count != 3 ||
		!initialRealPlan.DynamicFields.Exists(f => f.Placeholder == "@Name" && f.ShapeStaticId == 311) ||
		!initialRealPlan.DynamicFields.Exists(f => f.Placeholder == "@Designation" && f.ShapeStaticId == 312) ||
		!initialRealPlan.DynamicFields.Exists(f => f.Placeholder == "@Department" && f.ShapeStaticId == 313))
	{
		throw new InvalidOperationException("SystemOne decision application failed to promote real sample text fields.");
	}

	// 17. Paired Real-Sample Values + Strict Key-Never-Value & One-Field-Once Rules
	var sampleCardInput = new IdCardPageAnalysisInput
	{
		DocumentName = "RealSampleValuesCard",
		PageIndex = 1,
		PageWidthMm = 54.0,
		PageHeightMm = 86.0
	};
	sampleCardInput.GraphicShapes.Add(new IdCardGraphicShapeInput { StaticId = 401, ShapeType = "rectangle", XMm = 17, YMm = 21, WidthMm = 20, HeightMm = 24, HasOutline = true });
	sampleCardInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 410, Text = "NAME :", XMm = 5, YMm = 48, WidthMm = 14, HeightMm = 3.0 }); // trailing colon key with empty beside it -> NEVER becomes dynamic!
	sampleCardInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 411, Text = "Rohan Verma", XMm = 21, YMm = 48, WidthMm = 28, HeightMm = 3.2 });
	sampleCardInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 412, Text = "DESIGNATION", XMm = 5, YMm = 53, WidthMm = 20, HeightMm = 3.0 });
	sampleCardInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 413, Text = "Senior Teacher", XMm = 5, YMm = 56.5, WidthMm = 25, HeightMm = 3.0 });
	sampleCardInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 414, Text = "DATE OF BIRTH", XMm = 5, YMm = 61, WidthMm = 18, HeightMm = 3.0 });
	sampleCardInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 415, Text = "15-08-1998", XMm = 25, YMm = 61, WidthMm = 20, HeightMm = 3.0 });
	sampleCardInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 416, Text = "BLOOD GR.", XMm = 5, YMm = 65, WidthMm = 16, HeightMm = 3.0 });
	sampleCardInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 417, Text = "O+", XMm = 25, YMm = 65, WidthMm = 10, HeightMm = 3.0 });
	sampleCardInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 418, Text = "MOBILE NO", XMm = 5, YMm = 69, WidthMm = 16, HeightMm = 3.0 });
	sampleCardInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 419, Text = "9876543210", XMm = 25, YMm = 69, WidthMm = 20, HeightMm = 3.0 });

	var samplePlan = IdCardTemplateAnalyzer.AnalyzePage(sampleCardInput);
	if (samplePlan.DynamicFields.Count != 5 ||
		samplePlan.DynamicFields.Exists(f => f.ShapeStaticId == 410 || f.ShapeStaticId == 412 || f.ShapeStaticId == 414 || f.ShapeStaticId == 416 || f.ShapeStaticId == 418) ||
		!samplePlan.DynamicFields.Exists(f => f.ShapeStaticId == 411 && f.Placeholder == "@Name") ||
		!samplePlan.DynamicFields.Exists(f => f.ShapeStaticId == 413 && f.Placeholder == "@Designation") ||
		!samplePlan.DynamicFields.Exists(f => f.ShapeStaticId == 415 && f.Placeholder == "@DOB") ||
		!samplePlan.DynamicFields.Exists(f => f.ShapeStaticId == 417 && f.Placeholder == "@BloodGroup") ||
		!samplePlan.DynamicFields.Exists(f => f.ShapeStaticId == 419 && f.Placeholder == "@Mobile"))
	{
		throw new InvalidOperationException("Real-sample field promotion or Key-never-Value protection failed.");
	}

	// Verify low-confidence AI predictions do not overturn high-confidence deterministic rule or tag matches
	var lowConfidenceNoise = @"{
		""answers"": {
			""is_id_card"": { ""type"": ""noul"", ""noul"": 0.30 },
			""role_415"": { ""type"": ""choice"", ""choice"": ""static_label"", ""probabilities"": { ""static_label"": 0.63 } },
			""role_417"": { ""type"": ""choice"", ""choice"": ""dynamic_value"", ""probabilities"": { ""dynamic_value"": 0.80 } },
			""tag_417"": { ""type"": ""choice"", ""choice"": ""name"", ""probabilities"": { ""name"": 0.42 } }
		}
	}";
	SystemOneSchema.ApplyDecisionsToPlan(sampleCardInput, samplePlan, SystemOneSchema.ParseResponseDecisions(lowConfidenceNoise));
	if (!samplePlan.IsIdCardDetected ||
		!samplePlan.DynamicFields.Exists(f => f.ShapeStaticId == 415 && f.Placeholder == "@DOB") ||
		!samplePlan.DynamicFields.Exists(f => f.ShapeStaticId == 417 && f.Placeholder == "@BloodGroup"))
	{
		throw new InvalidOperationException("Low-confidence AI response should not overturn deterministic ID card, DOB, or BloodGroup tag match.");
	}

	// 18. Explicit @Tag / #Tag syntax & manual selection inference tests
	var prefixTagInput = new IdCardPageAnalysisInput
	{
		DocumentName = "ExplicitPrefixCard",
		PageIndex = 1,
		PageWidthMm = 54.0,
		PageHeightMm = 86.0
	};
	prefixTagInput.GraphicShapes.Add(new IdCardGraphicShapeInput { StaticId = 501, ShapeType = "rectangle", XMm = 17, YMm = 20, WidthMm = 20, HeightMm = 24, HasOutline = true });
	prefixTagInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 510, Text = "@Name", XMm = 6, YMm = 47, WidthMm = 40, HeightMm = 4 });
	prefixTagInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 511, Text = "#FatherName", XMm = 6, YMm = 54, WidthMm = 40, HeightMm = 3.5 });
	prefixTagInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 512, Text = "ROLL NO : @RollNo", XMm = 6, YMm = 60, WidthMm = 40, HeightMm = 3.5 });
	prefixTagInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 513, Text = "EMAIL : info@school.com", XMm = 6, YMm = 78, WidthMm = 40, HeightMm = 3.5 });

	var prefixPlan = IdCardTemplateAnalyzer.AnalyzePage(prefixTagInput);
	var manualRollTag = IdCardTemplateAnalyzer.InferTagForManualSelection(string.Empty, "#RollNo", out var manualRollKey, out _);
	var manualCustomTag = IdCardTemplateAnalyzer.InferTagForManualSelection(string.Empty, "Rohan Verma", out var manualCustomKey, out _);
	if (prefixPlan.DynamicFields.Count != 3 ||
		!prefixPlan.DynamicFields.Exists(f => f.ShapeStaticId == 510 && f.Placeholder == "@Name") ||
		!prefixPlan.DynamicFields.Exists(f => f.ShapeStaticId == 511 && f.Placeholder == "@FatherName" && f.Key == "father_name") ||
		!prefixPlan.DynamicFields.Exists(f => f.ShapeStaticId == 512 && f.Placeholder == "@RollNo") ||
		prefixPlan.DynamicFields.Exists(f => f.ShapeStaticId == 513) ||
		IdCardTemplateAnalyzer.FormatTagToken("Name") != "@Name" ||
		IdCardTemplateAnalyzer.FormatTagToken("#dob") != "@Dob" ||
		manualRollTag != "@RollNo" || manualRollKey != "roll_no" ||
		manualCustomTag != "@CustomField" || manualCustomKey != "custom_field")
	{
		throw new InvalidOperationException("Explicit @Tag / #Tag recognition or manual selection tag inference failed.");
	}

	// 19. Unkeyed Name / Designation / Class-Section (XII - "A", X, 10th) + Ft's/Guardian/Parents/Mother + Inline Real Values
	var schoolRealCard = new IdCardPageAnalysisInput
	{
		DocumentName = "IndianSchoolUnkeyedAndKeysCard",
		PageIndex = 1,
		PageWidthMm = 54.0,
		PageHeightMm = 86.0
	};
	schoolRealCard.GraphicShapes.Add(new IdCardGraphicShapeInput { StaticId = 601, ShapeType = "rectangle", XMm = 17, YMm = 18, WidthMm = 20, HeightMm = 23, HasOutline = true });
	schoolRealCard.TextShapes.Add(new IdCardTextShapeInput { StaticId = 610, Text = "Aarav Patel", XMm = 6, YMm = 43, WidthMm = 42, HeightMm = 4, SizePt = 11 }); // unkeyed real Name below photo
	schoolRealCard.TextShapes.Add(new IdCardTextShapeInput { StaticId = 611, Text = "Student", XMm = 12, YMm = 47.5, WidthMm = 30, HeightMm = 3.2, SizePt = 8.5 }); // unkeyed Designation below Name
	schoolRealCard.TextShapes.Add(new IdCardTextShapeInput { StaticId = 612, Text = "XII - \"A\"", XMm = 14, YMm = 51.5, WidthMm = 26, HeightMm = 3.2, SizePt = 8.5 }); // unkeyed Class - "Section"
	schoolRealCard.TextShapes.Add(new IdCardTextShapeInput { StaticId = 613, Text = "FT'S NAME", XMm = 5, YMm = 56, WidthMm = 18, HeightMm = 2.6, SizePt = 7 }); // stacked key
	schoolRealCard.TextShapes.Add(new IdCardTextShapeInput { StaticId = 614, Text = "Mahesh Patel", XMm = 5, YMm = 59, WidthMm = 36, HeightMm = 3, SizePt = 8 }); // stacked real value
	schoolRealCard.TextShapes.Add(new IdCardTextShapeInput { StaticId = 615, Text = "GUARDIAN NAME :", XMm = 5, YMm = 63.5, WidthMm = 20, HeightMm = 2.6, SizePt = 7 }); // side-by-side key
	schoolRealCard.TextShapes.Add(new IdCardTextShapeInput { StaticId = 616, Text = "Suresh Gupta", XMm = 26, YMm = 63.5, WidthMm = 24, HeightMm = 2.8, SizePt = 7.5 }); // side-by-side real value
	schoolRealCard.TextShapes.Add(new IdCardTextShapeInput { StaticId = 617, Text = "PARENTS NAME : Ramesh & Sunita\rMOTHER'S NAME : Kavita Patel", XMm = 5, YMm = 68, WidthMm = 44, HeightMm = 6, SizePt = 7 }); // inline real composite

	var schoolPlan = IdCardTemplateAnalyzer.AnalyzePage(schoolRealCard);
	if (schoolPlan.DynamicFields.Count != 7 ||
		!schoolPlan.DynamicFields.Exists(f => f.ShapeStaticId == 610 && f.Placeholder == "@Name") ||
		!schoolPlan.DynamicFields.Exists(f => f.ShapeStaticId == 611 && f.Placeholder == "@Designation") ||
		!schoolPlan.DynamicFields.Exists(f => f.ShapeStaticId == 612 && f.Placeholder == "@Class") ||
		!schoolPlan.DynamicFields.Exists(f => f.ShapeStaticId == 614 && f.Placeholder == "@FatherHusbandName") ||
		!schoolPlan.DynamicFields.Exists(f => f.ShapeStaticId == 616 && f.Placeholder == "@GuardianName") ||
		!schoolPlan.DynamicFields.Exists(f => f.ShapeStaticId == 617 && f.Placeholder == "@ParentsName") ||
		!schoolPlan.DynamicFields.Exists(f => f.ShapeStaticId == 617 && f.Placeholder == "@MotherName"))
	{
		throw new InvalidOperationException("Unkeyed Name/Designation/Class-Section or Father/Guardian/Parents/Mother recognition failed.");
	}

	// Verify standalone X / 10 / 10th / inline Class : X - "B" variations also map cleanly
	foreach (var clsSample in new[] { "X", "XII", "10", "10th", "X - \"B\"" })
	{
		var clsInput = new IdCardPageAnalysisInput { DocumentName = "ClsCheck", PageIndex = 1, PageWidthMm = 54, PageHeightMm = 86 };
		clsInput.GraphicShapes.Add(new IdCardGraphicShapeInput { StaticId = 1, ShapeType = "rectangle", XMm = 17, YMm = 18, WidthMm = 20, HeightMm = 24, HasOutline = true });
		clsInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 2, Text = clsSample, XMm = 12, YMm = 55, WidthMm = 30, HeightMm = 4 });
		var clsPlan = IdCardTemplateAnalyzer.AnalyzePage(clsInput);
		if (!clsPlan.DynamicFields.Exists(f => f.ShapeStaticId == 2 && f.Placeholder == "@Class"))
		{
			throw new InvalidOperationException($"Standalone class sample '{clsSample}' was not recognized as @Class.");
		}
	}

	// 20. Bottom-row Phone / Contact / Multiple Numbers / Dash Delimiters / Soft Return (\v) / StandardTagOptions
	var phoneCard = new IdCardPageAnalysisInput
	{
		DocumentName = "MultiPhoneBottomCard",
		PageIndex = 1,
		PageWidthMm = 54.0,
		PageHeightMm = 86.0
	};
	phoneCard.GraphicShapes.Add(new IdCardGraphicShapeInput { StaticId = 701, ShapeType = "rectangle", XMm = 17, YMm = 18, WidthMm = 20, HeightMm = 22, HasOutline = true });
	phoneCard.TextShapes.Add(new IdCardTextShapeInput { StaticId = 710, Text = "Rohan Das", XMm = 6, YMm = 43, WidthMm = 42, HeightMm = 4, SizePt = 10 });
	phoneCard.TextShapes.Add(new IdCardTextShapeInput { StaticId = 711, Text = "PH. NO. - 98765 43210\u000bCONT. NO. : +91 91234 56789", XMm = 5, YMm = 52, WidthMm = 44, HeightMm = 7, SizePt = 7.5 });
	phoneCard.TextShapes.Add(new IdCardTextShapeInput { StaticId = 712, Text = "MOBILE NO.", XMm = 5, YMm = 75, WidthMm = 15, HeightMm = 2.5, SizePt = 7 }); // bottom band >= 86%
	phoneCard.TextShapes.Add(new IdCardTextShapeInput { StaticId = 713, Text = "99887 76655", XMm = 22, YMm = 75, WidthMm = 26, HeightMm = 2.8, SizePt = 7.5 });
	phoneCard.TextShapes.Add(new IdCardTextShapeInput { StaticId = 714, Text = "0123456789", XMm = 5, YMm = 71, WidthMm = 24, HeightMm = 2.8, SizePt = 7.5 }); // standalone unkeyed dummy digits

	var phonePlan = IdCardTemplateAnalyzer.AnalyzePage(phoneCard);
	if (phonePlan.DynamicFields.Count != 5 ||
		!phonePlan.DynamicFields.Exists(f => f.ShapeStaticId == 711 && f.Placeholder == "@Phone") ||
		!phonePlan.DynamicFields.Exists(f => f.ShapeStaticId == 711 && f.Placeholder == "@Contact") ||
		!phonePlan.DynamicFields.Exists(f => f.ShapeStaticId == 713 && f.Placeholder == "@Mobile") ||
		!phonePlan.DynamicFields.Exists(f => f.ShapeStaticId == 714 && f.Placeholder == "@Mobile2") ||
		Array.IndexOf(IdCardTemplateAnalyzer.StandardTagOptions, "@Phone") < 0 ||
		Array.IndexOf(IdCardTemplateAnalyzer.StandardTagOptions, "@Contact") < 0)
	{
		throw new InvalidOperationException("Bottom-row/multi-number Phone/Contact/dash-delimiter/soft-return detection failed.");
	}

	// 21. Left-Side Icon Keys (Phone/DOB/Email/Multi-line Address) + Centered No-Key Stack (Name -> Class -> Designation)
	var iconAndCenterCard = new IdCardPageAnalysisInput
	{
		DocumentName = "IconKeysAndCenteredNoKeyCard",
		PageIndex = 1,
		PageWidthMm = 54.0,
		PageHeightMm = 86.0
	};
	iconAndCenterCard.GraphicShapes.Add(new IdCardGraphicShapeInput { StaticId = 801, ShapeType = "rectangle", XMm = 17, YMm = 15, WidthMm = 20, HeightMm = 22, HasOutline = true }); // photo
	iconAndCenterCard.TextShapes.Add(new IdCardTextShapeInput { StaticId = 810, Text = "Ananya Tiwari", Alignment = "center", XMm = 6, YMm = 39, WidthMm = 42, HeightMm = 4, SizePt = 11 }); // 1st centered: Name
	iconAndCenterCard.TextShapes.Add(new IdCardTextShapeInput { StaticId = 811, Text = "XI - \"B\"", Alignment = "center", XMm = 14, YMm = 44, WidthMm = 26, HeightMm = 3.2, SizePt = 9 }); // 2nd centered: Class
	iconAndCenterCard.TextShapes.Add(new IdCardTextShapeInput { StaticId = 812, Text = "Head Girl", Alignment = "center", XMm = 14, YMm = 48.2, WidthMm = 26, HeightMm = 3.2, SizePt = 8.5 }); // 3rd centered: Designation under Class!

	iconAndCenterCard.GraphicShapes.Add(new IdCardGraphicShapeInput { StaticId = 802, ShapeType = "group", XMm = 5, YMm = 55, WidthMm = 3.2, HeightMm = 3.2 }); // cake icon
	iconAndCenterCard.TextShapes.Add(new IdCardTextShapeInput { StaticId = 813, Text = "15-08-2009", XMm = 10, YMm = 55, WidthMm = 25, HeightMm = 3, SizePt = 8 });
	iconAndCenterCard.GraphicShapes.Add(new IdCardGraphicShapeInput { StaticId = 803, ShapeType = "curve", XMm = 5, YMm = 59.5, WidthMm = 3.2, HeightMm = 3.2 }); // phone icon
	iconAndCenterCard.TextShapes.Add(new IdCardTextShapeInput { StaticId = 814, Text = "98765 43210", XMm = 10, YMm = 59.5, WidthMm = 28, HeightMm = 3, SizePt = 8 });
	iconAndCenterCard.GraphicShapes.Add(new IdCardGraphicShapeInput { StaticId = 804, ShapeType = "curve", XMm = 5, YMm = 64, WidthMm = 3.2, HeightMm = 3.2 }); // mail icon
	iconAndCenterCard.TextShapes.Add(new IdCardTextShapeInput { StaticId = 815, Text = "ananya@mail.com", XMm = 10, YMm = 64, WidthMm = 36, HeightMm = 3, SizePt = 8 });
	iconAndCenterCard.GraphicShapes.Add(new IdCardGraphicShapeInput { StaticId = 805, ShapeType = "group", XMm = 5, YMm = 68.5, WidthMm = 3.2, HeightMm = 3.2 }); // pin icon aligned to top line of 2-line address
	iconAndCenterCard.TextShapes.Add(new IdCardTextShapeInput { StaticId = 816, Text = "14 Saket Nagar,\rBhopal", XMm = 10, YMm = 68.5, WidthMm = 38, HeightMm = 6.2, SizePt = 7.5 });
	iconAndCenterCard.GraphicShapes.Add(new IdCardGraphicShapeInput { StaticId = 806, ShapeType = "curve", XMm = 4, YMm = 80, WidthMm = 3.0, HeightMm = 3.0 }); // footer pin icon
	iconAndCenterCard.TextShapes.Add(new IdCardTextShapeInput { StaticId = 817, Text = "Plot 2, MP Nagar | +91 9876543210", XMm = 8.5, YMm = 80, WidthMm = 42, HeightMm = 3.5, SizePt = 6.5 }); // static school footer

	var iconPlan = IdCardTemplateAnalyzer.AnalyzePage(iconAndCenterCard);
	var iconSysOne = SystemOneSchema.BuildRequestJson(iconAndCenterCard, iconPlan, "kev-0.8b");
	if (iconPlan.DynamicFields.Count != 7 ||
		!iconPlan.DynamicFields.Exists(f => f.ShapeStaticId == 810 && f.Placeholder == "@Name") ||
		!iconPlan.DynamicFields.Exists(f => f.ShapeStaticId == 811 && f.Placeholder == "@Class") ||
		!iconPlan.DynamicFields.Exists(f => f.ShapeStaticId == 812 && f.Placeholder == "@Designation") ||
		!iconPlan.DynamicFields.Exists(f => f.ShapeStaticId == 813 && f.Placeholder == "@DOB" && f.PairingMode == "inferred_icon_value") ||
		!iconPlan.DynamicFields.Exists(f => f.ShapeStaticId == 814 && f.Placeholder == "@Phone" && f.PairingMode == "inferred_icon_value") ||
		!iconPlan.DynamicFields.Exists(f => f.ShapeStaticId == 815 && f.Placeholder == "@Email" && f.PairingMode == "inferred_icon_value") ||
		!iconPlan.DynamicFields.Exists(f => f.ShapeStaticId == 816 && f.Placeholder == "@Address" && f.MultiLine && f.PairingMode == "inferred_icon_value") ||
		iconPlan.DynamicFields.Exists(f => f.ShapeStaticId == 817) ||
		!iconSysOne.Contains("\"hasLeftIcon\": true") ||
		!iconSysOne.Contains("\"centered\": true"))
	{
		throw new InvalidOperationException("Left-icon field detection or centered Name->Class->Designation stack failed.");
	}

	// 22. ProPanel Client Fields API URL Builder, JSON Parser, Target-Guided Scanning & Strict Cross-Check
	if (!ProPanelSchemaHelper.TryBuildFetchUri("http://localhost:5000/api/propanel/clients/{id}/fields", "CL-104", out var ppUri, out _) ||
		ppUri?.ToString() != "http://localhost:5000/api/propanel/clients/CL-104/fields")
	{
		throw new InvalidOperationException("ProPanel URL template substitution failed.");
	}

	var ppJson = @"{
		""clientName"": ""St. Xavier School"",
		""fields"": [
			{ ""name"": ""Photo"", ""required"": true },
			{ ""name"": ""Student Name"", ""checked"": true },
			{ ""name"": ""Phone No"", ""checked"": true },
			{ ""name"": ""Blood Group"", ""checked"": false },
			{ ""name"": ""Father Name"", ""checked"": true }
		]
	}";
	var ppProfile = ProPanelSchemaHelper.ParseClientFieldsResponse(ppJson, "CL-104");
	if (ppProfile.ClientName != "St. Xavier School" || ppProfile.Fields.Count != 5 ||
		ppProfile.Fields[0].CanonicalKey != "photo" ||
		ppProfile.Fields[1].CanonicalTag != "@Name" ||
		ppProfile.Fields[2].CanonicalTag != "@Phone" ||
		ppProfile.Fields[3].IsChecked)
	{
		throw new InvalidOperationException("ProPanel JSON response parser failed.");
	}

	// Test target-guided scanning: card has Name, Mobile (compatible with Phone!), AND BloodGroup (unchecked!), while Father Name is MISSING!
	var ppCardInput = new IdCardPageAnalysisInput { DocumentName = "ProPanelCard", PageIndex = 1, PageWidthMm = 54, PageHeightMm = 86 };
	ppCardInput.GraphicShapes.Add(new IdCardGraphicShapeInput { StaticId = 901, ShapeType = "rectangle", XMm = 17, YMm = 16, WidthMm = 20, HeightMm = 23, HasOutline = true });
	ppCardInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 910, Text = "Aarav Mehta", Alignment = "center", XMm = 6, YMm = 42, WidthMm = 42, HeightMm = 4, SizePt = 11 });
	ppCardInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 911, Text = "MOBILE : 9876543210", XMm = 6, YMm = 52, WidthMm = 40, HeightMm = 3.2, SizePt = 8 });
	ppCardInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 912, Text = "BLOOD GR. : B+", XMm = 6, YMm = 58, WidthMm = 40, HeightMm = 3.2, SizePt = 8 });

	var guidedPlan = IdCardTemplateAnalyzer.AnalyzePage(ppCardInput, ppProfile.Fields);
	var crossMissing = ProPanelSchemaHelper.EvaluateCrossCheck(ppProfile.Fields, guidedPlan);
	if (guidedPlan.DynamicFields.Count != 2 ||
		!guidedPlan.DynamicFields.Exists(f => f.Placeholder == "@Name") ||
		!guidedPlan.DynamicFields.Exists(f => f.Placeholder == "@Phone") ||
		guidedPlan.DynamicFields.Exists(f => f.Placeholder == "@BloodGroup") ||
		crossMissing.IsAllMatched || crossMissing.MissingFields.Count != 1 || crossMissing.MissingFields[0].CanonicalTag != "@FatherHusbandName")
	{
		throw new InvalidOperationException("ProPanel target-guided filtering or missing field cross-check failed.");
	}

	// Once Father Name is added/mapped (simulating designer selecting shape & + Add Field), cross-check passes cleanly
	ppCardInput.TextShapes.Add(new IdCardTextShapeInput { StaticId = 913, Text = "Rajesh Mehta", XMm = 6, YMm = 64, WidthMm = 40, HeightMm = 3.2, SizePt = 8 });
	guidedPlan.AllItems.Add(new IdCardFieldPlanItem { PageIndex = 1, ShapeStaticId = 913, Role = IdCardItemRole.DynamicValue, Key = "father_husband_name", Placeholder = "@FatherHusbandName", PairingMode = "manual_selection" });
	IdCardTemplateAnalyzer.RebalanceAfterOverrides(guidedPlan);
	var crossComplete = ProPanelSchemaHelper.EvaluateCrossCheck(ppProfile.Fields, guidedPlan);
	var guidedSysOne = SystemOneSchema.BuildRequestJson(ppCardInput, guidedPlan, "kev-0.8b", ppProfile.Fields);
	if (!crossComplete.IsAllMatched || crossComplete.MatchedFields.Count != 4 || !guidedSysOne.Contains("\"expectedFields\":"))
	{
		throw new InvalidOperationException("ProPanel cross-check completion or expectedFields SystemOne prompt failed.");
	}

	// 23. Offline / Manual Common Presets helper test
	var presets = ProPanelSchemaHelper.CreateCommonPresets();
	if (presets.Count < 8 ||
		!presets.Exists(p => p.CanonicalTag == "@Photo") ||
		!presets.Exists(p => p.CanonicalTag == "@Phone") ||
		!presets.TrueForAll(p => p.IsChecked))
	{
		throw new InvalidOperationException("ProPanelSchemaHelper.CreateCommonPresets validation failed.");
	}
}
finally
{
	if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, true);
}

Console.WriteLine("All CorelMate.Tests passed successfully.");
CorelMate.Tests.HindiConverterTests.RunAll();

static void CreateSyntheticXlsx(string path)
{
	using (var archive = ZipFile.Open(path, ZipArchiveMode.Create))
	{
		AddEntry(archive, "xl/workbook.xml", "<workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\"><sheets><sheet name=\"Badges\" sheetId=\"1\" r:id=\"rId1\" /></sheets></workbook>");
		AddEntry(archive, "xl/_rels/workbook.xml.rels", "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Target=\"worksheets/sheet1.xml\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" /></Relationships>");
		AddEntry(archive, "xl/worksheets/sheet1.xml", "<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"><sheetData><row r=\"1\"><c r=\"A1\" t=\"inlineStr\"><is><t>TITLE</t></is></c><c r=\"B1\" t=\"inlineStr\"><is><t>STANDARD</t></is></c><c r=\"C1\" t=\"inlineStr\"><is><t>QUANTITY</t></is></c></row><row r=\"2\"><c r=\"A2\" t=\"inlineStr\"><is><t>MONITOR</t></is></c><c r=\"B2\" t=\"inlineStr\"><is><t>NURSERY</t></is></c><c r=\"C2\"><v>2</v></c></row><row r=\"3\"><c r=\"A3\" t=\"inlineStr\"><is><t>मॉनिटर</t></is></c><c r=\"B3\" t=\"inlineStr\"><is><t>वरिष्ठ</t></is></c><c r=\"C3\"><v>1</v></c></row></sheetData></worksheet>");
	}
}

static void AddEntry(ZipArchive archive, string name, string content)
{
	using (var writer = new StreamWriter(archive.CreateEntry(name).Open(), new UTF8Encoding(false))) writer.Write(content);
}
