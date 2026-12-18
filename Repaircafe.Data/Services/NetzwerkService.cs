using System;
using System.Runtime.InteropServices;

namespace Repaircafe.Data.Services;

public static class NetzwerkService
{
    [StructLayout(LayoutKind.Sequential)]
    private struct NETRESOURCE
    {
        public int dwScope;
        public int dwType;
        public int dwDisplayType;
        public int dwUsage;
        public string? lpLocalName;
        public string? lpRemoteName;
        public string? lpComment;
        public string? lpProvider;
    }

    [DllImport("mpr.dll")]
    private static extern int WNetAddConnection2(
        ref NETRESOURCE netResource,
        string? password,
        string? username,
        int flags);

    [DllImport("mpr.dll")]
    private static extern int WNetCancelConnection2(
        string name,
        int flags,
        bool force);

    private const int RESOURCETYPE_DISK = 1;

    /// <summary>
    /// Verbindet sich mit einer Netzwerkfreigabe (z. B. \\Server\Share) mit Benutzername und Passwort.
    /// Gibt true zurück, wenn die Verbindung erfolgreich war (oder bereits bestand).
    /// </summary>
    public static bool Verbinde(string uncPfad, string? benutzername, string? passwort)
    {
        if (string.IsNullOrWhiteSpace(uncPfad)) return false;
        if (!uncPfad.StartsWith("\\\\")) return true; // Lokaler Pfad – keine Verbindung nötig

        try
        {
            var netResource = new NETRESOURCE
            {
                dwType = RESOURCETYPE_DISK,
                lpRemoteName = uncPfad
            };

            int result = WNetAddConnection2(ref netResource, passwort, benutzername, 0);

            // 0 = Erfolg, 1219 = bereits verbunden mit anderen Credentials, 1200 = bereits verbunden
            // Wir akzeptieren auch "bereits verbunden", weil das Backup dann trotzdem funktioniert.
            return result == 0 || result == 1219 || result == 1200;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Trennt eine bestehende Netzwerkverbindung.
    /// </summary>
    public static void Trenne(string uncPfad)
    {
        if (string.IsNullOrWhiteSpace(uncPfad)) return;
        if (!uncPfad.StartsWith("\\\\")) return;

        try
        {
            WNetCancelConnection2(uncPfad, 0, true);
        }
        catch
        {
            // Fehler ignorieren
        }
    }

    /// <summary>
    /// Prüft, ob der Pfad ein Netzwerkpfad ist.
    /// </summary>
    public static bool IstNetzwerkPfad(string? pfad)
    {
        return !string.IsNullOrWhiteSpace(pfad) && pfad.StartsWith("\\\\");
    }
}