using System;

namespace Repaircafe.Core.Models;

public class SyncQueueItem
{
    public int Id { get; set; }
    public int AuftragId { get; set; }
    public string Operation { get; set; } = string.Empty; // "Insert", "Update", "Delete"
    public string PayloadJson { get; set; } = string.Empty;
    public string Zeitstempel { get; set; } = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
    public bool Gesendet { get; set; } = false;
    public int Versuche { get; set; } = 0;
    public string? LetzterFehler { get; set; }
}