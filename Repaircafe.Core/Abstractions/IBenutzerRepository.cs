using System.Collections.Generic;
using System.Threading.Tasks;
using Repaircafe.Core.Models;

namespace Repaircafe.Core.Abstractions;

public interface IBenutzerRepository
{
    Task<IEnumerable<Benutzer>> GetAllAsync();
    Task<Benutzer?> GetByNameAsync(string benutzername);
    Task<int> InsertAsync(Benutzer benutzer);
    Task<bool> UpdateAsync(Benutzer benutzer);
    Task<bool> DeleteAsync(int id);
    Task<int> GetAnzahlAdminsAsync();
    Task<int> GetAnzahlBedienerAsync();
}