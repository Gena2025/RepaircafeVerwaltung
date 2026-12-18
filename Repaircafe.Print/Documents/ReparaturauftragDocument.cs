using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Repaircafe.Core.Models;
using System.IO;

namespace Repaircafe.Print.Documents;

public class ReparaturauftragDocument
{
    public byte[] Generate(Auftrag auftrag, Einstellungen einstellungen)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        QuestPDF.Settings.UseSystemFonts = true;

        // Währungssymbol ermitteln
        string wSymbol = einstellungen.Waehrung switch
        {
            "USD" => "$",
            "GBP" => "£",
            "CHF" => "CHF",
            _ => "€"
        };

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(15, Unit.Millimetre);
                page.DefaultTextStyle(x => x.FontFamily("Segoe UI").FontSize(10));

                page.Content().Column(column =>
                {
                    // === KOPFBEREICH (Logo links, Titel zentriert) ===
                    column.Item().Row(row =>
                    {
                        // Echtes Logo oder Platzhalter
                        var logoItem = row.ConstantItem(30, Unit.Millimetre).Height(20, Unit.Millimetre);
                        if (!string.IsNullOrEmpty(einstellungen.LogoPfad) && File.Exists(einstellungen.LogoPfad))
                        {
                            logoItem.Image(einstellungen.LogoPfad).FitArea();
                        }
                        else
                        {
                            logoItem.Border(1).BorderColor(Colors.Grey.Medium).AlignCenter().AlignMiddle().Text("LOGO").FontColor(Colors.Grey.Medium);
                        }

                        // Titel und Stationsname zentriert
                        row.RelativeItem().Column(col =>
                        {
                            col.Item().AlignCenter().Text("Reparaturauftrag").FontSize(22).Bold();
                            col.Item().AlignCenter().Text(einstellungen.Stationsname).FontSize(12).FontColor(Colors.Grey.Darken2);
                        });

                        row.ConstantItem(30, Unit.Millimetre);
                    });

                    column.Item().PaddingVertical(5, Unit.Millimetre);

                    // === KOPFDATEN (Tabelle) ===
                    column.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.ConstantColumn(35, Unit.Millimetre);
                            columns.RelativeColumn();
                            columns.ConstantColumn(30, Unit.Millimetre);
                            columns.RelativeColumn();
                        });

                        void AddRow(string label1, string value1, string label2, string value2)
                        {
                            table.Cell().Background(Colors.Grey.Lighten3).Border(0.5f).Padding(2).Text(label1).Bold();
                            table.Cell().Border(0.5f).Padding(2).Text(value1);
                            table.Cell().Background(Colors.Grey.Lighten3).Border(0.5f).Padding(2).Text(label2).Bold();
                            table.Cell().Border(0.5f).Padding(2).Text(value2);
                        }

                        void AddFullRow(string label, string value)
                        {
                            table.Cell().Background(Colors.Grey.Lighten3).Border(0.5f).Padding(2).Text(label).Bold();
                            table.Cell().ColumnSpan(3).Border(0.5f).Padding(2).Text(value);
                        }

                        AddFullRow("Besucher-ID", auftrag.BesucherabgabeId);
                        AddRow("Annahmedatum", auftrag.AnnahmeDatum.ToString("dd.MM.yyyy"), "Termin", auftrag.Termin?.ToString("dd.MM.yyyy") ?? "");
                        AddRow("Name", auftrag.Nachname, "Vorname", auftrag.Vorname);
                        AddFullRow("Mail", auftrag.Email ?? "");
                        AddFullRow("Telefon", auftrag.Rufnummer);
                        // Hier wird das Währungssymbol genutzt:
                        AddFullRow("Limit", (auftrag.Limit ?? 0).ToString("N2") + " " + wSymbol);
                        AddFullRow("ReparaturObjekt", auftrag.ReparaturObjekt);
                        AddFullRow("Zubehör", auftrag.Zubehoer ?? "");
                    });

                    column.Item().PaddingVertical(3, Unit.Millimetre);

                    // === MÄNGELBESCHREIBUNG ===
                    column.Item().Background(Colors.Grey.Lighten3).Border(0.5f).Padding(2).AlignCenter().Text("Mängelbeschreibung").Bold();
                    column.Item().Border(0.5f).MinHeight(15, Unit.Millimetre).Padding(2).Text(auftrag.MaengelBeschreibung);

                    column.Item().PaddingVertical(3, Unit.Millimetre);

                    // === KOSTENTABELLE ===
                    column.Item().Background(Colors.Grey.Lighten3).Border(0.5f).Padding(2).AlignCenter().Text("Kosten").Bold();
                    column.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(40);
                            columns.RelativeColumn(60);
                        });

                        table.Cell().Background(Colors.Grey.Lighten3).Border(0.5f).Padding(2).Text("Verbrauchsmaterialien").Bold();
                        // Hier wird das Währungssymbol genutzt:
                        table.Cell().Border(0.5f).Padding(2).AlignCenter().Text(auftrag.Verbrauchsmaterialien.ToString("N2") + " " + wSymbol);

                        for (int i = 0; i < 6; i++)
                        {
                            table.Cell().Border(0.5f).MinHeight(6, Unit.Millimetre).Text("");
                            table.Cell().Border(0.5f).Text("");
                        }

                        table.Cell().Background(Colors.Grey.Lighten3).Border(0.5f).Padding(2).Text("Gesamt").Bold();
                        table.Cell().Border(0.5f).Padding(2).Text("");
                    });

                    column.Item().PaddingVertical(3, Unit.Millimetre);

                    // === ANGABEN ZUR REPARATUR ===
                    column.Item().Background(Colors.Grey.Lighten3).Border(0.5f).Padding(2).AlignCenter().Text("Angaben zur Reparatur").Bold();
                    column.Item().Border(0.5f).MinHeight(15, Unit.Millimetre).Padding(2).Text("");

                    column.Item().PaddingVertical(3, Unit.Millimetre);

                    // === ZEIT IN H ===
                    column.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.ConstantColumn(40, Unit.Millimetre);
                            columns.RelativeColumn();
                        });
                        table.Cell().Background(Colors.Grey.Lighten3).Border(0.5f).Padding(2).Text("Zeit in h").Bold();
                        table.Cell().Border(0.5f).Padding(2).Text("");
                    });

                    column.Item().PaddingVertical(3, Unit.Millimetre);

                    // === CHECKBOXEN ===
                    column.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn();
                            columns.RelativeColumn();
                        });

                        table.Cell().Padding(2).Text("Rechnung anbei - ja   [   ]");
                        table.Cell().Padding(2).Text("Rechnung anbei - nein  [   ]");

                        table.Cell().Padding(2).Text("Erfolg - ja          [   ]");
                        table.Cell().Padding(2).Text("Erfolg - nein        [   ]");
                    });
                });
            });
        });

        return document.GeneratePdf();
    }
}