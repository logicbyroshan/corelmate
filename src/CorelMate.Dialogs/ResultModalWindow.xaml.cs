using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using CorelMate.Core;

namespace CorelMate.Dialogs;

public partial class ResultModalWindow : Window
{
    private readonly ModalRequest _request;

    public ResultModalWindow(ModalRequest request)
    {
        _request = request ?? throw new ArgumentNullException(nameof(request));
        InitializeComponent();
        ConfigureView();
    }

    private void ConfigureView()
    {
        var status = (_request.Status ?? "success").Trim().ToLowerInvariant();
        if (status == "warning")
        {
            StatusBadgeBorder.Background = (Brush)FindResource("ModalWarningBg");
            StatusIconPath.Stroke = (Brush)FindResource("ModalWarningFg");
            StatusIconPath.Data = Geometry.Parse("M 7,1 L 7,8 M 7,11.5 L 7,12");
        }
        else if (status == "error")
        {
            StatusBadgeBorder.Background = (Brush)FindResource("ModalErrorBg");
            StatusIconPath.Stroke = (Brush)FindResource("ModalErrorFg");
            StatusIconPath.Data = Geometry.Parse("M 2,2 L 11,11 M 11,2 L 2,11");
        }
        else
        {
            StatusBadgeBorder.Background = (Brush)FindResource("ModalSuccessBg");
            StatusIconPath.Stroke = (Brush)FindResource("ModalSuccessFg");
            StatusIconPath.Data = Geometry.Parse("M 1,6 L 5,10 L 13,2");
        }

        var title = string.IsNullOrWhiteSpace(_request.Title) ? "CorelMate" : _request.Title;
        Title = title;
        TitleText.Text = title;

        if (!string.IsNullOrWhiteSpace(_request.Subtitle))
        {
            SubtitleText.Text = _request.Subtitle;
            SubtitleText.Visibility = Visibility.Visible;
        }
        else
        {
            SubtitleText.Visibility = Visibility.Collapsed;
        }

        if (!string.IsNullOrWhiteSpace(_request.Message))
        {
            MessageText.Text = _request.Message;
            MessageText.Visibility = Visibility.Visible;
        }
        else
        {
            MessageText.Visibility = Visibility.Collapsed;
        }

        if (_request.Details.Count > 0)
        {
            DetailsCard.Visibility = Visibility.Visible;
            for (var i = 0; i < _request.Details.Count; i++)
            {
                var detail = _request.Details[i];
                var row = new Grid
                {
                    Margin = i < _request.Details.Count - 1 ? new Thickness(0, 0, 0, 7) : new Thickness(0)
                };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(108) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                var labelBlock = new TextBlock
                {
                    Text = detail.Label,
                    FontSize = 12,
                    FontWeight = FontWeights.Medium,
                    Foreground = (Brush)FindResource("ModalTextSecondary"),
                    VerticalAlignment = VerticalAlignment.Top
                };
                Grid.SetColumn(labelBlock, 0);

                var valueBlock = new TextBlock
                {
                    Text = detail.Value,
                    ToolTip = detail.Value,
                    FontSize = 12,
                    FontWeight = FontWeights.SemiBold,
                    TextWrapping = TextWrapping.Wrap,
                    Foreground = (Brush)FindResource("ModalTextPrimary"),
                    VerticalAlignment = VerticalAlignment.Top
                };
                Grid.SetColumn(valueBlock, 1);

                row.Children.Add(labelBlock);
                row.Children.Add(valueBlock);
                DetailsStack.Children.Add(row);
            }
        }

        if (!string.IsNullOrWhiteSpace(_request.OpenFolderPath) && Directory.Exists(_request.OpenFolderPath))
        {
            OpenFolderButton.Visibility = Visibility.Visible;
        }

        if (!string.IsNullOrWhiteSpace(_request.PrimaryButtonText))
        {
            DoneButton.Content = _request.PrimaryButtonText;
        }
    }

    private void OpenFolderButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(_request.OpenFolderPath) && Directory.Exists(_request.OpenFolderPath))
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "explorer.exe",
                    Arguments = $"\"{_request.OpenFolderPath}\"",
                    UseShellExecute = true
                });
            }
        }
        catch
        {
            // Ignore explorer launch errors
        }
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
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
            Close();
        }
    }
}
