using System;
using System.IO;
using System.Text;

namespace Repaircafe.Data.Services;

public static class LogService
{
    private static readonly object _lock = new();

    /// <summary>
    /// Schreibt eine Zeile in die Log-Datei im Datenbank-Ordner.
    /// </summary>
    public static void Schreibe(string benutzer, string aktion)
    {
        try
        {
            var ordner = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "Repaircafe");
            if (!Directory.Exists(ordner)) Directory.CreateDirectory(ordner);

            var logPfad = Path.Combine(ordner, "changes.log");
            string zeile = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} | {benutzer} | {aktion}";

            lock (_lock)
            {
                File.AppendAllText(logPfad, zeile + Environment.NewLine, Encoding.UTF8);
            }
        }
        catch
        {
            // Logging-Fehler dürfen die App nicht blockieren
        }
    }
}