using Microsoft.EntityFrameworkCore;
using PharmaDesk.Data;
using PharmaDesk.Models;
using PharmaDesk.Repositories.Interfaces;

namespace PharmaDesk.Repositories;

public class PasswordResetOtpRepository : Repository<PasswordResetOtp>, IPasswordResetOtpRepository
{
    public PasswordResetOtpRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<List<PasswordResetOtp>> GetUnusedForUserAsync(string userId)
    {
        // No AsNoTracking: the caller changes these rows and saves them
        return await _context.PasswordResetOtps
            .Where(o => o.UserId == userId && o.UsedAt == null)
            .OrderByDescending(o => o.Id)
            .ToListAsync();
    }
}
