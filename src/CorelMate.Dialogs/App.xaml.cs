using System;
using System.IO;
using System.Text;
using System.Windows;
using CorelMate.Core;

namespace CorelMate.Dialogs;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DialogThemeHelper.ApplyTheme(Resources);
        Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri("pack://application:,,,/CorelMate.Dialogs;component/Themes/ModalStyles.xaml", UriKind.Absolute)
        });

        try
        {
            var reqPath = GetArg(e.Args, "--req");
            var outPath = GetArg(e.Args, "--out");

            ModalRequest request;
            if (!string.IsNullOrWhiteSpace(reqPath) && File.Exists(reqPath))
            {
                var content = File.ReadAllText(reqPath);
                request = ModalDialogProtocol.ParseRequest(content);
            }
            else
            {
                request = ParseInlineArgs(e.Args);
            }

            if (string.Equals(request.Mode, "hindi", StringComparison.OrdinalIgnoreCase))
            {
                var hindiWindow = new HindiConverterWindow();
                WindowOwnerHelper.AttachAndCenter(hindiWindow, request.OwnerHwnd);
                hindiWindow.ShowDialog();
                Shutdown(0);
                return;
            }

            if (string.Equals(request.Mode, "hindi", StringComparison.OrdinalIgnoreCase))
            {
                var hindiWindow = new HindiConverterWindow();
                WindowOwnerHelper.AttachAndCenter(hindiWindow, request.OwnerHwnd);
                hindiWindow.ShowDialog();
                Shutdown(0);
                return;
            }

            if (string.Equals(request.Mode, "result", StringComparison.OrdinalIgnoreCase))
            {
                var resultWindow = new ResultModalWindow(request);
                WindowOwnerHelper.AttachAndCenter(resultWindow, request.OwnerHwnd);
                resultWindow.ShowDialog();
                Shutdown(0);
                return;
            }

            var actionWindow = new ActionModalWindow(request);
            WindowOwnerHelper.AttachAndCenter(actionWindow, request.OwnerHwnd);
            actionWindow.ShowDialog();

            var response = actionWindow.Response;
            if (!string.IsNullOrWhiteSpace(outPath))
            {
                var dir = Path.GetDirectoryName(outPath);
                if (!string.IsNullOrWhiteSpace(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                File.WriteAllText(outPath, ModalDialogProtocol.FormatResponse(response), new UnicodeEncoding(false, true));
            }

            Shutdown(response.Confirmed ? 0 : 1);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"CorelMate dialog error: {ex.Message}", "CorelMate", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(2);
        }
    }

    private static ModalRequest ParseInlineArgs(string[] args)
    {
        var req = new ModalRequest
        {
            Mode = GetArg(args, "--mode") ?? "action",
            Tool = GetArg(args, "--tool") ?? "curves",
            DocumentName = GetArg(args, "--doc") ?? "Untitled.cdr",
            DefaultOutDir = GetArg(args, "--dir") ?? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            Status = GetArg(args, "--status") ?? "success",
            Title = GetArg(args, "--title") ?? string.Empty,
            Subtitle = GetArg(args, "--subtitle") ?? string.Empty,
            Message = GetArg(args, "--message") ?? string.Empty,
            OpenFolderPath = GetArg(args, "--folder") ?? string.Empty
        };

        if (int.TryParse(GetArg(args, "--page"), out var p)) req.PageIndex = p;
        if (int.TryParse(GetArg(args, "--pages"), out var pc)) req.PageCount = pc;
        if (int.TryParse(GetArg(args, "--sel"), out var sc)) req.SelectionCount = sc;
        if (long.TryParse(GetArg(args, "--owner"), out var hwnd)) req.OwnerHwnd = hwnd;

        return req;
    }

    private static string? GetArg(string[] args, string flag)
    {
        for (var i = 0; i < args.Length - 1; i++)
        {
            if (string.Equals(args[i], flag, StringComparison.OrdinalIgnoreCase))
            {
                return args[i + 1];
            }
        }

        return null;
    }
}
