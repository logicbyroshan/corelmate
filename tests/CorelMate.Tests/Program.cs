using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using CorelMate.Core;

var tempRoot = Path.Combine(Path.GetTempPath(), "CorelMate-tests-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(tempRoot);
try
{
	// 1. Workspace Patcher XML & UserDraw.xslt Tests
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
	<dockers><dockerData guid=""{A63F9C4C-64A3-4E91-9AC9-3A15C783D5D7}"" userCaption=""CorelMate.UI.CorelMatePanel"" dock=""fill"" /><dockerData guid=""{A63F9C4C-64A3-4E91-9AC9-3A15C783D5E6}"" userCaption=""Fonts"" dock=""fill"" /></dockers>
	<items><itemData guid=""eaa2648a-69d1-46dd-8527-9cd9a00c467f"" type=""wpfhost"" /><itemData guid=""eaa2648a-69d1-46dd-8527-9cd9a00c4682"" type=""wpfhost"" /><itemData guid=""f7e39e56-4755-4b52-92c0-22dc29749568"" type=""wpfhost"" hostedType=""C:\Users\demo\AppData\Local\Temp\CorelMate-Setup-123\CorelMate.UI.dll,CorelMate.UI.ToolsDockerPanel"" /><itemData guid=""a63f9c4c-cmd-mcurv-3a15c783d5e1"" dynamicCommand=""CorelMate.Workflows.OpenCurvesModal"" /></items>
</uiConfig>";
	var wsXmlDoc = new System.Xml.XmlDocument();
	wsXmlDoc.LoadXml(rawWsXml);
	CorelWorkspacePatcher.PatchWorkspaceXml(wsXmlDoc, @"C:\CorelMate\CorelMate.UI.dll");

	var legacyDockerNode = wsXmlDoc.SelectSingleNode($"//dockers/dockerData[@guid='{CorelWorkspacePatcher.DockerGuid}']") as System.Xml.XmlElement;
	if (legacyDockerNode != null) throw new InvalidOperationException("Legacy combined CorelMate dockerData should be removed.");

	var toolsDockerNode = wsXmlDoc.SelectSingleNode($"//dockers/dockerData[@guid='{CorelWorkspacePatcher.ToolsDockerGuid}']") as System.Xml.XmlElement;
	if (toolsDockerNode == null || toolsDockerNode.GetAttribute("userCaption") != "Tools" || toolsDockerNode.GetAttribute("caption") != "Tools")
	{
		throw new InvalidOperationException("Tools Docker registration failed or caption is not 'Tools'.");
	}

	var hindiDockerNode = wsXmlDoc.SelectSingleNode($"//dockers/dockerData[@guid='{CorelWorkspacePatcher.HindiDockerGuid}']") as System.Xml.XmlElement;
	if (hindiDockerNode == null || hindiDockerNode.GetAttribute("userCaption") != "Hindi" || hindiDockerNode.GetAttribute("caption") != "Hindi")
	{
		throw new InvalidOperationException("Hindi Docker registration failed or caption is not 'Hindi'.");
	}

	var idCardDockerNode = wsXmlDoc.SelectSingleNode($"//dockers/dockerData[@guid='{CorelWorkspacePatcher.IdCardDockerGuid}']") as System.Xml.XmlElement;
	if (idCardDockerNode == null || idCardDockerNode.GetAttribute("userCaption") != "Template" || idCardDockerNode.GetAttribute("caption") != "Template")
	{
		throw new InvalidOperationException("Template Docker registration failed or caption is not 'Template'.");
	}

	var fontsDockerNode = wsXmlDoc.SelectSingleNode($"//dockers/dockerData[@guid='{CorelWorkspacePatcher.FontsDockerGuid}']") as System.Xml.XmlElement;
	if (fontsDockerNode != null)
	{
		throw new InvalidOperationException("Retired Fonts Docker registration should be removed.");
	}

	var toolsHostItem = wsXmlDoc.SelectSingleNode($"//items/itemData[@guid='{CorelWorkspacePatcher.ToolsDockerHostedItemGuid}']") as System.Xml.XmlElement;
	var hindiHostItem = wsXmlDoc.SelectSingleNode($"//items/itemData[@guid='{CorelWorkspacePatcher.HindiDockerHostedItemGuid}']") as System.Xml.XmlElement;
	var idCardHostItem = wsXmlDoc.SelectSingleNode($"//items/itemData[@guid='{CorelWorkspacePatcher.IdCardDockerHostedItemGuid}']") as System.Xml.XmlElement;
	var fontsHostItem = wsXmlDoc.SelectSingleNode($"//items/itemData[@guid='{CorelWorkspacePatcher.FontsDockerHostedItemGuid}']") as System.Xml.XmlElement;
	if (toolsHostItem == null || toolsHostItem.GetAttribute("type") != "wpfhost" || toolsHostItem.GetAttribute("hostedType") != @"C:\CorelMate\CorelMate.UI.dll,CorelMate.UI.ToolsDockerPanel" ||
		hindiHostItem == null || hindiHostItem.GetAttribute("type") != "wpfhost" || hindiHostItem.GetAttribute("hostedType") != @"C:\CorelMate\CorelMate.UI.dll,CorelMate.UI.HindiDockerPanel" ||
		idCardHostItem == null || idCardHostItem.GetAttribute("type") != "wpfhost" || idCardHostItem.GetAttribute("hostedType") != @"C:\CorelMate\CorelMate.UI.dll,CorelMate.UI.IdCardDockerPanel" ||
		fontsHostItem != null)
	{
		throw new InvalidOperationException("WPF Docker hosted items were not configured properly.");
	}

	var trayToolsRef = wsXmlDoc.SelectSingleNode($"//viewHost[@guid='{CorelWorkspacePatcher.RightDockTrayGuid}']/dockerData[@guidRef='{CorelWorkspacePatcher.ToolsDockerGuid}']");
	var trayHindiRef = wsXmlDoc.SelectSingleNode($"//viewHost[@guid='{CorelWorkspacePatcher.RightDockTrayGuid}']/dockerData[@guidRef='{CorelWorkspacePatcher.HindiDockerGuid}']");
	var trayIdCardRef = wsXmlDoc.SelectSingleNode($"//viewHost[@guid='{CorelWorkspacePatcher.RightDockTrayGuid}']/dockerData[@guidRef='{CorelWorkspacePatcher.IdCardDockerGuid}']");
	var trayFontsRef = wsXmlDoc.SelectSingleNode($"//viewHost[@guid='{CorelWorkspacePatcher.RightDockTrayGuid}']/dockerData[@guidRef='{CorelWorkspacePatcher.FontsDockerGuid}']");
	if (trayToolsRef == null || trayHindiRef == null || trayIdCardRef == null || trayFontsRef != null)
	{
		throw new InvalidOperationException("Tools, IDCard, and Hindi Dockers must be pinned in RightDockTrayGuid, and Fonts must be removed.");
	}

	// Verify separator + Tools + IDCard + Hindi were appended cleanly at the bottom of the right-tray '+' Dockers list (3eaa9bbe...)
	var dockersListMenu = wsXmlDoc.SelectSingleNode($"//commandBars/commandBarData[@guid='{CorelWorkspacePatcher.DockersListCommandBarGuid}']/menu");
	if (dockersListMenu == null || dockersListMenu.ChildNodes.Count != 5 ||
		(dockersListMenu.ChildNodes[1] as System.Xml.XmlElement)?.GetAttribute("guidRef") != CorelWorkspacePatcher.SeparatorItemGuid ||
		(dockersListMenu.ChildNodes[2] as System.Xml.XmlElement)?.GetAttribute("guidRef") != CorelWorkspacePatcher.CmdToolsDockerGuid ||
		(dockersListMenu.ChildNodes[3] as System.Xml.XmlElement)?.GetAttribute("guidRef") != CorelWorkspacePatcher.CmdIdCardDockerGuid ||
		(dockersListMenu.ChildNodes[4] as System.Xml.XmlElement)?.GetAttribute("guidRef") != CorelWorkspacePatcher.CmdHindiConverterModalGuid)
	{
		throw new InvalidOperationException("Right-tray '+' Dockers list must end with Separator + Tools + IDCard + Hindi.");
	}

	var menubarMaster = wsXmlDoc.SelectSingleNode($"//commandBarData[@guid='{CorelWorkspacePatcher.MenuBarGuid}']/menubar/modeData[@guid='{CorelWorkspacePatcher.ModeDocOpenGuid}']/item[@guidRef='{CorelWorkspacePatcher.CorelMateMenuFlyoutGuid}']") as System.Xml.XmlElement;
	if (menubarMaster == null) throw new InvalidOperationException("Workspace menubar CorelMate master flyout item patch failed.");

	// Verify CorelMate is placed BEFORE Help
	var nextSibling = menubarMaster.NextSibling as System.Xml.XmlElement;
	if (nextSibling == null || nextSibling.GetAttribute("guidRef") != CorelWorkspacePatcher.HelpItemGuid)
	{
		throw new InvalidOperationException("CorelMate master menu item must be placed immediately before Help.");
	}

	// Verify master command bar contains the 3 single-word Docker toggles (Tools, IDCard, Hindi)
	var masterCb = wsXmlDoc.SelectSingleNode($"//commandBars/commandBarData[@guid='{CorelWorkspacePatcher.CorelMateCommandBarGuid}']/menu");
	if (masterCb == null || masterCb.ChildNodes.Count != 3)
	{
		throw new InvalidOperationException("Master CorelMate command bar must contain the 3 single-word Docker items (Tools, IDCard, Hindi).");
	}

	var firstChildRef = (masterCb.ChildNodes[0] as System.Xml.XmlElement)?.GetAttribute("guidRef");
	var secondChildRef = (masterCb.ChildNodes[1] as System.Xml.XmlElement)?.GetAttribute("guidRef");
	var thirdChildRef = (masterCb.ChildNodes[2] as System.Xml.XmlElement)?.GetAttribute("guidRef");
	if (firstChildRef != CorelWorkspacePatcher.CmdToolsDockerGuid ||
		secondChildRef != CorelWorkspacePatcher.CmdIdCardDockerGuid ||
		thirdChildRef != CorelWorkspacePatcher.CmdHindiConverterModalGuid)
	{
		throw new InvalidOperationException("Master CorelMate menu items do not match the 3 single-word Dockers (Tools, IDCard, Hindi).");
	}

	var toolsItem = wsXmlDoc.SelectSingleNode($"//items/itemData[@guid='{CorelWorkspacePatcher.CmdToolsDockerGuid}']") as System.Xml.XmlElement;
	if (toolsItem == null || toolsItem.GetAttribute("type") != "checkButton" || toolsItem.GetAttribute("check") != $"*Docker('{CorelWorkspacePatcher.ToolsDockerGuid}')" || toolsItem.GetAttribute("userCaption") != "Tools" || toolsItem.GetAttribute("noBmpOnMenu") != "true" || toolsItem.SelectSingleNode("userSmallBitmap") != null)
	{
		throw new InvalidOperationException("Tools menu item must be single-word text-only checkButton bound to Tools Docker.");
	}

	var hindiItem = wsXmlDoc.SelectSingleNode($"//items/itemData[@guid='{CorelWorkspacePatcher.CmdHindiConverterModalGuid}']") as System.Xml.XmlElement;
	if (hindiItem == null || hindiItem.GetAttribute("type") != "checkButton" || hindiItem.GetAttribute("check") != $"*Docker('{CorelWorkspacePatcher.HindiDockerGuid}')" || hindiItem.GetAttribute("userCaption") != "Hindi" || hindiItem.GetAttribute("noBmpOnMenu") != "true" || hindiItem.SelectSingleNode("userSmallBitmap") != null)
	{
		throw new InvalidOperationException("Hindi menu item must be single-word text-only checkButton bound to Hindi Docker.");
	}

	var idCardItem = wsXmlDoc.SelectSingleNode($"//items/itemData[@guid='{CorelWorkspacePatcher.CmdIdCardDockerGuid}']") as System.Xml.XmlElement;
	if (idCardItem == null || idCardItem.GetAttribute("type") != "checkButton" || idCardItem.GetAttribute("check") != $"*Docker('{CorelWorkspacePatcher.IdCardDockerGuid}')" || idCardItem.GetAttribute("userCaption") != "Template" || idCardItem.GetAttribute("noBmpOnMenu") != "true" || idCardItem.SelectSingleNode("userSmallBitmap") != null)
	{
		throw new InvalidOperationException("Template menu item must be single-word text-only checkButton bound to Template Docker.");
	}

	var fontsItem = wsXmlDoc.SelectSingleNode($"//items/itemData[@guid='{CorelWorkspacePatcher.CmdFontsDockerGuid}']") as System.Xml.XmlElement;
	if (fontsItem != null)
	{
		throw new InvalidOperationException("Retired Fonts menu item should be removed.");
	}

	// Verify legacy modal commands and nested flyouts were removed
	if (wsXmlDoc.SelectSingleNode($"//items/itemData[@guid='{CorelWorkspacePatcher.CmdCurvesModalGuid}']") != null ||
		wsXmlDoc.SelectSingleNode($"//items/itemData[@guid='{CorelWorkspacePatcher.CmdExportModalGuid}']") != null ||
		wsXmlDoc.SelectSingleNode($"//items/itemData[@guid='{CorelWorkspacePatcher.CmdColorModalGuid}']") != null)
	{
		throw new InvalidOperationException("Superseded standalone Curves/Export/Color modal items should be removed after merging into Tools Docker.");
	}

	if (wsXmlDoc.SelectSingleNode($"//commandBars/commandBarData[@guid='{CorelWorkspacePatcher.CBarCurvesGuid}']") != null)
	{
		throw new InvalidOperationException("Legacy nested Curves commandBar should be removed.");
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

	// 14. Endpoint Security Validation Tests
	if (!EndpointSecurityHelper.TryValidateEndpointUrl("http://localhost:8000/v1/systemone", hasApiKey: false, out var pfUri, out _) || pfUri == null)
	{
		throw new InvalidOperationException("Valid endpoint URL was rejected.");
	}
	if (EndpointSecurityHelper.TryValidateEndpointUrl("ftp://invalid-scheme/upload", hasApiKey: false, out _, out _))
	{
		throw new InvalidOperationException("Non-HTTP scheme should be rejected for API endpoint.");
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

	// Verify stale temp-path wpfhost items were purged
	if (wsXmlDoc.SelectSingleNode("//items/itemData[@guid='f7e39e56-4755-4b52-92c0-22dc29749568']") != null)
	{
		throw new InvalidOperationException("Stale temp-path wpfhost itemData must be purged.");
	}

	// 22. UserDraw.xslt Generation & Endpoint Security Validation Tests
	var xslt = CorelWorkspacePatcher.GenerateUserDrawXslt();
	var xsltXml = new System.Xml.XmlDocument();
	xsltXml.LoadXml(xslt);
	if (!xslt.Contains("*Docker('{A63F9C4C-64A3-4E91-9AC9-3A15C783D5E7}')") ||
		!xslt.Contains("*Docker('{A63F9C4C-64A3-4E91-9AC9-3A15C783D5E5}')") ||
		!xslt.Contains("*Docker('{A63F9C4C-64A3-4E91-9AC9-3A15C783D5E4}')") ||
		!xslt.Contains(CorelWorkspacePatcher.CmdToolsDockerGuid) ||
		xslt.Contains("CorelMate.Workflows.OpenCurvesModal") ||
		xslt.Contains("CorelMate.Workflows.OpenExportModal") ||
		xslt.Contains("CorelMate.Workflows.OpenColorModal") ||
		xslt.Contains("CorelMate.Workflows.ToggleFontsDocker"))
	{
		throw new InvalidOperationException("CorelWorkspacePatcher.GenerateUserDrawXslt validation failed.");
	}

	var xsltWithUi = CorelWorkspacePatcher.GenerateUserDrawXslt(@"C:\CorelMate\CorelMate.UI.dll");
	var xsltWithUiXml = new System.Xml.XmlDocument();
	xsltWithUiXml.LoadXml(xsltWithUi);
	if (!xsltWithUi.Contains(@"C:\CorelMate\CorelMate.UI.dll,CorelMate.UI.ToolsDockerPanel") ||
		!xsltWithUi.Contains(CorelWorkspacePatcher.ToolsDockerGuid) ||
		!xsltWithUi.Contains(CorelWorkspacePatcher.RightDockTrayGuid))
	{
		throw new InvalidOperationException("CorelWorkspacePatcher.GenerateUserDrawXslt(uiAssemblyPath) validation failed.");
	}

	if (!CorelWorkspacePatcher.IsDrawWorkspacePath(@"C:\Users\demo\AppData\Roaming\Corel\CorelDRAW Graphics Suite 2017\Draw\Workspace\_default.cdws") ||
		CorelWorkspacePatcher.IsDrawWorkspacePath(@"C:\Users\demo\AppData\Roaming\Corel\CorelDRAW Graphics Suite 2017\PHOTO-PAINT\Workspace\_default.cdws"))
	{
		throw new InvalidOperationException("IsDrawWorkspacePath must accept Draw\\Workspace and skip PHOTO-PAINT\\Workspace.");
	}

	var inspectSummary = CorelWorkspacePatcher.InspectWorkspaceArchive(syntheticCdws);
	if (!inspectSummary.Contains("menubar=True") || !inspectSummary.Contains("menu=True") ||
		!inspectSummary.Contains("tools=True") || !inspectSummary.Contains("template=True") ||
		!inspectSummary.Contains("hindi=True"))
	{
		throw new InvalidOperationException($"InspectWorkspaceArchive returned unexpected summary: {inspectSummary}");
	}

	if (EndpointSecurityHelper.TryValidateEndpointUrl("http://user:pass@localhost:5000/api", hasApiKey: false, out _, out _))
		throw new InvalidOperationException("URLs with embedded credentials must be rejected.");
	if (EndpointSecurityHelper.TryValidateEndpointUrl("http://api.example.com/import", hasApiKey: true, out _, out _))
		throw new InvalidOperationException("Sending an API key over plain http:// to a remote host must be rejected.");
	if (!EndpointSecurityHelper.TryValidateEndpointUrl("http://localhost:8000/v1/systemone", hasApiKey: true, out _, out _))
		throw new InvalidOperationException("Localhost http:// with API key should remain allowed for local servers.");
	if (!EndpointSecurityHelper.TryValidateEndpointUrl("https://api.example.com/import", hasApiKey: true, out _, out _))
		throw new InvalidOperationException("HTTPS remote endpoint with API key should be allowed.");
	if (EndpointSecurityHelper.SanitizeErrorSnippet("  line1\r\n  line2  ", 10) != "line1 lin…")
		throw new InvalidOperationException("SanitizeErrorSnippet normalization/truncation failed.");

	// 23. Multi-Card Sheet Detector Tests (2x6 Outpass Sheet, Multi-page Partial Last Page, Borderless Grid, Cutlines)
	var sheetP1 = new SheetPageInput { PageIndex = 1, PageWidthMm = 210, PageHeightMm = 297 };
	var sid = 1000;
	// Add a full-sheet outer margin border around everything (must be excluded into OrphanSheetShapeIds)
	sheetP1.Shapes.Add(new SheetShapeInput { PageIndex = 1, StaticId = sid++, ShapeType = "rectangle", XMm = 5, YMm = 5, WidthMm = 200, HeightMm = 285, HasOutline = true });
	for (var r = 0; r < 6; r++)
	{
		for (var c = 0; c < 2; c++)
		{
			var cx = 14.0 + c * 92.0;
			var cy = 12.0 + r * 45.0; // wait: use 44mm height so 6 fit cleanly inside 297mm!
			// Outer card rounded rectangle (85.6 x 42 mm)
			sheetP1.Shapes.Add(new SheetShapeInput { PageIndex = 1, StaticId = sid++, ShapeType = "roundedRectangle", XMm = cx, YMm = cy, WidthMm = 85.6, HeightMm = 42.0, HasFill = true });
			// Navy header bar inside card
			sheetP1.Shapes.Add(new SheetShapeInput { PageIndex = 1, StaticId = sid++, ShapeType = "roundedRectangle", XMm = cx, YMm = cy, WidthMm = 85.6, HeightMm = 9.0, HasFill = true });
			// Bottom bar
			sheetP1.Shapes.Add(new SheetShapeInput { PageIndex = 1, StaticId = sid++, ShapeType = "rectangle", XMm = cx, YMm = cy + 38.0, WidthMm = 85.6, HeightMm = 4.0, HasFill = true });
			// Zero-height hairline divider inside card
			sheetP1.Shapes.Add(new SheetShapeInput { PageIndex = 1, StaticId = sid++, ShapeType = "curve", XMm = cx + 3.0, YMm = cy + 21.0, WidthMm = 79.6, HeightMm = 0.0, HasOutline = true });
			// Card texts
			sheetP1.Shapes.Add(new SheetShapeInput { PageIndex = 1, StaticId = sid++, ShapeType = "text", PreviewText = $"Class : {3 + r / 2} Section : {(c == 0 ? "A" : "B")}", XMm = cx + 8.0, YMm = cy + 12.0, WidthMm = 68.0, HeightMm = 4.0 });
			sheetP1.Shapes.Add(new SheetShapeInput { PageIndex = 1, StaticId = sid++, ShapeType = "text", PreviewText = "BOY", XMm = cx + 35.0, YMm = cy + 24.0, WidthMm = 14.0, HeightMm = 4.0 });
		}
	}

	// Partial last page with 1 remaining card on A4 sheet
	var sheetP2 = new SheetPageInput { PageIndex = 2, PageWidthMm = 210, PageHeightMm = 297 };
	sheetP2.Shapes.Add(new SheetShapeInput { PageIndex = 2, StaticId = 9001, ShapeType = "roundedRectangle", XMm = 14, YMm = 12, WidthMm = 85.6, HeightMm = 42.0, HasFill = true });
	sheetP2.Shapes.Add(new SheetShapeInput { PageIndex = 2, StaticId = 9002, ShapeType = "text", PreviewText = "Class : 6 Section : A", XMm = 22, YMm = 24, WidthMm = 68, HeightMm = 4 });

	var sheetPlan = CardSheetDetector.AnalyzeDocument("Outpass.cdr", new[] { sheetP1, sheetP2 }, SheetScopeMode.AllPages);
	if (sheetPlan.SplitCandidateCards != 13 ||
		sheetPlan.NeedsSplitPageCount != 2 ||
		Math.Abs(sheetPlan.CanonicalCardWidthMm - 85.6) > 0.2 ||
		Math.Abs(sheetPlan.CanonicalCardHeightMm - 42.0) > 0.2 ||
		sheetPlan.PageSummaries[0].ColumnCount != 2 ||
		sheetPlan.PageSummaries[0].RowCount != 6 ||
		sheetPlan.PageSummaries[0].OrphanSheetShapeIds.Count != 1 ||
		sheetPlan.Cards[0].ShapeStaticIds.Count != 6 ||
		!sheetPlan.Cards[1].PreviewLabel.Contains("Section : B") ||
		sheetPlan.Cards[12].SourcePageIndex != 2)
	{
		throw new InvalidOperationException("Multi-page 2x6 Outpass card sheet detection failed.");
	}

	// Borderless ungrouped cards (no outer rectangle; only header bar + text + footer bar + center vertical cutline)
	var borderlessPage = new SheetPageInput { PageIndex = 1, PageWidthMm = 210, PageHeightMm = 297 };
	borderlessPage.Shapes.Add(new SheetShapeInput { PageIndex = 1, StaticId = 500, ShapeType = "curve", XMm = 104.9, YMm = 5, WidthMm = 0.2, HeightMm = 285, HasOutline = true });
	var bid = 600;
	for (var r = 0; r < 3; r++)
	{
		for (var c = 0; c < 2; c++)
		{
			var bx = 12.0 + c * 96.0;
			var by = 15.0 + r * 70.0;
			borderlessPage.Shapes.Add(new SheetShapeInput { PageIndex = 1, StaticId = bid++, ShapeType = "rectangle", XMm = bx, YMm = by, WidthMm = 85.0, HeightMm = 10.0, HasFill = true });
			borderlessPage.Shapes.Add(new SheetShapeInput { PageIndex = 1, StaticId = bid++, ShapeType = "text", PreviewText = $"Card R{r}C{c}", XMm = bx + 10.0, YMm = by + 22.0, WidthMm = 60.0, HeightMm = 5.0 });
			borderlessPage.Shapes.Add(new SheetShapeInput { PageIndex = 1, StaticId = bid++, ShapeType = "rectangle", XMm = bx, YMm = by + 48.0, WidthMm = 85.0, HeightMm = 6.0, HasFill = true });
		}
	}
	var borderlessPlan = CardSheetDetector.AnalyzeDocument("Borderless.cdr", new[] { borderlessPage }, SheetScopeMode.AllPages);
	if (borderlessPlan.SplitCandidateCards != 6 ||
		Math.Abs(borderlessPlan.CanonicalCardWidthMm - 85.0) > 1.0 ||
		Math.Abs(borderlessPlan.CanonicalCardHeightMm - 54.0) > 1.0 ||
		!borderlessPlan.PageSummaries[0].OrphanSheetShapeIds.Contains(500) ||
		borderlessPlan.Cards.Exists(cd => cd.ShapeStaticIds.Count != 3))
	{
		throw new InvalidOperationException("Borderless whitespace-gutter card sheet detection failed.");
	}

	// Stacked duplicate borders at same slot must deduplicate into exact 2 cards
	var dupGroupPage = new SheetPageInput { PageIndex = 1, PageWidthMm = 210, PageHeightMm = 297 };
	dupGroupPage.Shapes.Add(new SheetShapeInput { PageIndex = 1, StaticId = 1, ShapeType = "rectangle", XMm = 10, YMm = 10, WidthMm = 85, HeightMm = 54, HasFill = true });
	dupGroupPage.Shapes.Add(new SheetShapeInput { PageIndex = 1, StaticId = 2, ShapeType = "rectangle", XMm = 10, YMm = 10, WidthMm = 85, HeightMm = 54, HasOutline = true });
	dupGroupPage.Shapes.Add(new SheetShapeInput { PageIndex = 1, StaticId = 3, ShapeType = "rectangle", XMm = 105, YMm = 10, WidthMm = 85, HeightMm = 54, HasFill = true });
	dupGroupPage.Shapes.Add(new SheetShapeInput { PageIndex = 1, StaticId = 4, ShapeType = "rectangle", XMm = 105, YMm = 10, WidthMm = 85, HeightMm = 54, HasOutline = true });
	var dupPlan = CardSheetDetector.AnalyzeDocument("StackedBorders.cdr", new[] { dupGroupPage }, SheetScopeMode.CurrentPage);
	if (dupPlan.SplitCandidateCards != 2 || dupPlan.Cards[0].ShapeStaticIds.Count != 2 || dupPlan.Cards[1].ShapeStaticIds.Count != 2)
	{
		throw new InvalidOperationException("Colocated stacked card border deduplication failed.");
	}

	// Already card-sized page should not trigger split
	var singleCardPage = new SheetPageInput { PageIndex = 1, PageWidthMm = 85.6, PageHeightMm = 54.0 };
	singleCardPage.Shapes.Add(new SheetShapeInput { PageIndex = 1, StaticId = 10, ShapeType = "group", XMm = 0, YMm = 0, WidthMm = 85.6, HeightMm = 54.0 });
	var singlePlan = CardSheetDetector.AnalyzeDocument("Single.cdr", new[] { singleCardPage }, SheetScopeMode.AllPages);
	if (singlePlan.SplitCandidateCards != 0 || !singlePlan.PageSummaries[0].AlreadySingleCardPage)
	{
		throw new InvalidOperationException("Already card-sized single page should not be marked for splitting.");
	}

	// 24. PageRangeParser Tests (Copy Selection to Pages)
	var allPages = PageRangeParser.ResolveTargetPages(PageCopyTargetMode.AllPages, null, 5, 1, skipSourcePage: true, out var rErr1);
	if (allPages.Count != 4 || allPages[0] != 2 || allPages[3] != 5 || !string.IsNullOrEmpty(rErr1))
	{
		throw new InvalidOperationException("PageRangeParser AllPages skipping source failed.");
	}

	var oddPages = PageRangeParser.ResolveTargetPages(PageCopyTargetMode.OddPages, null, 6, 1, skipSourcePage: true, out _);
	if (oddPages.Count != 2 || oddPages[0] != 3 || oddPages[1] != 5)
	{
		throw new InvalidOperationException("PageRangeParser OddPages failed.");
	}

	var evenPages = PageRangeParser.ResolveTargetPages(PageCopyTargetMode.EvenPages, null, 6, 1, skipSourcePage: true, out _);
	if (evenPages.Count != 3 || evenPages[0] != 2 || evenPages[1] != 4 || evenPages[2] != 6)
	{
		throw new InvalidOperationException("PageRangeParser EvenPages failed.");
	}

	var customPages = PageRangeParser.ResolveTargetPages(PageCopyTargetMode.CustomRange, "2-4, 7, 10-8", 10, 3, skipSourcePage: true, out _);
	if (customPages.Count != 6 || string.Join(",", customPages) != "2,4,7,8,9,10")
	{
		throw new InvalidOperationException("PageRangeParser CustomRange failed.");
	}

	var badRange = PageRangeParser.ResolveTargetPages(PageCopyTargetMode.CustomRange, "2-abc", 10, 1, skipSourcePage: true, out var badErr);
	if (badRange.Count != 0 || string.IsNullOrWhiteSpace(badErr))
	{
		throw new InvalidOperationException("PageRangeParser must reject invalid custom range strings.");
	}

	// 25. ExportPageScope + FormatPageRange Tests
	var expRange = PageRangeParser.ResolveExportPages(ExportPageScope.Range, "1, 3-5, 7", 8, 2, out var expErr);
	if (expRange.Count != 5 || PageRangeParser.FormatPageRange(expRange) != "1,3-5,7" || !string.IsNullOrEmpty(expErr))
	{
		throw new InvalidOperationException("ExportPageScope Range parsing or formatting failed.");
	}

	var expCurrent = PageRangeParser.ResolveExportPages(ExportPageScope.CurrentPage, null, 4, 3, out _);
	if (expCurrent.Count != 1 || expCurrent[0] != 3)
	{
		throw new InvalidOperationException("ExportPageScope CurrentPage resolution failed.");
	}

	// 26. ImageInspectionHelper Tests
	if (ImageInspectionHelper.GetColorModeLabel(4) != "RGB" ||
		ImageInspectionHelper.GetColorModeLabel(5) != "CMYK" ||
		ImageInspectionHelper.FormatDpiLabel(150, 200) != "150×200 DPI" ||
		ImageInspectionHelper.FormatDpiLabel(300, 300) != "300 DPI")
	{
		throw new InvalidOperationException("ImageInspectionHelper label formatting failed.");
	}

	if (!ImageInspectionHelper.TryParseTargetDpi("300", out var parsedDpi, out var keepDpi) ||
		parsedDpi != 300 || keepDpi ||
		!ImageInspectionHelper.TryParseTargetDpi("Keep", out _, out var keepFlag) || !keepFlag ||
		ImageInspectionHelper.TryParseTargetDpi("10", out _, out _))
	{
		throw new InvalidOperationException("ImageInspectionHelper DPI parsing failed.");
	}

	var imgSummary = ImageInspectionHelper.BuildSummaryText(new[]
	{
		new DockerImageItem { PageIndex = 1, StaticId = 1, Name = "Hero", ResolutionX = 72, ResolutionY = 72, ModeCode = 4, ModeLabel = "RGB" },
		new DockerImageItem { PageIndex = 2, StaticId = 2, Name = "Logo", ResolutionX = 300, ResolutionY = 300, ModeCode = 5, ModeLabel = "CMYK" }
	});
	if (imgSummary != "2 img • 72–300 DPI • 1 CMYK, 1 RGB")
	{
		throw new InvalidOperationException($"Unexpected image summary: {imgSummary}");
	}

	// 27. Single-line Inline Key-Value PrefixText + Full-Width Center Preservation Test
	var singleInlineInput = new IdCardPageAnalysisInput
	{
		DocumentName = "InviteCard",
		PageIndex = 1,
		PageWidthMm = 90.0,
		PageHeightMm = 130.0
	};
	singleInlineInput.TextShapes.Add(new IdCardTextShapeInput
	{
		StaticId = 101,
		Text = "City : Indore",
		Font = "Arial",
		SizePt = 11.0,
		Alignment = "center",
		XMm = 20.0,
		YMm = 30.0,
		WidthMm = 50.0,
		HeightMm = 5.0
	});
	var singleInlinePlan = IdCardTemplateAnalyzer.AnalyzePage(singleInlineInput);
	if (singleInlinePlan.DynamicFields.Count != 1 ||
		singleInlinePlan.DynamicFields[0].Placeholder != "@City" ||
		singleInlinePlan.DynamicFields[0].PrefixText != "City : " ||
		Math.Abs(singleInlinePlan.DynamicFields[0].XMm - 20.0) > 0.01 ||
		Math.Abs(singleInlinePlan.DynamicFields[0].WidthMm - 50.0) > 0.01 ||
		!IdCardTemplateAnalyzer.BuildPrintFlowTemplateJson(singleInlinePlan).Contains("\"prefixText\": \"City : \""))
	{
		throw new InvalidOperationException("Single-line inline PrefixText + full-width preservation test failed.");
	}

	IdCardTemplateAnalyzer.NormalizePlaceholderFromLabel("नगर", out var hindiCityKey, out _);
	if (hindiCityKey != "city")
	{
		throw new InvalidOperationException("Hindi label normalization failed for 'नगर'.");
	}

	// 28. Manual Selection Partial Text Tool & Inline Key-Value Split Tests
	if (!IdCardTemplateAnalyzer.SplitManualSelectionInlinePrefix("नगर : अहमदाबाद", 6, 8, out var p1Prefix, out var p1Label, out var p1Val, out var p1Line, out var p1Cnt) ||
		p1Prefix != "नगर : " || p1Label != "नगर" || p1Val != "अहमदाबाद" || p1Line != 0 || p1Cnt != 1)
	{
		throw new InvalidOperationException("Partial Text Tool selection split failed for 'नगर : अहमदाबाद'.");
	}
	if (!IdCardTemplateAnalyzer.SplitManualSelectionInlinePrefix("नगर : अहमदाबाद", null, null, out var p2Prefix, out var p2Label, out var p2Val, out _, out _) ||
		p2Prefix != "नगर : " || p2Label != "नगर" || p2Val != "अहमदाबाद")
	{
		throw new InvalidOperationException("Whole-shape inline split failed for 'नगर : अहमदाबाद'.");
	}
	if (!IdCardTemplateAnalyzer.SplitManualSelectionInlinePrefix("गुरु भक्त\nनगर : अहमदाबाद", 16, 8, out var p3Prefix, out var p3Label, out var p3Val, out var p3Line, out var p3Cnt) ||
		p3Prefix != "नगर : " || p3Label != "नगर" || p3Val != "अहमदाबाद" || p3Line != 1 || p3Cnt != 2)
	{
		throw new InvalidOperationException("Multi-line partial Text Tool split failed.");
	}

	// 29. Legacy KrutiDev/Abbasi Yamini % Separator + Trailing CR + Middle Selection SuffixText Tests
	if (!IdCardTemplateAnalyzer.SplitManualSelectionInline(" uxj % vgenkckn\r", null, null, out var kdPrefix, out var kdSuffix, out var kdLabel, out var kdVal, out _, out var kdLines) ||
		kdLines != 1 || kdPrefix != " uxj % " || !string.IsNullOrEmpty(kdSuffix) || kdLabel != "uxj" || kdVal != "vgenkckn")
	{
		throw new InvalidOperationException("KrutiDev/Abbasi '%'-separator + trailing CR split failed.");
	}
	IdCardTemplateAnalyzer.NormalizePlaceholderFromLabel("uxj", out var kdCityKey, out _);
	if (kdCityKey != "city")
	{
		throw new InvalidOperationException("KrutiDev 'uxj' city key normalization failed.");
	}
	if (!IdCardTemplateAnalyzer.SplitManualSelectionInline("श्री अक्षय जैन जी\r", 5, 10, out var midPrefix, out var midSuffix, out _, out var midVal, out _, out var midLines) ||
		midLines != 1 || midPrefix != "श्री " || midSuffix != " जी" || midVal != "अक्षय जैन")
	{
		throw new InvalidOperationException("Middle partial selection Prefix/Suffix split failed.");
	}

	// 30. Age Unit Auto-Suffix ("आयु : 29 वर्ष") + Text Outline JSON Export Tests
	var ageCard = new IdCardPageAnalysisInput { DocumentName = "AgeOutline", PageIndex = 1, PageWidthMm = 90.0, PageHeightMm = 130.0 };
	ageCard.TextShapes.Add(new IdCardTextShapeInput
	{
		StaticId = 201,
		Text = "आयु : 29 वर्ष",
		Font = "Nirmala UI",
		SizePt = 12.0,
		ColorHex = "#660022",
		OutlineWidthMm = 0.45,
		OutlineColorHex = "#FFFFFF",
		OutlineBehindFill = true,
		OutlineScaleWithObject = true,
		XMm = 10.0,
		YMm = 40.0,
		WidthMm = 60.0,
		HeightMm = 6.0
	});
	var agePlan = IdCardTemplateAnalyzer.AnalyzePage(ageCard);
	if (agePlan.DynamicFields.Count != 1 ||
		agePlan.DynamicFields[0].Placeholder != "@Age" ||
		agePlan.DynamicFields[0].PrefixText != "आयु : " ||
		agePlan.DynamicFields[0].SuffixText != " वर्ष" ||
		agePlan.DynamicFields[0].SampleValue != "29")
	{
		throw new InvalidOperationException("Age unit Prefix/Suffix split failed.");
	}
	var ageJson = IdCardTemplateAnalyzer.BuildPrintFlowTemplateJson(agePlan);
	if (!ageJson.Contains("\"suffixText\": \" वर्ष\"") ||
		!ageJson.Contains("\"outlineWidthMm\": 0.450") ||
		!ageJson.Contains("\"outlineColor\": \"#FFFFFF\"") ||
		!ageJson.Contains("\"outlineBehindFill\": true"))
	{
		throw new InvalidOperationException("SuffixText or Outline JSON export failed.");
	}

	// 31. Exact BaselineYMm / AnchorXMm JSON + Multi-Line Full-Width Prefix Preservation Tests
	var mlCard = new IdCardPageAnalysisInput { DocumentName = "ExactPos", PageIndex = 1, PageWidthMm = 90.0, PageHeightMm = 130.0 };
	mlCard.TextShapes.Add(new IdCardTextShapeInput
	{
		StaticId = 301,
		Text = "आयु : 29 साल\rनगर : अहमदाबाद\rमो.नं.: 9876543210",
		Font = "Nirmala UI",
		SizePt = 11.0,
		XMm = 14.0,
		YMm = 50.0,
		WidthMm = 62.0,
		HeightMm = 18.0
	});
	var mlPlan = IdCardTemplateAnalyzer.AnalyzePage(mlCard);
	if (mlPlan.DynamicFields.Count != 3 ||
		mlPlan.DynamicFields[0].PrefixText != "आयु : " || mlPlan.DynamicFields[0].SuffixText != " साल" ||
		mlPlan.DynamicFields[1].PrefixText != "नगर : " || Math.Abs(mlPlan.DynamicFields[1].XMm - 14.0) > 0.01 ||
		mlPlan.DynamicFields[2].PrefixText != "मो.नं.: " || Math.Abs(mlPlan.DynamicFields[2].WidthMm - 62.0) > 0.01)
	{
		throw new InvalidOperationException("Multi-line full-width Prefix/Suffix preservation test failed.");
	}
	mlPlan.DynamicFields[0].AnchorXMm = 14.0;
	mlPlan.DynamicFields[0].BaselineYMm = 54.25;
	var mlJson = IdCardTemplateAnalyzer.BuildPrintFlowTemplateJson(mlPlan);
	if (!mlJson.Contains("\"anchorXMm\": 14.000") || !mlJson.Contains("\"baselineYMm\": 54.250"))
	{
		throw new InvalidOperationException("AnchorXMm / BaselineYMm JSON export failed.");
	}

	// 32. Mixed PrefixFont / SuffixFont JSON + TemplateDesignConfigStore Save/Load Round-Trip Tests
	var mixedFontItem = mlPlan.DynamicFields[0];
	mixedFontItem.PrefixFont = "Nirmala UI";
	mixedFontItem.PrefixSizePt = 11.0;
	mixedFontItem.Font = "Baskerville Old Face";
	mixedFontItem.SizePt = 12.0;
	mixedFontItem.SuffixFont = "Abbasi Yamini";
	mixedFontItem.SuffixSizePt = 15.0;
	var mixedJson = IdCardTemplateAnalyzer.BuildPrintFlowTemplateJson(mlPlan);
	if (!mixedJson.Contains("\"prefixFont\": \"Nirmala UI\"") ||
		!mixedJson.Contains("\"suffixFont\": \"Abbasi Yamini\"") ||
		!mixedJson.Contains("\"suffixSizePt\": 15.0"))
	{
		throw new InvalidOperationException("Mixed PrefixFont / SuffixFont JSON export failed.");
	}

	var cfgDir = Path.Combine(tempRoot, "design-configs");
	var dKey = TemplateDesignConfigStore.BuildDesignKey(@"D:\D\2_For Print\Guru Bakta Cards Yuva Teerth.cdr", "Guru Bakta Cards Yuva Teerth.cdr", 91.0, 131.0);
	var savedCfg = new SavedDesignConfig
	{
		DesignKey = dKey,
		DocumentName = "Guru Bakta Cards Yuva Teerth.cdr"
	};
	savedCfg.Pages["1"] = new SavedPageTemplateConfig
	{
		PageIndex = 1,
		DataPath = @"D:\D\2_For Print\yuva tirth yatra - Guru Bhakt.xlsx",
		AutoHindiFontMap = false,
		TextAlignOverride = "center",
		FieldOverrides = new List<SavedFieldOverride>
		{
			new SavedFieldOverride
			{
				ShapeStaticId = 9,
				InlineLineStart = 0,
				Placeholder = "@City",
				Key = "city",
				PrefixText = " uxj % ",
				SuffixText = "",
				Alignment = "center",
				Font = "Abbasi Yamini",
				SizePt = 15.0
			}
		},
		ColumnMappings = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
		{
			["field_1"] = "City",
			["field_2"] = "Name"
		}
	};
	if (!TemplateDesignConfigStore.Save(savedCfg, cfgDir))
	{
		throw new InvalidOperationException("TemplateDesignConfigStore.Save failed.");
	}
	var loadedCfg = TemplateDesignConfigStore.Load(dKey, cfgDir);
	if (loadedCfg == null ||
		!loadedCfg.Pages.TryGetValue("1", out var p1Cfg) ||
		p1Cfg.AutoHindiFontMap != false ||
		p1Cfg.TextAlignOverride != "center" ||
		p1Cfg.FieldOverrides.Count != 1 ||
		p1Cfg.FieldOverrides[0].PrefixText != " uxj % " ||
		p1Cfg.ColumnMappings["field_1"] != "City")
	{
		throw new InvalidOperationException("TemplateDesignConfigStore.Load round-trip mismatch.");
	}

	// 33. Stable Column Mapping Key Preservation & Merged Output Layer Detection Tests
	var fShape9 = new IdCardFieldPlanItem { Id = "field_1", ShapeStaticId = 9, InlineLineStart = 0, Placeholder = "@City" };
	var fShape12 = new IdCardFieldPlanItem { Id = "field_2", ShapeStaticId = 12, InlineLineStart = 0, Placeholder = "@Name" };
	if (IdCardTemplateAnalyzer.GetStableColumnKey(fShape9) != "shape:9:0" ||
		IdCardTemplateAnalyzer.GetStableColumnKey(fShape12) != "shape:12:0")
	{
		throw new InvalidOperationException("GetStableColumnKey mismatch.");
	}

	var choices = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
	{
		["shape:9:0"] = "Nagar",
		["field_2"] = "(Skip)"
	};
	var headersList = new[] { "FullName", "Nagar", "Mobile" };

	// Even when sequential field.Id shifts from field_1 to field_3 after inserting/reordering fields, shape:9:0 keeps "Nagar"!
	fShape9.Id = "field_3";
	if (!IdCardTemplateAnalyzer.TryResolveSavedColumnChoice(fShape9, choices, headersList, "(Skip)", out var resolvedNagar, out var migratedNagar) ||
		resolvedNagar != "Nagar" || migratedNagar)
	{
		throw new InvalidOperationException("Stable column key should preserve choice across field_N renumbering.");
	}

	// Legacy key field_2 migrates cleanly to shape:12:0 including explicit "(Skip)".
	if (!IdCardTemplateAnalyzer.TryResolveSavedColumnChoice(fShape12, choices, headersList, "(Skip)", out var resolvedSkip, out var migratedSkip) ||
		resolvedSkip != "(Skip)" || !migratedSkip)
	{
		throw new InvalidOperationException("Legacy key migration for (Skip) failed.");
	}

	if (!IdCardTemplateAnalyzer.IsMergedOutputLayerNames(new[] { "Guides", "Background", "Merged Fields" }) ||
		IdCardTemplateAnalyzer.IsMergedOutputLayerNames(new[] { "Layer 1" }))
	{
		throw new InvalidOperationException("IsMergedOutputLayerNames detection failed.");
	}
}
finally
{
	if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, true);
}

Console.WriteLine("All CorelMate.Tests passed successfully.");
CorelMate.Tests.HindiConverterTests.RunAll();

static void AddEntry(ZipArchive archive, string name, string content)
{
	using (var writer = new StreamWriter(archive.CreateEntry(name).Open(), new UTF8Encoding(false))) writer.Write(content);
}
