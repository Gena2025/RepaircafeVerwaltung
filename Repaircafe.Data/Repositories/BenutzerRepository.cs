using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using Microsoft.Data.Sqlite;
using Repaircafe.Core.Abstractions;
using Repaircafe.Core.Models;

namespace Repaircafe.Data.Repositories;

public class BenutzerRepository : IBenutzerRepository
{
    private readonly string _connectionString;

    public BenutzerRepository(string databasePath)
    {
        _connectionString = $"Data Source={databasePath}";
    }

    public async Task<IEnumerable<Benutzer>> GetAllAsync()
    {
        using var connection = new SqliteConnection(_connectionString);
        return await connection.QueryAsync<Benutzer>("SELECT * FROM Benutzer ORDER BY Rolle DESC, Benutzername ASC");
    }

    public async Task<Benutzer?> GetByNameAsync(string benutzername)
    {
        using var connection = new SqliteConnection(_connectionString);
        return await connection.QueryFirstOrDefaultAsync<Benutzer>(
            "SELECT * FROM Benutzer WHERE Benutzername = @Name", new { Name = benutzername });
    }

    public async Task<int> InsertAsync(Benutzer benutzer)
    {
        using var connection = new SqliteConnection(_connectionString);
        var sql = @"
            INSERT INTO Benutzer (Benutzername, PasswortHash, Rolle, MussPasswortAendern, ErstelltAm)
            VALUES (@Benutzername, @PasswortHash, @Rolle, @MussPasswortAendern, @ErstelltAm);
            SELECT last_insert_rowid();";
        return await connection.ExecuteScalarAsync<int>(sql, benutzer);
    }

    public async Task<bool> UpdateAsync(Benutzer benutzer)
    {
        using var connection = new SqliteConnection(_connectionString);
        var sql = @"
            UPDATE Benutzer SET 
                Benutzername = @Benutzername, 
                PasswortHash = @PasswortHash, 
                Rolle = @Rolle, 
                MussPasswortAendern = @MussPasswortAendern
            WHERE Id = @Id";
        return await connection.ExecuteAsync(sql, benutzer) > 0;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        using var connection = new SqliteConnection(_connectionString);
        if (id == 1) return false; // Admin darf nicht gelöscht werden
        return await connection.ExecuteAsync("DELETE FROM Benutzer WHERE Id = @Id", new { Id = id }) > 0;
    }

    public async Task<int> GetAnzahlAdminsAsync()
    {
        using var connection = new SqliteConnection(_connectionString);
        return await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Benutzer WHERE Rolle = 'Admin'");
    }

    public async Task<int> GetAnzahlBedienerAsync()
    {
        using var connection = new SqliteConnection(_connectionString);
        return await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Benutzer WHERE Rolle = 'Bediener'");
    }
}