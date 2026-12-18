using CommunityToolkit.Mvvm.ComponentModel;

namespace Repaircafe.Core.Models;

public partial class Aktiver : ObservableObject
{
    public int Id { get; set; }

    [ObservableProperty]
    private string _anzeigeName = string.Empty;

    [ObservableProperty]
    private bool _aktiv = true;

    public DateTime ErstelltAm { get; set; } = DateTime.Now;
}