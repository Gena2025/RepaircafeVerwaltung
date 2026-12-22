using System;
using System.Drawing.Printing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using PdfiumViewer;

namespace Repaircafe.Print.Printing;

public enum PapierGroesse
{
    A4,
    Etikett70x50
}

public class PrintService
{
    public async Task DruckePdfAsync(byte[] pdfBytes, string druckerName, string dokumentName,
                                    PapierGroesse groesse = PapierGroesse.A4)
    {
        if (string.IsNullOrWhiteSpace(druckerName))
        {
            druckerName = "Microsoft Print to PDF";
        }

        var tempFile = Path.Combine(Path.GetTempPath(), $"{dokumentName}_{Guid.NewGuid()}.pdf");
        await File.WriteAllBytesAsync(tempFile, pdfBytes);

        try
        {
            using var document = PdfDocument.Load(tempFile);

            var printSettings = new PdfPrintSettings(
                PdfPrintMode.CutMargin,
                new PdfPrintMultiplePages(1, 1, Orientation.Horizontal, 0));

            using var printDocument = document.CreatePrintDocument(printSettings);

            printDocument.PrinterSettings.PrinterName = druckerName;
            printDocument.DefaultPageSettings.Margins = new Margins(0, 0, 0, 0);

            if (groesse == PapierGroesse.Etikett70x50)
            {
                // 70 × 50 mm = 276 × 197 Hundertstel-Zoll
                printDocument.DefaultPageSettings.PaperSize =
                    new PaperSize("Etikett 70x50", 276, 197);
            }
            else
            {
                // A4 = 210 × 297 mm = 827 × 1169 Hundertstel-Zoll
                printDocument.DefaultPageSettings.PaperSize =
                    new PaperSize("A4", 827, 1169);
            }

            printDocument.PrintController = new StandardPrintController();
            printDocument.Print();
        }
        finally
        {
            await Task.Delay(3000);
            try { File.Delete(tempFile); } catch { /* ignorieren */ }
        }
    }
}