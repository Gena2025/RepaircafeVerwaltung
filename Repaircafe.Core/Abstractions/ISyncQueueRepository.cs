using System.Collections.Generic;
using System.Threading.Tasks;
using Repaircafe.Core.Models;

namespace Repaircafe.Core.Abstractions;

public interface ISyncQueueRepository
{
    Task<IEnumerable<SyncQueueItem>> GetOffeneEintraegeAsync();
    Task InsertAsync(SyncQueueItem item);
    Task MarkiereAlsGesendetAsync(int id);
    Task<int> GetAnzahlOffenerEintraegeAsync();
    Task ProtokolliereFehlerAsync(int id, string fehler); // NEU
}