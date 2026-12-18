using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Repaircafe.Core.Models;
using System.IO;

namespace Repaircafe.Print.Documents;

public class EtikettenDocument
{
    public byte[] GenerateAuftragsetikett(Auftrag auftrag, Einstellungen einstellungen)
    {
        if (einstellungen.EtikettenModus == "A4")
            return GeneriereA4Blatt(auftrag, einstellungen, einstellungen.Schneidelinien);
        return GeneriereEinzelEtikett("Auftragsetikett", auftrag, einstellungen, "Dieses Etikett kommt in die Auftragsablage.", false);
    }

    public byte[] GenerateGeraeteetikett(Auftrag auftrag, Einstellungen einstellungen)
    {
        if (einstellungen.EtikettenModus == "A4")
            return GeneriereA4Blatt(auftrag, einstellungen, einstellungen.Schneidelinien);
        return GeneriereEinzelEtikett("Geräte-Etikett", auftrag, einstellungen, "Dieses Etikett bleibt am Gerät.", false);
    }

    public byte[] GenerateAbholschein(Auftrag auftrag, Einstellungen einstellungen)
    {
        if (einstellungen.EtikettenModus == "A4")
            return GeneriereA4Blatt(auftrag, einstellungen, einstellungen.Schneidelinien);
        return GeneriereEinzelEtikett("Abholschein (bitte bei Abholung mitbringen)", auftrag, einstellungen, null, true);
    }

    private byte[] GeneriereEinzelEtikett(string titel, Auftrag auftrag, Einstellungen einstellungen, string? hinweis, bool zeigeKontakt)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        QuestPDF.Settings.UseSystemFonts = true;

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                if (einstellungen.EtikettenModus == "A7")
                    page.Size(74, 105, Unit.Millimetre);
                else
                    page.Size(74, 52, Unit.Millimetre);

                page.Margin(2, Unit.Millimetre);
                page.DefaultTextStyle(x => x.FontFamily("Segoe UI").FontSize(7));

                page.Content().Border(1).BorderColor(Colors.Black).Padding(2, Unit.Millimetre).Column(column =>
                {
                    ZeichneEtikettInhalt(column, titel, auftrag, einstellungen, hinweis, zeigeKontakt);
                });
            });
        });

        return document.GeneratePdf();
    }

    private byte[] GeneriereA4Blatt(Auftrag auftrag, Einstellungen einstellungen, bool schneidelinien)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        QuestPDF.Settings.UseSystemFonts = true;

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(10, Unit.Millimetre);
                page.DefaultTextStyle(x => x.FontFamily("Segoe UI").FontSize(7));

                // Hier ist die Anpassung: AlignTop (oberer Rand) und AlignCenter (horizontal zentriert)
                page.Content().AlignTop().AlignCenter().Row(row =>
                {
                    // 1. Etikett (Auftragsetikett)
                    row.RelativeItem().Border(1).BorderColor(Colors.Black).Padding(2, Unit.Millimetre).Column(column =>
                    {
                        ZeichneEtikettInhalt(column, "Auftragsetikett", auftrag, einstellungen, "Dieses Etikett kommt in die Auftragsablage.", false);
                    });

                    // Schneidelinie
                    if (schneidelinien)
                    {
                        row.ConstantItem(5, Unit.Millimetre).PaddingVertical(2).LineVertical(1).LineColor(Colors.Grey.Medium).LineDashPattern(new float[] { 4, 4 });
                    }
                    else
                    {
                        row.ConstantItem(5, Unit.Millimetre);
                    }

                    // 2. Etikett (Geräte-Etikett)
                    row.RelativeItem().Border(1).BorderColor(Colors.Black).Padding(2, Unit.Millimetre).Column(column =>
                    {
                        ZeichneEtikettInhalt(column, "Geräte-Etikett", auftrag, einstellungen, "Dieses Etikett bleibt am Gerät.", false);
                    });

                    // Schneidelinie
                    if (schneidelinien)
                    {
                        row.ConstantItem(5, Unit.Millimetre).PaddingVertical(2).LineVertical(1).LineColor(Colors.Grey.Medium).LineDashPattern(new float[] { 4, 4 });
                    }
                    else
                    {
                        row.ConstantItem(5, Unit.Millimetre);
                    }

                    // 3. Etikett (Abholschein)
                    row.RelativeItem().Border(1).BorderColor(Colors.Black).Padding(2, Unit.Millimetre).Column(column =>
                    {
                        ZeichneEtikettInhalt(column, "Abholschein", auftrag, einstellungen, "Bitte bei Abholung mitbringen.", true);
                    });
                });
            });
        });

        return document.GeneratePdf();
    }

    private void ZeichneEtikettInhalt(ColumnDescriptor column, string titel, Auftrag auftrag, Einstellungen einstellungen, string? hinweis, bool zeigeKontakt)
    {
        if (!string.IsNullOrEmpty(einstellungen.LogoPfad) && File.Exists(einstellungen.LogoPfad))
        {
            column.Item().Height(8, Unit.Millimetre).Image(einstellungen.LogoPfad).FitHeight();
        }
        else
        {
            column.Item().AlignCenter().Text(einstellungen.Stationsname).FontSize(9).Bold();
        }

        column.Item().AlignCenter().Text(titel).FontSize(8).Bold();

        column.Item().PaddingVertical(0.5f, Unit.Millimetre).LineHorizontal(0.5f).LineColor(Colors.Black);

        column.Item().Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn(30);
                columns.RelativeColumn(70);
            });

            void AddRow(string label, string value, bool bold = false)
            {
                table.Cell().BorderBottom(0.2f).BorderColor(Colors.Grey.Medium).PaddingVertical(0.5f).Text(text =>
                {
                    var span = text.Span(label);
                    if (bold) span.Bold();
                });

                table.Cell().BorderBottom(0.2f).BorderColor(Colors.Grey.Medium).PaddingVertical(0.5f).PaddingLeft(2, Unit.Millimetre).Text(text =>
                {
                    var span = text.Span(value);
                    if (bold) span.Bold();
                });
            }

            AddRow("Besucher-ID", auftrag.BesucherabgabeId, true);

            if (zeigeKontakt)
            {
                AddRow("Abfragecode", auftrag.AbfrageCode, true);
            }

            AddRow("Name", auftrag.Nachname);
            AddRow("Vorname", auftrag.Vorname);
            AddRow("Annahme", auftrag.AnnahmeDatum.ToString("dd.MM.yyyy"));
            AddRow("ReparaturObjekt", auftrag.ReparaturObjekt);

            if (!zeigeKontakt)
            {
                AddRow("Rufnummer", auftrag.Rufnummer, true);
            }
        });

        if (!string.IsNullOrEmpty(hinweis))
        {
            column.Item().PaddingVertical(0.5f, Unit.Millimetre).LineHorizontal(0.2f).LineColor(Colors.Grey.Medium);
            column.Item().AlignCenter().Text(hinweis).FontSize(6.5f).Italic();
        }

        if (zeigeKontakt)
        {
            column.Item().PaddingVertical(0.5f, Unit.Millimetre).LineHorizontal(0.2f).LineColor(Colors.Grey.Medium);
            column.Item().Text(text =>
            {
                text.Span("Rufnummer: ").FontSize(6).Bold();
                text.Span(einstellungen.Telefon).FontSize(6);
                text.Span("  ·  ").FontSize(6);
                text.Span("Öffnungszeiten: ").FontSize(6).Bold();
                text.Span(einstellungen.Oeffnungszeiten).FontSize(6);
            });

            column.Item().PaddingVertical(0.3f, Unit.Millimetre).LineHorizontal(0.2f).LineColor(Colors.Black);

            column.Item().Row(row =>
            {
                row.RelativeItem().Text(einstellungen.Webseite).FontSize(6);
                row.RelativeItem().AlignRight().Text(einstellungen.Email).FontSize(6);
            });
        }
    }
}