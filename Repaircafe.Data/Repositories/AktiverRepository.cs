using System.Collections.Generic;
using System.Threading.Tasks;
using Dapper;
using Microsoft.Data.Sqlite;
using Repaircafe.Core.Abstractions;
using Repaircafe.Core.Models;

namespace Repaircafe.Data.Repositories;

public class AktiverRepository : IAktiverRepository
{
    private readonly string _connectionString;

    public AktiverRepository(string databasePath)
    {
        _connectionString = $"Data Source={databasePath}";
    }

    private SqliteConnection GetConnection() => new SqliteConnection(_connectionString);

    public async Task<IEnumerable<Aktiver>> GetAllAsync()
    {
        using var connection = GetConnection();
        var sql = "SELECT * FROM Aktiver ORDER BY AnzeigeName";
        return await connection.QueryAsync<Aktiver>(sql);
    }

    public async Task<Aktiver?> GetByIdAsync(int id)
    {
        using var connection = GetConnection();
        var sql = "SELECT * FROM Aktiver WHERE Id = @Id";
        return await connection.QueryFirstOrDefaultAsync<Aktiver>(sql, new { Id = id });
    }

    public async Task<int> InsertAsync(Aktiver aktiver)
    {
        using var connection = GetConnection();
        var sql = @"
            INSERT INTO Aktiver (AnzeigeName, Aktiv, ErstelltAm)
            VALUES (@AnzeigeName, @Aktiv, @ErstelltAm);
            SELECT last_insert_rowid();";

        return await connection.ExecuteScalarAsync<int>(sql, aktiver);
    }

    public async Task<bool> UpdateAsync(Aktiver aktiver)
    {
        using var connection = GetConnection();
        var sql = "UPDATE Aktiver SET AnzeigeName = @AnzeigeName, Aktiv = @Aktiv WHERE Id = @Id";
        var rowsAffected = await connection.ExecuteAsync(sql, aktiver);
        return rowsAffected > 0;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        using var connection = GetConnection();
        var sql = "DELETE FROM Aktiver WHERE Id = @Id";
        var rowsAffected = await connection.ExecuteAsync(sql, new { Id = id });
        return rowsAffected > 0;
    }
}