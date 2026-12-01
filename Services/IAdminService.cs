using PharmaDesk.ViewModels;

namespace PharmaDesk.Services;

// Everything the admin can LOOK at (orders, decisions, logins, users) plus creating
// pharmacy accounts. There is nothing here that changes an order: the admin cannot do that.
public interface IAdminService
{
    Task<AdminDashboardViewModel> GetDashboardAsync();

    Task<AdminOrdersViewModel> GetOrdersAsync(string? status, DateTime? from, DateTime? to);
    Task<AdminOrderDetailsViewModel?> GetOrderDetailsAsync(int orderId);

    Task<AdminReviewsViewModel> GetReviewsAsync(string? decision, string? reason, DateTime? from, DateTime? to);

    Task<AdminLoginHistoryViewModel> GetLoginHistoryAsync(
        string? email, string? result, DateTime? from, DateTime? to, int page);

    Task<List<AdminUserRow>> GetUsersAsync();

    // Creates a Pharmacist or PharmacyStaff account. Fails for any other role or an email already in use.
    Task<ServiceResult> CreateInternalUserAsync(string email, string password, string role);
}
