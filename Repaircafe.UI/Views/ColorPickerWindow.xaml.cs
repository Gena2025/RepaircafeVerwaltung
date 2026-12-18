using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Repaircafe.UI.Views;

public partial class ColorPickerWindow : Window
{
    public string SelectedColor { get; private set; } = "#000000";

    public ColorPickerWindow(string startColor)
    {
        InitializeComponent();
        SelectedColor = startColor;
        LadeFarben();
    }

    private void LadeFarben()
    {
        // Eine Auswahl an Standardfarben (Hex-Codes)
        var farben = new List<string>
        {
            "#F07C0E", "#7BABAC", "#C8C2BE", "#C11629",
            "#E74C3C", "#E67E22", "#F1C40F", "#2ECC71",
            "#1ABC9C", "#3498DB", "#9B59B6", "#34495E",
            "#95A5A6", "#BDC3C7", "#FFFFFF", "#000000"
        };

        foreach (var farbe in farben)
        {
            var btn = new Button
            {
                Width = 40,
                Height = 40,
                Margin = new Thickness(5),
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(farbe)),
                BorderBrush = (Brush)FindResource("InputBorderColor"),
                BorderThickness = new Thickness(1),
                Tag = farbe
            };
            btn.Click += FarbeGewaehlt_Click;
            FarbPanel.Children.Add(btn);
        }
    }

    private void FarbeGewaehlt_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string farbe)
        {
            SelectedColor = farbe;
            // Kurze visuelle Bestätigung
            foreach (var child in FarbPanel.Children)
            {
                if (child is Button b)
                {
                    b.BorderThickness = new Thickness(1);
                    b.BorderBrush = (Brush)FindResource("InputBorderColor");
                }
            }
            btn.BorderThickness = new Thickness(3);
            btn.BorderBrush = (Brush)FindResource("PrimaryColor");
        }
    }

    private void Uebernehmen_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }

    private void Abbrechen_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}