using System;
using System.Windows;
using System.Windows.Media;
using Repaircafe.Core.Models;

namespace Repaircafe.UI.Services;

public static class ThemeService
{
    public static void ApplyTheme(Einstellungen einstellungen)
    {
        var resources = Application.Current.Resources;

        resources["PrimaryColor"] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(einstellungen.PrimaryColor));
        resources["SecondaryColor"] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(einstellungen.SecondaryColor));
        resources["NeutralColor"] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(einstellungen.NeutralColor));
        resources["DangerColor"] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(einstellungen.DangerColor));

        double fontSize = einstellungen.Schriftgroesse switch
        {
            "Klein" => 13,
            "Groß" => 17,
            _ => 14
        };
        resources["BaseFontSize"] = fontSize;

        if (einstellungen.DarkMode == "Dunkel")
        {
            resources["BackgroundColor"] = new SolidColorBrush(Color.FromRgb(30, 30, 30));
            resources["PanelColor"] = new SolidColorBrush(Color.FromRgb(45, 45, 45));
            resources["TextColor"] = new SolidColorBrush(Colors.White);

            resources["InputBackgroundColor"] = new SolidColorBrush(Color.FromRgb(60, 60, 60));
            resources["InputTextColor"] = new SolidColorBrush(Colors.White);
            resources["InputBorderColor"] = new SolidColorBrush(Color.FromRgb(100, 100, 100));

            resources["IsDarkMode"] = new SolidColorBrush(Color.FromRgb(58, 58, 58)); // #3A3A3A
        }
        else
        {
            resources["BackgroundColor"] = new SolidColorBrush(Color.FromRgb(245, 243, 242));
            resources["PanelColor"] = new SolidColorBrush(Colors.White);
            resources["TextColor"] = new SolidColorBrush(Color.FromRgb(26, 26, 26));

            resources["InputBackgroundColor"] = new SolidColorBrush(Colors.White);
            resources["InputTextColor"] = new SolidColorBrush(Color.FromRgb(26, 26, 26));
            resources["InputBorderColor"] = new SolidColorBrush(Color.FromRgb(208, 204, 201));

            resources["IsDarkMode"] = new SolidColorBrush(Colors.White); // #FFFFFF
        }
    }
}