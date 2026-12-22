using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Printing;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using Repaircafe.Core.Abstractions;
using Repaircafe.Core.Models;
using Repaircafe.Core.Services;

namespace Repaircafe.UI.Views
{
    public partial class EinstellungenWindow : Window
    {
        private readonly SettingsService _settingsService;
        private readonly IAktiverRepository _aktiverRepository;
        private readonly IBenutzerRepository _benutzerRepository;
        private readonly Einstellungen _einstellungen;
        private readonly ObservableCollection<Aktiver> _aktive;
        private readonly bool _istAdmin;

        private Einstellungen _sicherungskopie;

        public event Action? ImportAbgeschlossen;

        public EinstellungenWindow(SettingsService settingsService, IAktiverRepository aktiverRepository, IBenutzerRepository benutzerRepository, bool istAdmin)
        {
            InitializeComponent();

            _settingsService = settingsService ?? throw new ArgumentNullException(nameof(settingsService));
            _aktiverRepository = aktiverRepository ?? throw new ArgumentNullException(nameof(aktiverRepository));
            _benutzerRepository = benutzerRepository ?? throw new ArgumentNullException(nameof(benutzerRepository));
            _einstellungen = _settingsService.AktuelleEinstellungen;
            _istAdmin = istAdmin;

            _aktive = new ObservableCollection<Aktiver>();
            DgAktive.ItemsSource = _aktive;

            _sicherungskopie = CloneEinstellungen(_einstellungen);

            Loaded += EinstellungenWindow_Loaded;
        }

        private static Einstellungen CloneEinstellungen(Einstellungen original)
        {
            var json = JsonSerializer.Serialize(original);
            return JsonSerializer.Deserialize<Einstellungen>(json) ?? new Einstellungen();
        }

        private void Log(string aktion)
        {
            try
            {
                Repaircafe.Data.Services.LogService.Schreibe(App.AktuellerBenutzerName, aktion);
            }
            catch { }
        }

        private void LogAenderung(string feld, string? altWert, string? neuWert)
        {
            if (string.Equals(altWert ?? "", neuWert ?? "", StringComparison.Ordinal)) return;
            Log($"Einstellung geändert: {feld}: \"{altWert}\" → \"{neuWert}\"");
        }

        private async void EinstellungenWindow_Loaded(object sender, RoutedEventArgs e)
        {
            LadeDrucker();
            LadeEinstellungenInUi();
            LadeLizenzen();

            try
            {
                var liste = await _aktiverRepository.GetAllAsync();
                foreach (var a in liste) _aktive.Add(a);
            }
            catch { }

            LadeBenutzer();

            if (!_istAdmin)
            {
                foreach (var item in NavListBox.Items.OfType<ListBoxItem>())
                {
                    string tag = item.Tag?.ToString() ?? "";
                    if (tag == "Stammdaten" || tag == "Backup" || tag == "Sync" || tag == "ImportExport" || tag == "Benutzer" || tag == "Anonymisierung")
                    {
                        item.Visibility = Visibility.Collapsed;
                    }
                }
            }

            WaehleTab(_einstellungen.LetzterEinstellungenTab);
            await AktualisiereAnonymisierungStatistikAsync();
        }

        private void WaehleTab(string tag)
        {
            if (string.IsNullOrWhiteSpace(tag)) tag = "Darstellung";

            foreach (var item in NavListBox.Items.OfType<ListBoxItem>())
            {
                if (item.Tag?.ToString() == tag && item.Visibility == Visibility.Visible)
                {
                    NavListBox.SelectedItem = item;
                    return;
                }
            }
            foreach (var item in NavListBox.Items.OfType<ListBoxItem>())
            {
                if (item.Visibility == Visibility.Visible)
                {
                    NavListBox.SelectedItem = item;
                    return;
                }
            }
        }

        private void NavListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (NavListBox.SelectedItem is not ListBoxItem item) return;
            _einstellungen.LetzterEinstellungenTab = item.Tag?.ToString() ?? "Darstellung";

            PanelDarstellung.Visibility = Visibility.Collapsed;
            PanelStammdaten.Visibility = Visibility.Collapsed;
            PanelAktive.Visibility = Visibility.Collapsed;
            PanelDrucken.Visibility = Visibility.Collapsed;
            PanelBenutzer.Visibility = Visibility.Collapsed;
            PanelBackup.Visibility = Visibility.Collapsed;
            PanelSync.Visibility = Visibility.Collapsed;
            PanelImportExport.Visibility = Visibility.Collapsed;
            PanelAnonymisierung.Visibility = Visibility.Collapsed;
            PanelInfo.Visibility = Visibility.Collapsed;

            switch (_einstellungen.LetzterEinstellungenTab)
            {
                case "Darstellung": PanelDarstellung.Visibility = Visibility.Visible; break;
                case "Stammdaten": PanelStammdaten.Visibility = Visibility.Visible; break;
                case "Aktive": PanelAktive.Visibility = Visibility.Visible; break;
                case "Drucken": PanelDrucken.Visibility = Visibility.Visible; break;
                case "Benutzer": PanelBenutzer.Visibility = Visibility.Visible; break;
                case "Backup": PanelBackup.Visibility = Visibility.Visible; break;
                case "Sync": PanelSync.Visibility = Visibility.Visible; break;
                case "ImportExport": PanelImportExport.Visibility = Visibility.Visible; break;
                case "Anonymisierung": PanelAnonymisierung.Visibility = Visibility.Visible; break;
                case "Info": PanelInfo.Visibility = Visibility.Visible; break;
            }
        }

        private void LadeEinstellungenInUi()
        {
            TxtPrimary.Text = _einstellungen.PrimaryColor ?? "#F07C0E";
            TxtSecondary.Text = _einstellungen.SecondaryColor ?? "#7BABAC";
            TxtNeutral.Text = _einstellungen.NeutralColor ?? "#C8C2BE";
            TxtDanger.Text = _einstellungen.DangerColor ?? "#C11629";

            string darkMode = _einstellungen.DarkMode ?? "Hell";
            RbSystem.IsChecked = (darkMode == "System");
            RbHell.IsChecked = (darkMode == "Hell");
            RbDunkel.IsChecked = (darkMode == "Dunkel");

            string schrift = _einstellungen.Schriftgroesse ?? "Mittel";
            RbKlein.IsChecked = (schrift == "Klein");
            RbMittel.IsChecked = (schrift == "Mittel");
            RbGross.IsChecked = (schrift == "Groß");

            TxtStationsname.Text = _einstellungen.Stationsname ?? string.Empty;
            TxtAnschrift.Text = _einstellungen.Anschrift ?? string.Empty;
            TxtAusstellungsort.Text = _einstellungen.Ausstellungsort ?? string.Empty;
            TxtTelefon.Text = _einstellungen.Telefon ?? string.Empty;
            TxtWebseite.Text = _einstellungen.Webseite ?? string.Empty;
            TxtEmail.Text = _einstellungen.Email ?? string.Empty;
            TxtOeffnungszeiten.Text = _einstellungen.Oeffnungszeiten ?? string.Empty;
            TxtLogoPfad.Text = _einstellungen.LogoPfad ?? string.Empty;
            TxtIdPraefix.Text = _einstellungen.IdPraefix ?? "R";
            SelectComboByTag(CmbWaehrung, _einstellungen.Waehrung ?? "EUR");
            TxtVerbrauchsmaterialien.Text = _einstellungen.VerbrauchsmaterialienDefault.ToString("0.00", CultureInfo.CurrentCulture);
            TxtAlarmSchwelle.Text = _einstellungen.AlarmSchwelleWochen.ToString(CultureInfo.CurrentCulture);
            TxtHaftungsPdf.Text = _einstellungen.HaftungsPdfPfad ?? string.Empty;
            ChkHaftungBegrenzung.IsChecked = _einstellungen.HaftungsbegrenzungNotwendig;
            PruefeHaftungsPdf();

            SelectComboByText(CmbStandardDrucker, _einstellungen.StandardDrucker);
            SelectComboByText(CmbEtikettendrucker, _einstellungen.Etikettendrucker);
            SelectComboByTag(CmbEtikettenModus, _einstellungen.Etikettendrucker ?? "A8");
            ChkSchneidelinien.IsChecked = _einstellungen.Schneidelinien;

            SelectComboByTag(CmbBackupZiel, _einstellungen.BackupZiel ?? "NAS");
            TxtBackupPfad.Text = _einstellungen.BackupPfad ?? string.Empty;
            TxtBackupAufbewahrung.Text = _einstellungen.BackupAufbewahrung.ToString();
            ChkBackupBeimBeenden.IsChecked = _einstellungen.BackupBeimBeenden;
            TxtBackupBenutzer.Text = _einstellungen.BackupBenutzer ?? string.Empty;
            TxtBackupPasswort.Password = _einstellungen.BackupPasswort ?? string.Empty;

            ChkSyncAktiviert.IsChecked = _einstellungen.SyncAktiviert;
            TxtRestEndpunkt.Text = _einstellungen.RestEndpunkt ?? string.Empty;
            TxtSyncPasswort.Password = _einstellungen.SyncPasswort ?? string.Empty;
            TxtSyncIntervall.Text = _einstellungen.SyncIntervallSekunden.ToString();

            TxtExportOrdner.Text = _einstellungen.ExportOrdner ?? string.Empty;
            TxtAnonymisierungMonate.Text = _einstellungen.AnonymisierungMonate.ToString();

            TxtVersion.Text = "Version: " + (typeof(EinstellungenWindow).Assembly.GetName().Version?.ToString() ?? "1.0.0");
        }

        private void LadeLizenzen()
        {
            DgLizenzen.ItemsSource = new[]
            {
                new { Name = "CommunityToolkit.Mvvm", Zweck = "MVVM-Hilfsklassen", Lizenz = "MIT" },
                new { Name = "Extended.Wpf.Toolkit", Zweck = "WPF-Steuerelemente", Lizenz = "Xceed Community License" },
                new { Name = "Dapper", Zweck = "Datenbankzugriff (ORM)", Lizenz = "Apache 2.0" },
                new { Name = "Microsoft.Data.Sqlite", Zweck = "SQLite-Treiber", Lizenz = "MIT" },
                new { Name = "PDFsharp", Zweck = "PDF-Erzeugung (Haftungs-PDF)", Lizenz = "MIT (Version 6.2.4)" },
                new { Name = "SkiaSharp", Zweck = "2D-Grafik (via PDFsharp)", Lizenz = "MIT" },
                new { Name = "HarfBuzzSharp", Zweck = "Schrift-Rendering (via PDFsharp)", Lizenz = "MIT" },
            };
        }

        private void Hyperlink_RequestNavigate(object sender, System.Windows.Navigation.RequestNavigateEventArgs e)
        {
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = e.Uri.AbsoluteUri,
                    UseShellExecute = true
                });
            }
            catch { }
            e.Handled = true;
        }

        private async void LadeBenutzer()
        {
            var liste = await _benutzerRepository.GetAllAsync();
            DgBenutzer.ItemsSource = liste;
        }

        private async void BenutzerHinzufuegen_Click(object sender, RoutedEventArgs e)
        {
            string name = TxtNeuerBenutzer.Text.Trim();
            if (string.IsNullOrWhiteSpace(name)) return;

            string rolle = (CmbNeueRolle.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "Bediener";

            if ((await _benutzerRepository.GetByNameAsync(name)) != null)
            {
                MessageBox.Show("Benutzername existiert bereits.", "Fehler", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (rolle == "Admin")
            {
                if ((await _benutzerRepository.GetAnzahlAdminsAsync()) >= 3)
                {
                    MessageBox.Show("Es sind maximal 3 Admins erlaubt.", "Limit erreicht", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
            }
            else
            {
                if ((await _benutzerRepository.GetAnzahlBedienerAsync()) >= 7)
                {
                    MessageBox.Show("Es sind maximal 7 Bediener erlaubt.", "Limit erreicht", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
            }

            var neuerBenutzer = new Benutzer
            {
                Benutzername = name,
                PasswortHash = PasswortService.HashPasswort("start"),
                Rolle = rolle,
                MussPasswortAendern = true,
                ErstelltAm = DateTime.Now
            };

            await _benutzerRepository.InsertAsync(neuerBenutzer);
            Log($"Benutzer angelegt: {name} (Rolle: {rolle})");
            TxtNeuerBenutzer.Clear();
            LadeBenutzer();
        }

        private async void BenutzerLoeschen_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button b && b.Tag is Benutzer benutzer)
            {
                if (benutzer.Id == 1)
                {
                    MessageBox.Show("Der Standard-Admin kann nicht gelöscht werden.", "Fehler", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (MessageBox.Show($"Benutzer '{benutzer.Benutzername}' wirklich löschen?", "Löschen", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    await _benutzerRepository.DeleteAsync(benutzer.Id);
                    Log($"Benutzer gelöscht: {benutzer.Benutzername} (Rolle: {benutzer.Rolle})");
                    LadeBenutzer();
                }
            }
        }

        private void LadeDrucker()
        {
            try
            {
                using var server = new LocalPrintServer();
                var drucker = server.GetPrintQueues(new[] { EnumeratedPrintQueueTypes.Local, EnumeratedPrintQueueTypes.Connections })
                                    .Select(q => q.FullName).OrderBy(n => n).ToList();
                CmbStandardDrucker.ItemsSource = drucker;
                CmbEtikettendrucker.ItemsSource = drucker;
            }
            catch { }
        }

        private static void SelectComboByTag(ComboBox combo, string tag)
        {
            if (combo == null) return;
            foreach (var obj in combo.Items)
                if (obj is ComboBoxItem item && string.Equals(item.Tag?.ToString(), tag, StringComparison.OrdinalIgnoreCase))
                { combo.SelectedItem = item; return; }
        }

        private static void SelectComboByText(ComboBox combo, string text)
        {
            if (combo == null) return;
            if (string.IsNullOrWhiteSpace(text)) { combo.SelectedIndex = -1; return; }
            foreach (var obj in combo.Items)
                if (string.Equals(obj?.ToString(), text, StringComparison.OrdinalIgnoreCase))
                { combo.SelectedItem = obj; return; }
        }

        private void FarbAuswahl_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn) return;
            TextBox? target = btn.Tag?.ToString() switch
            {
                "Primary" => TxtPrimary,
                "Secondary" => TxtSecondary,
                "Neutral" => TxtNeutral,
                "Danger" => TxtDanger,
                _ => null
            };
            if (target == null) return;
            string start = string.IsNullOrWhiteSpace(target.Text) ? "#808080" : target.Text.Trim();
            var picker = new ColorPickerWindow(start) { Owner = this };
            if (picker.ShowDialog() == true) target.Text = picker.SelectedColor;
        }

        private void FarbenZuruecksetzen_Click(object sender, RoutedEventArgs e)
        {
            TxtPrimary.Text = "#F07C0E";
            TxtSecondary.Text = "#7BABAC";
            TxtNeutral.Text = "#C8C2BE";
            TxtDanger.Text = "#C11629";
        }

        private void LogoWaehlen_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog { Title = "Logo auswählen", Filter = "Bilddateien (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg|Alle Dateien (*.*)|*.*" };
            if (dlg.ShowDialog() == true) TxtLogoPfad.Text = dlg.FileName;
        }

        private void HaftungsPdfWaehlen_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog { Title = "Haftungs-PDF auswählen", Filter = "PDF-Dateien (*.pdf)|*.pdf|Alle Dateien (*.*)|*.*" };
            if (dlg.ShowDialog() == true) TxtHaftungsPdf.Text = dlg.FileName;
            PruefeHaftungsPdf();
        }

        private void PruefeHaftungsPdf()
        {
            if (TxtHaftungsPdfStatus == null) return;
            var pfad = TxtHaftungsPdf?.Text?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(pfad)) { TxtHaftungsPdfStatus.Text = "Noch keine Datei ausgewählt."; TxtHaftungsPdfStatus.Foreground = Brushes.Gray; return; }
            bool ok = System.IO.File.Exists(pfad);
            TxtHaftungsPdfStatus.Text = ok ? "✓ Gültige PDF-Datei gefunden." : "✗ Datei nicht gefunden!";
            TxtHaftungsPdfStatus.Foreground = ok ? Brushes.Green : Brushes.Red;
        }

        private async void AktiverHinzufuegen_Click(object sender, RoutedEventArgs e)
        {
            var name = TxtNeuerAktiver.Text?.Trim();
            if (string.IsNullOrEmpty(name)) return;
            if (_aktive.Any(a => string.Equals(a.AnzeigeName, name, StringComparison.OrdinalIgnoreCase))) return;

            var neuerAktiver = new Aktiver { AnzeigeName = name, Aktiv = true, ErstelltAm = DateTime.Now };
            try
            {
                await _aktiverRepository.InsertAsync(neuerAktiver);
                _aktive.Add(neuerAktiver);
                Log($"Aktiver angelegt: {name}");
                TxtNeuerAktiver.Clear();
            }
            catch (Exception ex) { MessageBox.Show("Fehler beim Speichern: " + ex.Message); }
        }

        private void AktiverBearbeiten_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button b && b.Tag is Aktiver a)
            {
                string alterName = a.AnzeigeName;
                string neuerName = Microsoft.VisualBasic.Interaction.InputBox(
                    "Neuen Anzeigenamen eingeben:", "Aktiven bearbeiten", a.AnzeigeName);

                if (!string.IsNullOrWhiteSpace(neuerName) && neuerName != a.AnzeigeName)
                {
                    a.AnzeigeName = neuerName.Trim();
                    _ = _aktiverRepository.UpdateAsync(a);
                    Log($"Aktiver umbenannt: \"{alterName}\" → \"{a.AnzeigeName}\"");
                }
            }
        }

        private async void AktiverToggleStatus_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button b && b.Tag is Aktiver a)
            {
                a.Aktiv = !a.Aktiv;
                await _aktiverRepository.UpdateAsync(a);
                Log($"Aktiver {(a.Aktiv ? "aktiviert" : "deaktiviert")}: {a.AnzeigeName}");
                DgAktive.Items.Refresh();
            }
        }

        private async void AktiverLoeschen_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button b && b.Tag is Aktiver a)
            {
                if (MessageBox.Show($"Aktiven „{a.AnzeigeName}“ wirklich löschen?", "Löschen", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    try
                    {
                        await _aktiverRepository.DeleteAsync(a.Id);
                        _aktive.Remove(a);
                        Log($"Aktiver gelöscht: {a.AnzeigeName}");
                    }
                    catch (Exception ex) { MessageBox.Show("Fehler beim Löschen: " + ex.Message); }
                }
            }
        }

        private void Modus_Checked(object sender, RoutedEventArgs e) { }
        private void Schriftgroesse_Checked(object sender, RoutedEventArgs e) { }

        private async void ExcelImport_Click(object sender, RoutedEventArgs e)
        {
            // Admin-Passwort über eigenen Dialog abfragen (Passwort verdeckt)
            var pwDlg = new PasswordDialog("Bitte geben Sie das Admin-Passwort für den Excel-Import ein.")
            {
                Owner = this
            };

            if (pwDlg.ShowDialog() != true) return;

            if (pwDlg.Passwort != "repair2026")
            {
                MessageBox.Show("Falsches Passwort! Der Import wurde abgebrochen.", "Fehler", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var dlg = new OpenFileDialog
            {
                Title = "Excel-Datei für den Import auswählen",
                Filter = "Excel-Dateien (*.xlsx)|*.xlsx"
            };

            if (dlg.ShowDialog() != true) return;

            try
            {
                Cursor = System.Windows.Input.Cursors.Wait;

                var importService = new Repaircafe.Data.Services.ExcelImportService(
                    App.Repository,
                    App.AktiverRepository,
                    _einstellungen.IdPraefix,
                    _einstellungen.VerbrauchsmaterialienDefault,
                    App.DbPath);   // <-- dbPfad für das Fehlerprotokoll

                int anzahl = await importService.ImportiereExcelAsync(dlg.FileName);

                Cursor = System.Windows.Input.Cursors.Arrow;

                if (anzahl > 0)
                {
                    MessageBox.Show($"{anzahl} Aufträge wurden erfolgreich importiert!", "Import erfolgreich", MessageBoxButton.OK, MessageBoxImage.Information);
                    Log($"Excel-Import: {anzahl} Aufträge aus \"{System.IO.Path.GetFileName(dlg.FileName)}\" importiert");
                    ImportAbgeschlossen?.Invoke();
                }
                else
                {
                    string fehlerText = string.Join("\n", importService.FehlerProtokoll);
                    MessageBox.Show($"Es wurden 0 Aufträge importiert.\n\nFehlerprotokoll:\n{(string.IsNullOrEmpty(fehlerText) ? "Keine Fehler (Alle Zeilen waren leer?)" : fehlerText)}", "Import fehlgeschlagen", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                Cursor = System.Windows.Input.Cursors.Arrow;
                MessageBox.Show("Fehler beim Import:\n" + ex.Message, "Import-Fehler", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ============ EXPORT ============

        private void ExportOrdnerWaehlen_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFolderDialog { Title = "Export-Ordner auswählen" };
            var aktuellerPfad = TxtExportOrdner.Text?.Trim();
            if (!string.IsNullOrEmpty(aktuellerPfad) && System.IO.Directory.Exists(aktuellerPfad))
                dlg.InitialDirectory = aktuellerPfad;
            if (dlg.ShowDialog() == true) TxtExportOrdner.Text = dlg.FolderName;
        }

        private async void Exportieren_Click(object sender, RoutedEventArgs e)
        {
            var ordner = TxtExportOrdner.Text?.Trim();
            if (string.IsNullOrEmpty(ordner))
            {
                MessageBox.Show("Bitte wählen Sie zuerst einen Zielordner aus.", "Fehler", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (!System.IO.Directory.Exists(ordner))
            {
                MessageBox.Show("Der Zielordner existiert nicht.", "Fehler", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var variante = RbExportStatistik.IsChecked == true
                ? Repaircafe.Data.Services.ExportService.ExportVariante.Statistik
                : Repaircafe.Data.Services.ExportService.ExportVariante.ErsatzDb;

            var format = ((CmbExportFormat.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "Csv")
                .Equals("Xlsx", StringComparison.OrdinalIgnoreCase)
                ? Repaircafe.Data.Services.ExportService.ExportFormat.Xlsx
                : Repaircafe.Data.Services.ExportService.ExportFormat.Csv;

            string dateinameVorschlag = variante == Repaircafe.Data.Services.ExportService.ExportVariante.Statistik
                ? $"export_statistik_{DateTime.Now:yyyy-MM-dd_HH-mm}.{(format == Repaircafe.Data.Services.ExportService.ExportFormat.Xlsx ? "xlsx" : "csv")}"
                : $"export_ersatzdb_{DateTime.Now:yyyy-MM-dd_HH-mm}.{(format == Repaircafe.Data.Services.ExportService.ExportFormat.Xlsx ? "xlsx" : "csv")}";

            var dlg = new SaveFileDialog
            {
                Title = "Export speichern unter...",
                InitialDirectory = ordner,
                FileName = dateinameVorschlag,
                Filter = format == Repaircafe.Data.Services.ExportService.ExportFormat.Xlsx
                    ? "Excel-Dateien (*.xlsx)|*.xlsx"
                    : "CSV-Dateien (*.csv)|*.csv",
                OverwritePrompt = true
            };

            if (dlg.ShowDialog() != true) return;

            try
            {
                Cursor = System.Windows.Input.Cursors.Wait;

                var alle = await App.Repository.GetAllAsync();
                var exportService = new Repaircafe.Data.Services.ExportService();

                if (variante == Repaircafe.Data.Services.ExportService.ExportVariante.Statistik)
                    exportService.ExportiereStatistik(alle, dlg.FileName, format);
                else
                    exportService.ExportiereErsatzDb(alle, dlg.FileName, format);

                Cursor = System.Windows.Input.Cursors.Arrow;

                Log($"Export ({variante}): {alle.Count()} Aufträge nach \"{dlg.FileName}\" exportiert");
                MessageBox.Show($"Export erfolgreich!\n\nDatei: {dlg.FileName}\nAnzahl: {alle.Count()}", "Export erfolgreich", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                Cursor = System.Windows.Input.Cursors.Arrow;
                MessageBox.Show("Fehler beim Export:\n" + ex.Message, "Export-Fehler", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ============ ANONYMISIERUNG ============

        private async System.Threading.Tasks.Task AktualisiereAnonymisierungStatistikAsync()
        {
            try
            {
                int monate = _einstellungen.AnonymisierungMonate;
                if (int.TryParse(TxtAnonymisierungMonate.Text, out int uiMonate) && uiMonate > 0)
                    monate = uiMonate;

                var service = new Repaircafe.Data.Services.AnonymisierungService(App.DbPath, App.Repository);
                int anzahl = await service.AnzahlZuLoeschenAsync(monate);

                if (anzahl == 0)
                {
                    TxtAnonymisierungStatistik.Text = "Keine Datensätze zu anonymisieren.";
                    TxtAnonymisierungStatistik.Foreground = Brushes.Green;
                    BtnAnonymisieren.IsEnabled = false;
                }
                else
                {
                    TxtAnonymisierungStatistik.Text = $"Es sind {anzahl} Datensätze älter als {monate} Monate und können gelöscht werden.";
                    TxtAnonymisierungStatistik.Foreground = Brushes.Red;
                    BtnAnonymisieren.IsEnabled = _istAdmin;
                }
            }
            catch (Exception ex)
            {
                TxtAnonymisierungStatistik.Text = "Fehler bei der Prüfung: " + ex.Message;
                TxtAnonymisierungStatistik.Foreground = Brushes.Red;
                BtnAnonymisieren.IsEnabled = false;
            }
        }

        private async void Anonymisieren_Click(object sender, RoutedEventArgs e)
        {
            if (!_istAdmin)
            {
                MessageBox.Show("Nur Admins dürfen anonymisieren.", "Fehler", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int monate = _einstellungen.AnonymisierungMonate;
            if (int.TryParse(TxtAnonymisierungMonate.Text, out int uiMonate) && uiMonate > 0)
                monate = uiMonate;

            var service = new Repaircafe.Data.Services.AnonymisierungService(App.DbPath, App.Repository);
            int anzahl = await service.AnzahlZuLoeschenAsync(monate);

            if (anzahl == 0)
            {
                MessageBox.Show("Es gibt keine Datensätze zu anonymisieren.", "Hinweis", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (MessageBox.Show(
                $"Es werden {anzahl} Datensätze komplett gelöscht.\n\n" +
                "Wichtig: Denken Sie daran, ggf. vorher einen Statistik-Export zu erstellen, " +
                "da die Daten nach dem Löschen nicht mehr verfügbar sind.\n\n" +
                "Möchten Sie fortfahren?",
                "Anonymisierung bestätigen",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;

            // Admin-Passwort über eigenen Dialog abfragen (Passwort verdeckt)
            var dlg = new PasswordDialog("Bitte geben Sie Ihr Admin-Passwort ein, um die Anonymisierung zu bestätigen:")
            {
                Owner = this
            };

            if (dlg.ShowDialog() != true) return;

            string passwort = dlg.Passwort;

            var benutzer = await _benutzerRepository.GetByNameAsync(App.AktuellerBenutzerName);
            if (benutzer == null || !PasswortService.PruefePasswort(passwort, benutzer.PasswortHash))
            {
                MessageBox.Show("Falsches Passwort! Die Anonymisierung wurde abgebrochen.", "Fehler", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            try
            {
                int geloescht = await service.AnonymisiereAsync(monate);
                Log($"Anonymisierung: {geloescht} Datensätze gelöscht (Frist: {monate} Monate)");
                MessageBox.Show($"{geloescht} Datensätze wurden erfolgreich anonymisiert (gelöscht).", "Anonymisierung erfolgreich", MessageBoxButton.OK, MessageBoxImage.Information);
                await AktualisiereAnonymisierungStatistikAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Fehler bei der Anonymisierung:\n" + ex.Message, "Anonymisierungs-Fehler", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ============ BACKUP ============

        private void BackupPfadWaehlen_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFolderDialog { Title = "Backup-Ordner auswählen" };

            var aktuellerPfad = TxtBackupPfad.Text?.Trim();
            if (!string.IsNullOrEmpty(aktuellerPfad))
            {
                if (Repaircafe.Data.Services.NetzwerkService.IstNetzwerkPfad(aktuellerPfad))
                {
                    Repaircafe.Data.Services.NetzwerkService.Verbinde(
                        aktuellerPfad,
                        TxtBackupBenutzer.Text?.Trim(),
                        TxtBackupPasswort.Password);
                }

                if (System.IO.Directory.Exists(aktuellerPfad))
                    dlg.InitialDirectory = aktuellerPfad;
            }

            if (dlg.ShowDialog() == true)
            {
                TxtBackupPfad.Text = dlg.FolderName;
            }
        }

        private void BackupOrdnerOeffnen_Click(object sender, RoutedEventArgs e)
        {
            var pfad = TxtBackupPfad.Text?.Trim();
            if (string.IsNullOrEmpty(pfad))
            {
                MessageBox.Show("Der Backup-Pfad ist leer.", "Fehler", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (Repaircafe.Data.Services.NetzwerkService.IstNetzwerkPfad(pfad))
            {
                Repaircafe.Data.Services.NetzwerkService.Verbinde(
                    pfad,
                    TxtBackupBenutzer.Text?.Trim(),
                    TxtBackupPasswort.Password);
            }

            if (!System.IO.Directory.Exists(pfad))
            {
                MessageBox.Show("Der Backup-Pfad existiert nicht (NAS nicht erreichbar?).", "Fehler", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            System.Diagnostics.Process.Start("explorer.exe", pfad);
        }

        private void BackupErstellen_Click(object sender, RoutedEventArgs e)
        {
            var zielPfad = TxtBackupPfad.Text?.Trim();
            if (string.IsNullOrEmpty(zielPfad))
            {
                MessageBox.Show("Bitte wählen Sie zuerst einen Backup-Pfad aus.", "Fehler", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                int tage = 30;
                int.TryParse(TxtBackupAufbewahrung.Text, out tage);

                Repaircafe.Data.Services.BackupService.ErstelleBackup(
                    App.DbPath,
                    zielPfad,
                    tage,
                    TxtBackupBenutzer.Text?.Trim(),
                    TxtBackupPasswort.Password);

                Log($"Manuelles Backup erstellt: \"{zielPfad}\"");
                MessageBox.Show($"Backup erfolgreich erstellt!\n\nPfad: {zielPfad}", "Backup erfolgreich", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Fehler beim Backup:\n" + ex.Message, "Backup-Fehler", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BackupWiederherstellen_Click(object sender, RoutedEventArgs e)
        {
            var zielPfad = TxtBackupPfad.Text?.Trim();
            if (string.IsNullOrEmpty(zielPfad))
            {
                MessageBox.Show("Bitte wählen Sie zuerst einen Backup-Pfad aus.", "Fehler", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (Repaircafe.Data.Services.NetzwerkService.IstNetzwerkPfad(zielPfad))
            {
                bool verbunden = Repaircafe.Data.Services.NetzwerkService.Verbinde(
                    zielPfad,
                    TxtBackupBenutzer.Text?.Trim(),
                    TxtBackupPasswort.Password);

                if (!verbunden)
                {
                    MessageBox.Show("Die Verbindung zur NAS konnte nicht hergestellt werden. Bitte Benutzername und Passwort prüfen.",
                        "Fehler", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
            }

            if (!System.IO.Directory.Exists(zielPfad))
            {
                MessageBox.Show("Der Backup-Pfad existiert nicht oder ist leer.", "Fehler", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var dlg = new OpenFileDialog
            {
                Title = "Backup-Datei zum Wiederherstellen auswählen",
                InitialDirectory = zielPfad,
                Filter = "Datenbank-Backups (*.db)|*.db|Alle Dateien (*.*)|*.*"
            };

            if (dlg.ShowDialog() != true) return;

            if (MessageBox.Show("ACHTUNG: Die aktuelle Datenbank wird überschrieben!\n\nMöchten Sie wirklich fortfahren?",
                                "Wiederherstellung bestätigen",
                                MessageBoxButton.YesNo,
                                MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;

            try
            {
                string sicherheitskopie = App.DbPath + ".vor_restore";
                if (System.IO.File.Exists(App.DbPath))
                    System.IO.File.Copy(App.DbPath, sicherheitskopie, true);

                System.IO.File.Copy(dlg.FileName, App.DbPath, true);

                Log($"Backup wiederhergestellt aus: \"{dlg.FileName}\"");
                MessageBox.Show("Wiederherstellung erfolgreich!\n\nBitte starten Sie das Programm neu, damit die Änderungen wirksam werden.",
                                "Restore erfolgreich", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Fehler bei der Wiederherstellung:\n" + ex.Message, "Restore-Fehler", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ============ SYNC ============

        private async void SyncTest_Click(object sender, RoutedEventArgs e)
        {
            var url = TxtRestEndpunkt.Text?.Trim();
            if (string.IsNullOrWhiteSpace(url))
            {
                MessageBox.Show("Bitte geben Sie einen REST-Endpunkt ein.", "Fehler", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            BtnSyncTest.IsEnabled = false;
            TxtSyncStatus.Text = "Teste Verbindung...";

            try
            {
                using var client = new System.Net.Http.HttpClient();
                client.Timeout = TimeSpan.FromSeconds(5);

                var response = await client.GetAsync($"{url}/health");

                if (response.IsSuccessStatusCode)
                {
                    TxtSyncStatus.Text = "✓ Verbindung erfolgreich!";
                    TxtSyncStatus.Foreground = Brushes.Green;
                }
                else
                {
                    TxtSyncStatus.Text = $"✗ Server antwortet mit Fehler: {response.StatusCode}";
                    TxtSyncStatus.Foreground = Brushes.Red;
                }
            }
            catch (Exception ex)
            {
                TxtSyncStatus.Text = $"✗ Verbindung fehlgeschlagen: {ex.Message}";
                TxtSyncStatus.Foreground = Brushes.Red;
            }
            finally
            {
                BtnSyncTest.IsEnabled = true;
            }
        }

        // ============ SPEICHERN ============

        private void Speichern_Click(object sender, RoutedEventArgs e)
        {
            var alt = _sicherungskopie;

            _einstellungen.PrimaryColor = TxtPrimary.Text?.Trim() ?? "#F07C0E";
            _einstellungen.SecondaryColor = TxtSecondary.Text?.Trim() ?? "#7BABAC";
            _einstellungen.NeutralColor = TxtNeutral.Text?.Trim() ?? "#C8C2BE";
            _einstellungen.DangerColor = TxtDanger.Text?.Trim() ?? "#C11629";

            if (RbSystem.IsChecked == true) _einstellungen.DarkMode = "System";
            else if (RbHell.IsChecked == true) _einstellungen.DarkMode = "Hell";
            else if (RbDunkel.IsChecked == true) _einstellungen.DarkMode = "Dunkel";

            if (RbKlein.IsChecked == true) _einstellungen.Schriftgroesse = "Klein";
            else if (RbMittel.IsChecked == true) _einstellungen.Schriftgroesse = "Mittel";
            else if (RbGross.IsChecked == true) _einstellungen.Schriftgroesse = "Groß";

            _einstellungen.Stationsname = TxtStationsname.Text?.Trim() ?? string.Empty;
            _einstellungen.Anschrift = TxtAnschrift.Text?.Trim() ?? string.Empty;
            _einstellungen.Ausstellungsort = TxtAusstellungsort.Text?.Trim() ?? string.Empty;
            _einstellungen.Telefon = TxtTelefon.Text?.Trim() ?? string.Empty;
            _einstellungen.Webseite = TxtWebseite.Text?.Trim() ?? string.Empty;
            _einstellungen.Email = TxtEmail.Text?.Trim() ?? string.Empty;
            _einstellungen.Oeffnungszeiten = TxtOeffnungszeiten.Text?.Trim() ?? string.Empty;
            _einstellungen.LogoPfad = TxtLogoPfad.Text?.Trim() ?? string.Empty;
            _einstellungen.IdPraefix = string.IsNullOrWhiteSpace(TxtIdPraefix.Text) ? "R" : TxtIdPraefix.Text.Trim();

            _einstellungen.Waehrung = (CmbWaehrung.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "EUR";

            if (decimal.TryParse(TxtVerbrauchsmaterialien.Text, NumberStyles.Any, CultureInfo.CurrentCulture, out decimal vbm))
                _einstellungen.VerbrauchsmaterialienDefault = vbm;

            if (int.TryParse(TxtAlarmSchwelle.Text, out int alarm) && alarm > 0)
                _einstellungen.AlarmSchwelleWochen = alarm;

            _einstellungen.HaftungsPdfPfad = TxtHaftungsPdf.Text?.Trim() ?? string.Empty;
            _einstellungen.HaftungsbegrenzungNotwendig = ChkHaftungBegrenzung.IsChecked.GetValueOrDefault();

            _einstellungen.StandardDrucker = CmbStandardDrucker.SelectedItem?.ToString() ?? "Microsoft Print to PDF";
            _einstellungen.Etikettendrucker = CmbEtikettendrucker.SelectedItem?.ToString() ?? "Microsoft Print to PDF";
            _einstellungen.EtikettenModus = (CmbEtikettenModus.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "A8";
            _einstellungen.Schneidelinien = ChkSchneidelinien.IsChecked.GetValueOrDefault();

            _einstellungen.BackupZiel = (CmbBackupZiel.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "NAS";
            _einstellungen.BackupPfad = TxtBackupPfad.Text?.Trim() ?? string.Empty;
            if (int.TryParse(TxtBackupAufbewahrung.Text, out int aufbewahrung) && aufbewahrung > 0)
                _einstellungen.BackupAufbewahrung = aufbewahrung;
            _einstellungen.BackupBeimBeenden = ChkBackupBeimBeenden.IsChecked.GetValueOrDefault();
            _einstellungen.BackupBenutzer = TxtBackupBenutzer.Text?.Trim() ?? string.Empty;
            _einstellungen.BackupPasswort = TxtBackupPasswort.Password ?? string.Empty;

            _einstellungen.SyncAktiviert = ChkSyncAktiviert.IsChecked.GetValueOrDefault();
            _einstellungen.RestEndpunkt = TxtRestEndpunkt.Text?.Trim() ?? string.Empty;
            _einstellungen.SyncPasswort = TxtSyncPasswort.Password ?? string.Empty;
            if (int.TryParse(TxtSyncIntervall.Text, out int intervall) && intervall > 0)
                _einstellungen.SyncIntervallSekunden = intervall;

            _einstellungen.ExportOrdner = TxtExportOrdner.Text?.Trim() ?? string.Empty;
            if (int.TryParse(TxtAnonymisierungMonate.Text, out int anonMonate) && anonMonate > 0)
                _einstellungen.AnonymisierungMonate = anonMonate;

            _settingsService.Speichern(_einstellungen);

            // Logging
            LogAenderung("Primärfarbe", alt.PrimaryColor, _einstellungen.PrimaryColor);
            LogAenderung("Sekundärfarbe", alt.SecondaryColor, _einstellungen.SecondaryColor);
            LogAenderung("Neutralfarbe", alt.NeutralColor, _einstellungen.NeutralColor);
            LogAenderung("Gefahrenfarbe", alt.DangerColor, _einstellungen.DangerColor);
            LogAenderung("DarkMode", alt.DarkMode, _einstellungen.DarkMode);
            LogAenderung("Schriftgroesse", alt.Schriftgroesse, _einstellungen.Schriftgroesse);

            LogAenderung("Stationsname", alt.Stationsname, _einstellungen.Stationsname);
            LogAenderung("Anschrift", alt.Anschrift, _einstellungen.Anschrift);
            LogAenderung("Ausstellungsort", alt.Ausstellungsort, _einstellungen.Ausstellungsort);
            LogAenderung("Telefon", alt.Telefon, _einstellungen.Telefon);
            LogAenderung("Webseite", alt.Webseite, _einstellungen.Webseite);
            LogAenderung("E-Mail", alt.Email, _einstellungen.Email);
            LogAenderung("Öffnungszeiten", alt.Oeffnungszeiten, _einstellungen.Oeffnungszeiten);
            LogAenderung("Logo-Pfad", alt.LogoPfad, _einstellungen.LogoPfad);
            LogAenderung("ID-Präfix", alt.IdPraefix, _einstellungen.IdPraefix);
            LogAenderung("Währung", alt.Waehrung, _einstellungen.Waehrung);
            LogAenderung("Verbrauchsmaterialien-Default", alt.VerbrauchsmaterialienDefault.ToString("0.00"), _einstellungen.VerbrauchsmaterialienDefault.ToString("0.00"));
            LogAenderung("Alarm-Schwelle (Wochen)", alt.AlarmSchwelleWochen.ToString(), _einstellungen.AlarmSchwelleWochen.ToString());
            LogAenderung("Haftungs-PDF-Pfad", alt.HaftungsPdfPfad, _einstellungen.HaftungsPdfPfad);
            LogAenderung("Haftungsbegrenzung notwendig", alt.HaftungsbegrenzungNotwendig.ToString(), _einstellungen.HaftungsbegrenzungNotwendig.ToString());

            LogAenderung("Standarddrucker", alt.StandardDrucker, _einstellungen.StandardDrucker);
            LogAenderung("Etikettendrucker", alt.Etikettendrucker, _einstellungen.Etikettendrucker);
            LogAenderung("Etiketten-Modus", alt.EtikettenModus, _einstellungen.EtikettenModus);
            LogAenderung("Schneidelinien", alt.Schneidelinien.ToString(), _einstellungen.Schneidelinien.ToString());

            LogAenderung("Backup-Ziel", alt.BackupZiel, _einstellungen.BackupZiel);
            LogAenderung("Backup-Pfad", alt.BackupPfad, _einstellungen.BackupPfad);
            LogAenderung("Backup-Aufbewahrung (Tage)", alt.BackupAufbewahrung.ToString(), _einstellungen.BackupAufbewahrung.ToString());
            LogAenderung("Backup beim Beenden", alt.BackupBeimBeenden.ToString(), _einstellungen.BackupBeimBeenden.ToString());
            LogAenderung("Backup-Benutzer", alt.BackupBenutzer, _einstellungen.BackupBenutzer);
            if (alt.BackupPasswort != _einstellungen.BackupPasswort)
                Log("Einstellung geändert: Backup-Passwort (geändert)");

            LogAenderung("Sync aktiviert", alt.SyncAktiviert.ToString(), _einstellungen.SyncAktiviert.ToString());
            LogAenderung("Sync REST-Endpunkt", alt.RestEndpunkt, _einstellungen.RestEndpunkt);
            if (alt.SyncPasswort != _einstellungen.SyncPasswort)
                Log("Einstellung geändert: Sync-Passwort (geändert)");
            LogAenderung("Sync-Intervall (Sekunden)", alt.SyncIntervallSekunden.ToString(), _einstellungen.SyncIntervallSekunden.ToString());

            LogAenderung("Export-Ordner", alt.ExportOrdner, _einstellungen.ExportOrdner);
            LogAenderung("Anonymisierung (Monate)", alt.AnonymisierungMonate.ToString(), _einstellungen.AnonymisierungMonate.ToString());

            try { Repaircafe.UI.Services.ThemeService.ApplyTheme(_einstellungen); } catch { }
        }

        private void Abbrechen_Click(object sender, RoutedEventArgs e)
        {
            _einstellungen.PrimaryColor = _sicherungskopie.PrimaryColor;
            _einstellungen.SecondaryColor = _sicherungskopie.SecondaryColor;
            _einstellungen.NeutralColor = _sicherungskopie.NeutralColor;
            _einstellungen.DangerColor = _sicherungskopie.DangerColor;

            _einstellungen.DarkMode = _sicherungskopie.DarkMode;
            _einstellungen.Schriftgroesse = _sicherungskopie.Schriftgroesse;

            _einstellungen.Stationsname = _sicherungskopie.Stationsname;
            _einstellungen.Anschrift = _sicherungskopie.Anschrift;
            _einstellungen.Ausstellungsort = _sicherungskopie.Ausstellungsort;
            _einstellungen.Telefon = _sicherungskopie.Telefon;
            _einstellungen.Webseite = _sicherungskopie.Webseite;
            _einstellungen.Email = _sicherungskopie.Email;
            _einstellungen.Oeffnungszeiten = _sicherungskopie.Oeffnungszeiten;
            _einstellungen.LogoPfad = _sicherungskopie.LogoPfad;
            _einstellungen.IdPraefix = _sicherungskopie.IdPraefix;
            _einstellungen.Waehrung = _sicherungskopie.Waehrung;
            _einstellungen.VerbrauchsmaterialienDefault = _sicherungskopie.VerbrauchsmaterialienDefault;
            _einstellungen.AlarmSchwelleWochen = _sicherungskopie.AlarmSchwelleWochen;
            _einstellungen.HaftungsPdfPfad = _sicherungskopie.HaftungsPdfPfad;
            _einstellungen.HaftungsbegrenzungNotwendig = _sicherungskopie.HaftungsbegrenzungNotwendig;

            _einstellungen.StandardDrucker = _sicherungskopie.StandardDrucker;
            _einstellungen.Etikettendrucker = _sicherungskopie.Etikettendrucker;
            _einstellungen.EtikettenModus = _sicherungskopie.EtikettenModus;
            _einstellungen.Schneidelinien = _sicherungskopie.Schneidelinien;

            _einstellungen.BackupZiel = _sicherungskopie.BackupZiel;
            _einstellungen.BackupPfad = _sicherungskopie.BackupPfad;
            _einstellungen.BackupAufbewahrung = _sicherungskopie.BackupAufbewahrung;
            _einstellungen.BackupBeimBeenden = _sicherungskopie.BackupBeimBeenden;
            _einstellungen.BackupBenutzer = _sicherungskopie.BackupBenutzer;
            _einstellungen.BackupPasswort = _sicherungskopie.BackupPasswort;

            _einstellungen.SyncAktiviert = _sicherungskopie.SyncAktiviert;
            _einstellungen.RestEndpunkt = _sicherungskopie.RestEndpunkt;
            _einstellungen.SyncPasswort = _sicherungskopie.SyncPasswort;
            _einstellungen.SyncIntervallSekunden = _sicherungskopie.SyncIntervallSekunden;

            _einstellungen.ExportOrdner = _sicherungskopie.ExportOrdner;
            _einstellungen.AnonymisierungMonate = _sicherungskopie.AnonymisierungMonate;

            LadeEinstellungenInUi();
            WaehleTab(_einstellungen.LetzterEinstellungenTab);
        }

        private void Schliessen_Click(object sender, RoutedEventArgs e) => Close();
    }
}