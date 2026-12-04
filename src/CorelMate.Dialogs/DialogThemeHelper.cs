using System;
using System.Windows;
using Microsoft.Win32;

namespace CorelMate.Dialogs;

internal static class DialogThemeHelper
{
    public static bool IsDarkMode()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            var val = key?.GetValue("AppsUseLightTheme");
            if (val is int intVal)
            {
                return intVal == 0;
            }
        }
        catch
        {
            // Default to Light mode matching CorelDRAW default workspace
        }

        return false;
    }

    public static void ApplyTheme(ResourceDictionary resources)
    {
        var dark = IsDarkMode();
        var themeUri = new Uri(
            dark ? "pack://application:,,,/CorelMate.Dialogs;component/Themes/ModalDarkTheme.xaml"
                 : "pack://application:,,,/CorelMate.Dialogs;component/Themes/ModalLightTheme.xaml",
            UriKind.Absolute);

        resources.MergedDictionaries.Add(new ResourceDictionary { Source = themeUri });
    }
}
