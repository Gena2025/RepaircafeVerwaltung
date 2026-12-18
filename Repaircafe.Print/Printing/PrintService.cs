using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;

namespace Repaircafe.Print.Printing;

public class PrintService
{
    public async Task DruckePdfAsync(byte[] pdfBytes, string druckerName, string dokumentName)
    {
        // Fallback, falls kein Drucker ausgewählt wurde
        if (string.IsNullOrWhiteSpace(druckerName))
        {
            druckerName = "Microsoft Print to PDF";
        }

        // Temporäre Datei erstellen
        var tempFile = Path.Combine(Path.GetTempPath(), $"{dokumentName}_{Guid.NewGuid()}.pdf");
        await File.WriteAllBytesAsync(tempFile, pdfBytes);

        try
        {
            // Wenn der virtuelle PDF-Drucker gewählt ist, öffnen wir das PDF direkt.
            // Das verhindert, dass das Programm im Hintergrund hängt, weil Windows 
            // ein "Speichern unter"-Fenster öffnen will.
            if (druckerName.Contains("Microsoft Print to PDF", StringComparison.OrdinalIgnoreCase))
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = tempFile,
                    UseShellExecute = true
                });
                return;
            }

            // PDF über die Windows-Shell an den echten Drucker senden
            var psi = new ProcessStartInfo
            {
                FileName = tempFile,
                Verb = "printto",
                Arguments = $"\"{druckerName}\"",
                CreateNoWindow = true,
                UseShellExecute = true,
                WindowStyle = ProcessWindowStyle.Hidden
            };

            using var process = Process.Start(psi);
            if (process != null)
            {
                await process.WaitForExitAsync();
            }
        }
        finally
        {
            // Temporäre Datei nach kurzer Verzögerung löschen (damit der Spooler sie lesen kann)
            await Task.Delay(3000);
            try { File.Delete(tempFile); } catch { /* ignorieren */ }
        }
    }
}