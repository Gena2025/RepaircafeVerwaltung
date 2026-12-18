using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Repaircafe.Core.Abstractions;
using Repaircafe.Core.Models;
using Repaircafe.Core.Services;

namespace Repaircafe.UI.Views
{
    public partial class LoginWindow : Window
    {
        private readonly IBenutzerRepository _benutzerRepository;

        public Benutzer? AktuellerBenutzer { get; private set; }

        public LoginWindow(IBenutzerRepository benutzerRepository, bool anonymisierungHinweis = false)
        {
            InitializeComponent();
            _benutzerRepository = benutzerRepository;

            if (anonymisierungHinweis)
            {
                AnonymisierungHinweisBorder.Visibility = Visibility.Visible;
            }

            Loaded += (s, e) => TxtBenutzername.Focus();
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                BtnLogin_Click(BtnLogin, new RoutedEventArgs());
                e.Handled = true;
            }
        }

        private async void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            TxtFehler.Visibility = Visibility.Collapsed;

            if (PanelPasswortAendern.Visibility == Visibility.Visible)
            {
                await PasswortAendernAsync();
                return;
            }

            string name = TxtBenutzername.Text.Trim();
            string passwort = TxtPasswort.Password;

            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(passwort))
            {
                ZeigeFehler("Bitte Benutzername und Passwort eingeben.");
                return;
            }

            var benutzer = await _benutzerRepository.GetByNameAsync(name);
            if (benutzer == null || !PasswortService.PruefePasswort(passwort, benutzer.PasswortHash))
            {
                ZeigeFehler("Benutzername oder Passwort ist falsch.");
                return;
            }

            AktuellerBenutzer = benutzer;

            if (benutzer.MussPasswortAendern)
            {
                PanelLogin.Visibility = Visibility.Collapsed;
                PanelPasswortAendern.Visibility = Visibility.Visible;
                BtnLogin.Content = "Passwort speichern";
                TxtNeuesPasswort.Focus();
                return;
            }

            DialogResult = true;
            Close();
        }

        private async System.Threading.Tasks.Task PasswortAendernAsync()
        {
            string pw1 = TxtNeuesPasswort.Password;
            string pw2 = TxtPasswortWiederholen.Password;

            if (pw1 != pw2)
            {
                TxtRegelFehler.Text = "Die Passwörter stimmen nicht überein.";
                return;
            }

            var (istGueltig, fehlermeldung) = PasswortService.PruefeRegeln(pw1);
            if (!istGueltig)
            {
                TxtRegelFehler.Text = fehlermeldung;
                return;
            }

            if (AktuellerBenutzer != null)
            {
                AktuellerBenutzer.PasswortHash = PasswortService.HashPasswort(pw1);
                AktuellerBenutzer.MussPasswortAendern = false;
                await _benutzerRepository.UpdateAsync(AktuellerBenutzer);

                DialogResult = true;
                Close();
            }
        }

        private void TxtNeuesPasswort_PasswordChanged(object sender, RoutedEventArgs e)
        {
            int staerke = PasswortService.BerechneStaerke(TxtNeuesPasswort.Password);
            PbStaerke.Value = staerke;
            TxtStaerkeText.Text = staerke switch
            {
                0 => "–",
                1 or 2 => "Schwach",
                3 => "Mittel",
                4 or 5 => "Stark",
                _ => "–"
            };
        }

        private void ZeigeFehler(string text)
        {
            TxtFehler.Text = text;
            TxtFehler.Visibility = Visibility.Visible;
        }

        private void BtnRegeln_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show(
                "Passwort-Regeln:\n\n" +
                "- Mindestens 8 Zeichen\n" +
                "- Mindestens eine Zahl (0-9)\n" +
                "- Mindestens ein Großbuchstabe (A-Z)\n" +
                "- Mindestens ein Sonderzeichen aus: !§$%&()_-#*+\n" +
                "- Erlaubt sind sonst nur Buchstaben und Ziffern\n\n" +
                "Tipp: Je länger und abwechslungsreicher das Passwort, desto besser.",
                "Passwort-Regeln",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
    }
}