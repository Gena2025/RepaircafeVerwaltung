namespace Repaircafe.Core.Abstractions;

public interface IIdGenerator
{
    string GenerateBesucherabgabeId(string praefix);
    string GenerateAbfrageCode(string praefix);

    // Setzt den Zähler zurück und liest neu aus der Datenbank
    void ResetUndNeuLaden();
}