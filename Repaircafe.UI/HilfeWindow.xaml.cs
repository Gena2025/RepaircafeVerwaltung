using System.Windows;

namespace Repaircafe.UI.Views;

public partial class HilfeWindow : Window
{
    public HilfeWindow()
    {
        InitializeComponent();
    }

    private void Schliessen_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}