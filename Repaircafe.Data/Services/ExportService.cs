using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using ClosedXML.Excel;
using Repaircafe.Core.Models;

namespace Repaircafe.Data.Services;

public class ExportService
{
    public enum ExportVariante
    {
        Statistik,
        ErsatzDb
    }

    public enum ExportFormat
    {
        Csv,
        Xlsx
    }

    /// <summary>
    /// Exportiert die Aufträge als Statistik-Export (ausgewählte Felder, inkl. stornierte).
    /// </summary>
    public void ExportiereStatistik(IEnumerable<Auftrag> auftraege, string zielPfad, ExportFormat format)
    {
        var zeilen = new List<string[]>
        {
            new[] { "BesucherabgabeId", "AnnahmeDatum", "ReparaturObjekt", "MaengelBeschreibung", "Status", "StatusGesetztAm", "AbholDatum" }
        };

        foreach (var a in auftraege)
        {
            string status = a.Storniert ? "storniert" : a.Status;
            string statusGesetzt = a.Storniert
                ? a.GeaendertAm.ToString("yyyy-MM-dd HH:mm:ss")
                : (a.StatusGesetztAm?.ToString("yyyy-MM-dd HH:mm:ss") ?? "");

            zeilen.Add(new[]
            {
                a.BesucherabgabeId ?? "",
                a.AnnahmeDatum.ToString("yyyy-MM-dd"),
                a.ReparaturObjekt ?? "",
                a.MaengelBeschreibung ?? "",
                status ?? "",
                statusGesetzt,
                a.AbholDatum?.ToString("yyyy-MM-dd") ?? ""
            });
        }

        SchreibeDatei(zielPfad, zeilen, format);
    }

    /// <summary>
    /// Exportiert die Aufträge als Ersatz-DB (alle Felder außer AbfrageCode).
    /// </summary>
    public void ExportiereErsatzDb(IEnumerable<Auftrag> auftraege, string zielPfad, ExportFormat format)
    {
        var zeilen = new List<string[]>
        {
            new[]
            {
                "Id", "BesucherabgabeId", "AnnahmeDatum", "Termin", "AbholDatum",
                "Nachname", "Vorname", "Rufnummer", "Email", "Plz", "Ort", "Strasse", "Hausnummer",
                "ReparaturObjekt", "Zubehoer", "MaengelBeschreibung", "Limit", "Verbrauchsmaterialien",
                "BearbeiterId", "Status", "StatusGesetztAm", "TerminalStatusGesetztAm",
                "HaftungUnterschrieben", "HaftungDatum", "FotoPfad", "Storniert", "Anonymisiert",
                "ErstelltAm", "GeaendertAm"
            }
        };

        foreach (var a in auftraege)
        {
            zeilen.Add(new[]
            {
                a.Id.ToString(),
                a.BesucherabgabeId ?? "",
                a.AnnahmeDatum.ToString("yyyy-MM-dd"),
                a.Termin?.ToString("yyyy-MM-dd") ?? "",
                a.AbholDatum?.ToString("yyyy-MM-dd") ?? "",
                a.Nachname ?? "",
                a.Vorname ?? "",
                a.Rufnummer ?? "",
                a.Email ?? "",
                a.Plz ?? "",
                a.Ort ?? "",
                a.Strasse ?? "",
                a.Hausnummer ?? "",
                a.ReparaturObjekt ?? "",
                a.Zubehoer ?? "",
                a.MaengelBeschreibung ?? "",
                a.Limit?.ToString("0.00", CultureInfo.InvariantCulture) ?? "",
                a.Verbrauchsmaterialien.ToString("0.00", CultureInfo.InvariantCulture),
                a.BearbeiterId?.ToString() ?? "",
                a.Status ?? "",
                a.StatusGesetztAm?.ToString("yyyy-MM-dd HH:mm:ss") ?? "",
                a.TerminalStatusGesetztAm?.ToString("yyyy-MM-dd HH:mm:ss") ?? "",
                a.HaftungUnterschrieben ? "1" : "0",
                a.HaftungDatum?.ToString("yyyy-MM-dd") ?? "",
                a.FotoPfad ?? "",
                a.Storniert ? "1" : "0",
                a.Anonymisiert ? "1" : "0",
                a.ErstelltAm.ToString("yyyy-MM-dd HH:mm:ss"),
                a.GeaendertAm.ToString("yyyy-MM-dd HH:mm:ss")
            });
        }

        SchreibeDatei(zielPfad, zeilen, format);
    }

    private void SchreibeDatei(string zielPfad, List<string[]> zeilen, ExportFormat format)
    {
        if (zeilen.Count == 0) return;

        var ordner = Path.GetDirectoryName(zielPfad);
        if (!string.IsNullOrEmpty(ordner) && !Directory.Exists(ordner))
            Directory.CreateDirectory(ordner);

        if (format == ExportFormat.Csv)
        {
            // CSV mit Komma als Trennzeichen, UTF-8 mit BOM (für Excel)
            using var writer = new StreamWriter(zielPfad, false, new UTF8Encoding(true));
            foreach (var zeile in zeilen)
            {
                writer.WriteLine(string.Join(",", zeile.Select(EscapeCsvField)));
            }
        }
        else
        {
            // XLSX mit ClosedXML
            using var workbook = new XLWorkbook();
            var worksheet = workbook.Worksheets.Add("Export");

            for (int row = 0; row < zeilen.Count; row++)
            {
                for (int col = 0; col < zeilen[row].Length; col++)
                {
                    worksheet.Cell(row + 1, col + 1).Value = zeilen[row][col];
                }
            }

            worksheet.Columns().AdjustToContents();
            workbook.SaveAs(zielPfad);
        }
    }

    private static string EscapeCsvField(string field)
    {
        if (field == null) return "";
        if (field.Contains(',') || field.Contains('"') || field.Contains('\n') || field.Contains('\r'))
        {
            return "\"" + field.Replace("\"", "\"\"") + "\"";
        }
        return field;
    }
}