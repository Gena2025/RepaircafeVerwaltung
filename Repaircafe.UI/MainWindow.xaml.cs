using CommunityToolkit.Mvvm.Input;
using Repaircafe.Core.Models;
using Repaircafe.Core.Services;
using Repaircafe.UI.Services;
using Repaircafe.UI.ViewModels;
using Repaircafe.UI.Views;
using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Repaircafe.UI
{
    public partial class MainWindow : Window
    {
        private bool _listIstMaximiert = false;
        private DispatcherTimer? _syncTimer;
        private Benutzer _angemeldeterBenutzer = new Benutzer { Benutzername = "Unbekannt", Rolle = "Bediener" };
        private bool _istAdmin;

        public ICommand HilfeCommand { get; private set; } = null!;
        public ICommand ToggleAnsichtCommand { get; private set; } = null!;

        public MainWindow()
        {
            InitializeComponent();
        }

        public MainWindow(LoginWindow loginWindow) : this()
        {
            _angemeldeterBenutzer = loginWindow.AktuellerBenutzer ?? new Benutzer { Benutzername = "Unbekannt", Rolle = "Bediener" };
            _istAdmin = _angemeldeterBenutzer.Rolle == "Admin";

            // Benutzer-Kreis einrichten
            SetzeBenutzerKreis();

            HilfeCommand = new RelayCommand(HilfeOeffnen);
            ToggleAnsichtCommand = new RelayCommand(ToggleAnsicht);

            var settings = App.SettingsService.AktuelleEinstellungen;
            var repository = App.Repository;
            var idGenerator = App.IdGenerator;

            ThemeService.ApplyTheme(settings);

            StationsNameText.Text = settings.Stationsname;

            if (!string.IsNullOrEmpty(settings.LogoPfad) && File.Exists(settings.LogoPfad))
            {
                LogoImage.Source = new BitmapImage(new Uri(settings.LogoPfad));
                LogoPlaceholder.Visibility = Visibility.Collapsed;
                LogoImage.Visibility = Visibility.Visible;
            }
            else
            {
                LogoPlaceholder.Visibility = Visibility.Visible;
                LogoImage.Visibility = Visibility.Collapsed;
            }

            var erfassenVm = new ErfassenViewModel(repository, App.AktiverRepository, idGenerator, App.PrintService, App.SyncQueueRepository, settings);
            this.DataContext = erfassenVm;

            var listenVm = new ListenViewModel(repository, _istAdmin);
            ListenViewControl.DataContext = listenVm;
            FilterBar.DataContext = listenVm;

            Loaded += async (s, e) => await listenVm.LadenAsync();

            erfassenVm.AuftragGespeichert += async () => await listenVm.LadenAsync();

            erfassenVm.StatusGeaendert += (text) =>
            {
                StatusText.Text = text;
            };

            App.SettingsService.SettingsChanged += () =>
            {
                var neueSettings = App.SettingsService.AktuelleEinstellungen;
                ThemeService.ApplyTheme(neueSettings);

                StationsNameText.Text = neueSettings.Stationsname;

                if (!string.IsNullOrEmpty(neueSettings.LogoPfad) && File.Exists(neueSettings.LogoPfad))
                {
                    LogoImage.Source = new BitmapImage(new Uri(neueSettings.LogoPfad));
                    LogoPlaceholder.Visibility = Visibility.Collapsed;
                    LogoImage.Visibility = Visibility.Visible;
                }
                else
                {
                    LogoPlaceholder.Visibility = Visibility.Visible;
                    LogoImage.Visibility = Visibility.Collapsed;
                }

                erfassenVm.AktualisiereEinstellungen(neueSettings);

                // Auch den Benutzer-Kreis neu einfärben, falls sich die NeutralColor geändert hat
                SetzeBenutzerKreis();
            };

            _syncTimer = new DispatcherTimer();
            _syncTimer.Tick += async (s, e) =>
            {
                if (App.SettingsService.AktuelleEinstellungen.SyncAktiviert)
                {
                    await App.SyncService.SyncAusfuehrenAsync();
                    await AktualisiereSyncStatusAsync();
                }
                else
                {
                    ZeigeSyncIcon(SyncIconCloud);
                    SyncStatusText.Text = "Sync deaktiviert";
                }
            };

            var intervall = App.SettingsService.AktuelleEinstellungen.SyncIntervallSekunden;
            _syncTimer.Interval = TimeSpan.FromSeconds(intervall > 0 ? intervall : 60);
            _syncTimer.Start();

            _ = AktualisiereSyncStatusAsync();

            this.Closing += MainWindow_Closing;
        }

        private void SetzeBenutzerKreis()
        {
            // Anfangsbuchstabe des Benutzernamens (Großbuchstabe)
            string name = _angemeldeterBenutzer.Benutzername ?? "?";
            string initial = string.IsNullOrEmpty(name) ? "?" : name.Substring(0, 1).ToUpper();
            BenutzerInitial.Text = initial;

            // Farbe: Standard-Admin (Id 1) = Orange, alle anderen = NeutralColor aus den Einstellungen
            if (_angemeldeterBenutzer.Id == 1)
            {
                BenutzerKreis.Background = new SolidColorBrush(Color.FromRgb(0xF0, 0x7C, 0x0E)); // Orange (PrimaryColor)
            }
            else
            {
                var neutralColor = App.SettingsService.AktuelleEinstellungen.NeutralColor;
                SolidColorBrush? brush = null;
                try
                {
                    brush = new BrushConverter().ConvertFromString(neutralColor) as SolidColorBrush;
                }
                catch
                {
                    // ignorieren
                }

                BenutzerKreis.Background = brush ?? new SolidColorBrush(Color.FromRgb(0xC8, 0xC2, 0xBE));
            }
        }


        public void ZurEingabemaskeWechseln()
        {
            if (_listIstMaximiert)
            {
                ToggleAnsicht();
            }
        }

        private void ZeigeSyncIcon(TextBlock iconToShow)
        {
            SyncIconOk.Visibility = Visibility.Collapsed;
            SyncIconWarn.Visibility = Visibility.Collapsed;
            SyncIconError.Visibility = Visibility.Collapsed;
            SyncIconCloud.Visibility = Visibility.Collapsed;

            iconToShow.Visibility = Visibility.Visible;
        }

        private async Task AktualisiereSyncStatusAsync()
        {
            try
            {
                var einstellungen = App.SettingsService.AktuelleEinstellungen;
                if (!einstellungen.SyncAktiviert)
                {
                    ZeigeSyncIcon(SyncIconCloud);
                    SyncStatusText.Text = "Sync deaktiviert";
                    return;
                }

                int offeneEintraege = await App.SyncQueueRepository.GetAnzahlOffenerEintraegeAsync();

                if (offeneEintraege == 0)
                {
                    ZeigeSyncIcon(SyncIconOk);
                    SyncStatusText.Text = "Synchronisiert";
                }
                else
                {
                    ZeigeSyncIcon(SyncIconWarn);
                    SyncStatusText.Text = $"{offeneEintraege} ausstehend";
                }
            }
            catch
            {
                ZeigeSyncIcon(SyncIconError);
                SyncStatusText.Text = "Sync-Fehler";
            }
        }

        private void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
        {
            _syncTimer?.Stop();
            var einstellungen = App.SettingsService.AktuelleEinstellungen;

            if (einstellungen.BackupBeimBeenden && !string.IsNullOrWhiteSpace(einstellungen.BackupPfad))
            {
                try
                {
                    if (Repaircafe.Data.Services.NetzwerkService.IstNetzwerkPfad(einstellungen.BackupPfad))
                    {
                        bool verbunden = Repaircafe.Data.Services.NetzwerkService.Verbinde(
                            einstellungen.BackupPfad,
                            einstellungen.BackupBenutzer,
                            einstellungen.BackupPasswort);

                        if (!verbunden)
                        {
                            System.Diagnostics.Debug.WriteLine("Backup übersprungen: NAS nicht erreichbar.");
                            return;
                        }
                    }

                    Repaircafe.Data.Services.BackupService.ErstelleBackup(
                        App.DbPath,
                        einstellungen.BackupPfad,
                        einstellungen.BackupAufbewahrung,
                        einstellungen.BackupBenutzer,
                        einstellungen.BackupPasswort);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine("Backup-Fehler beim Beenden: " + ex.Message);
                }
            }
        }

        private void Einstellungen_Click(object sender, RoutedEventArgs e)
        {
            var einstellungenWindow = new EinstellungenWindow(App.SettingsService, App.AktiverRepository, App.BenutzerRepository, _istAdmin);
            einstellungenWindow.Owner = this;

            einstellungenWindow.ImportAbgeschlossen += async () =>
            {
                if (ListenViewControl.DataContext is ListenViewModel listenVm)
                {
                    await listenVm.LadenAsync();
                }
            };

            einstellungenWindow.Closed += async (s, args) =>
            {
                if (DataContext is ErfassenViewModel vm)
                {
                    await vm.AktiveLadenAsync();
                }
                await AktualisiereSyncStatusAsync();
            };

            einstellungenWindow.ShowDialog();
        }

        private void Hilfe_Click(object sender, RoutedEventArgs e) => HilfeOeffnen();

        private void HilfeOeffnen()
        {
            var hilfe = new HilfeWindow { Owner = this };
            hilfe.ShowDialog();
        }

        private void ToggleAnsicht_Click(object sender, RoutedEventArgs e) => ToggleAnsicht();

        private void ToggleAnsicht()
        {
            _listIstMaximiert = !_listIstMaximiert;

            RowErfassen.Height = _listIstMaximiert ? new GridLength(0) : GridLength.Auto;

            BtnToggleAnsicht.Content = _listIstMaximiert ? "⛶ Liste verkleinern" : "⛶ Liste vergrößern";
        }
    }
}