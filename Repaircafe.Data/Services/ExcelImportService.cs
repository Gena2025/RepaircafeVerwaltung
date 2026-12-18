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

    public List<string> FehlerProtokoll { get; } = new();

    public ExcelImportService(IAuftragRepository auftragRepository, IAktiverRepository aktiverRepository,
        string idPraefix = "R", decimal verbrauchsmaterialienDefault = 7.50m)
    {
        _auftragRepository = auftragRepository;
        _aktiverRepository = aktiverRepository;
        _idPraefix = string.IsNullOrWhiteSpace(idPraefix) ? "R" : idPraefix.Trim();
        _verbrauchsmaterialienDefault = verbrauchsmaterialienDefault;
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

        var rows = usedRange.RowsUsed().Skip(1); // Kopfzeile überspringen

        foreach (var row in rows)
        {
            int zeilenNummer = row.RowNumber();
            try
            {
                string excelId = GetString(row, GetCol("Besucher-ID"));
                if (string.IsNullOrWhiteSpace(excelId)) continue;

                excelId = FormatiereBesucherId(excelId);
                laufendeNummer++;

                string nachname = GetString(row, GetCol("Name"));
                string vorname = GetString(row, GetCol("Vorname"));
                string plz = NormalisierePlz(GetString(row, GetCol("PLZ")));
                string ort = GetString(row, GetCol("Ort"));
                string strasseUndNr = GetString(row, GetCol("Straße und Nummer"));
                string telefon = GetString(row, GetCol("Telefon"));
                string email = GetString(row, GetCol("Mail"));
                DateTime? annahmeDatum = GetDateTime(row, GetCol("Annahme"));
                DateTime? termin = GetDateTime(row, GetCol("Besucher Informiert"));
                DateTime? abholDatum = GetDateTime(row, GetCol("Rückgabe"));
                string geraet = GetString(row, GetCol("Gerät"));
                string zubehoer = GetString(row, GetCol("Zubehör"));
                string fehler = GetString(row, GetCol("Fehlerbeschreibung"));
                decimal? limit = GetDecimal(row, GetCol("Ersatzteile Limit"));
                string stand = GetString(row, GetCol("Stand der Reparatur")).ToLower();
                string erfolg = GetString(row, GetCol("Erfolg")).ToLower();

                // Status-Logik: "in Arbeit" hat Vorrang vor "Erfolg"
                string status = "abgegeben";
                if (stand.Contains("in arbeit")) status = "in Arbeit";
                else if (stand.Contains("ersatzteil")) status = "Ersatzteil bestellt";
                else if (stand.Contains("abgeholt")) status = "abgeholt";
                else if (erfolg.Contains("kein erfolg") || erfolg.Contains("defekt") || erfolg.Contains("schrott")) status = "nicht reparierbar";
                else if (erfolg.Contains("repariert")) status = "fertig";

                // Wenn AbholDatum gesetzt ist, aber Status nicht "abgeholt" → Status = "abgeholt"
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

        return importierteZeilen;
    }

    // ---------- Hilfsmethoden (akzeptieren jetzt IXLRangeRow) ----------

    private static string GetString(IXLRangeRow row, int col)
    {
        if (col < 1) return string.Empty;
        return row.Cell(col).GetString().Trim();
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

    private static string NormalisierePlz(string plz)
    {
        if (string.IsNullOrWhiteSpace(plz)) return string.Empty;
        return Regex.Replace(plz, @"^[A-Za-z]{1,2}[-\s]*", "").Trim();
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