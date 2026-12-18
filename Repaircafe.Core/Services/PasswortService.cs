using System;
using System.Linq;

namespace Repaircafe.Core.Services;

public static class PasswortService
{
    private const string ErlaubteZeichen = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789!§$%&()_-#*+";

    public static string HashPasswort(string passwort)
    {
        return BCrypt.Net.BCrypt.HashPassword(passwort);
    }

    public static bool PruefePasswort(string passwort, string hash)
    {
        return BCrypt.Net.BCrypt.Verify(passwort, hash);
    }

    public static (bool IstGueltig, string Fehlermeldung) PruefeRegeln(string passwort)
    {
        if (string.IsNullOrWhiteSpace(passwort))
            return (false, "Passwort darf nicht leer sein.");

        if (passwort.Length < 8)
            return (false, "Das Passwort muss mindestens 8 Zeichen lang sein.");

        if (passwort.Any(c => !ErlaubteZeichen.Contains(c)))
            return (false, "Das Passwort enthält ungültige Zeichen. Erlaubt sind nur Buchstaben, Ziffern und !§$%&()_-#*+.");

        if (!passwort.Any(char.IsDigit))
            return (false, "Das Passwort muss mindestens eine Zahl enthalten.");

        if (!passwort.Any(char.IsUpper))
            return (false, "Das Passwort muss mindestens einen Großbuchstaben enthalten.");

        if (!passwort.Any(c => "!§$%&()_-#*+".Contains(c)))
            return (false, "Das Passwort muss mindestens ein Sonderzeichen (!§$%&()_-#*+) enthalten.");

        return (true, string.Empty);
    }

    public static int BerechneStaerke(string passwort)
    {
        if (string.IsNullOrEmpty(passwort)) return 0;

        int punkte = 0;
        if (passwort.Length >= 8) punkte++;
        if (passwort.Length >= 12) punkte++;
        if (passwort.Any(char.IsDigit)) punkte++;
        if (passwort.Any(char.IsUpper)) punkte++;
        if (passwort.Any(char.IsLower)) punkte++;
        if (passwort.Any(c => "!§$%&()_-#*+".Contains(c))) punkte++;

        return Math.Min(punkte, 5);
    }
}