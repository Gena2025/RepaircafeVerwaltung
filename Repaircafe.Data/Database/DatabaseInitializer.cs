using System;
using System.IO;
using Dapper;
using Microsoft.Data.Sqlite;
using Repaircafe.Core.Services;

namespace Repaircafe.Data.Database;

public static class DatabaseInitializer
{
    public static void Initialize(string databasePath)
    {
        var dir = Path.GetDirectoryName(databasePath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            Directory.CreateDirectory(dir);

        // 1. Auftrag
        using (var connection = new SqliteConnection($"Data Source={databasePath}"))
        {
            connection.Open();
            connection.Execute(@"
                CREATE TABLE IF NOT EXISTS Auftrag (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    BesucherabgabeId TEXT NOT NULL UNIQUE,
                    AbfrageCode TEXT NOT NULL UNIQUE,
                    AnnahmeDatum TEXT NOT NULL,
                    Termin TEXT,
                    AbholDatum TEXT,
                    Nachname TEXT NOT NULL,
                    Vorname TEXT NOT NULL,
                    Rufnummer TEXT NOT NULL,
                    Email TEXT,
                    Plz TEXT NOT NULL,
                    Ort TEXT NOT NULL,
                    Strasse TEXT NOT NULL,
                    Hausnummer TEXT NOT NULL,
                    ReparaturObjekt TEXT NOT NULL,
                    Zubehoer TEXT,
                    MaengelBeschreibung TEXT NOT NULL,
                    `Limit` REAL,
                    Verbrauchsmaterialien REAL NOT NULL DEFAULT 0,
                    BearbeiterId INTEGER,
                    Status TEXT NOT NULL DEFAULT 'abgegeben',
                    StatusGesetztAm TEXT,
                    TerminalStatusGesetztAm TEXT,
                    HaftungUnterschrieben INTEGER NOT NULL DEFAULT 0,
                    HaftungDatum TEXT,
                    FotoPfad TEXT,
                    Storniert INTEGER NOT NULL DEFAULT 0,
                    Anonymisiert INTEGER NOT NULL DEFAULT 0,
                    ErstelltAm TEXT NOT NULL,
                    GeaendertAm TEXT NOT NULL
                );");
        }

        // 2. Aktiver
        using (var connection = new SqliteConnection($"Data Source={databasePath}"))
        {
            connection.Open();
            connection.Execute(@"
                CREATE TABLE IF NOT EXISTS Aktiver (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    AnzeigeName TEXT NOT NULL UNIQUE,
                    Aktiv INTEGER NOT NULL DEFAULT 1,
                    ErstelltAm TEXT NOT NULL
                );");
        }

        // 3. SyncQueue
        using (var connection = new SqliteConnection($"Data Source={databasePath}"))
        {
            connection.Open();
            connection.Execute(@"
                CREATE TABLE IF NOT EXISTS SyncQueue (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    AuftragId INTEGER NOT NULL,
                    Operation TEXT NOT NULL,
                    PayloadJson TEXT NOT NULL,
                    Zeitstempel TEXT NOT NULL,
                    Gesendet INTEGER NOT NULL DEFAULT 0,
                    Versuche INTEGER NOT NULL DEFAULT 0,
                    LetzterFehler TEXT,
                    FOREIGN KEY (AuftragId) REFERENCES Auftrag(Id) ON DELETE CASCADE
                );");
        }

        // 4. Benutzer
        using (var connection = new SqliteConnection($"Data Source={databasePath}"))
        {
            connection.Open();
            connection.Execute(@"
                CREATE TABLE IF NOT EXISTS Benutzer (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Benutzername TEXT NOT NULL UNIQUE,
                    PasswortHash TEXT NOT NULL,
                    Rolle TEXT NOT NULL,
                    MussPasswortAendern INTEGER NOT NULL DEFAULT 0,
                    ErstelltAm TEXT NOT NULL
                );");
        }

        // Standard-Admin anlegen (falls kein Admin existiert)
        using (var connection = new SqliteConnection($"Data Source={databasePath}"))
        {
            connection.Open();
            var adminCount = connection.ExecuteScalar<int>("SELECT COUNT(*) FROM Benutzer WHERE Rolle = 'Admin'");
            if (adminCount == 0)
            {
                string standardHash = PasswortService.HashPasswort("repair2026");
                connection.Execute(
                    @"INSERT INTO Benutzer (Benutzername, PasswortHash, Rolle, MussPasswortAendern, ErstelltAm) 
                      VALUES (@Name, @Hash, 'Admin', 0, @Datum)",
                    new
                    {
                        Name = "Admin",
                        Hash = standardHash,
                        Datum = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                    });
            }
        }
    }
}