using PharmaDesk.Data;
using PharmaDesk.Models;

namespace PharmaDesk.Services;

public class LoginHistoryService : ILoginHistoryService
{
    private readonly ApplicationDbContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public LoginHistoryService(ApplicationDbContext context, IHttpContextAccessor httpContextAccessor)
    {
        _context = context;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task RecordAsync(string? userId, string email, bool success)
    {
        var request = _httpContextAccessor.HttpContext?.Request;
        var connection = _httpContextAccessor.HttpContext?.Connection;

        var row = new LoginHistory
        {
            UserId = userId,
            Email = email,
            Time = DateTime.UtcNow,
            Success = success,
            IpAddress = connection?.RemoteIpAddress?.ToString(),
            UserAgent = Truncate(request?.Headers.UserAgent.ToString(), 512)
        };

        _context.LoginHistories.Add(row);
        await _context.SaveChangesAsync();
    }

    // Keeps text inside the column size so saving never fails
    private static string? Truncate(string? text, int maxLength)
    {
        if (string.IsNullOrEmpty(text)) return null;
        return text.Length <= maxLength ? text : text.Substring(0, maxLength);
    }
}
