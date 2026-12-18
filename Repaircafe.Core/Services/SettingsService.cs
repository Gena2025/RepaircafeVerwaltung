using System;
using System.IO;
using System.Text.Json;
using Repaircafe.Core.Models;

namespace Repaircafe.Core.Services;

public class SettingsService
{
    private readonly string _settingsPath;
    private Einstellungen _aktuelleEinstellungen;

    // Event, um die UI zu benachrichtigen
    public event Action? SettingsChanged;

    public SettingsService()
    {
        var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var settingsDir = Path.Combine(appDataPath, "Repaircafe");
        Directory.CreateDirectory(settingsDir);
        _settingsPath = Path.Combine(settingsDir, "settings.json");

        _aktuelleEinstellungen = Laden();
    }

    public Einstellungen AktuelleEinstellungen => _aktuelleEinstellungen;

    private Einstellungen Laden()
    {
        if (!File.Exists(_settingsPath))
            return new Einstellungen();

        try
        {
            var json = File.ReadAllText(_settingsPath);
            return JsonSerializer.Deserialize<Einstellungen>(json) ?? new Einstellungen();
        }
        catch
        {
            return new Einstellungen();
        }
    }

    public void Speichern(Einstellungen einstellungen)
    {
        _aktuelleEinstellungen = einstellungen;
        var json = JsonSerializer.Serialize(einstellungen, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(_settingsPath, json);

        SettingsChanged?.Invoke();
    }
}