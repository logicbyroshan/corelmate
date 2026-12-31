using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Xml;

namespace CorelMate.Core;

public static class CorelWorkspacePatcher
{
    public const string DockerGuid = "{A63F9C4C-64A3-4E91-9AC9-3A15C783D5D7}";
    public const string DockerClassName = "CorelMate.UI.CorelMatePanel";
    public const string DockerHostedItemGuid = "eaa2648a-69d1-46dd-8527-9cd9a00c467f";

    // Dedicated CorelDRAW right-side native WPF Dockers
    public const string HindiDockerGuid = "{A63F9C4C-64A3-4E91-9AC9-3A15C783D5E4}";
    public const string HindiDockerClassName = "CorelMate.UI.HindiDockerPanel";
    public const string HindiDockerHostedItemGuid = "eaa2648a-69d1-46dd-8527-9cd9a00c4680";

    public const string IdCardDockerGuid = "{A63F9C4C-64A3-4E91-9AC9-3A15C783D5E5}";
    public const string IdCardDockerClassName = "CorelMate.UI.IdCardDockerPanel";
    public const string IdCardDockerHostedItemGuid = "eaa2648a-69d1-46dd-8527-9cd9a00c4681";

    public const string FontsDockerGuid = "{A63F9C4C-64A3-4E91-9AC9-3A15C783D5E6}";
    public const string FontsDockerClassName = "CorelMate.UI.FontsDockerPanel";
    public const string FontsDockerHostedItemGuid = "eaa2648a-69d1-46dd-8527-9cd9a00c4682";

    public const string ToolsDockerGuid = "{A63F9C4C-64A3-4E91-9AC9-3A15C783D5E7}";
    public const string ToolsDockerClassName = "CorelMate.UI.ToolsDockerPanel";
    public const string ToolsDockerHostedItemGuid = "eaa2648a-69d1-46dd-8527-9cd9a00c4683";

    public const string MenuBarGuid = "f3016f3c-2847-4557-b61a-a2d05319cf18";
    public const string CorelMateMenuFlyoutGuid = "a63f9c4c-4e91-menu-9ac9-3a15c783d5d7";
    public const string CorelMateCommandBarGuid = "a63f9c4c-cbef-4276-b686-adb4f77c80d6";

    // Legacy Item GUIDs (retained for binary/library compatibility)
    public const string ItemShowDockerGuid        = "a63f9c4c-item-dock-9ac9-3a15c783d5d4";
    public const string ItemConvertPageCurvesGuid = "a63f9c4c-cmd-cpage-3a15c783d5d1";
    public const string ItemConvertAllCurvesGuid  = "a63f9c4c-cmd-callp-3a15c783d5d2";
    public const string ItemConvertSelCurvesGuid  = "a63f9c4c-cmd-csele-3a15c783d5d3";
    public const string ItemInspectorGuid         = "a63f9c4c-item-inspect-9ac9-3a15c783d5d5";
    public const string ItemBadgesGuid            = "a63f9c4c-item-badge-9ac9-3a15c783d5d6";
    public const string ItemAboutGuid             = "a63f9c4c-item-about-9ac9-3a15c783d5d7";

    // Direct Single-Word Menu Commands & Native Docker Toggles under CorelMate
    public const string CmdCurvesModalGuid          = "a63f9c4c-cmd-mcurv-3a15c783d5e1";
    public const string CmdExportModalGuid          = "a63f9c4c-cmd-mexpo-3a15c783d5e2";
    public const string CmdColorModalGuid           = "a63f9c4c-cmd-mcolr-3a15c783d5e3";
    public const string CmdHindiConverterModalGuid  = "a63f9c4c-cmd-mhind-3a15c783d5e4";
    public const string CmdIdCardDockerGuid         = "a63f9c4c-cmd-midcd-3a15c783d5e5";
    public const string CmdFontsDockerGuid          = "a63f9c4c-cmd-mfont-3a15c783d5e6";
    public const string CmdToolsDockerGuid          = "a63f9c4c-cmd-mtool-3a15c783d5e7";

    // Legacy Feature 1: Curves (retained for compatibility & cleanup)
    public const string FlyoutCurvesGuid        = "a63f9c4c-flyout-curves-3a15c783d5d1";
    public const string CBarCurvesGuid          = "a63f9c4c-cbar-curves-3a15c783d5d1";
    public const string CmdCurveCurrentPageGuid = "a63f9c4c-cmd-cpage-3a15c783d5d1";
    public const string CmdCurveAllPagesGuid    = "a63f9c4c-cmd-callp-3a15c783d5d2";
    public const string CmdCurveSelectionGuid   = "a63f9c4c-cmd-csele-3a15c783d5d3";

    // Legacy Feature 2: Export (retained for compatibility & cleanup)
    public const string FlyoutExportGuid        = "a63f9c4c-flyout-export-3a15c783d5d2";
    public const string CBarExportGuid          = "a63f9c4c-cbar-export-3a15c783d5d2";
    public const string CmdExportIdCardGuid     = "a63f9c4c-cmd-eidcd-3a15c783d5d4";
    public const string CmdExportPrintGuid      = "a63f9c4c-cmd-eprnt-3a15c783d5d5";

    // Legacy Feature 3: Color (retained for compatibility & cleanup)
    public const string FlyoutColorGuid         = "a63f9c4c-flyout-color-3a15c783d5d3";
    public const string CBarColorGuid           = "a63f9c4c-cbar-color-3a15c783d5d3";
    public const string CmdColorCmykGuid        = "a63f9c4c-cmd-ccmyk-3a15c783d5d6";
    public const string CmdColorRgbGuid         = "a63f9c4c-cmd-crgbb-3a15c783d5d7";

    // Macro Category GUID in CorelDRAW
    public const string MacroCategoryGuid = "2cc24a3e-fe24-4708-9a74-9c75406eebcd";

    // CorelDRAW Workspace Menubar & DockHost GUIDs
    public const string ModeWelcomeGuid = "6d1d9e94-13f3-4517-a976-ba9154671db4";
    public const string ModeDocOpenGuid = "76d73481-9076-44c9-821c-52de9408cce2";
    public const string HelpItemGuid    = "71f8ffd6-46bd-43a3-8256-5412bc2d7741";
    public const string WindowMenuModeGuid = "6c91d5ab-d648-4364-96fb-3e71bcfaf70d";
    public const string RightDockTrayGuid = "bf2668a0-d25d-4eb8-97c6-c0f9fe6e7516";
    public const string DockersListCommandBarGuid = "3eaa9bbe-28fd-4672-9128-02974ee96332";
    public const string SeparatorItemGuid = "266435b4-6e53-460f-9fa7-f45be187d400";

    public static void PatchWorkspaceXml(XmlDocument xml, string uiAssemblyPath)
    {
        if (xml == null) throw new ArgumentNullException(nameof(xml));

        // 1. Clean up superseded combined Docker and retired Fonts Docker; register dedicated Hindi & IDCard Dockers
        foreach (var retiredGuid in new[] { DockerGuid, FontsDockerGuid })
        {
            var retiredDockerNode = xml.SelectSingleNode($"//dockers/dockerData[@guid='{retiredGuid}']");
            retiredDockerNode?.ParentNode?.RemoveChild(retiredDockerNode);

            var retiredTrayDocker = xml.SelectSingleNode($"//viewHost[@guid='{RightDockTrayGuid}']/dockerData[@guidRef='{retiredGuid}']");
            retiredTrayDocker?.ParentNode?.RemoveChild(retiredTrayDocker);
        }

        foreach (var retiredMenuItem in new[] { ItemShowDockerGuid, CmdFontsDockerGuid })
        {
            var winDockerItem = xml.SelectSingleNode($"//modeData[@guid='{WindowMenuModeGuid}']/item[@guidRef='{retiredMenuItem}']");
            winDockerItem?.ParentNode?.RemoveChild(winDockerItem);
        }

        var dockersNode = xml.SelectSingleNode("//dockers") as XmlElement;
        if (dockersNode == null)
        {
            dockersNode = xml.CreateElement("dockers");
            xml.DocumentElement?.AppendChild(dockersNode);
        }

        if (dockersNode != null)
        {
            EnsureDockerData(dockersNode, ToolsDockerGuid, "Tools", ToolsDockerHostedItemGuid);
            EnsureDockerData(dockersNode, IdCardDockerGuid, "Template", IdCardDockerHostedItemGuid);
            EnsureDockerData(dockersNode, HindiDockerGuid, "Hindi", HindiDockerHostedItemGuid);
        }

        // 2. Ensure <items> exists
        var itemsNode = xml.SelectSingleNode("//items") as XmlElement;
        if (itemsNode == null)
        {
            itemsNode = xml.CreateElement("items");
            xml.DocumentElement?.AppendChild(itemsNode);
        }

        if (itemsNode != null)
        {
            // Remove all legacy docker, obsolete menu items, and superseded modal/submenu items
            string[] legacyItemGuids = {
                DockerHostedItemGuid,
                FontsDockerHostedItemGuid,
                CmdFontsDockerGuid,
                CmdCurvesModalGuid,
                CmdExportModalGuid,
                CmdColorModalGuid,
                ItemShowDockerGuid,
                "a63f9c4c-item-page-9ac9-3a15c783d5d1",
                "a63f9c4c-item-pall-9ac9-3a15c783d5d2",
                "a63f9c4c-item-psel-9ac9-3a15c783d5d3",
                "a63f9c4c-item-inspect-9ac9-3a15c783d5d5",
                "a63f9c4c-item-badge-9ac9-3a15c783d5d6",
                "a63f9c4c-item-about-9ac9-3a15c783d5d7",
                FlyoutCurvesGuid,
                FlyoutExportGuid,
                FlyoutColorGuid,
                CmdCurveCurrentPageGuid,
                CmdCurveAllPagesGuid,
                CmdCurveSelectionGuid,
                CmdExportIdCardGuid,
                CmdExportPrintGuid,
                CmdColorCmykGuid,
                CmdColorRgbGuid
            };
            foreach (var legId in legacyItemGuids)
            {
                var oldNode = itemsNode.SelectSingleNode($"itemData[@guid='{legId}']");
                oldNode?.ParentNode?.RemoveChild(oldNode);
            }

            // Purge any auto-generated or temp-path wpfhost entries for CorelMate.UI.* before writing canonical items
            var staleWpfNodes = itemsNode.SelectNodes("itemData[@type='wpfhost']");
            if (staleWpfNodes != null)
            {
                foreach (XmlNode node in staleWpfNodes)
                {
                    if (node is not XmlElement el) continue;
                    var ht = el.GetAttribute("hostedType");
                    if (ht.IndexOf(",CorelMate.UI.", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        el.ParentNode?.RemoveChild(el);
                    }
                }
            }

            if (!string.IsNullOrWhiteSpace(uiAssemblyPath))
            {
                EnsureItemData(itemsNode, ToolsDockerHostedItemGuid, new Dictionary<string, string>
                {
                    ["type"] = "wpfhost",
                    ["hostedType"] = $"{uiAssemblyPath},{ToolsDockerClassName}"
                });

                EnsureItemData(itemsNode, IdCardDockerHostedItemGuid, new Dictionary<string, string>
                {
                    ["type"] = "wpfhost",
                    ["hostedType"] = $"{uiAssemblyPath},{IdCardDockerClassName}"
                });

                EnsureItemData(itemsNode, HindiDockerHostedItemGuid, new Dictionary<string, string>
                {
                    ["type"] = "wpfhost",
                    ["hostedType"] = $"{uiAssemblyPath},{HindiDockerClassName}"
                });
            }

            // Master CorelMate flyout item (on Main Navbar, text-only)
            EnsureItemData(itemsNode, CorelMateMenuFlyoutGuid, new Dictionary<string, string>
            {
                ["type"] = "flyout",
                ["flyoutBarRef"] = CorelMateCommandBarGuid,
                ["userCaption"] = "CorelMate",
                ["userToolTip"] = "CorelMate Productivity Suite",
                ["userCreated"] = "true"
            });

            // Clean single-word text-only native Docker toggles
            EnsureItemData(itemsNode, CmdToolsDockerGuid, new Dictionary<string, string>
            {
                ["type"] = "checkButton",
                ["check"] = $"*Docker('{ToolsDockerGuid}')",
                ["userCaption"] = "Tools",
                ["userToolTip"] = "Toggle Curves, Export, Color, Copy, Images & Split Docker"
            });

            EnsureItemData(itemsNode, CmdIdCardDockerGuid, new Dictionary<string, string>
            {
                ["type"] = "checkButton",
                ["check"] = $"*Docker('{IdCardDockerGuid}')",
                ["userCaption"] = "Template",
                ["userToolTip"] = "Toggle Template Fields & Print Merge Docker"
            });

            EnsureItemData(itemsNode, CmdHindiConverterModalGuid, new Dictionary<string, string>
            {
                ["type"] = "checkButton",
                ["check"] = $"*Docker('{HindiDockerGuid}')",
                ["userCaption"] = "Hindi",
                ["userToolTip"] = "Toggle Hindi Text Converter Docker"
            });
        }

        // 3. Ensure <commandBars> exists and build clean 3-item single-word CorelMate Docker menu
        var cbs = xml.SelectSingleNode("//commandBars") as XmlElement;
        if (cbs == null)
        {
            cbs = xml.CreateElement("commandBars");
            xml.DocumentElement?.AppendChild(cbs);
        }

        if (cbs != null)
        {
            // Remove superseded nested flyout command bars
            string[] legacyCommandBars = { CBarCurvesGuid, CBarExportGuid, CBarColorGuid };
            foreach (var oldCbGuid in legacyCommandBars)
            {
                var oldCb = cbs.SelectSingleNode($"commandBarData[@guid='{oldCbGuid}']");
                oldCb?.ParentNode?.RemoveChild(oldCb);
            }

            // Master CorelMate command bar with 3 single-word Docker toggles
            EnsureCommandBarMenu(cbs, CorelMateCommandBarGuid, "CorelMate", new[]
            {
                CmdToolsDockerGuid,
                CmdIdCardDockerGuid,
                CmdHindiConverterModalGuid
            });
        }

        // 4. Inject single 'CorelMate' menu into Navigation Bar BEFORE Help across all menubar modes (v19-v28)
        string[] separateFlyouts = { FlyoutCurvesGuid, FlyoutExportGuid, FlyoutColorGuid };
        var modeNodes = xml.SelectNodes($"//commandBarData[@guid='{MenuBarGuid}']/menubar/modeData");
        var processedModes = new HashSet<XmlElement>();
        if (modeNodes != null)
        {
            foreach (XmlNode n in modeNodes)
            {
                if (n is XmlElement el) processedModes.Add(el);
            }
        }
        foreach (var mGuid in new[] { ModeWelcomeGuid, ModeDocOpenGuid })
        {
            if (xml.SelectSingleNode($"//commandBarData[@guid='{MenuBarGuid}']/menubar/modeData[@guid='{mGuid}']") is XmlElement el)
            {
                processedModes.Add(el);
            }
        }

        foreach (var modeNode in processedModes)
        {
            // Remove individual flyouts if previously added to main menubar
            foreach (var sepId in separateFlyouts)
            {
                var sepNode = modeNode.SelectSingleNode($"item[@guidRef='{sepId}']");
                sepNode?.ParentNode?.RemoveChild(sepNode);
            }

            // Remove existing CorelMate item so we re-insert cleanly before Help
            var existingMaster = modeNode.SelectSingleNode($"item[@guidRef='{CorelMateMenuFlyoutGuid}']");
            existingMaster?.ParentNode?.RemoveChild(existingMaster);

            var newMaster = xml.CreateElement("item");
            newMaster.SetAttribute("guidRef", CorelMateMenuFlyoutGuid);

            // Find Help item to insert BEFORE it
            var helpNode = modeNode.SelectSingleNode($"item[@guidRef='{HelpItemGuid}']");
            if (helpNode != null)
            {
                modeNode.InsertBefore(newMaster, helpNode);
            }
            else
            {
                modeNode.AppendChild(newMaster);
            }
        }

        // 5. Register active Dockers in Window menu and right-side Docker tray strip
        var winMode = xml.SelectSingleNode($"//modeData[@guid='{WindowMenuModeGuid}']") as XmlElement;
        if (winMode != null)
        {
            EnsureMenuItemRef(winMode, CmdToolsDockerGuid);
            EnsureMenuItemRef(winMode, CmdIdCardDockerGuid);
            EnsureMenuItemRef(winMode, CmdHindiConverterModalGuid);
        }

        var tray = xml.SelectSingleNode($"//viewHost[@guid='{RightDockTrayGuid}']") as XmlElement;
        if (tray != null)
        {
            EnsureTrayDockerRef(tray, ToolsDockerGuid);
            EnsureTrayDockerRef(tray, IdCardDockerGuid);
            EnsureTrayDockerRef(tray, HindiDockerGuid);
        }

        // 6. Append a divider and our Dockers (Tools, IDCard, Hindi) at the end of the right-tray '+' Dockers list
        var dockersMenu = xml.SelectSingleNode($"//commandBars/commandBarData[@guid='{DockersListCommandBarGuid}']/menu") as XmlElement;
        if (dockersMenu != null)
        {
            AppendDockersMenuItems(dockersMenu, CmdToolsDockerGuid, CmdIdCardDockerGuid, CmdHindiConverterModalGuid);
        }
    }

    private static void EnsureCommandBarMenu(XmlElement commandBarsNode, string guid, string name, string[] itemGuids)
    {
        var cbNode = commandBarsNode.SelectSingleNode($"commandBarData[@guid='{guid}']") as XmlElement;
        if (cbNode == null)
        {
            cbNode = commandBarsNode.OwnerDocument.CreateElement("commandBarData");
            cbNode.SetAttribute("guid", guid);
            cbNode.SetAttribute("type", "menu");
            cbNode.SetAttribute("nonLocalizableName", name);
            cbNode.SetAttribute("flyout", "true");
            commandBarsNode.AppendChild(cbNode);
        }

        var menuNode = cbNode.SelectSingleNode("menu") as XmlElement;
        if (menuNode == null)
        {
            menuNode = cbNode.OwnerDocument.CreateElement("menu");
            cbNode.AppendChild(menuNode);
        }

        // Rebuild items in correct order
        menuNode.RemoveAll();
        foreach (var id in itemGuids)
        {
            var it = cbNode.OwnerDocument.CreateElement("item");
            it.SetAttribute("guidRef", id);
            menuNode.AppendChild(it);
        }
    }

    private static void EnsureItemData(XmlElement parent, string guid, Dictionary<string, string> attrs, string? iconBase64 = null)
    {
        var item = parent.SelectSingleNode($"itemData[@guid='{guid}']") as XmlElement;
        if (item == null)
        {
            item = parent.OwnerDocument.CreateElement("itemData");
            item.SetAttribute("guid", guid);
            parent.AppendChild(item);
        }
        foreach (var kvp in attrs)
        {
            item.SetAttribute(kvp.Key, kvp.Value);
        }

        if (!attrs.ContainsKey("type"))
        {
            item.RemoveAttribute("type");
        }
        if (!attrs.ContainsKey("check"))
        {
            item.RemoveAttribute("check");
        }
        if (!attrs.ContainsKey("dynamicCommand"))
        {
            item.RemoveAttribute("dynamicCommand");
        }
        if (!attrs.ContainsKey("dynamicCategory"))
        {
            item.RemoveAttribute("dynamicCategory");
        }

        // Clean text-only menu: suppress icons unless explicit wpfhost item
        if (!string.IsNullOrEmpty(iconBase64))
        {
            item.RemoveAttribute("noBmpOnMenu");
            var bmpNode = item.SelectSingleNode("userSmallBitmap") as XmlElement;
            if (bmpNode == null)
            {
                bmpNode = item.OwnerDocument.CreateElement("userSmallBitmap");
                item.AppendChild(bmpNode);
            }
            bmpNode.SetAttribute("xmlns:dt", "urn:schemas-microsoft-com:datatypes");
            bmpNode.SetAttribute("dt", "urn:schemas-microsoft-com:datatypes", "bin.base64");
            bmpNode.InnerText = iconBase64!;
        }
        else if (!attrs.TryGetValue("type", out var itemType) || itemType != "wpfhost")
        {
            item.SetAttribute("noBmpOnMenu", "true");
            var existingBmp = item.SelectSingleNode("userSmallBitmap");
            existingBmp?.ParentNode?.RemoveChild(existingBmp);
        }
    }

    private static void EnsureDockerData(XmlElement dockersNode, string guid, string caption, string hostedItemGuid)
    {
        var dockerNode = dockersNode.SelectSingleNode($"dockerData[@guid='{guid}']") as XmlElement;
        if (dockerNode == null)
        {
            dockerNode = dockersNode.OwnerDocument.CreateElement("dockerData");
            dockerNode.SetAttribute("guid", guid);
            dockersNode.AppendChild(dockerNode);
        }

        dockerNode.SetAttribute("userCaption", caption);
        dockerNode.SetAttribute("caption", caption);
        dockerNode.SetAttribute("dock", "fill");
        dockerNode.SetAttribute("focusStyle", "noThrow");

        var container = dockerNode.SelectSingleNode("container") as XmlElement;
        if (container == null)
        {
            container = dockersNode.OwnerDocument.CreateElement("container");
            dockerNode.AppendChild(container);
        }

        var hostedItem = container.SelectSingleNode($"item[@guidRef='{hostedItemGuid}']") as XmlElement;
        if (hostedItem == null)
        {
            container.RemoveAll();
            hostedItem = dockersNode.OwnerDocument.CreateElement("item");
            hostedItem.SetAttribute("dock", "fill");
            hostedItem.SetAttribute("guidRef", hostedItemGuid);
            container.AppendChild(hostedItem);
        }
    }

    private static void EnsureMenuItemRef(XmlElement modeNode, string itemGuid)
    {
        if (modeNode.SelectSingleNode($"item[@guidRef='{itemGuid}']") == null)
        {
            var it = modeNode.OwnerDocument.CreateElement("item");
            it.SetAttribute("guidRef", itemGuid);
            modeNode.AppendChild(it);
        }
    }

    private static void EnsureTrayDockerRef(XmlElement trayNode, string dockerGuid)
    {
        if (trayNode.SelectSingleNode($"dockerData[@guidRef='{dockerGuid}']") == null)
        {
            var dRef = trayNode.OwnerDocument.CreateElement("dockerData");
            dRef.SetAttribute("guidRef", dockerGuid);
            dRef.SetAttribute("category", "view+docker");
            trayNode.AppendChild(dRef);
        }
    }

    private static void AppendDockersMenuItems(XmlElement dockersMenu, params string[] dockerMenuItemGuids)
    {
        // Remove any prior insertions of our items (plus retired docker items) so ordering stays clean at bottom
        var removalSet = new HashSet<string>(dockerMenuItemGuids, StringComparer.OrdinalIgnoreCase)
        {
            ItemShowDockerGuid,
            CmdFontsDockerGuid
        };
        foreach (var g in removalSet)
        {
            var nodes = dockersMenu.SelectNodes($"item[@guidRef='{g}']");
            if (nodes == null) continue;
            foreach (XmlNode n in nodes)
            {
                n.ParentNode?.RemoveChild(n);
            }
        }

        // Trim any trailing separator before re-appending a clean single divider
        while (dockersMenu.LastChild is XmlElement lastEl &&
               lastEl.Name == "item" &&
               lastEl.GetAttribute("guidRef") == SeparatorItemGuid)
        {
            dockersMenu.RemoveChild(lastEl);
        }

        var doc = dockersMenu.OwnerDocument;
        var sep = doc.CreateElement("item");
        sep.SetAttribute("guidRef", SeparatorItemGuid);
        dockersMenu.AppendChild(sep);

        foreach (var guidRef in dockerMenuItemGuids)
        {
            var item = doc.CreateElement("item");
            item.SetAttribute("guidRef", guidRef);
            dockersMenu.AppendChild(item);
        }
    }

    public static bool PatchWorkspaceArchive(string cdwsPath, string uiAssemblyPath, out string message)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(cdwsPath) || !File.Exists(cdwsPath))
            {
                message = $"Workspace file '{cdwsPath}' does not exist.";
                return false;
            }

            var xml = new XmlDocument();
            using (var zip = ZipFile.Open(cdwsPath, ZipArchiveMode.Update))
            {
                var entry = zip.GetEntry("content/workspace.xml");
                if (entry == null)
                {
                    message = $"Archive '{cdwsPath}' does not contain 'content/workspace.xml'.";
                    return false;
                }

                using (var stream = entry.Open())
                {
                    xml.Load(stream);
                }

                PatchWorkspaceXml(xml, uiAssemblyPath);

                entry.Delete();

                var newEntry = zip.CreateEntry("content/workspace.xml", CompressionLevel.Optimal);
                using (var stream = newEntry.Open())
                using (var writer = new StreamWriter(stream, Encoding.UTF8))
                {
                    xml.Save(writer);
                }
            }

            message = $"Successfully patched workspace '{cdwsPath}'.";
            return true;
        }
        catch (Exception ex)
        {
            message = $"Failed to patch workspace '{cdwsPath}': {ex.Message}";
            return false;
        }
    }

    public static bool IsDrawWorkspacePath(string cdwsPath)
    {
        if (string.IsNullOrWhiteSpace(cdwsPath)) return false;
        var wsDir = Path.GetDirectoryName(cdwsPath);
        if (string.IsNullOrWhiteSpace(wsDir)) return false;
        var parentName = Path.GetFileName(wsDir);
        var grandParentDir = Path.GetDirectoryName(wsDir);
        var grandParentName = grandParentDir != null ? Path.GetFileName(grandParentDir) : string.Empty;

        return string.Equals(parentName, "Workspace", StringComparison.OrdinalIgnoreCase) &&
               string.Equals(grandParentName, "Draw", StringComparison.OrdinalIgnoreCase);
    }

    public static string InspectWorkspaceArchive(string cdwsPath)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(cdwsPath) || !File.Exists(cdwsPath))
            {
                return "missing";
            }

            var xml = new XmlDocument();
            using (var zip = ZipFile.OpenRead(cdwsPath))
            {
                var entry = zip.GetEntry("content/workspace.xml");
                if (entry == null) return "no-workspace-xml";
                using var stream = entry.Open();
                xml.Load(stream);
            }

            var hasMenuBar = xml.SelectSingleNode($"//commandBarData[@guid='{MenuBarGuid}']/menubar") != null;
            var hasCorelMate = xml.SelectSingleNode($"//items/itemData[@guid='{CorelMateMenuFlyoutGuid}']") != null;
            var hasTools = xml.SelectSingleNode($"//dockers/dockerData[@guid='{ToolsDockerGuid}']") != null;
            var hasTemplate = xml.SelectSingleNode($"//dockers/dockerData[@guid='{IdCardDockerGuid}']") != null;
            var hasHindi = xml.SelectSingleNode($"//dockers/dockerData[@guid='{HindiDockerGuid}']") != null;
            return $"menubar={hasMenuBar}, menu={hasCorelMate}, tools={hasTools}, template={hasTemplate}, hindi={hasHindi}";
        }
        catch (Exception ex)
        {
            return $"error: {ex.Message}";
        }
    }

    public static bool PatchAllUserWorkspaces(string uiAssemblyPath, out string message)
    {
        try
        {
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            var corelRoot = Path.Combine(appData, "Corel");
            if (!Directory.Exists(corelRoot))
            {
                message = "Corel AppData directory not found.";
                return false;
            }

            var allCdwsFiles = Directory.GetFiles(corelRoot, "*.cdws", SearchOption.AllDirectories);
            var targetFiles = new List<string>();
            foreach (var file in allCdwsFiles)
            {
                if (IsDrawWorkspacePath(file))
                {
                    targetFiles.Add(file);
                }
            }

            if (targetFiles.Count == 0)
            {
                message = "No active Draw .cdws workspace files found in Corel AppData.";
                return false;
            }

            int count = 0;
            var sb = new StringBuilder();
            foreach (var file in targetFiles)
            {
                var resolvedUiPath = ResolveUiAssemblyPath(file, uiAssemblyPath);
                if (PatchWorkspaceArchive(file, resolvedUiPath, out var patchMsg))
                {
                    count++;
                    sb.AppendLine(patchMsg);
                }
            }

            message = $"Patched {count} workspace file(s).\n{sb}";
            return count > 0;
        }
        catch (Exception ex)
        {
            message = $"Error during workspace scanning: {ex.Message}";
            return false;
        }
    }

    private static string ResolveUiAssemblyPath(string cdwsPath, string explicitUiAssemblyPath)
    {
        if (!string.IsNullOrWhiteSpace(explicitUiAssemblyPath) && File.Exists(explicitUiAssemblyPath))
        {
            return explicitUiAssemblyPath;
        }

        // cdws sits in ...\Draw\Workspace\_default.cdws -> look beside it in ...\Draw\Addons\CorelMate\CorelMate.UI.dll
        var wsDir = Path.GetDirectoryName(cdwsPath);
        var drawDir = wsDir != null ? Path.GetDirectoryName(wsDir) : null;
        if (!string.IsNullOrWhiteSpace(drawDir))
        {
            var addonUi = Path.Combine(drawDir!, "Addons", "CorelMate", "CorelMate.UI.dll");
            if (File.Exists(addonUi))
            {
                return addonUi;
            }
        }

        var localUi = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "CorelMate.UI.dll");
        if (File.Exists(localUi))
        {
            return localUi;
        }

        return !string.IsNullOrWhiteSpace(explicitUiAssemblyPath)
            ? explicitUiAssemblyPath
            : (!string.IsNullOrWhiteSpace(drawDir)
                ? Path.Combine(drawDir!, "Addons", "CorelMate", "CorelMate.UI.dll")
                : string.Empty);
    }

    public static string GenerateUserDrawXslt() => GenerateUserDrawXslt(null);

    public static string GenerateUserDrawXslt(string? uiAssemblyPath)
    {
        var hasUiPath = !string.IsNullOrWhiteSpace(uiAssemblyPath);
        var escapedUiPath = hasUiPath ? System.Security.SecurityElement.Escape(uiAssemblyPath!.Trim()) : string.Empty;

        var dockersSection = hasUiPath
            ? $@"
  <!-- Ensure Tools, IDCard, and Hindi WPF Dockers exist even on fresh/unpatched workspaces (v19-v28) -->
  <xsl:template match=""uiConfig/dockers"">
    <xsl:copy>
      <xsl:apply-templates select=""node()|@*""/>
      <xsl:if test=""not(./dockerData[@guid='{ToolsDockerGuid}'])"">
        <dockerData guid=""{ToolsDockerGuid}"" userCaption=""Tools"" caption=""Tools"" dock=""fill"" focusStyle=""noThrow"">
          <container><item dock=""fill"" guidRef=""{ToolsDockerHostedItemGuid}""/></container>
        </dockerData>
      </xsl:if>
      <xsl:if test=""not(./dockerData[@guid='{IdCardDockerGuid}'])"">
        <dockerData guid=""{IdCardDockerGuid}"" userCaption=""Template"" caption=""Template"" dock=""fill"" focusStyle=""noThrow"">
          <container><item dock=""fill"" guidRef=""{IdCardDockerHostedItemGuid}""/></container>
        </dockerData>
      </xsl:if>
      <xsl:if test=""not(./dockerData[@guid='{HindiDockerGuid}'])"">
        <dockerData guid=""{HindiDockerGuid}"" userCaption=""Hindi"" caption=""Hindi"" dock=""fill"" focusStyle=""noThrow"">
          <container><item dock=""fill"" guidRef=""{HindiDockerHostedItemGuid}""/></container>
        </dockerData>
      </xsl:if>
    </xsl:copy>
  </xsl:template>

  <xsl:template match=""//viewHost[@guid='{RightDockTrayGuid}']"">
    <xsl:copy>
      <xsl:apply-templates select=""node()|@*""/>
      <xsl:if test=""not(./dockerData[@guidRef='{ToolsDockerGuid}'])"">
        <dockerData guidRef=""{ToolsDockerGuid}"" category=""view+docker""/>
      </xsl:if>
      <xsl:if test=""not(./dockerData[@guidRef='{IdCardDockerGuid}'])"">
        <dockerData guidRef=""{IdCardDockerGuid}"" category=""view+docker""/>
      </xsl:if>
      <xsl:if test=""not(./dockerData[@guidRef='{HindiDockerGuid}'])"">
        <dockerData guidRef=""{HindiDockerGuid}"" category=""view+docker""/>
      </xsl:if>
    </xsl:copy>
  </xsl:template>"
            : string.Empty;

        var wpfHostItems = hasUiPath
            ? $@"
      <xsl:if test=""not(./itemData[@guid='{ToolsDockerHostedItemGuid}'])"">
        <itemData guid=""{ToolsDockerHostedItemGuid}"" type=""wpfhost"" hostedType=""{escapedUiPath},{ToolsDockerClassName}""/>
      </xsl:if>
      <xsl:if test=""not(./itemData[@guid='{IdCardDockerHostedItemGuid}'])"">
        <itemData guid=""{IdCardDockerHostedItemGuid}"" type=""wpfhost"" hostedType=""{escapedUiPath},{IdCardDockerClassName}""/>
      </xsl:if>
      <xsl:if test=""not(./itemData[@guid='{HindiDockerHostedItemGuid}'])"">
        <itemData guid=""{HindiDockerHostedItemGuid}"" type=""wpfhost"" hostedType=""{escapedUiPath},{HindiDockerClassName}""/>
      </xsl:if>"
            : string.Empty;

        return $@"<?xml version=""1.0""?>
<xsl:stylesheet version=""1.0""
    xmlns:xsl=""http://www.w3.org/1999/XSL/Transform""
    xmlns:frmwrk=""Corel Framework Data""
    exclude-result-prefixes=""frmwrk"">
  <xsl:output method=""xml"" encoding=""UTF-8"" indent=""yes""/>

  <frmwrk:uiconfig>
    <frmwrk:applicationInfo name=""CorelDRAW"" framework=""CorelDRAW"" userConfiguration=""true"" />
  </frmwrk:uiconfig>

  <!-- Identity template: copy everything untouched -->
  <xsl:template match=""node()|@*"">
    <xsl:copy>
      <xsl:apply-templates select=""node()|@*""/>
    </xsl:copy>
  </xsl:template>

  <!-- Remove legacy CorelMate & retired Fonts docker registrations and superseded nested flyouts -->
  <xsl:template match=""uiConfig/dockers/dockerData[@guid='{{A63F9C4C-64A3-4E91-9AC9-3A15C783D5D7}}']""/>
  <xsl:template match=""//dockerData[@guidRef='{{A63F9C4C-64A3-4E91-9AC9-3A15C783D5D7}}']""/>
  <xsl:template match=""uiConfig/dockers/dockerData[@guid='{{A63F9C4C-64A3-4E91-9AC9-3A15C783D5E6}}']""/>
  <xsl:template match=""//dockerData[@guidRef='{{A63F9C4C-64A3-4E91-9AC9-3A15C783D5E6}}']""/>
  <xsl:template match=""//item[@guidRef='a63f9c4c-item-dock-9ac9-3a15c783d5d4']""/>
  <xsl:template match=""//item[@guidRef='a63f9c4c-cmd-mfont-3a15c783d5e6']""/>
  <xsl:template match=""//item[@guidRef='a63f9c4c-cmd-mcurv-3a15c783d5e1']""/>
  <xsl:template match=""//item[@guidRef='a63f9c4c-cmd-mexpo-3a15c783d5e2']""/>
  <xsl:template match=""//item[@guidRef='a63f9c4c-cmd-mcolr-3a15c783d5e3']""/>
  <xsl:template match=""uiConfig/items/itemData[@guid='a63f9c4c-cmd-mfont-3a15c783d5e6']""/>
  <xsl:template match=""uiConfig/items/itemData[@guid='a63f9c4c-cmd-mcurv-3a15c783d5e1']""/>
  <xsl:template match=""uiConfig/items/itemData[@guid='a63f9c4c-cmd-mexpo-3a15c783d5e2']""/>
  <xsl:template match=""uiConfig/items/itemData[@guid='a63f9c4c-cmd-mcolr-3a15c783d5e3']""/>
  <xsl:template match=""uiConfig/items/itemData[@guid='eaa2648a-69d1-46dd-8527-9cd9a00c4682']""/>
  <xsl:template match=""//item[@guidRef='a63f9c4c-flyout-curves-3a15c783d5d1']""/>
  <xsl:template match=""//item[@guidRef='a63f9c4c-flyout-export-3a15c783d5d2']""/>
  <xsl:template match=""//item[@guidRef='a63f9c4c-flyout-color-3a15c783d5d3']""/>
  <xsl:template match=""uiConfig/commandBars/commandBarData[@guid='a63f9c4c-cbar-curves-3a15c783d5d1']""/>
  <xsl:template match=""uiConfig/commandBars/commandBarData[@guid='a63f9c4c-cbar-export-3a15c783d5d2']""/>
  <xsl:template match=""uiConfig/commandBars/commandBarData[@guid='a63f9c4c-cbar-color-3a15c783d5d3']""/>
{dockersSection}
  <!-- Register clean text-only menu commands in items -->
  <xsl:template match=""uiConfig/items"">
    <xsl:copy>
      <xsl:apply-templates select=""node()|@*""/>
{wpfHostItems}
      <!-- Master CorelMate Menu Item (text-only) -->
      <xsl:if test=""not(./itemData[@guid='a63f9c4c-4e91-menu-9ac9-3a15c783d5d7'])"">
        <itemData guid=""a63f9c4c-4e91-menu-9ac9-3a15c783d5d7"" flyoutBarRef=""a63f9c4c-cbef-4276-b686-adb4f77c80d6"" type=""flyout"" noBmpOnMenu=""true"" userCaption=""CorelMate"" userToolTip=""CorelMate Productivity Suite"" userCreated=""true""/>
      </xsl:if>

      <!-- Single-word text-only native Docker toggles -->
      <xsl:if test=""not(./itemData[@guid='a63f9c4c-cmd-mtool-3a15c783d5e7'])"">
        <itemData guid=""a63f9c4c-cmd-mtool-3a15c783d5e7"" type=""checkButton"" check=""*Docker('{ToolsDockerGuid}')"" noBmpOnMenu=""true"" userCaption=""Tools"" userToolTip=""Toggle Curves, Export, Color &amp; Copy Tools Docker""/>
      </xsl:if>
      <xsl:if test=""not(./itemData[@guid='a63f9c4c-cmd-midcd-3a15c783d5e5'])"">
        <itemData guid=""a63f9c4c-cmd-midcd-3a15c783d5e5"" type=""checkButton"" check=""*Docker('{IdCardDockerGuid}')"" noBmpOnMenu=""true"" userCaption=""Template"" userToolTip=""Toggle Template Fields &amp; Print Merge Docker""/>
      </xsl:if>
      <xsl:if test=""not(./itemData[@guid='a63f9c4c-cmd-mhind-3a15c783d5e4'])"">
        <itemData guid=""a63f9c4c-cmd-mhind-3a15c783d5e4"" type=""checkButton"" check=""*Docker('{HindiDockerGuid}')"" noBmpOnMenu=""true"" userCaption=""Hindi"" userToolTip=""Toggle Hindi Text Converter Docker""/>
      </xsl:if>
    </xsl:copy>
  </xsl:template>

  <!-- Append CommandBar for CorelMate with 3 single-word Docker items -->
  <xsl:template match=""uiConfig/commandBars"">
    <xsl:copy>
      <xsl:apply-templates select=""node()|@*""/>

      <xsl:if test=""not(./commandBarData[@guid='a63f9c4c-cbef-4276-b686-adb4f77c80d6'])"">
        <commandBarData guid=""a63f9c4c-cbef-4276-b686-adb4f77c80d6"" type=""menu"" nonLocalizableName=""CorelMate"" flyout=""true"">
          <menu>
            <item guidRef=""a63f9c4c-cmd-mtool-3a15c783d5e7""/>
            <item guidRef=""a63f9c4c-cmd-midcd-3a15c783d5e5""/>
            <item guidRef=""a63f9c4c-cmd-mhind-3a15c783d5e4""/>
          </menu>
        </commandBarData>
      </xsl:if>
    </xsl:copy>
  </xsl:template>

  <!-- Insert CorelMate BEFORE Help (71f8ffd6-46bd-43a3-8256-5412bc2d7741) in Menubar -->
  <xsl:template match=""//commandBarData[@guid='f3016f3c-2847-4557-b61a-a2d05319cf18']/menubar/modeData/item[@guidRef='71f8ffd6-46bd-43a3-8256-5412bc2d7741']"">
    <xsl:if test=""not(../item[@guidRef='a63f9c4c-4e91-menu-9ac9-3a15c783d5d7'])"">
      <item guidRef=""a63f9c4c-4e91-menu-9ac9-3a15c783d5d7""/>
    </xsl:if>
    <xsl:copy-of select="".""/>
  </xsl:template>

  <!-- Append separator + Tools + IDCard + Hindi to the bottom of the right-tray '+' Dockers list (3eaa9bbe-28fd-4672-9128-02974ee96332) -->
  <xsl:template match=""//commandBarData[@guid='3eaa9bbe-28fd-4672-9128-02974ee96332']/menu"">
    <xsl:copy>
      <xsl:apply-templates select=""node()|@*""/>
      <xsl:if test=""not(./item[@guidRef='a63f9c4c-cmd-mtool-3a15c783d5e7'])"">
        <item guidRef=""266435b4-6e53-460f-9fa7-f45be187d400""/>
        <item guidRef=""a63f9c4c-cmd-mtool-3a15c783d5e7""/>
      </xsl:if>
      <xsl:if test=""not(./item[@guidRef='a63f9c4c-cmd-midcd-3a15c783d5e5'])"">
        <item guidRef=""a63f9c4c-cmd-midcd-3a15c783d5e5""/>
      </xsl:if>
      <xsl:if test=""not(./item[@guidRef='a63f9c4c-cmd-mhind-3a15c783d5e4'])"">
        <item guidRef=""a63f9c4c-cmd-mhind-3a15c783d5e4""/>
      </xsl:if>
    </xsl:copy>
  </xsl:template>
</xsl:stylesheet>";
    }
}
