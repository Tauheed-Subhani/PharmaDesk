using PharmaDesk.ViewModels;

namespace PharmaDesk.Services;

// Everything the admin can LOOK at (orders, decisions, logins, users) plus managing
// accounts. There is nothing here that changes an order: the admin cannot do that.
public interface IAdminService
{
    Task<AdminDashboardViewModel> GetDashboardAsync();

    Task<AdminOrdersViewModel> GetOrdersAsync(string? status, string? search, DateTime? from, DateTime? to);
    Task<AdminOrderDetailsViewModel?> GetOrderDetailsAsync(int orderId);

    Task<AdminReviewsViewModel> GetReviewsAsync(string? decision, string? reason, DateTime? from, DateTime? to);

    Task<AdminLoginHistoryViewModel> GetLoginHistoryAsync(
        string? email, string? result, DateTime? from, DateTime? to, int page);

    Task<List<AdminUserRow>> GetUsersAsync();

    // Creates a Pharmacist or PharmacyStaff account. Fails for any other role or an email already in use.
    Task<ServiceResult> CreateInternalUserAsync(string email, string password, string role);

    // ----- Managing one account (Admin only) -----

    // The data for the Manage page, or null if the user does not exist or was removed
    Task<AdminManageUserViewModel?> GetUserForManageAsync(string userId);

    // Customer, Pharmacist or PharmacyStaff only. Never Admin, and the admin account cannot be changed.
    Task<ServiceResult> ChangeRoleAsync(string userId, string newRole);

    // Sets a new password for any account (normal password rules apply)
    Task<ServiceResult> SetPasswordAsync(string userId, string newPassword);

    // Removes any account except the admin. Orders and prescription decisions are always kept.
    Task<ServiceResult> RemoveUserAsync(string userId);
}
