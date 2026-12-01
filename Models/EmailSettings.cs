namespace PharmaDesk.Models;

// SMTP settings. Defaults are in appsettings.json (a local dev mailbox).
// The real password goes in user-secrets: dotnet user-secrets set "EmailSettings:Password" "..."
public class EmailSettings
{
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 25;
    public bool UseSsl { get; set; } = false;
    public string UserName { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FromAddress { get; set; } = "no-reply@pharmadesk.com";
    public string FromName { get; set; } = "PharmaDesk";
}
