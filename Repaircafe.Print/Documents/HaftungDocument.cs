using PdfSharp.Pdf;
using PdfSharp.Pdf.AcroForms;
using PdfSharp.Pdf.IO;
using Repaircafe.Core.Models;
using System;
using System.IO;

namespace Repaircafe.Print.Documents;

public class HaftungDocument
{
    public byte[] Generate(Auftrag auftrag, Einstellungen einstellungen)
    {
        if (string.IsNullOrEmpty(einstellungen.HaftungsPdfPfad) || !File.Exists(einstellungen.HaftungsPdfPfad))
        {
            throw new FileNotFoundException("Die Haftungs-PDF wurde nicht gefunden. Bitte prüfen Sie den Pfad in den Einstellungen.");
        }

        using var inputStream = File.OpenRead(einstellungen.HaftungsPdfPfad);
        using var outputStream = new MemoryStream();

        using (var document = PdfReader.Open(inputStream, PdfDocumentOpenMode.Modify))
        {
            var form = document.AcroForm;
            if (form == null)
            {
                throw new InvalidOperationException("Das Haftungs-PDF enthält kein AcroForm (Formularfelder).");
            }

            if (form.Elements.ContainsKey("/NeedAppearances"))
                form.Elements["/NeedAppearances"] = new PdfBoolean(true);
            else
                form.Elements.Add("/NeedAppearances", new PdfBoolean(true));

            // Felder befüllen und Rahmen entfernen
            SetFieldValue(form, "NameVorname", $"{auftrag.Nachname}, {auftrag.Vorname}");
            SetFieldValue(form, "Adresse", $"{auftrag.Strasse} {auftrag.Hausnummer}, {auftrag.Plz} {auftrag.Ort}");
            SetFieldValue(form, "Telefon", auftrag.Rufnummer);
            SetFieldValue(form, "Reparaturgegenstand", auftrag.ReparaturObjekt);
            SetFieldValue(form, "Datum", DateTime.Now.ToString("dd.MM.yyyy"));

            document.Flatten();

            document.Save(outputStream, false);
        }

        return outputStream.ToArray();
    }

    private static void SetFieldValue(PdfAcroForm form, string fieldName, string value)
    {
        if (form.Fields[fieldName] is PdfTextField textField)
        {
            // 1. Wert setzen
            textField.Text = value ?? string.Empty;

            // 2. Den Rahmen entfernen (BorderColor = null, BorderWidth = 0)
            // Dadurch wird der schwarze Kasten um das Feld nicht mehr gezeichnet.
            textField.Elements.Remove("/MK"); // Entfernt die "Make Appearance" Definition, die oft Rahmen enthält
            textField.Elements.Remove("/BS"); // Entfernt die "Border Style" Definition
        }
        else
        {
            Console.WriteLine($"Warnung: Feld '{fieldName}' nicht im PDF gefunden.");
        }
    }
}