using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Repaircafe.Core.Abstractions;
using Repaircafe.Core.Models;
using Repaircafe.Core.Services;
using Repaircafe.Print.Documents;
using Repaircafe.Print.Printing;
using Repaircafe.Sync.Services;

namespace Repaircafe.UI.ViewModels;

public partial class ErfassenViewModel : ObservableObject
{
    private readonly IAuftragRepository _auftragRepository;
    private readonly IAktiverRepository _aktiverRepository;
    private readonly IIdGenerator _idGenerator;
    private readonly PrintService _printService;
    private readonly ISyncQueueRepository _syncQueueRepository;
    private Einstellungen _einstellungen;

    private bool _aktualisiereStatusListeAktiv = false;

    public ObservableCollection<Aktiver> AktiveListe { get; } = new();

    [ObservableProperty]
    private ObservableCollection<Auftrag> _vorschlaege = new();

    [ObservableProperty]
    private bool _istVorschlagPopupOffen;

    [ObservableProperty]
    private Auftrag _aktuellerAuftrag = new();

    [ObservableProperty]
    private Aktiver? _ausgewaehlterAktiver;

    [ObservableProperty]
    private string _statusText = "Bereit";

    [ObservableProperty]
    private bool _istBearbeitungsmodus;

    [ObservableProperty]
    private ObservableCollection<string> _erlaubteStatus = new();

    public string WaehrungsSymbol => _einstellungen.Waehrung switch
    {
        "USD" => "$",
        "GBP" => "£",
        "CHF" => "CHF",
        _ => "€"
    };

    public string SpeichernButtonText => IstBearbeitungsmodus ? "Aktualisieren" : "Speichern";

    partial void OnIstBearbeitungsmodusChanged(bool value)
    {
        OnPropertyChanged(nameof(SpeichernButtonText));
    }

    partial void OnAktuellerAuftragChanged(Auftrag value)
    {
        if (value != null)
        {
            value.PropertyChanged += async (s, e) =>
            {
                if (e.PropertyName == nameof(Auftrag.Status))
                {
                    AktualisiereStatusListe();
                }
                else if (e.PropertyName == nameof(Auftrag.Nachname))
                {
                    await SucheVorschlaegeAsync(value.Nachname);
                }
            };
            AktualisiereStatusListe();
        }
    }

    private void AktualisiereStatusListe()
    {
        if (AktuellerAuftrag == null || _aktualisiereStatusListeAktiv) return;

        _aktualisiereStatusListeAktiv = true;

        var neueStatusListe = AktuellerAuftrag.GetErlaubteFolgeStatus();

        if (ErlaubteStatus.SequenceEqual(neueStatusListe))
        {
            _aktualisiereStatusListeAktiv = false;
            return;
        }

        var statusZumEntfernen = ErlaubteStatus.Where(s => !neueStatusListe.Contains(s)).ToList();
        foreach (var s in statusZumEntfernen)
        {
            ErlaubteStatus.Remove(s);
        }

        foreach (var s in neueStatusListe)
        {
            if (!ErlaubteStatus.Contains(s))
            {
                ErlaubteStatus.Add(s);
            }
        }

        _aktualisiereStatusListeAktiv = false;
    }

    private async Task SucheVorschlaegeAsync(string nachname)
    {
        if (string.IsNullOrWhiteSpace(nachname) || nachname.Length < 2)
        {
            Vorschlaege.Clear();
            IstVorschlagPopupOffen = false;
            return;
        }

        try
        {
            var gefundene = await _auftragRepository.SearchBesucherAsync(nachname);

            var distinctVorschlaege = gefundene
                .GroupBy(a => new { a.Nachname, a.Vorname, a.Plz, a.Strasse })
                .Select(g => g.First())
                .Take(5)
                .ToList();

            Vorschlaege.Clear();
            foreach (var v in distinctVorschlaege)
            {
                Vorschlaege.Add(v);
            }

            IstVorschlagPopupOffen = Vorschlaege.Count > 0;
        }
        catch { }
    }

    public event Func<Task>? AuftragGespeichert;
    public event Action<string>? StatusGeaendert;

    public ErfassenViewModel(
        IAuftragRepository auftragRepository,
        IAktiverRepository aktiverRepository,
        IIdGenerator idGenerator,
        PrintService printService,
        ISyncQueueRepository syncQueueRepository,
        Einstellungen einstellungen)
    {
        _auftragRepository = auftragRepository ?? throw new ArgumentNullException(nameof(auftragRepository));
        _aktiverRepository = aktiverRepository ?? throw new ArgumentNullException(nameof(aktiverRepository));
        _idGenerator = idGenerator ?? throw new ArgumentNullException(nameof(idGenerator));
        _printService = printService ?? throw new ArgumentNullException(nameof(printService));
        _syncQueueRepository = syncQueueRepository ?? throw new ArgumentNullException(nameof(syncQueueRepository));
        _einstellungen = einstellungen ?? throw new ArgumentNullException(nameof(einstellungen));

        NeuerAuftrag();
        _ = AktiveLadenAsync();
    }

    public async Task AktiveLadenAsync()
    {
        try
        {
            var liste = await _aktiverRepository.GetAllAsync();
            AktiveListe.Clear();
            foreach (var a in liste.Where(x => x.Aktiv))
            {
                AktiveListe.Add(a);
            }
        }
        catch (Exception ex)
        {
            StatusText = "Fehler beim Laden der Aktiven: " + ex.Message;
            StatusGeaendert?.Invoke(StatusText);
        }
    }

    public void AktualisiereEinstellungen(Einstellungen neueEinstellungen)
    {
        _einstellungen = neueEinstellungen;
        if (AktuellerAuftrag.Id == 0)
        {
            AktuellerAuftrag.Verbrauchsmaterialien = _einstellungen.VerbrauchsmaterialienDefault;
        }
        OnPropertyChanged(nameof(WaehrungsSymbol));
    }

    [RelayCommand]
    private void NeuerAuftrag()
    {
        string praefix = string.IsNullOrWhiteSpace(_einstellungen.IdPraefix) ? "R" : _einstellungen.IdPraefix.Trim();

        AktuellerAuftrag = new Auftrag
        {
            BesucherabgabeId = _idGenerator.GenerateBesucherabgabeId(praefix),
            AbfrageCode = _idGenerator.GenerateAbfrageCode(praefix),
            AnnahmeDatum = DateTime.Today,
            Verbrauchsmaterialien = _einstellungen.VerbrauchsmaterialienDefault,
            Status = "abgegeben"
        };
        AusgewaehlterAktiver = null;
        IstBearbeitungsmodus = false;
        IstVorschlagPopupOffen = false;

        StatusText = "Neuer Auftrag angelegt.";
        StatusGeaendert?.Invoke(StatusText);
    }

    public void LadeAuftragZurBearbeitung(Auftrag auftrag)
    {
        if (auftrag == null) return;

        AktuellerAuftrag = auftrag;
        IstBearbeitungsmodus = true;

        AusgewaehlterAktiver = AktiveListe.FirstOrDefault(a => a.Id == auftrag.BearbeiterId);

        StatusText = $"Auftrag {auftrag.BesucherabgabeId} zur Bearbeitung geladen.";
        StatusGeaendert?.Invoke(StatusText);
    }

    [RelayCommand]
    private void VorschlagAuswaehlen(Auftrag? vorschlag)
    {
        if (vorschlag == null) return;

        AktuellerAuftrag.Nachname = vorschlag.Nachname;
        AktuellerAuftrag.Vorname = vorschlag.Vorname;
        AktuellerAuftrag.Rufnummer = vorschlag.Rufnummer;
        AktuellerAuftrag.Email = vorschlag.Email;
        AktuellerAuftrag.Plz = vorschlag.Plz;
        AktuellerAuftrag.Ort = vorschlag.Ort;
        AktuellerAuftrag.Strasse = vorschlag.Strasse;
        AktuellerAuftrag.Hausnummer = vorschlag.Hausnummer;

        IstVorschlagPopupOffen = false;
        Vorschlaege.Clear();
    }

    [RelayCommand]
    private async Task SpeichernAsync()
    {
        try
        {
            bool istNeu = AktuellerAuftrag.Id == 0;

            var fehlendeFelder = new List<string>();

            if (string.IsNullOrWhiteSpace(AktuellerAuftrag.Nachname)) fehlendeFelder.Add("Nachname");
            if (string.IsNullOrWhiteSpace(AktuellerAuftrag.Vorname)) fehlendeFelder.Add("Vorname");
            if (string.IsNullOrWhiteSpace(AktuellerAuftrag.Plz)) fehlendeFelder.Add("PLZ");
            if (string.IsNullOrWhiteSpace(AktuellerAuftrag.Ort)) fehlendeFelder.Add("Ort");
            if (string.IsNullOrWhiteSpace(AktuellerAuftrag.Strasse)) fehlendeFelder.Add("Straße");
            if (string.IsNullOrWhiteSpace(AktuellerAuftrag.Hausnummer)) fehlendeFelder.Add("Hausnummer");
            if (string.IsNullOrWhiteSpace(AktuellerAuftrag.Rufnummer)) fehlendeFelder.Add("Rufnummer");
            if (string.IsNullOrWhiteSpace(AktuellerAuftrag.ReparaturObjekt)) fehlendeFelder.Add("ReparaturObjekt");
            if (string.IsNullOrWhiteSpace(AktuellerAuftrag.MaengelBeschreibung)) fehlendeFelder.Add("Mängelbeschreibung");
            if (AktuellerAuftrag.Verbrauchsmaterialien <= 0) fehlendeFelder.Add("Verbrauchsmaterialien");
            if (!AktuellerAuftrag.HaftungUnterschrieben) fehlendeFelder.Add("Haftungsbegrenzung unterschrieben");

            if (fehlendeFelder.Any())
            {
                string meldung = "Bitte füllen Sie folgende Pflichtfelder aus:\n\n- " + string.Join("\n- ", fehlendeFelder);
                MessageBox.Show(meldung, "Pflichtfelder fehlen", MessageBoxButton.OK, MessageBoxImage.Warning);

                StatusText = "Fehler: Pflichtfelder fehlen.";
                StatusGeaendert?.Invoke(StatusText);
                return;
            }

            if (AusgewaehlterAktiver != null)
            {
                AktuellerAuftrag.BearbeiterId = AusgewaehlterAktiver.Id;
            }

            AktuellerAuftrag.GeaendertAm = DateTime.Now;
            AktuellerAuftrag.StatusGesetztAm = DateTime.Now;

            if (istNeu)
            {
                int neueId = await _auftragRepository.InsertAsync(AktuellerAuftrag);
                AktuellerAuftrag.Id = neueId;
                StatusText = "Auftrag erfolgreich gespeichert.";
                IstBearbeitungsmodus = true;
            }
            else
            {
                await _auftragRepository.UpdateAsync(AktuellerAuftrag);
                StatusText = $"Auftrag auf '{AktuellerAuftrag.Status}' aktualisiert.";
            }

            if (AktuellerAuftrag.Id > 0)
            {
                try
                {
                    var payload = SyncService.ErstelleAnonymenPayload(AktuellerAuftrag);
                    await _syncQueueRepository.InsertAsync(new SyncQueueItem
                    {
                        AuftragId = AktuellerAuftrag.Id,
                        Operation = istNeu ? "Insert" : "Update",
                        PayloadJson = payload,
                        Zeitstempel = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                        Gesendet = false
                    });
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine("SyncQueue-Fehler (Speichern): " + ex.Message);
                }
            }

            if (AuftragGespeichert != null)
            {
                await AuftragGespeichert.Invoke();
            }

            StatusGeaendert?.Invoke(StatusText);
        }
        catch (Exception ex)
        {
            StatusText = "Fehler beim Speichern: " + ex.Message;
            StatusGeaendert?.Invoke(StatusText);
            MessageBox.Show("Fehler beim Speichern:\n" + ex.Message, "Fehler", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private async Task StornierenAsync()
    {
        if (AktuellerAuftrag.Id == 0)
        {
            StatusText = "Es gibt keinen gespeicherten Auftrag zum Stornieren.";
            StatusGeaendert?.Invoke(StatusText);
            NeuerAuftrag();
            return;
        }

        var result = MessageBox.Show($"Möchten Sie den Auftrag {AktuellerAuftrag.BesucherabgabeId} wirklich stornieren?",
                                     "Stornieren bestätigen", MessageBoxButton.YesNo, MessageBoxImage.Question);

        if (result == MessageBoxResult.Yes)
        {
            try
            {
                string besucherabgabeId = AktuellerAuftrag.BesucherabgabeId;

                AktuellerAuftrag.Storniert = true;
                AktuellerAuftrag.GeaendertAm = DateTime.Now;
                await _auftragRepository.UpdateAsync(AktuellerAuftrag);

                if (AktuellerAuftrag.Id > 0)
                {
                    try
                    {
                        var payload = SyncService.ErstelleAnonymenPayload(AktuellerAuftrag);
                        await _syncQueueRepository.InsertAsync(new SyncQueueItem
                        {
                            AuftragId = AktuellerAuftrag.Id,
                            Operation = "Delete",
                            PayloadJson = payload,
                            Zeitstempel = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                            Gesendet = false
                        });
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine("SyncQueue-Fehler (Storno): " + ex.Message);
                    }
                }

                try
                {
                    Repaircafe.Data.Services.LogService.Schreibe(
                        App.AktuellerBenutzerName,
                        $"Auftrag {besucherabgabeId} storniert");
                }
                catch { }

                if (AuftragGespeichert != null)
                {
                    await AuftragGespeichert.Invoke();
                }

                StatusText = $"Auftrag {besucherabgabeId} wurde storniert.";
                StatusGeaendert?.Invoke(StatusText);
                NeuerAuftrag();
            }
            catch (Exception ex)
            {
                StatusText = "Fehler beim Stornieren: " + ex.Message;
                StatusGeaendert?.Invoke(StatusText);
                MessageBox.Show("Fehler beim Stornieren:\n" + ex.Message, "Fehler", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    // ==========================================
    // DRUCK-LOGIK
    // ==========================================

    [RelayCommand]
    private async Task AlleDruckenAsync()
    {
        if (AktuellerAuftrag == null) return;

        try
        {
            StatusText = "Sende alle Dokumente an Drucker...";
            StatusGeaendert?.Invoke(StatusText);

            if (!string.IsNullOrEmpty(_einstellungen.HaftungsPdfPfad) && System.IO.File.Exists(_einstellungen.HaftungsPdfPfad))
            {
                var haftungDoc = new HaftungDocument();
                var pdfHaftung = haftungDoc.Generate(AktuellerAuftrag, _einstellungen);
                await _printService.DruckePdfAsync(pdfHaftung, _einstellungen.StandardDrucker, "Haftung", PapierGroesse.A4);
            }

            var repDoc = new ReparaturauftragDocument();
            var pdfReparatur = repDoc.Generate(AktuellerAuftrag, _einstellungen);
            await _printService.DruckePdfAsync(pdfReparatur, _einstellungen.StandardDrucker, "Reparaturauftrag", PapierGroesse.A4);

            var etikettDoc = new EtikettenDocument();
            if (_einstellungen.EtikettenModus == "A4")
            {
                var pdfA4 = etikettDoc.GenerateAuftragsetikett(AktuellerAuftrag, _einstellungen);
                await _printService.DruckePdfAsync(pdfA4, _einstellungen.StandardDrucker, "Etiketten_A4", PapierGroesse.A4);
            }
            else
            {
                var pdfEtikett = etikettDoc.GenerateAuftragsetikett(AktuellerAuftrag, _einstellungen);
                await _printService.DruckePdfAsync(pdfEtikett, _einstellungen.Etikettendrucker, "Auftragsetikett", PapierGroesse.Etikett70x50);

                var pdfGeraet = etikettDoc.GenerateGeraeteetikett(AktuellerAuftrag, _einstellungen);
                await _printService.DruckePdfAsync(pdfGeraet, _einstellungen.Etikettendrucker, "Geraeteetikett", PapierGroesse.Etikett70x50);

                var pdfAbhol = etikettDoc.GenerateAbholschein(AktuellerAuftrag, _einstellungen);
                await _printService.DruckePdfAsync(pdfAbhol, _einstellungen.Etikettendrucker, "Abholschein", PapierGroesse.Etikett70x50);
            }

            StatusText = "Alle Dokumente erfolgreich an Drucker gesendet.";
            StatusGeaendert?.Invoke(StatusText);
        }
        catch (Exception ex)
        {
            StatusText = "Fehler beim Drucken: " + ex.Message;
            StatusGeaendert?.Invoke(StatusText);
            MessageBox.Show("Fehler beim Drucken:\n" + ex.Message, "Druckfehler", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private async Task ReparaturauftragDruckenAsync()
    {
        if (AktuellerAuftrag == null) return;
        try
        {
            StatusText = "Sende Reparaturauftrag an Drucker...";
            StatusGeaendert?.Invoke(StatusText);

            var doc = new ReparaturauftragDocument();
            var pdf = doc.Generate(AktuellerAuftrag, _einstellungen);
            await _printService.DruckePdfAsync(pdf, _einstellungen.StandardDrucker, "Reparaturauftrag", PapierGroesse.A4);

            StatusText = "Reparaturauftrag an Drucker gesendet.";
            StatusGeaendert?.Invoke(StatusText);
        }
        catch (Exception ex)
        {
            StatusText = "Fehler beim Drucken: " + ex.Message;
            StatusGeaendert?.Invoke(StatusText);
            MessageBox.Show("Fehler beim Drucken:\n" + ex.Message, "Druckfehler", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private async Task HaftungDruckenAsync()
    {
        if (AktuellerAuftrag == null) return;
        try
        {
            StatusText = "Sende Haftungs-PDF an Drucker...";
            StatusGeaendert?.Invoke(StatusText);

            var doc = new HaftungDocument();
            var pdf = doc.Generate(AktuellerAuftrag, _einstellungen);
            await _printService.DruckePdfAsync(pdf, _einstellungen.StandardDrucker, "Haftung", PapierGroesse.A4);

            StatusText = "Haftungs-PDF an Drucker gesendet.";
            StatusGeaendert?.Invoke(StatusText);
        }
        catch (Exception ex)
        {
            StatusText = "Fehler beim Drucken: " + ex.Message;
            StatusGeaendert?.Invoke(StatusText);
            MessageBox.Show("Fehler beim Drucken:\n" + ex.Message, "Druckfehler", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private async Task AuftragsetikettenDruckenAsync()
    {
        if (AktuellerAuftrag == null) return;
        try
        {
            StatusText = "Sende Auftragsetikett an Drucker...";
            StatusGeaendert?.Invoke(StatusText);

            var doc = new EtikettenDocument();
            var pdf = doc.GenerateAuftragsetikett(AktuellerAuftrag, _einstellungen);

            if (_einstellungen.EtikettenModus == "A4")
            {
                await _printService.DruckePdfAsync(pdf, _einstellungen.StandardDrucker, "Auftragsetikett", PapierGroesse.A4);
            }
            else
            {
                await _printService.DruckePdfAsync(pdf, _einstellungen.Etikettendrucker, "Auftragsetikett", PapierGroesse.Etikett70x50);
            }

            StatusText = "Auftragsetikett an Drucker gesendet.";
            StatusGeaendert?.Invoke(StatusText);
        }
        catch (Exception ex)
        {
            StatusText = "Fehler beim Drucken: " + ex.Message;
            StatusGeaendert?.Invoke(StatusText);
            MessageBox.Show("Fehler beim Drucken:\n" + ex.Message, "Druckfehler", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private async Task GeraeteetikettDruckenAsync()
    {
        if (AktuellerAuftrag == null) return;
        try
        {
            StatusText = "Sende Geräteetikett an Drucker...";
            StatusGeaendert?.Invoke(StatusText);

            var doc = new EtikettenDocument();
            var pdf = doc.GenerateGeraeteetikett(AktuellerAuftrag, _einstellungen);

            if (_einstellungen.EtikettenModus == "A4")
            {
                await _printService.DruckePdfAsync(pdf, _einstellungen.StandardDrucker, "Geraeteetikett", PapierGroesse.A4);
            }
            else
            {
                await _printService.DruckePdfAsync(pdf, _einstellungen.Etikettendrucker, "Geraeteetikett", PapierGroesse.Etikett70x50);
            }

            StatusText = "Geräteetikett an Drucker gesendet.";
            StatusGeaendert?.Invoke(StatusText);
        }
        catch (Exception ex)
        {
            StatusText = "Fehler beim Drucken: " + ex.Message;
            StatusGeaendert?.Invoke(StatusText);
            MessageBox.Show("Fehler beim Drucken:\n" + ex.Message, "Druckfehler", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private async Task AbholscheinDruckenAsync()
    {
        if (AktuellerAuftrag == null) return;
        try
        {
            StatusText = "Sende Abholschein an Drucker...";
            StatusGeaendert?.Invoke(StatusText);

            var doc = new EtikettenDocument();
            var pdf = doc.GenerateAbholschein(AktuellerAuftrag, _einstellungen);

            if (_einstellungen.EtikettenModus == "A4")
            {
                await _printService.DruckePdfAsync(pdf, _einstellungen.StandardDrucker, "Abholschein", PapierGroesse.A4);
            }
            else
            {
                await _printService.DruckePdfAsync(pdf, _einstellungen.Etikettendrucker, "Abholschein", PapierGroesse.Etikett70x50);
            }

            StatusText = "Abholschein an Drucker gesendet.";
            StatusGeaendert?.Invoke(StatusText);
        }
        catch (Exception ex)
        {
            StatusText = "Fehler beim Drucken: " + ex.Message;
            StatusGeaendert?.Invoke(StatusText);
            MessageBox.Show("Fehler beim Drucken:\n" + ex.Message, "Druckfehler", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}