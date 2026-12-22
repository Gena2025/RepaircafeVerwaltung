using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Repaircafe.Core.Abstractions;
using Repaircafe.Core.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;

namespace Repaircafe.UI.ViewModels;

public partial class ListenViewModel : ObservableObject
{
    private readonly IAuftragRepository _repository;
    private List<Auftrag> _alleAuftraege = new();

    [ObservableProperty]
    private ObservableCollection<Auftrag> _auftraege = new();

    [ObservableProperty]
    private string _aktiverFilter = "Alle";

    [ObservableProperty]
    private string _suchtext = string.Empty;

    [ObservableProperty] private int _anzahlAbgegeben;
    [ObservableProperty] private int _anzahlErsatzteil;
    [ObservableProperty] private int _anzahlInArbeit;
    [ObservableProperty] private int _anzahlNichtRep;
    [ObservableProperty] private int _anzahlUeberfaellig;
    [ObservableProperty] private int _anzahlAlle;

    public bool IstAdmin { get; }

    public double[] SpaltenBreiten { get; private set; }

    public ListenViewModel(IAuftragRepository repository, bool istAdmin = false)
    {
        _repository = repository;
        IstAdmin = istAdmin;
        SpaltenBreiten = ParseSpaltenBreiten(App.SettingsService.AktuelleEinstellungen.SpaltenBreiten);
    }

    private double[] ParseSpaltenBreiten(string csv)
    {
        var defaultBreiten = new double[] { 90, 100, 120, 120, 140, 150, 170, 140, 130 };
        if (string.IsNullOrEmpty(csv)) return defaultBreiten;

        try
        {
            var teile = csv.Split(',');
            if (teile.Length != 9) return defaultBreiten;

            var result = new double[9];
            for (int i = 0; i < 9; i++)
            {
                if (!double.TryParse(teile[i], out result[i])) return defaultBreiten;
            }
            return result;
        }
        catch
        {
            return defaultBreiten;
        }
    }

    public void SpeichereSpaltenBreiten(double[] breiten)
    {
        var einstellungen = App.SettingsService.AktuelleEinstellungen;
        einstellungen.SpaltenBreiten = string.Join(",", breiten.Select(b => (int)b));
        App.SettingsService.Speichern(einstellungen);
    }

    public async Task LadenAsync()
    {
        var daten = await _repository.GetAllAsync();

        // Stornierte Aufträge: nur für Admins sichtbar, für Nicht-Admins komplett ausgeblendet.
        _alleAuftraege = daten.Where(a => !a.Storniert || IstAdmin).ToList();

        var schwelleWochen = App.SettingsService.AktuelleEinstellungen.AlarmSchwelleWochen;

        foreach (var auftrag in _alleAuftraege)
        {
            auftrag.AlarmSchwelleWochen = schwelleWochen;
            auftrag.BerechneUeberfaelligkeit();
        }

        AnzahlAbgegeben = _alleAuftraege.Count(a => a.Status?.Trim().ToLower() == "abgegeben");
        AnzahlErsatzteil = _alleAuftraege.Count(a => a.Status?.Trim().ToLower() == "ersatzteil bestellt");
        AnzahlInArbeit = _alleAuftraege.Count(a => a.Status?.Trim().ToLower() == "in arbeit");
        AnzahlNichtRep = _alleAuftraege.Count(a => a.Status?.Trim().ToLower() == "nicht reparierbar");
        AnzahlUeberfaellig = _alleAuftraege.Count(a => a.IstUeberfaellig);
        AnzahlAlle = _alleAuftraege.Count;

        FiltereAnzeigen();
    }

    partial void OnSuchtextChanged(string value) => FiltereAnzeigen();

    [RelayCommand]
    private void FilterSetzen(string filter)
    {
        AktiverFilter = filter;
        FiltereAnzeigen();
    }

    private void FiltereAnzeigen()
    {
        var gefiltert = _alleAuftraege.AsEnumerable();

        if (AktiverFilter != "Alle")
        {
            if (AktiverFilter == "Überfällig")
            {
                gefiltert = gefiltert.Where(a => a.IstUeberfaellig);
            }
            else
            {
                string suchStatus = AktiverFilter switch
                {
                    "Abgegeben" => "abgegeben",
                    "Ersatzteil" => "Ersatzteil bestellt",
                    "In Arbeit" => "in arbeit",
                    "Nicht rep." => "nicht reparierbar",
                    _ => AktiverFilter
                };
                gefiltert = gefiltert.Where(a => string.Equals(a.Status?.Trim(), suchStatus, StringComparison.OrdinalIgnoreCase));
            }
        }

        if (!string.IsNullOrWhiteSpace(Suchtext))
        {
            string lower = Suchtext.ToLower();
            gefiltert = gefiltert.Where(a =>
                (a.Nachname?.ToLower().Contains(lower) ?? false) ||
                (a.Vorname?.ToLower().Contains(lower) ?? false) ||
                (a.ReparaturObjekt?.ToLower().Contains(lower) ?? false) ||
                (a.BesucherabgabeId?.ToLower().Contains(lower) ?? false));
        }

        Auftraege.Clear();
        foreach (var item in gefiltert)
        {
            Auftraege.Add(item);
        }
    }
}