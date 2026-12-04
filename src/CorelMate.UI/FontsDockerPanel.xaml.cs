using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using CorelMate.Core;

namespace CorelMate.UI;

internal sealed class FontListRowViewModel
{
    public string FontName { get; set; } = string.Empty;
    public int ShapeCount { get; set; }
    public bool IsInstalled { get; set; }
    public string StatusBadge { get; set; } = string.Empty;
    public string SourceNote { get; set; } = string.Empty;
    public string CountLabel { get; set; } = string.Empty;
    public Brush StatusBrush { get; set; } = Brushes.Gray;
}

public partial class FontsDockerPanel : UserControl
{
    private DocumentFontsSnapshot? _currentSnapshot;
    private readonly Dictionary<string, FontInstallOutcome> _lastInstallOutcomes =
        new(StringComparer.OrdinalIgnoreCase);
    private bool _isBusy;

    public string Title => "Fonts";
    public string Caption => "Fonts";

    public FontsDockerPanel()
    {
        InitializeComponent();
        LoadSavedVaultFolder();
        Loaded += (_, _) => RefreshDocumentFonts();
    }

    private void RefreshDocumentFonts()
    {
        var snapshot = CorelDrawDockerBridge.InspectActiveDocumentFonts();
        _currentSnapshot = snapshot;

        DocSummaryText.Text = snapshot.StatusMessage;
        DocSummaryText.ToolTip = snapshot.StatusMessage;

        var rows = new List<FontListRowViewModel>();
        var missingCount = 0;

        var successBrush = (Brush)FindResource("CorelDockerSuccessFg");
        var warningBrush = (Brush)FindResource("CorelDockerWarningFg");
        var errorBrush = (Brush)FindResource("CorelDockerErrorFg");

        foreach (var entry in snapshot.Fonts)
        {
            if (!entry.IsInstalled) missingCount++;

            var note = entry.SourceNote;
            var badge = entry.StatusBadge;
            var brush = entry.IsInstalled ? successBrush : warningBrush;

            if (!entry.IsInstalled &&
                _lastInstallOutcomes.TryGetValue(entry.FontName, out var prevOutcome) &&
                !prevOutcome.Installed)
            {
                badge = "Unavailable";
                note = prevOutcome.Message;
                brush = errorBrush;
            }
            else if (entry.IsInstalled &&
                     _lastInstallOutcomes.TryGetValue(entry.FontName, out var okOutcome) &&
                     okOutcome.Source == "Google Fonts")
            {
                note = $"Installed from Google Fonts ({okOutcome.ResolvedFamilyName})";
            }

            rows.Add(new FontListRowViewModel
            {
                FontName = entry.FontName,
                ShapeCount = entry.ShapeCount,
                IsInstalled = entry.IsInstalled,
                StatusBadge = badge,
                SourceNote = note,
                CountLabel = entry.CountLabel,
                StatusBrush = brush
            });
        }

        FontsListBox.ItemsSource = rows;
        FontsHeaderText.Text = $"Document Fonts ({rows.Count} • {missingCount} missing)";

        UpdateActionButtonsState(snapshot, missingCount);

        if (!snapshot.CorelConnected)
        {
            SetStatus("warning", snapshot.StatusMessage);
        }
        else if (!snapshot.HasActiveDocument)
        {
            SetStatus("normal", "No open document. Use Open .cdr File below.");
        }
        else if (missingCount == 0)
        {
            SetStatus("success", $"All {rows.Count} document font(s) are installed.");
        }
        else
        {
            SetStatus("warning", $"{missingCount} missing font(s) found. Click Install Missing or Curve Missing.");
        }
    }

    private void UpdateActionButtonsState(DocumentFontsSnapshot? snapshot, int missingCount)
    {
        var hasDoc = snapshot != null && snapshot.HasActiveDocument;
        var hasMissing = hasDoc && missingCount > 0;

        InstallMissingButton.IsEnabled = !_isBusy && hasMissing;
        CurveMissingButton.IsEnabled = !_isBusy && hasMissing;
        ReloadDocButton.IsEnabled = !_isBusy && hasDoc && !string.IsNullOrWhiteSpace(snapshot?.DocumentFullPath);
        SmartOpenCdrButton.IsEnabled = !_isBusy;
        RefreshButton.IsEnabled = !_isBusy;
    }

    private void SetBusy(bool busy)
    {
        _isBusy = busy;
        var missingCount = _currentSnapshot?.Fonts.Count(f => !f.IsInstalled) ?? 0;
        UpdateActionButtonsState(_currentSnapshot, missingCount);
    }

    private void SetStatus(string level, string text, string? tooltip = null)
    {
        StatusLineText.Text = text;
        StatusLineText.ToolTip = tooltip ?? text;

        StatusLineText.Foreground = level switch
        {
            "error" => (Brush)FindResource("CorelDockerErrorFg"),
            "warning" => (Brush)FindResource("CorelDockerWarningFg"),
            "success" => (Brush)FindResource("CorelDockerSuccessFg"),
            _ => (Brush)FindResource("CorelDockerTextSecondary")
        };
    }

    private void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        _lastInstallOutcomes.Clear();
        RefreshDocumentFonts();
    }

    private async void InstallMissingButton_Click(object sender, RoutedEventArgs e)
    {
        RefreshDocumentFonts();
        if (_currentSnapshot == null || !_currentSnapshot.HasActiveDocument)
        {
            SetStatus("warning", "Open a CorelDRAW document first.");
            return;
        }

        var missingNames = _currentSnapshot.Fonts
            .Where(f => !f.IsInstalled)
            .Select(f => f.FontName)
            .ToList();

        if (missingNames.Count == 0)
        {
            SetStatus("success", "All active document fonts are already installed.");
            return;
        }

        var vaultDir = (LocalFontsFolderTextBox.Text ?? string.Empty).Trim();
        var progress = new Progress<string>(msg => SetStatus("normal", msg));

        SetBusy(true);
        try
        {
            var outcomes = await GoogleFontsInstaller.InstallMissingFontsAsync(
                missingNames,
                vaultDir,
                progress,
                CancellationToken.None);

            foreach (var outcome in outcomes)
            {
                _lastInstallOutcomes[outcome.RequestedFontName] = outcome;
            }

            CorelDrawDockerBridge.ForceCorelFontTableRefresh();
            RefreshDocumentFonts();

            var installedCount = outcomes.Count(o => o.Installed && o.Source != "Already Installed");
            var unavailableCount = outcomes.Count(o => !o.Installed);

            if (installedCount > 0 && unavailableCount == 0)
            {
                SetStatus("success", $"Installed {installedCount} missing font(s). Click Reload if already open with substitutions.");
            }
            else if (installedCount > 0)
            {
                SetStatus("warning", $"Installed {installedCount} font(s); {unavailableCount} unavailable on Google Fonts (use Curve Missing or Vault Dir).");
            }
            else
            {
                SetStatus("warning", $"None of the {unavailableCount} missing font(s) matched Google Fonts. Add fonts to Vault Dir or click Curve Missing.");
            }
        }
        catch (Exception ex)
        {
            SetStatus("error", $"Font install error: {ex.Message}");
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void CurveMissingButton_Click(object sender, RoutedEventArgs e)
    {
        RefreshDocumentFonts();
        if (_currentSnapshot == null || !_currentSnapshot.HasActiveDocument)
        {
            SetStatus("warning", "Open a CorelDRAW document first.");
            return;
        }

        var missingSet = new HashSet<string>(
            _currentSnapshot.Fonts.Where(f => !f.IsInstalled).Select(f => f.FontName),
            StringComparer.OrdinalIgnoreCase);

        if (missingSet.Count == 0)
        {
            SetStatus("success", "No missing fonts to curve.");
            return;
        }

        var result = CorelDrawDockerBridge.CurveActiveDocumentFonts(curveAllText: false, missingSet);
        SetStatus(result.Success ? "success" : "warning", result.Message);
    }

    private void ReloadDocButton_Click(object sender, RoutedEventArgs e)
    {
        if (CorelDrawDockerBridge.ReloadActiveDocument(out var msg))
        {
            RefreshDocumentFonts();
            SetStatus("success", msg);
        }
        else
        {
            SetStatus("warning", msg);
        }
    }

    private void CurveOnOpenCheckBox_Changed(object sender, RoutedEventArgs e)
    {
        if (CurveScopeRow == null) return;
        CurveScopeRow.Visibility = CurveOnOpenCheckBox.IsChecked == true
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    private async void SmartOpenCdrButton_Click(object sender, RoutedEventArgs e)
    {
        using var dialog = new System.Windows.Forms.OpenFileDialog
        {
            Title = "Open CorelDRAW File with Pre-Open Font Handling",
            Filter = "CorelDRAW Files (*.cdr)|*.cdr|All Files (*.*)|*.*",
            CheckFileExists = true,
            Multiselect = false
        };

        if (dialog.ShowDialog() != System.Windows.Forms.DialogResult.OK ||
            string.IsNullOrWhiteSpace(dialog.FileName))
        {
            return;
        }

        var cdrPath = dialog.FileName;
        var autoInstall = AutoInstallBeforeOpenCheckBox.IsChecked == true;
        var curveOnOpen = CurveOnOpenCheckBox.IsChecked == true;
        var curveAllText = (CurveScopeComboBox.SelectedItem as ComboBoxItem)?.Tag?.ToString() == "all";
        var vaultDir = (LocalFontsFolderTextBox.Text ?? string.Empty).Trim();

        SetBusy(true);
        try
        {
            SetStatus("normal", $"Inspecting '{Path.GetFileName(cdrPath)}' before opening...");
            var inspect = CdrFontInspector.InspectCdrFile(cdrPath);
            var installedSet = GoogleFontsInstaller.GetInstalledFontFamilySet();

            var missingBeforeOpen = inspect.FontsUsed
                .Where(f => !GoogleFontsInstaller.IsFontInstalled(f, installedSet))
                .ToList();

            var installedBeforeOpen = 0;
            var stillMissing = new HashSet<string>(missingBeforeOpen, StringComparer.OrdinalIgnoreCase);

            if (autoInstall && missingBeforeOpen.Count > 0)
            {
                var progress = new Progress<string>(msg => SetStatus("normal", msg));
                var outcomes = await GoogleFontsInstaller.InstallMissingFontsAsync(
                    missingBeforeOpen,
                    vaultDir,
                    progress,
                    CancellationToken.None);

                foreach (var outcome in outcomes)
                {
                    _lastInstallOutcomes[outcome.RequestedFontName] = outcome;
                    if (outcome.Installed)
                    {
                        stillMissing.Remove(outcome.RequestedFontName);
                        if (outcome.Source != "Already Installed")
                        {
                            installedBeforeOpen++;
                        }
                    }
                }
            }

            if (autoInstall)
            {
                CorelDrawDockerBridge.ForceCorelFontTableRefresh();
            }

            // Recompute remaining missing fonts against updated system collection
            var updatedInstalled = GoogleFontsInstaller.GetInstalledFontFamilySet();
            foreach (var font in inspect.FontsUsed)
            {
                if (GoogleFontsInstaller.IsFontInstalled(font, updatedInstalled))
                {
                    stillMissing.Remove(font);
                }
            }

            SetStatus("normal", $"Opening '{Path.GetFileName(cdrPath)}' in CorelDRAW...");
            var opened = CorelDrawDockerBridge.OpenCdrDocument(
                cdrPath,
                curveOnOpen,
                curveAllText,
                stillMissing,
                out var curveResult,
                out var openMessage);

            RefreshDocumentFonts();

            if (!opened)
            {
                SetStatus("error", openMessage);
                return;
            }

            var prefix = installedBeforeOpen > 0
                ? $"Installed {installedBeforeOpen} font(s) before open. "
                : string.Empty;

            if (curveOnOpen)
            {
                SetStatus(curveResult.Success ? "success" : "warning", prefix + openMessage);
            }
            else if (stillMissing.Count > 0)
            {
                SetStatus("warning", prefix + $"{openMessage} ({stillMissing.Count} font(s) unavailable on Google Fonts)");
            }
            else
            {
                SetStatus("success", prefix + openMessage);
            }
        }
        catch (Exception ex)
        {
            SetStatus("error", $"Open .cdr failed: {ex.Message}");
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void BrowseVaultButton_Click(object sender, RoutedEventArgs e)
    {
        using var dialog = new System.Windows.Forms.FolderBrowserDialog
        {
            Description = "Select local font folder (.ttf / .otf backups)",
            ShowNewFolderButton = false
        };

        var current = (LocalFontsFolderTextBox.Text ?? string.Empty).Trim();
        if (!string.IsNullOrWhiteSpace(current) && Directory.Exists(current))
        {
            dialog.SelectedPath = current;
        }

        if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK &&
            !string.IsNullOrWhiteSpace(dialog.SelectedPath))
        {
            LocalFontsFolderTextBox.Text = dialog.SelectedPath;
            SaveVaultFolder(dialog.SelectedPath);
        }
    }

    private void LocalFontsFolderTextBox_LostFocus(object sender, RoutedEventArgs e)
        => SaveVaultFolder(LocalFontsFolderTextBox.Text ?? string.Empty);

    private void LoadSavedVaultFolder()
    {
        try
        {
            var path = GetVaultSettingPath();
            if (File.Exists(path))
            {
                LocalFontsFolderTextBox.Text = File.ReadAllText(path, Encoding.UTF8).Trim();
            }
        }
        catch
        {
        }
    }

    private static void SaveVaultFolder(string folder)
    {
        try
        {
            var path = GetVaultSettingPath();
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir!);
            File.WriteAllText(path, (folder ?? string.Empty).Trim(), new UTF8Encoding(false));
        }
        catch
        {
        }
    }

    private static string GetVaultSettingPath()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(localAppData, "CorelMate", "local_fonts_folder.txt");
    }
}
