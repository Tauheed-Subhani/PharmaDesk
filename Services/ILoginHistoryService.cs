namespace PharmaDesk.Services;

public interface ILoginHistoryService
{
    // Saves one row in LoginHistories. userId is null if the email is unknown.
    Task RecordAsync(string? userId, string email, bool success);
}
