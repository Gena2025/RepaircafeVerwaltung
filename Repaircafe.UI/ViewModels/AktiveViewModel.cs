using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Repaircafe.Core.Abstractions;
using Repaircafe.Core.Models;
using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows;

namespace Repaircafe.UI.ViewModels;

public partial class AktiveViewModel : ObservableObject
{
    private readonly IAktiverRepository _repository;

    [ObservableProperty]
    private ObservableCollection<Aktiver> _aktiveListe = new();

    [ObservableProperty]
    private Aktiver? _ausgewaehlterAktiver;

    [ObservableProperty]
    private string _neuerName = string.Empty;

    public event Action<string>? StatusGeaendert;

    public AktiveViewModel(IAktiverRepository repository)
    {
        _repository = repository;
        _ = LadenAsync();
    }

    public async Task LadenAsync()
    {
        var daten = await _repository.GetAllAsync();
        AktiveListe.Clear();
        foreach (var item in daten)
        {
            AktiveListe.Add(item);
        }
    }

    [RelayCommand]
    private async Task HinzufuegenAsync()
    {
        if (string.IsNullOrWhiteSpace(NeuerName))
        {
            StatusGeaendert?.Invoke("Bitte einen Namen eingeben.");
            return;
        }

        if (NeuerName.Length > 30)
        {
            StatusGeaendert?.Invoke("Name darf max. 30 Zeichen haben.");
            return;
        }

        var neuerAktiver = new Aktiver
        {
            AnzeigeName = NeuerName.Trim(),
            Aktiv = true,
            ErstelltAm = DateTime.Now
        };

        try
        {
            await _repository.InsertAsync(neuerAktiver);
            NeuerName = string.Empty;
            await LadenAsync();
            StatusGeaendert?.Invoke("Aktiver hinzugefügt.");
        }
        catch (Exception ex)
        {
            StatusGeaendert?.Invoke($"Fehler: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task DeaktivierenAsync(Aktiver aktiver)
    {
        if (aktiver == null) return;

        aktiver.Aktiv = false;
        await _repository.UpdateAsync(aktiver);
        await LadenAsync();
        StatusGeaendert?.Invoke($"{aktiver.AnzeigeName} deaktiviert.");
    }

    [RelayCommand]
    private async Task AktivierenAsync(Aktiver aktiver)
    {
        if (aktiver == null) return;

        aktiver.Aktiv = true;
        await _repository.UpdateAsync(aktiver);
        await LadenAsync();
        StatusGeaendert?.Invoke($"{aktiver.AnzeigeName} aktiviert.");
    }

    [RelayCommand]
    private async Task LoeschenAsync(Aktiver aktiver)
    {
        if (aktiver == null) return;

        var result = MessageBox.Show($"Möchten Sie {aktiver.AnzeigeName} wirklich löschen?",
            "Löschen", MessageBoxButton.YesNo, MessageBoxImage.Question);

        if (result == MessageBoxResult.Yes)
        {
            await _repository.DeleteAsync(aktiver.Id);
            await LadenAsync();
            StatusGeaendert?.Invoke("Aktiver gelöscht.");
        }
    }
}