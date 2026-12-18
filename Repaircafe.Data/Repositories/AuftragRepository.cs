using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Dapper;
using Microsoft.Data.Sqlite;
using Repaircafe.Core.Abstractions;
using Repaircafe.Core.Models;

namespace Repaircafe.Data.Repositories;

public class AuftragRepository : IAuftragRepository
{
    private readonly string _connectionString;

    public AuftragRepository(string databasePath)
    {
        _connectionString = $"Data Source={databasePath}";
    }

    private SqliteConnection GetConnection() => new SqliteConnection(_connectionString);

    public async Task<IEnumerable<Auftrag>> GetAllAsync()
    {
        using var connection = GetConnection();
        var sql = "SELECT * FROM Auftrag ORDER BY AnnahmeDatum DESC";
        return await connection.QueryAsync<Auftrag>(sql);
    }

    public async Task<Auftrag?> GetByIdAsync(int id)
    {
        using var connection = GetConnection();
        var sql = "SELECT * FROM Auftrag WHERE Id = @Id";
        return await connection.QueryFirstOrDefaultAsync<Auftrag>(sql, new { Id = id });
    }

    public async Task<Auftrag?> GetByBesucherabgabeIdAsync(string besucherabgabeId)
    {
        using var connection = GetConnection();
        var sql = "SELECT * FROM Auftrag WHERE BesucherabgabeId = @Id";
        return await connection.QueryFirstOrDefaultAsync<Auftrag>(sql, new { Id = besucherabgabeId });
    }

    public async Task<IEnumerable<Auftrag>> SearchBesucherAsync(string suchtext)
    {
        using var connection = GetConnection();
        var sql = @"
            SELECT * FROM Auftrag 
            WHERE Nachname LIKE @Suchtext || '%' 
              AND Storniert = 0
            GROUP BY Nachname, Vorname
            ORDER BY AnnahmeDatum DESC 
            LIMIT 10";

        return await connection.QueryAsync<Auftrag>(sql, new { Suchtext = suchtext });
    }

    public async Task<int> InsertAsync(Auftrag auftrag)
    {
        using var connection = GetConnection();
        var sql = @"
            INSERT INTO Auftrag (
                BesucherabgabeId, AbfrageCode, AnnahmeDatum, Termin, AbholDatum, 
                Nachname, Vorname, Rufnummer, Email, Plz, Ort, Strasse, Hausnummer, 
                ReparaturObjekt, Zubehoer, MaengelBeschreibung, `Limit`, Verbrauchsmaterialien, 
                BearbeiterId, Status, StatusGesetztAm, TerminalStatusGesetztAm, 
                HaftungUnterschrieben, HaftungDatum, 
                FotoPfad, Storniert, Anonymisiert, ErstelltAm, GeaendertAm
            ) VALUES (
                @BesucherabgabeId, @AbfrageCode, @AnnahmeDatum, @Termin, @AbholDatum, 
                @Nachname, @Vorname, @Rufnummer, @Email, @Plz, @Ort, @Strasse, @Hausnummer, 
                @ReparaturObjekt, @Zubehoer, @MaengelBeschreibung, @Limit, @Verbrauchsmaterialien, 
                @BearbeiterId, @Status, @StatusGesetztAm, @TerminalStatusGesetztAm, 
                @HaftungUnterschrieben, @HaftungDatum, 
                @FotoPfad, @Storniert, @Anonymisiert, @ErstelltAm, @GeaendertAm
            );
            SELECT last_insert_rowid();";

        return await connection.ExecuteScalarAsync<int>(sql, auftrag);
    }

    public async Task<bool> UpdateAsync(Auftrag auftrag)
    {
        using var connection = GetConnection();
        var sql = @"
            UPDATE Auftrag SET 
                AnnahmeDatum = @AnnahmeDatum, Termin = @Termin, AbholDatum = @AbholDatum,
                Nachname = @Nachname, Vorname = @Vorname, Rufnummer = @Rufnummer, Email = @Email,
                Plz = @Plz, Ort = @Ort, Strasse = @Strasse, Hausnummer = @Hausnummer,
                ReparaturObjekt = @ReparaturObjekt, Zubehoer = @Zubehoer, MaengelBeschreibung = @MaengelBeschreibung,
                `Limit` = @Limit, Verbrauchsmaterialien = @Verbrauchsmaterialien, BearbeiterId = @BearbeiterId,
                Status = @Status, StatusGesetztAm = @StatusGesetztAm, 
                TerminalStatusGesetztAm = @TerminalStatusGesetztAm, 
                HaftungUnterschrieben = @HaftungUnterschrieben, HaftungDatum = @HaftungDatum,
                FotoPfad = @FotoPfad, Storniert = @Storniert, Anonymisiert = @Anonymisiert,
                GeaendertAm = @GeaendertAm
            WHERE Id = @Id";

        var rowsAffected = await connection.ExecuteAsync(sql, auftrag);
        return rowsAffected > 0;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        using var connection = GetConnection();
        var sql = "DELETE FROM Auftrag WHERE Id = @Id";
        var rowsAffected = await connection.ExecuteAsync(sql, new { Id = id });
        return rowsAffected > 0;
    }
}