using System.Collections.Generic;
using System.Threading.Tasks;
using Repaircafe.Core.Models;

namespace Repaircafe.Core.Abstractions;

public interface IAuftragRepository
{
    Task<IEnumerable<Auftrag>> GetAllAsync();
    Task<Auftrag?> GetByIdAsync(int id);
    Task<int> InsertAsync(Auftrag auftrag);
    Task<bool> UpdateAsync(Auftrag auftrag);
    Task<bool> DeleteAsync(int id);
    Task<Auftrag?> GetByBesucherabgabeIdAsync(string besucherabgabeId);

    // NEU: Suche nach Besuchern (Autocomplete)
    Task<IEnumerable<Auftrag>> SearchBesucherAsync(string suchtext);
}