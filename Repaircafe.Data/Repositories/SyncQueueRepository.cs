using System.Collections.Generic;
using System.Threading.Tasks;
using Dapper;
using Microsoft.Data.Sqlite;
using Repaircafe.Core.Abstractions;
using Repaircafe.Core.Models;

namespace Repaircafe.Data.Repositories;

public class SyncQueueRepository : ISyncQueueRepository
{
    private readonly string _connectionString;

    public SyncQueueRepository(string databasePath)
    {
        _connectionString = $"Data Source={databasePath}";
    }

    public async Task<IEnumerable<SyncQueueItem>> GetOffeneEintraegeAsync()
    {
        using var connection = new SqliteConnection(_connectionString);
        // Nur Einträge holen, die noch nicht gesendet wurden und weniger als 5 Fehlversuche hatten
        return await connection.QueryAsync<SyncQueueItem>(
            "SELECT * FROM SyncQueue WHERE Gesendet = 0 AND Versuche < 5 ORDER BY Zeitstempel ASC");
    }

    public async Task InsertAsync(SyncQueueItem item)
    {
        using var connection = new SqliteConnection(_connectionString);
        await connection.ExecuteAsync(
            @"INSERT INTO SyncQueue (AuftragId, Operation, PayloadJson, Zeitstempel, Gesendet, Versuche, LetzterFehler) 
              VALUES (@AuftragId, @Operation, @PayloadJson, @Zeitstempel, @Gesendet, @Versuche, @LetzterFehler)", item);
    }

    public async Task MarkiereAlsGesendetAsync(int id)
    {
        using var connection = new SqliteConnection(_connectionString);
        await connection.ExecuteAsync(
            "UPDATE SyncQueue SET Gesendet = 1 WHERE Id = @Id", new { Id = id });
    }

    public async Task<int> GetAnzahlOffenerEintraegeAsync()
    {
        using var connection = new SqliteConnection(_connectionString);
        return await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM SyncQueue WHERE Gesendet = 0 AND Versuche < 5");
    }

    public async Task ProtokolliereFehlerAsync(int id, string fehler)
    {
        using var connection = new SqliteConnection(_connectionString);
        await connection.ExecuteAsync(
            @"UPDATE SyncQueue 
              SET Versuche = Versuche + 1, 
                  LetzterFehler = @Fehler 
              WHERE Id = @Id", new { Id = id, Fehler = fehler });
    }
}