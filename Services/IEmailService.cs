namespace PharmaDesk.Services;

public interface IEmailService
{
    // Sends one HTML email. Never throws: returns false and logs if sending fails.
    Task<bool> SendAsync(string toAddress, string subject, string htmlBody);
}
