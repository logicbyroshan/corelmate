using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace CorelMate.UI;

public partial class IdCardDockerPanel : UserControl
{
    private IdCardDocumentSnapshot? _currentSnapshot;

    public string Title => "IDCard";
    public string Caption => "IDCard";

    public IdCardDockerPanel()
    {
        InitializeComponent();
        OutputFolderTextBox.Text = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        Loaded += (_, _) => RefreshDocumentState(preserveCustomFolder: false);
    }

    private void RefreshDocumentState(bool preserveCustomFolder)
    {
        var allPages = AllPagesCheckBox.IsChecked == true;
        var snapshot = CorelDrawDockerBridge.InspectActiveDocumentForIdCard(allPages);
        _currentSnapshot = snapshot;

        DocSummaryText.Text = snapshot.StatusMessage;
        DocSummaryText.ToolTip = snapshot.StatusMessage;

        FieldsHeaderText.Text = $"Fields ({snapshot.Fields.Count})";
        FieldsListBox.ItemsSource = snapshot.Fields;

        FieldNameTextBox.Text = string.Empty;
        FieldNameTextBox.IsEnabled = false;
        RenameFieldButton.IsEnabled = false;

        if (snapshot.HasActiveDocument)
        {
            if (!preserveCustomFolder || string.IsNullOrWhiteSpace(OutputFolderTextBox.Text))
            {
                OutputFolderTextBox.Text = snapshot.DefaultOutputDir;
            }

            OutputFilePreviewText.Text = $"{snapshot.BaseName}_Template.pdf • {snapshot.BaseName}_Fields.json";
            OutputFilePreviewText.ToolTip = OutputFilePreviewText.Text;
            SetStatus("normal", snapshot.Fields.Count > 0
                ? $"Captured {snapshot.Fields.Count} text field(s). Ready to export."
                : "No text objects found on active page.");
        }
        else
        {
            OutputFilePreviewText.Text = "Untitled_IDCard_Template.pdf • Untitled_IDCard_Fields.json";
            SetStatus("warning", snapshot.StatusMessage);
        }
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
        => RefreshDocumentState(preserveCustomFolder: true);

    private void AllPagesCheckBox_Changed(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        RefreshDocumentState(preserveCustomFolder: true);
    }

    private void FieldsListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (FieldsListBox.SelectedItem is IdCardFieldItem item)
        {
            FieldNameTextBox.Text = item.Name;
            FieldNameTextBox.IsEnabled = true;
            RenameFieldButton.IsEnabled = true;
            CorelDrawDockerBridge.SelectShapeOnActivePage(item.StaticId);
        }
        else
        {
            FieldNameTextBox.Text = string.Empty;
            FieldNameTextBox.IsEnabled = false;
            RenameFieldButton.IsEnabled = false;
        }
    }

    private void RenameFieldButton_Click(object sender, RoutedEventArgs e)
    {
        if (FieldsListBox.SelectedItem is not IdCardFieldItem item) return;

        if (CorelDrawDockerBridge.RenameShapeOnActivePage(item.StaticId, FieldNameTextBox.Text, out var msg))
        {
            RefreshDocumentState(preserveCustomFolder: true);
            SetStatus("success", msg);
        }
        else
        {
            SetStatus("warning", msg);
        }
    }

    private void BrowseFolderButton_Click(object sender, RoutedEventArgs e)
    {
        using var dialog = new System.Windows.Forms.FolderBrowserDialog
        {
            Description = "Select ID Card template export folder",
            ShowNewFolderButton = true
        };

        var current = (OutputFolderTextBox.Text ?? string.Empty).Trim();
        if (!string.IsNullOrWhiteSpace(current) && Directory.Exists(current))
        {
            dialog.SelectedPath = current;
        }

        if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK &&
            !string.IsNullOrWhiteSpace(dialog.SelectedPath))
        {
            OutputFolderTextBox.Text = dialog.SelectedPath;
        }
    }

    private void ExportButton_Click(object sender, RoutedEventArgs e)
    {
        RefreshDocumentState(preserveCustomFolder: true);
        if (_currentSnapshot == null || !_currentSnapshot.HasActiveDocument)
        {
            SetStatus("warning", "Open a document in CorelDRAW before exporting.");
            return;
        }

        var result = CorelDrawDockerBridge.ExportIdCardTemplate(
            OutputFolderTextBox.Text ?? string.Empty,
            ExportPdfCheckBox.IsChecked == true,
            ExportJsonCheckBox.IsChecked == true,
            AllPagesCheckBox.IsChecked == true);

        if (result.Success)
        {
            var detail = $"PDF: {result.PdfPath}\nJSON: {result.JsonPath}";
            SetStatus("success", result.Message, detail);
        }
        else
        {
            SetStatus("error", result.Message);
        }
    }

    private void OpenFolderButton_Click(object sender, RoutedEventArgs e)
    {
        var dir = (OutputFolderTextBox.Text ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(dir)) return;

        try
        {
            if (!Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{dir}\"") { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            SetStatus("error", $"Cannot open folder: {ex.Message}");
        }
    }
}
