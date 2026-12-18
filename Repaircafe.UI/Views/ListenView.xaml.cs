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
        }

        private void DataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (sender is not DataGrid grid) return;

            // 1. Wenn ein Auftrag ausgewählt ist, direkt verwenden
            Auftrag? auftrag = grid.SelectedItem as Auftrag;

            // 2. Fallback: Über das angeklickte Element (OriginalSource) das Auftrag-Objekt holen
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

            // 3. ErfassenViewModel über MainWindow.DataContext holen
            var mainWindow = Window.GetWindow(this);
            if (mainWindow?.DataContext is ErfassenViewModel erfassenVm)
            {
                erfassenVm.LadeAuftragZurBearbeitung(auftrag);
            }

            // 4. Ansicht wechseln: Wenn die Liste maximiert ist, zur Eingabemaske zurück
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