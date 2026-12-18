using System;
using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Repaircafe.Core.Models;

public partial class Auftrag : ObservableObject
{
    public int Id { get; set; }

    [ObservableProperty]
    private string _besucherabgabeId = string.Empty;

    [ObservableProperty]
    private string _abfrageCode = string.Empty;

    [ObservableProperty]
    private DateTime _annahmeDatum = DateTime.Today;

    [ObservableProperty]
    private DateTime? _termin;

    [ObservableProperty]
    private DateTime? _abholDatum;

    [ObservableProperty]
    private string _nachname = string.Empty;

    [ObservableProperty]
    private string _vorname = string.Empty;

    [ObservableProperty]
    private string _rufnummer = string.Empty;

    [ObservableProperty]
    private string? _email;

    [ObservableProperty]
    private string _plz = string.Empty;

    [ObservableProperty]
    private string _ort = string.Empty;

    [ObservableProperty]
    private string _strasse = string.Empty;

    [ObservableProperty]
    private string _hausnummer = string.Empty;

    [ObservableProperty]
    private string _reparaturObjekt = string.Empty;

    [ObservableProperty]
    private string? _zubehoer;

    [ObservableProperty]
    private string _maengelBeschreibung = string.Empty;

    [ObservableProperty]
    private decimal? _limit;

    [ObservableProperty]
    private decimal _verbrauchsmaterialien = 7.50m;

    [ObservableProperty]
    private int? _bearbeiterId;

    [ObservableProperty]
    private string _status = "abgegeben";

    [ObservableProperty]
    private DateTime? _statusGesetztAm;

    [ObservableProperty]
    private DateTime? _terminalStatusGesetztAm;

    [ObservableProperty]
    private bool _haftungUnterschrieben;

    [ObservableProperty]
    private DateTime? _haftungDatum;

    [ObservableProperty]
    private string? _fotoPfad;

    [ObservableProperty]
    private bool _storniert;

    [ObservableProperty]
    private bool _anonymisiert;

    [ObservableProperty]
    private DateTime _erstelltAm = DateTime.Now;

    [ObservableProperty]
    private DateTime _geaendertAm = DateTime.Now;

    [System.Text.Json.Serialization.JsonIgnore]
    [ObservableProperty]
    private bool _istUeberfaellig;

    [System.Text.Json.Serialization.JsonIgnore]
    public int AlarmSchwelleWochen { get; set; } = 8;

    public void BerechneUeberfaelligkeit()
    {
        string aktuellerStatus = (Status ?? string.Empty).Trim().ToLower();

        bool istAbgeschlossen = aktuellerStatus == "fertig"
                             || aktuellerStatus == "abgeholt"
                             || aktuellerStatus == "nicht reparierbar";

        var grenzDatum = DateTime.Today.AddDays(-(AlarmSchwelleWochen * 7));
        IstUeberfaellig = !istAbgeschlossen && AnnahmeDatum.Date <= grenzDatum.Date;
    }

    /// <summary>
    /// Gibt eine Liste der Status zurück, die als Nächstes erlaubt sind.
    /// </summary>
    public List<string> GetErlaubteFolgeStatus()
    {
        var erlaubte = new List<string>();
        string aktuellerStatus = (Status ?? string.Empty).Trim().ToLower();

        // Der aktuelle Status ist immer erlaubt (um versehentliche Änderungen rückgängig zu machen)
        erlaubte.Add(Status!);

        switch (aktuellerStatus)
        {
            case "abgegeben":
                erlaubte.Add("in Arbeit");
                break;

            case "in arbeit":
                erlaubte.Add("Ersatzteil bestellt");
                erlaubte.Add("fertig");
                erlaubte.Add("nicht reparierbar");
                break;

            case "ersatzteil bestellt":
            case "fertig":
            case "nicht reparierbar":
                // Wechsel untereinander möglich
                if (aktuellerStatus != "ersatzteil bestellt") erlaubte.Add("Ersatzteil bestellt");
                if (aktuellerStatus != "fertig") erlaubte.Add("fertig");
                if (aktuellerStatus != "nicht reparierbar") erlaubte.Add("nicht reparierbar");
                // Nächster logischer Schritt
                erlaubte.Add("abgeholt");
                break;

            case "abgeholt":
                // Endstatus, keine Änderung mehr möglich (außer es war ein Fehler)
                break;
        }

        // Duplikate entfernen und sortieren (Reihenfolge im Dropdown)
        return erlaubte.Distinct().ToList();
    }
}