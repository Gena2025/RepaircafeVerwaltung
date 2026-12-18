using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using Microsoft.Data.Sqlite;
using Repaircafe.Core.Abstractions;
using Repaircafe.Core.Models;

namespace Repaircafe.Data.Services;

public class AnonymisierungService
{
    private readonly string _connectionString;
    private readonly IAuftragRepository _auftragRepository;

    public AnonymisierungService(string databasePath, IAuftragRepository auftragRepository)
    {
        _connectionString = $"Data Source={databasePath}";
        _auftragRepository = auftragRepository;
    }

    /// <summary>
    /// Ermittelt die Aufträge, die anonymisiert werden müssen:
    /// - AbholDatum gesetzt und älter als X Monate, ODER
    /// - Storniert = true und GeaendertAm älter als X Monate.
    /// </summary>
    public async Task<IEnumerable<Auftrag>> GetZuLoeschendeAuftraegeAsync(int monate)
    {
        var grenzDatum = DateTime.Today.AddMonths(-monate);

        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        var sql = @"
            SELECT * FROM Auftrag
            WHERE (AbholDatum IS NOT NULL AND AbholDatum < @GrenzDatum)
               OR (Storniert = 1 AND GeaendertAm < @GrenzDatum)
            ORDER BY Id";

        var liste = await connection.QueryAsync<Auftrag>(sql, new { GrenzDatum = grenzDatum.ToString("yyyy-MM-dd") });
        return liste.ToList();
    }

    /// <summary>
    /// Liefert die Anzahl der zu anonymisierenden Aufträge.
    /// </summary>
    public async Task<int> AnzahlZuLoeschenAsync(int monate)
    {
        var liste = await GetZuLoeschendeAuftraegeAsync(monate);
        return liste.Count();
    }

    /// <summary>
    /// Löscht die gefundenen Aufträge komplett aus der Datenbank.
    /// Gibt die Anzahl der gelöschten Aufträge zurück.
    /// </summary>
    public async Task<int> AnonymisiereAsync(int monate)
    {
        var zuLoeschen = (await GetZuLoeschendeAuftraegeAsync(monate)).ToList();
        if (zuLoeschen.Count == 0) return 0;

        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        using var transaction = connection.BeginTransaction();

        try
        {
            foreach (var a in zuLoeschen)
            {
                // Durch ON DELETE CASCADE werden auch die SyncQueue-Einträge gelöscht.
                await connection.ExecuteAsync(
                    "DELETE FROM Auftrag WHERE Id = @Id",
                    new { Id = a.Id },
                    transaction);
            }

            transaction.Commit();
            return zuLoeschen.Count;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }
}