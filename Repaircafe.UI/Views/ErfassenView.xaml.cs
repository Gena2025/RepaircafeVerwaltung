using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Repaircafe.Core.Models;
using Repaircafe.UI.ViewModels;

namespace Repaircafe.UI.Views;

public partial class ErfassenView : UserControl
{
    public ErfassenView()
    {
        InitializeComponent();
    }

    private void VorschlagDoppelklick(object sender, MouseButtonEventArgs e)
    {
        if (sender is ListBox listBox && listBox.SelectedItem is Auftrag vorschlag)
        {
            if (DataContext is ErfassenViewModel viewModel)
            {
                viewModel.VorschlagAuswaehlenCommand.Execute(vorschlag);
            }
        }
    }
}