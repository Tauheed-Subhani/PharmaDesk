using PharmaDesk.Models;

namespace PharmaDesk.Repositories.Interfaces;

public interface IPasswordResetOtpRepository : IRepository<PasswordResetOtp>
{
    // This user's codes that were not used or cancelled yet. TRACKED, so they can be changed and saved.
    Task<List<PasswordResetOtp>> GetUnusedForUserAsync(string userId);
}
