using System.Windows;
using System.Windows.Input;

namespace Repaircafe.UI.Views;

public partial class PasswordDialog : Window
{
    public string Passwort { get; private set; } = string.Empty;

    public PasswordDialog(string frage = "Bitte geben Sie Ihr Admin-Passwort ein:")
    {
        InitializeComponent();
        TxtFrage.Text = frage;
        Loaded += (s, e) => TxtPasswort.Focus();
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            Ok_Click(this, new RoutedEventArgs());
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            Abbrechen_Click(this, new RoutedEventArgs());
            e.Handled = true;
        }
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrEmpty(TxtPasswort.Password))
        {
            TxtFehler.Text = "Bitte ein Passwort eingeben.";
            TxtFehler.Visibility = Visibility.Visible;
            return;
        }

        Passwort = TxtPasswort.Password;
        DialogResult = true;
        Close();
    }

    private void Abbrechen_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}