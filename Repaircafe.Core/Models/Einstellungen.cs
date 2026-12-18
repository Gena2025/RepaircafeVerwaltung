namespace Repaircafe.Core.Models;

public class Einstellungen
{
    // Darstellung
    public string PrimaryColor { get; set; } = "#F07C0E";
    public string SecondaryColor { get; set; } = "#7BABAC";
    public string NeutralColor { get; set; } = "#C8C2BE";
    public string DangerColor { get; set; } = "#C11629";
    public string DarkMode { get; set; } = "Hell";
    public string Schriftgroesse { get; set; } = "Mittel";
    public string Sprache { get; set; } = "de";

    // Stammdaten
    public string Stationsname { get; set; } = "Repair Café Hohe Börde";
    public string Anschrift { get; set; } = "Musterstraße 1, 39167 Hermsdorf";
    public string Ausstellungsort { get; set; } = "Hermsdorf";
    public string Telefon { get; set; } = "01234 56789";
    public string Webseite { get; set; } = "https://www.repair-hoheboerde.de";
    public string Email { get; set; } = "info@repair-hoheboerde.de";
    public string Oeffnungszeiten { get; set; } = "Jeden 1. Samstag im Monat, 10–14 Uhr";
    public string LogoPfad { get; set; } = "";
    public string HaftungsPdfPfad { get; set; } = "";

    // Station & Druck
    public string IdPraefix { get; set; } = "R";
    public string Waehrung { get; set; } = "EUR";
    public decimal VerbrauchsmaterialienDefault { get; set; } = 7.50m;
    public bool HaftungsbegrenzungNotwendig { get; set; } = true;
    public int AlarmSchwelleWochen { get; set; } = 8;

    public string StandardDrucker { get; set; } = "Microsoft Print to PDF";
    public string Etikettendrucker { get; set; } = "Microsoft Print to PDF";
    public string EtikettenModus { get; set; } = "A8";
    public bool Schneidelinien { get; set; } = true;
    public bool HaftungEinmalProJahr { get; set; } = true;

    // Dateien
    public string ExportOrdner { get; set; } = "";
    public string FotoOrdner { get; set; } = "";

    // Sync
    public bool SyncAktiviert { get; set; } = false;
    public string RestEndpunkt { get; set; } = "https://repaircafe-hoheboerde.de/api/v1";
    public string SyncBenutzer { get; set; } = "";
    public string SyncPasswort { get; set; } = "";
    public int SyncIntervallSekunden { get; set; } = 60;

    // Backup
    public string BackupZiel { get; set; } = "NAS";
    public string BackupPfad { get; set; } = "";
    public int BackupAufbewahrung { get; set; } = 30;
    public bool BackupBeimBeenden { get; set; } = true;
    public string BackupBenutzer { get; set; } = "";
    public string BackupPasswort { get; set; } = "";

    // NEU: Anonymisierung (DSGVO)
    public int AnonymisierungMonate { get; set; } = 13;

    // NEU: Spaltenbreiten als CSV
    public string SpaltenBreiten { get; set; } = "90,100,120,120,140,150,170,140,130";

    // UI-Status
    [System.Text.Json.Serialization.JsonIgnore]
    public string HaftungsPdfStatusText { get; set; } = "";

    [System.Text.Json.Serialization.JsonIgnore]
    public bool HaftungsPdfIstGueltig { get; set; } = false;

    [System.Text.Json.Serialization.JsonIgnore]
    public bool HaftungsPdfWurdeGeprueft { get; set; } = false;

    [System.Text.Json.Serialization.JsonIgnore]
    public string LetzterEinstellungenTab { get; set; } = "Darstellung";
}