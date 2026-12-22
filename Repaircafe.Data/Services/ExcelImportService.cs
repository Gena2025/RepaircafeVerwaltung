using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using ClosedXML.Excel;
using Repaircafe.Core.Abstractions;
using Repaircafe.Core.Models;

namespace Repaircafe.Data.Services;

public class ExcelImportService
{
    private readonly IAuftragRepository _auftragRepository;
    private readonly IAktiverRepository _aktiverRepository;
    private readonly string _idPraefix;
    private readonly decimal _verbrauchsmaterialienDefault;
    private readonly string _dbPfad;

    public List<string> FehlerProtokoll { get; } = new();

    public ExcelImportService(IAuftragRepository auftragRepository, IAktiverRepository aktiverRepository,
        string idPraefix = "R", decimal verbrauchsmaterialienDefault = 7.50m, string? dbPfad = null)
    {
        _auftragRepository = auftragRepository;
        _aktiverRepository = aktiverRepository;
        _idPraefix = string.IsNullOrWhiteSpace(idPraefix) ? "R" : idPraefix.Trim();
        _verbrauchsmaterialienDefault = verbrauchsmaterialienDefault;
        _dbPfad = dbPfad ?? string.Empty;
    }

    public async Task<int> ImportiereExcelAsync(string dateiPfad)
    {
        FehlerProtokoll.Clear();
        if (!File.Exists(dateiPfad))
            throw new FileNotFoundException("Die Excel-Datei wurde nicht gefunden.");

        int importierteZeilen = 0;
        int laufendeNummer = 0;

        using var workbook = new XLWorkbook(dateiPfad);
        var worksheet = workbook.Worksheet(1);
        var usedRange = worksheet.RangeUsed();
        if (usedRange == null) return 0;

        // Spalten anhand der Kopfzeile erkennen
        var headerRow = usedRange.FirstRow();
        var spaltenIndex = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var cell in headerRow.Cells())
        {
            string header = cell.GetString().Trim();
            if (!string.IsNullOrEmpty(header) && !spaltenIndex.ContainsKey(header))
                spaltenIndex[header] = cell.Address.ColumnNumber;
        }

        // Pflicht-Spalten prüfen
        string[] pflichtSpalten = { "Besucher-ID", "Name", "Vorname" };
        foreach (var spalte in pflichtSpalten)
        {
            if (!spaltenIndex.ContainsKey(spalte))
                throw new InvalidOperationException($"Die Pflichtspalte '{spalte}' fehlt in der Excel-Datei.");
        }

        int GetCol(string name)
        {
            return spaltenIndex.TryGetValue(name, out int idx) ? idx : -1;
        }

        // Robuster: sucht nach einer Spalte, deren Header den Suchbegriff enthält
        int GetColContains(string suchbegriff)
        {
            foreach (var kv in spaltenIndex)
            {
                if (kv.Key.Contains(suchbegriff, StringComparison.OrdinalIgnoreCase))
                    return kv.Value;
            }
            return -1;
        }

        var rows = usedRange.Rows().Skip(1); // Kopfzeile überspringen – ALLE Zeilen, auch leere

        foreach (var row in rows)
        {
            int zeilenNummer = row.RowNumber();
            try
            {
                // Komplett leere Zeile überspringen (aber nicht wegen leerer Besucher-ID)
                if (row.Cells().All(c => c.IsEmpty())) continue;

                string excelId = GetString(row, GetCol("Besucher-ID"));
                if (string.IsNullOrWhiteSpace(excelId))
                {
                    FehlerProtokoll.Add($"Zeile {zeilenNummer}: Besucher-ID fehlt – übersprungen.");
                    continue;
                }

                excelId = FormatiereBesucherId(excelId);
                laufendeNummer++;

                string nachname = GetString(row, GetCol("Name"));
                string vorname = GetString(row, GetCol("Vorname"));
                string plz = GetPlz(row, GetCol("PLZ"));
                string ort = GetString(row, GetCol("Ort"));
                string strasseUndNr = GetString(row, GetCol("Straße und Nummer"));
                string telefon = GetString(row, GetCol("Telefon"));
                string email = GetString(row, GetCol("Mail"));
                DateTime? annahmeDatum = GetDateTime(row, GetCol("Annahme"));
                // Termin: exakter Header "Besucher Informiert" oder robust "Besucher"
                int terminCol = GetCol("Besucher Informiert");
                if (terminCol < 1) terminCol = GetColContains("Besucher");
                DateTime? termin = GetDateTime(row, terminCol);
                DateTime? abholDatum = GetDateTime(row, GetCol("Rückgabe"));
                string geraet = GetString(row, GetCol("Gerät"));
                string zubehoer = GetString(row, GetCol("Zubehör"));
                string fehler = GetString(row, GetCol("Fehlerbeschreibung"));
                decimal? limit = GetDecimal(row, GetCol("Ersatzteile Limit"));
                string stand = GetString(row, GetCol("Stand der Reparatur")).ToLower();
                string erfolg = GetString(row, GetCol("Erfolg")).ToLower();

                // Status-Logik
                string status = "abgegeben";
                if (stand.Contains("in arbeit")) status = "in Arbeit";
                else if (stand.Contains("ersatzteil")) status = "Ersatzteil bestellt";
                else if (stand.Contains("abgeholt")) status = "abgeholt";
                else if (erfolg.Contains("kein erfolg") || erfolg.Contains("defekt") || erfolg.Contains("schrott")) status = "nicht reparierbar";
                else if (erfolg.Contains("repariert") || erfolg.Contains("ja")) status = "fertig";

                if (abholDatum.HasValue && status != "abgeholt" && status != "nicht reparierbar")
                    status = "abgeholt";

                var (strasse, hausnummer) = SplitStrasseUndHausnummer(strasseUndNr);

                if (string.IsNullOrWhiteSpace(strasse)) strasse = "Unbekannt";
                if (string.IsNullOrWhiteSpace(hausnummer)) hausnummer = "0";
                if (string.IsNullOrWhiteSpace(plz)) plz = "00000";
                if (string.IsNullOrWhiteSpace(ort)) ort = "Unbekannt";
                if (string.IsNullOrWhiteSpace(telefon)) telefon = "Unbekannt";
                if (string.IsNullOrWhiteSpace(nachname)) nachname = "Unbekannt";
                if (string.IsNullOrWhiteSpace(vorname)) vorname = "Unbekannt";
                if (string.IsNullOrWhiteSpace(geraet)) geraet = "Unbekannt";
                if (string.IsNullOrWhiteSpace(fehler)) fehler = "Keine Beschreibung";

                var auftrag = new Auftrag
                {
                    BesucherabgabeId = excelId,
                    AbfrageCode = $"{_idPraefix}-IMPORT-{laufendeNummer:D4}",
                    AnnahmeDatum = annahmeDatum ?? DateTime.Today,
                    Termin = termin,
                    Nachname = nachname,
                    Vorname = vorname,
                    Plz = plz,
                    Ort = ort,
                    Strasse = strasse,
                    Hausnummer = hausnummer,
                    Rufnummer = telefon,
                    Email = email,
                    ReparaturObjekt = geraet,
                    Zubehoer = zubehoer,
                    MaengelBeschreibung = fehler,
                    Limit = limit,
                    Verbrauchsmaterialien = _verbrauchsmaterialienDefault,
                    Status = status,
                    AbholDatum = abholDatum,
                    TerminalStatusGesetztAm = (status == "abgeholt" || status == "nicht reparierbar") ? DateTime.Now : null,
                    HaftungUnterschrieben = true,
                    HaftungDatum = annahmeDatum ?? DateTime.Today,
                    Storniert = false,
                    Anonymisiert = false,
                    ErstelltAm = annahmeDatum ?? DateTime.Today,
                    GeaendertAm = DateTime.Now,
                    StatusGesetztAm = DateTime.Now
                };

                await _auftragRepository.InsertAsync(auftrag);
                importierteZeilen++;
            }
            catch (Exception ex)
            {
                FehlerProtokoll.Add($"Zeile {zeilenNummer}: {ex.Message}");
            }
        }

        // Fehlerprotokoll in die Log-Datei schreiben (auch bei Erfolg, falls Fehler)
        SchreibeFehlerprotokoll(importierteZeilen);

        return importierteZeilen;
    }

    /// <summary>
    /// Schreibt das Fehlerprotokoll in eine Log-Datei im Ordner der Datenbank.
    /// Dateiname: import_fehler.log
    /// </summary>
    private void SchreibeFehlerprotokoll(int importierteZeilen)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(_dbPfad)) return;
            string? ordner = Path.GetDirectoryName(_dbPfad);
            if (string.IsNullOrEmpty(ordner)) return;
            if (!Directory.Exists(ordner)) Directory.CreateDirectory(ordner);

            string logPfad = Path.Combine(ordner, "import_fehler.log");

            var zeilen = new List<string>
            {
                $"=== Excel-Import {DateTime.Now:yyyy-MM-dd HH:mm:ss} ===",
                $"Importierte Zeilen: {importierteZeilen}",
                $"Fehlerhafte Zeilen: {FehlerProtokoll.Count}",
                ""
            };

            if (FehlerProtokoll.Count == 0)
            {
                zeilen.Add("Keine Fehler.");
            }
            else
            {
                zeilen.AddRange(FehlerProtokoll);
            }

            File.WriteAllLines(logPfad, zeilen, System.Text.Encoding.UTF8);
        }
        catch
        {
            // Log-Fehler dürfen den Import nicht abbrechen
        }
    }

    // ---------- Hilfsmethoden ----------

    private static string GetString(IXLRangeRow row, int col)
    {
        if (col < 1) return string.Empty;
        return row.Cell(col).GetString().Trim();
    }

    /// <summary>
    /// Liest die PLZ als 5-stelligen Text. Excel interpretiert Zahlen im PLZ-Bereich
    /// oft als Datum – dann liefert GetString() "01.09.2007 00:00:00".
    /// Hier wird der Rohwert genommen (Seriennummer bei Datum, Text bei Text) und
    /// auf 5 Stellen mit führenden Nullen aufgefüllt.
    /// </summary>
    private static string GetPlz(IXLRangeRow row, int col)
    {
        if (col < 1) return string.Empty;
        var cell = row.Cell(col);
        if (cell.IsEmpty()) return string.Empty;

        string roh = string.Empty;

        try
        {
            // Rohwert als object holen – wirft nicht
            object? value = cell.Value;

            if (value is DateTime dt)
            {
                // Excel hat die PLZ als Datum interpretiert → Seriennummer zurückrechnen
                roh = dt.ToOADate().ToString("0");
            }
            else if (value is double d)
            {
                roh = ((long)Math.Round(d)).ToString();
            }
            else if (value is int i)
            {
                roh = i.ToString();
            }
            else if (value is long l)
            {
                roh = l.ToString();
            }
            else if (value is decimal dec)
            {
                roh = ((long)Math.Round(dec)).ToString();
            }
            else if (value != null)
            {
                roh = value.ToString() ?? string.Empty;
            }
        }
        catch
        {
            // Fallback: leer
            roh = string.Empty;
        }

        // Nur Ziffern behalten (D-39167 → 39167)
        roh = Regex.Replace(roh, @"\D", "");

        // Auf 5 Stellen mit führenden Nullen auffüllen (6844 → 06844)
        if (roh.Length > 0 && roh.Length < 5)
            roh = roh.PadLeft(5, '0');

        return roh;
    }

    private static DateTime? GetDateTime(IXLRangeRow row, int col)
    {
        if (col < 1) return null;
        var cell = row.Cell(col);
        if (cell.IsEmpty()) return null;

        if (cell.DataType == XLDataType.DateTime)
            return cell.GetDateTime();

        string text = cell.GetString().Trim();
        if (string.IsNullOrEmpty(text)) return null;

        string[] formate = { "dd.MM.yyyy", "d.M.yyyy", "yyyy-MM-dd", "MM/dd/yyyy", "dd/MM/yyyy" };
        if (DateTime.TryParseExact(text, formate, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
            return dt;

        if (DateTime.TryParse(text, CultureInfo.GetCultureInfo("de-DE"), DateTimeStyles.None, out dt))
            return dt;

        return null;
    }

    private static decimal? GetDecimal(IXLRangeRow row, int col)
    {
        if (col < 1) return null;
        var cell = row.Cell(col);
        if (cell.IsEmpty()) return null;

        if (cell.DataType == XLDataType.Number)
            return (decimal)cell.GetDouble();

        string text = cell.GetString().Trim().Replace("€", "").Replace(" ", "");
        if (string.IsNullOrEmpty(text)) return null;

        if (decimal.TryParse(text, NumberStyles.Any, CultureInfo.GetCultureInfo("de-DE"), out var d))
            return d;

        if (decimal.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out d))
            return d;

        return null;
    }

    private string FormatiereBesucherId(string excelId)
    {
        string idOhnePraefix = excelId.Trim();
        if (idOhnePraefix.StartsWith(_idPraefix, StringComparison.OrdinalIgnoreCase))
            idOhnePraefix = idOhnePraefix.Substring(_idPraefix.Length).Trim();

        var match = Regex.Match(idOhnePraefix, @"^(\d{4})[-_\s]?(\d+)$");
        if (match.Success)
        {
            string jahr = match.Groups[1].Value;
            if (int.TryParse(match.Groups[2].Value, out int nummer))
                return $"{_idPraefix}{jahr}-{nummer:D4}";
        }

        return $"{_idPraefix}{idOhnePraefix}";
    }

    private (string Strasse, string Hausnummer) SplitStrasseUndHausnummer(string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return (string.Empty, string.Empty);

        var match = Regex.Match(input, @"^(.*?)\s+(\d+[\s]*[a-zA-Z]?)$");
        if (match.Success)
            return (match.Groups[1].Value.Trim(), match.Groups[2].Value.Trim());

        match = Regex.Match(input, @"^(.*[a-zA-Z\.])\s*(\d+[\s]*[a-zA-Z]?)$");
        if (match.Success)
            return (match.Groups[1].Value.Trim(), match.Groups[2].Value.Trim());

        return (input.Trim(), string.Empty);
    }
}