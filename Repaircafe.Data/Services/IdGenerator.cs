using System;
using System.Linq;
using Dapper;
using Microsoft.Data.Sqlite;
using Repaircafe.Core.Abstractions;

namespace Repaircafe.Data.Services;

public class IdGenerator : IIdGenerator
{
    private readonly Random _random = new();
    private readonly string _connectionString;

    // Zwischenspeicher: für welches Jahr und welchen Präfix die aktuelle Nummer gilt
    private int _aktuellesJahr = 0;
    private string _aktuellerPraefix = string.Empty;
    private int _aktuelleNummer = 0;

    private const string CodeChars = "23456789ABCDEFGHJKMNPQRSTUVWXYZ";

    public IdGenerator(string databasePath)
    {
        _connectionString = $"Data Source={databasePath}";
    }

    public void ResetUndNeuLaden()
    {
        _aktuelleNummer = 0;
        _aktuellesJahr = 0;
        _aktuellerPraefix = string.Empty;
    }

    private void InitialisiereAktuelleNummer(string praefix)
    {
        try
        {
            using var connection = new SqliteConnection(_connectionString);
            string prefix = $"{praefix}{_aktuellesJahr}-";

            var sql = @"
                SELECT BesucherabgabeId 
                FROM Auftrag 
                WHERE BesucherabgabeId LIKE @Prefix || '%' 
                ORDER BY CAST(SUBSTR(BesucherabgabeId, INSTR(BesucherabgabeId, '-') + 1) AS INTEGER) DESC 
                LIMIT 1";

            var letzteId = connection.QueryFirstOrDefault<string>(sql, new { Prefix = prefix });

            if (!string.IsNullOrEmpty(letzteId))
            {
                var teile = letzteId.Split('-');
                if (teile.Length == 2 && int.TryParse(teile[1], out int letzteNummer))
                {
                    _aktuelleNummer = letzteNummer;
                }
            }
        }
        catch
        {
            _aktuelleNummer = 0;
        }
    }

    public string GenerateBesucherabgabeId(string praefix)
    {
        // Aktuelles Jahr dynamisch holen (nicht beim Start einfrieren)
        int jahr = DateTime.Now.Year;

        // Neu initialisieren, wenn Jahr oder Präfix gewechselt hat
        if (_aktuellesJahr != jahr || !string.Equals(_aktuellerPraefix, praefix, StringComparison.Ordinal))
        {
            _aktuellesJahr = jahr;
            _aktuellerPraefix = praefix;
            _aktuelleNummer = 0;
            InitialisiereAktuelleNummer(praefix);
        }
        else if (_aktuelleNummer == 0)
        {
            InitialisiereAktuelleNummer(praefix);
        }

        _aktuelleNummer++;
        return $"{praefix}{_aktuellesJahr}-{_aktuelleNummer:D4}";
    }

    public string GenerateAbfrageCode(string praefix)
    {
        var code = new string(Enumerable.Repeat(CodeChars, 8)
            .Select(s => s[_random.Next(s.Length)]).ToArray());

        return $"{praefix}-{code}";
    }
}