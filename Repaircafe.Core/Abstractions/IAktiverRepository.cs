using System.Collections.Generic;
using System.Threading.Tasks;
using Repaircafe.Core.Models;

namespace Repaircafe.Core.Abstractions;

public interface IAktiverRepository
{
    Task<IEnumerable<Aktiver>> GetAllAsync();
    Task<Aktiver?> GetByIdAsync(int id);
    Task<int> InsertAsync(Aktiver aktiver);
    Task<bool> UpdateAsync(Aktiver aktiver);
    Task<bool> DeleteAsync(int id);
}