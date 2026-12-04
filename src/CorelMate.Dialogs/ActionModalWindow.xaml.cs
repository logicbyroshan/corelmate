using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using CorelMate.Core;

namespace CorelMate.Dialogs;

public partial class ActionModalWindow : Window
{
    private readonly ModalRequest _request;
    private readonly List<RadioButton> _optionButtons = new();
    private string _selectedOutputFolder = string.Empty;

    public ModalResponse Response { get; private set; } = new() { Confirmed = false };

    public ActionModalWindow(ModalRequest request)
    {
        _request = request ?? throw new ArgumentNullException(nameof(request));
        InitializeComponent();
        ConfigureToolView();
    }

    private void ConfigureToolView()
    {
        var docLabel = string.IsNullOrWhiteSpace(_request.DocumentName) ? "Active Document" : _request.DocumentName;
        DocContextText.Text = docLabel;
        DocContextText.ToolTip = docLabel;

        var pageText = $"Page {Math.Max(1, _request.PageIndex)} of {Math.Max(1, _request.PageCount)}";
        SelectionContextText.Text = _request.SelectionCount > 0
            ? $"{pageText}  •  {_request.SelectionCount} selected"
            : pageText;

        var tool = (_request.Tool ?? "curves").Trim().ToLowerInvariant();
        switch (tool)
        {
            case "export":
                BuildExportView();
                break;
            case "color":
                BuildColorView();
                break;
            default:
                BuildCurvesView();
                break;
        }
    }

    private void BuildCurvesView()
    {
        Title = "CorelMate — Curves";
        TitleText.Text = "Convert Text to Curves";
        SubtitleText.Text = "Choose which text objects to convert into vector curves";
        PrimaryActionButton.Content = "Convert to Curves";
        FooterHintText.Text = "Single undoable step (Ctrl+Z)";

        var hasSelection = _request.SelectionCount > 0;
        var pageLabel = $"Page {Math.Max(1, _request.PageIndex)}";
        var pagesCount = Math.Max(1, _request.PageCount);

        AddOptionCard(
            actionKey: "curve_current_page",
            title: "Current Page",
            description: $"Convert all text on {pageLabel}, including groups and PowerClips",
            isChecked: !hasSelection,
            isEnabled: true);

        AddOptionCard(
            actionKey: "curve_all_pages",
            title: pagesCount > 1 ? $"All Pages ({pagesCount} pages)" : "All Pages",
            description: "Convert all text across every page in this document",
            isChecked: false,
            isEnabled: true);

        AddOptionCard(
            actionKey: "curve_selection",
            title: hasSelection ? $"Selected Objects ({_request.SelectionCount} selected)" : "Selected Objects",
            description: hasSelection
                ? "Convert only the currently selected objects and their nested groups"
                : "Select one or more objects in CorelDRAW to enable this option",
            isChecked: hasSelection,
            isEnabled: hasSelection);
    }

    private void BuildExportView()
    {
        Title = "CorelMate — Export";
        TitleText.Text = "Export Artwork";
        SubtitleText.Text = "Select an export preset and confirm the output folder";
        PrimaryActionButton.Content = "Export Now";
        FooterHintText.Text = $"Exports current page (Page {Math.Max(1, _request.PageIndex)})";

        AddOptionCard(
            actionKey: "export_print",
            title: "Export As Print (CMYK PDF)",
            description: "High-resolution 600 DPI CMYK PDF with all text curved and lossless images",
            isChecked: true,
            isEnabled: true);

        AddOptionCard(
            actionKey: "export_id_card",
            title: "Export As ID Card (JSON + PDF)",
            description: "Editable vector PDF template plus structured _Fields.json text metadata",
            isChecked: false,
            isEnabled: true);

        _selectedOutputFolder = string.IsNullOrWhiteSpace(_request.DefaultOutDir)
            ? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
            : _request.DefaultOutDir.Trim();

        UpdateFolderDisplay();
        ExportFolderSection.Visibility = Visibility.Visible;
    }

    private void BuildColorView()
    {
        Title = "CorelMate — Color";
        TitleText.Text = "Convert Document Colors";
        SubtitleText.Text = "Convert vector fills, outlines, gradients, and bitmaps";
        PrimaryActionButton.Content = "Convert Colors";
        FooterHintText.Text = "Single undoable step (Ctrl+Z)";

        AddOptionCard(
            actionKey: "color_cmyk",
            title: "Convert to CMYK",
            description: "Best for offset, digital, and commercial print workflows",
            isChecked: true,
            isEnabled: true);

        AddOptionCard(
            actionKey: "color_rgb",
            title: "Convert to RGB",
            description: "Best for screens, web graphics, and digital sharing",
            isChecked: false,
            isEnabled: true);

        var hasSelection = _request.SelectionCount > 0;
        ScopeSelectionRadio.Content = hasSelection
            ? $"Selected Objects ({_request.SelectionCount})"
            : "Selected Objects (0)";
        ScopeSelectionRadio.IsEnabled = hasSelection;
        ScopePageRadio.Content = $"Current Page (Page {Math.Max(1, _request.PageIndex)})";

        if (hasSelection)
        {
            ScopeSelectionRadio.IsChecked = true;
        }
        else
        {
            ScopePageRadio.IsChecked = true;
        }

        ColorScopeSection.Visibility = Visibility.Visible;
    }

    private void AddOptionCard(string actionKey, string title, string description, bool isChecked, bool isEnabled)
    {
        var contentPanel = new StackPanel();
        contentPanel.Children.Add(new TextBlock
        {
            Text = title,
            FontSize = 13,
            FontWeight = FontWeights.SemiBold,
            Foreground = (System.Windows.Media.Brush)FindResource("ModalTextPrimary")
        });
        contentPanel.Children.Add(new TextBlock
        {
            Text = description,
            FontSize = 11.5,
            Margin = new Thickness(0, 2, 0, 0),
            TextWrapping = TextWrapping.Wrap,
            Foreground = (System.Windows.Media.Brush)FindResource("ModalTextSecondary")
        });

        var radio = new RadioButton
        {
            GroupName = "PrimaryOptions",
            Tag = actionKey,
            IsChecked = isChecked,
            IsEnabled = isEnabled,
            Style = (Style)FindResource("ModalOptionCardRadio"),
            Content = contentPanel
        };

        _optionButtons.Add(radio);
        OptionsPanel.Children.Add(radio);
    }

    private void UpdateFolderDisplay()
    {
        OutputFolderText.Text = _selectedOutputFolder;
        OutputFolderText.ToolTip = _selectedOutputFolder;
    }

    private void BrowseFolderButton_Click(object sender, RoutedEventArgs e)
    {
        using var dialog = new System.Windows.Forms.FolderBrowserDialog
        {
            Description = "Select folder for exported CorelMate files",
            ShowNewFolderButton = true
        };

        if (!string.IsNullOrWhiteSpace(_selectedOutputFolder) && Directory.Exists(_selectedOutputFolder))
        {
            dialog.SelectedPath = _selectedOutputFolder;
        }

        if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK && !string.IsNullOrWhiteSpace(dialog.SelectedPath))
        {
            _selectedOutputFolder = dialog.SelectedPath;
            UpdateFolderDisplay();
        }
    }

    private void PrimaryActionButton_Click(object sender, RoutedEventArgs e)
    {
        var selectedAction = string.Empty;
        foreach (var btn in _optionButtons)
        {
            if (btn.IsChecked == true && btn.Tag is string key)
            {
                selectedAction = key;
                break;
            }
        }

        if (string.IsNullOrWhiteSpace(selectedAction))
        {
            return;
        }

        var scope = string.Empty;
        if (ColorScopeSection.Visibility == Visibility.Visible)
        {
            scope = ScopeSelectionRadio.IsChecked == true ? "selection" : "page";
        }

        Response = new ModalResponse
        {
            Confirmed = true,
            Action = selectedAction,
            Scope = scope,
            OutputDirectory = _selectedOutputFolder
        };

        DialogResult = true;
        Close();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        Response = new ModalResponse { Confirmed = false };
        DialogResult = false;
        Close();
    }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left)
        {
            DragMove();
        }
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            CancelButton_Click(sender, e);
        }
    }
}
