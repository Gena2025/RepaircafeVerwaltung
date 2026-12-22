using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Repaircafe.Core.Models;
using Repaircafe.UI.ViewModels;

namespace Repaircafe.UI.Views
{
    public partial class ListenView : UserControl
    {
        public ListenView()
        {
            InitializeComponent();
            Loaded += ListenView_Loaded;
        }

        private void ListenView_Loaded(object sender, RoutedEventArgs e)
        {
            SetzeStatusSpaltenBreite();
        }

        /// <summary>
        /// Setzt die Breite der drei rechten Spalten (Besucher informiert, Status gesetzt, Status)
        /// abhängig von der eingestellten Schriftgröße (BaseFontSize).
        /// Die Spalten orientieren sich am Header "Besucher informiert" und sind alle drei gleich breit.
        /// </summary>
        private void SetzeStatusSpaltenBreite()
        {
            double fontSize = 14;
            if (Application.Current != null &&
                Application.Current.Resources.Contains("BaseFontSize"))
            {
                var obj = Application.Current.Resources["BaseFontSize"];
                if (obj is double d) fontSize = d;
                else if (obj is int i) fontSize = i;
            }

            // Breite abhängig von der Schriftgröße:
            // 13 (Klein)  → 145 px
            // 14 (Mittel) → 160 px
            // 17 (Groß)   → 190 px
            double breite = fontSize switch
            {
                <= 13 => 145,
                <= 14 => 160,
                _ => 190
            };

            if (ColBesucherInformiert != null) ColBesucherInformiert.Width = new DataGridLength(breite);
            if (ColStatusGesetzt != null) ColStatusGesetzt.Width = new DataGridLength(breite);
            if (ColStatus != null) ColStatus.Width = new DataGridLength(breite);
        }

        private void DataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (sender is not DataGrid grid) return;

            Auftrag? auftrag = grid.SelectedItem as Auftrag;

            if (auftrag == null && e.OriginalSource is DependencyObject source)
            {
                var row = FindParent<DataGridRow>(source);
                if (row?.Item is Auftrag rowAuftrag)
                {
                    auftrag = rowAuftrag;
                    grid.SelectedItem = auftrag;
                }
            }

            if (auftrag == null) return;

            var mainWindow = Window.GetWindow(this);
            if (mainWindow?.DataContext is ErfassenViewModel erfassenVm)
            {
                erfassenVm.LadeAuftragZurBearbeitung(auftrag);
            }

            if (mainWindow is MainWindow mw)
            {
                mw.ZurEingabemaskeWechseln();
            }
        }

        private static T? FindParent<T>(DependencyObject child) where T : DependencyObject
        {
            DependencyObject? current = child;
            while (current != null)
            {
                if (current is T match) return match;
                current = VisualTreeHelper.GetParent(current);
            }
            return null;
        }
    }
}