using System;
using System.IO;
using System.Linq;

namespace Repaircafe.Data.Services;

public class BackupService
{
    public static void ErstelleBackup(string dbPfad, string backupPfad, int aufbewahrungTage,
        string? benutzername = null, string? passwort = null)
    {
        if (string.IsNullOrWhiteSpace(backupPfad))
            throw new ArgumentException("Der Backup-Pfad ist leer.");

        // Bei Netzwerkpfad: Verbindung mit Zugangsdaten aufbauen
        if (NetzwerkService.IstNetzwerkPfad(backupPfad))
        {
            bool verbunden = NetzwerkService.Verbinde(backupPfad, benutzername, passwort);
            if (!verbunden)
                throw new IOException($"Die Verbindung zur NAS ({backupPfad}) konnte nicht hergestellt werden. " +
                                      "Bitte Benutzername und Passwort prüfen.");
        }

        if (!Directory.Exists(backupPfad))
            Directory.CreateDirectory(backupPfad);

        string dateiname = $"repaircafe_backup_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.db";
        string ziel = Path.Combine(backupPfad, dateiname);

        // Datei kopieren
        File.Copy(dbPfad, ziel, true);

        // Alte Backups löschen – aber das neueste immer behalten
        if (aufbewahrungTage > 0)
        {
            var grenzDatum = DateTime.Now.AddDays(-aufbewahrungTage);

            // Alle Backup-Dateien, sortiert nach Erstellungsdatum (neueste zuerst)
            var alleDateien = Directory.GetFiles(backupPfad, "repaircafe_backup_*.db")
                .OrderByDescending(f => File.GetCreationTime(f))
                .ToList();

            // Die neueste Datei immer behalten (das ist die, die gerade erstellt wurde)
            // Wir fangen ab Index 1 an zu prüfen
            for (int i = 1; i < alleDateien.Count; i++)
            {
                var datei = alleDateien[i];
                if (File.GetCreationTime(datei) < grenzDatum)
                {
                    try { File.Delete(datei); } catch { /* Ignorieren, falls Datei gesperrt */ }
                }
            }
        }

        // Verbindung wieder trennen (optional)
        if (NetzwerkService.IstNetzwerkPfad(backupPfad))
        {
            // Nicht trennen, wenn wir sie nicht selbst geöffnet haben – sicher ist sicher
            // NetzwerkService.Trenne(backupPfad);
        }
    }
}