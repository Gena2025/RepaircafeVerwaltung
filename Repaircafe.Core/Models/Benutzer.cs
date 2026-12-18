using System;

namespace Repaircafe.Core.Models;

public class Benutzer
{
    public int Id { get; set; }
    public string Benutzername { get; set; } = string.Empty;
    public string PasswortHash { get; set; } = string.Empty;
    public string Rolle { get; set; } = "Bediener"; // "Admin" oder "Bediener"
    public bool MussPasswortAendern { get; set; } = true;
    public DateTime ErstelltAm { get; set; } = DateTime.Now;
}