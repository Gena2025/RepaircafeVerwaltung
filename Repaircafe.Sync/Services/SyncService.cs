using System;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Repaircafe.Core.Abstractions;
using Repaircafe.Core.Models;

namespace Repaircafe.Sync.Services;

public class SyncService
{
    private readonly ISyncQueueRepository _syncQueueRepository;
    private readonly Einstellungen _einstellungen;

    // Der HttpClient wird nur einmal erzeugt (statisch) und für alle Anfragen verwendet.
    private static readonly HttpClient _httpClient = new HttpClient();

    public SyncService(ISyncQueueRepository syncQueueRepository, Einstellungen einstellungen)
    {
        _syncQueueRepository = syncQueueRepository;
        _einstellungen = einstellungen;
    }

    public async Task SyncAusfuehrenAsync()
    {
        if (!_einstellungen.SyncAktiviert || string.IsNullOrWhiteSpace(_einstellungen.RestEndpunkt))
            return;

        var offeneEintraege = await _syncQueueRepository.GetOffeneEintraegeAsync();
        if (offeneEintraege == null || !offeneEintraege.Any()) return;

        foreach (var eintrag in offeneEintraege)
        {
            try
            {
                // 1. Wir bauen die Anfrage manuell auf (damit wir Header pro Anfrage setzen können)
                var request = new HttpRequestMessage();
                request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _einstellungen.SyncPasswort);

                // 2. Payload einlesen
                var payload = JsonSerializer.Deserialize<object>(eintrag.PayloadJson);
                var jsonContent = JsonSerializer.Serialize(payload);
                var content = new StringContent(jsonContent, System.Text.Encoding.UTF8, "application/json");

                // 3. Methode und URL je nach Operation festlegen
                string url;
                switch (eintrag.Operation)
                {
                    case "Insert":
                        request.Method = HttpMethod.Post;
                        url = $"{_einstellungen.RestEndpunkt}/auftrag";
                        request.Content = content;
                        break;
                    case "Update":
                        var jsonDoc = JsonDocument.Parse(eintrag.PayloadJson);
                        var bid = jsonDoc.RootElement.GetProperty("BesucherabgabeId").GetString();
                        request.Method = HttpMethod.Put;
                        url = $"{_einstellungen.RestEndpunkt}/auftrag/{bid}";
                        request.Content = content;
                        break;
                    case "Delete":
                        var jsonDoc2 = JsonDocument.Parse(eintrag.PayloadJson);
                        var bid2 = jsonDoc2.RootElement.GetProperty("BesucherabgabeId").GetString();
                        request.Method = HttpMethod.Delete;
                        url = $"{_einstellungen.RestEndpunkt}/auftrag/{bid2}";
                        break;
                    default:
                        continue;
                }
                request.RequestUri = new Uri(url);

                // 4. Anfrage senden
                var response = await _httpClient.SendAsync(request);

                if (response.IsSuccessStatusCode)
                {
                    await _syncQueueRepository.MarkiereAlsGesendetAsync(eintrag.Id);
                }
                else
                {
                    // API-Fehler (z.B. 400, 401, 500) -> protokollieren, aber weitermachen
                    string fehlerText = $"HTTP {(int)response.StatusCode} ({response.ReasonPhrase})";
                    await _syncQueueRepository.ProtokolliereFehlerAsync(eintrag.Id, fehlerText);
                }
            }
            catch (HttpRequestException ex)
            {
                // Netzwerkfehler (keine Verbindung) -> abbrechen, beim nächsten Timer-Tick wieder versuchen
                System.Diagnostics.Debug.WriteLine("SyncService: Netzwerkfehler - " + ex.Message);
                break;
            }
            catch (TaskCanceledException)
            {
                // Timeout -> abbrechen, beim nächsten Timer-Tick wieder versuchen
                System.Diagnostics.Debug.WriteLine("SyncService: Timeout.");
                break;
            }
            catch (Exception ex)
            {
                // Andere Fehler (z.B. JSON-Deserialisierung) -> protokollieren
                await _syncQueueRepository.ProtokolliereFehlerAsync(eintrag.Id, ex.Message);
            }
        }
    }

    /// <summary>
    /// Erstellt einen anonymen Payload für die SyncQueue (NUR die Felder, die Strato braucht).
    /// </summary>
    public static string ErstelleAnonymenPayload(Auftrag auftrag)
    {
        var payload = new
        {
            auftrag.BesucherabgabeId,
            auftrag.AbfrageCode,
            auftrag.AnnahmeDatum,
            auftrag.ReparaturObjekt,
            auftrag.Status,
            auftrag.AbholDatum,
            auftrag.TerminalStatusGesetztAm
        };
        return JsonSerializer.Serialize(payload);
    }
}