using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PharmaDesk.Models;
using PharmaDesk.Repositories.Interfaces;
using PharmaDesk.ViewModels;

namespace PharmaDesk.Services;

public class AdminService : IAdminService
{
    private const int LoginPageSize = 20;

    private readonly IOrderRepository _orders;
    private readonly IMedicineRepository _medicines;
    private readonly IPrescriptionReviewRepository _reviews;
    private readonly ILoginHistoryRepository _logins;
    private readonly UserManager<IdentityUser> _users;

    public AdminService(
        IOrderRepository orders,
        IMedicineRepository medicines,
        IPrescriptionReviewRepository reviews,
        ILoginHistoryRepository logins,
        UserManager<IdentityUser> users)
    {
        _orders = orders;
        _medicines = medicines;
        _reviews = reviews;
        _logins = logins;
        _users = users;
    }

    // ==================== Dashboard ====================

    public async Task<AdminDashboardViewModel> GetDashboardAsync()
    {
        // Plain counts straight from the database
        return new AdminDashboardViewModel
        {
            TotalOrders = await _orders.CountAsync(),
            PendingReview = await _orders.CountByStatusAsync(OrderStatus.PendingReview),
            Processing = await _orders.CountByStatusAsync(OrderStatus.Processing),
            OnTheWay = await _orders.CountByStatusAsync(OrderStatus.OnTheWay),
            Delivered = await _orders.CountByStatusAsync(OrderStatus.Delivered),
            Rejected = await _orders.CountByStatusAsync(OrderStatus.Rejected),

            ActiveMedicines = await _medicines.CountAsync(m => m.IsActive),
            OutOfStock = await _medicines.CountAsync(m => m.IsActive && m.Stock <= 0),

            Customers = (await _users.GetUsersInRoleAsync(AppRoles.Customer)).Count,
            Pharmacists = (await _users.GetUsersInRoleAsync(AppRoles.Pharmacist)).Count,
            Staff = (await _users.GetUsersInRoleAsync(AppRoles.PharmacyStaff)).Count,
            Admins = (await _users.GetUsersInRoleAsync(AppRoles.Admin)).Count,

            Approved = await _reviews.CountAsync(r => r.Decision == ReviewDecision.Approved),
            RejectedDecisions = await _reviews.CountAsync(r => r.Decision == ReviewDecision.Rejected),

            LoginAttempts = await _logins.CountAsync(),
            FailedLogins = await _logins.CountAsync(l => !l.Success)
        };
    }

    // ==================== Orders (read-only) ====================

    public async Task<AdminOrdersViewModel> GetOrdersAsync(string? status, DateTime? from, DateTime? to)
    {
        var (fromUtc, toUtc) = DateRange.ToUtc(from, to);
        var orders = await _orders.SearchAsync(status, fromUtc, toUtc);

        var emails = await EmailsByIdAsync(orders.Select(o => o.UserId));

        return new AdminOrdersViewModel
        {
            Status = status,
            From = from,
            To = to,
            Rows = orders.Select(o => new AdminOrderRow
            {
                Order = o,
                CustomerEmail = emails.GetValueOrDefault(o.UserId)
            }).ToList()
        };
    }

    public async Task<AdminOrderDetailsViewModel?> GetOrderDetailsAsync(int orderId)
    {
        var order = await _orders.GetWithItemsAsync(orderId);
        if (order == null) return null;

        var review = (await _reviews.FindAsync(r => r.OrderId == orderId)).FirstOrDefault();

        var ids = new List<string> { order.UserId };
        if (review != null) ids.Add(review.PharmacistId);
        var emails = await EmailsByIdAsync(ids);

        return new AdminOrderDetailsViewModel
        {
            Order = order,
            CustomerEmail = emails.GetValueOrDefault(order.UserId),
            Review = review,
            PharmacistEmail = review == null ? null : emails.GetValueOrDefault(review.PharmacistId)
        };
    }

    // ==================== Review history ====================

    public async Task<AdminReviewsViewModel> GetReviewsAsync(string? decision, string? reason, DateTime? from, DateTime? to)
    {
        var (fromUtc, toUtc) = DateRange.ToUtc(from, to);
        var reviews = await _reviews.SearchAsync(decision, reason, fromUtc, toUtc);

        var emails = await EmailsByIdAsync(reviews.Select(r => r.PharmacistId));

        // Count per reason: every reason from the fixed list, also the ones nobody used
        var counted = await _reviews.CountRejectionsByReasonAsync(fromUtc, toUtc);
        var reasonCounts = RejectionReasons.All
            .Select(r => new KeyValuePair<string, int>(r, counted.GetValueOrDefault(r)))
            .ToList();

        return new AdminReviewsViewModel
        {
            Decision = decision,
            Reason = reason,
            From = from,
            To = to,
            ReasonCounts = reasonCounts,
            Rows = reviews.Select(r => new AdminReviewRow
            {
                Review = r,
                Order = r.Order!,
                PharmacistEmail = emails.GetValueOrDefault(r.PharmacistId)
            }).ToList()
        };
    }

    // ==================== Login history ====================

    public async Task<AdminLoginHistoryViewModel> GetLoginHistoryAsync(
        string? email, string? result, DateTime? from, DateTime? to, int page)
    {
        var (fromUtc, toUtc) = DateRange.ToUtc(from, to);

        bool? success = result switch
        {
            "success" => true,
            "failed" => false,
            _ => null
        };

        if (page < 1) page = 1;

        var (items, total) = await _logins.SearchAsync(email, success, fromUtc, toUtc, (page - 1) * LoginPageSize, LoginPageSize);

        var model = new AdminLoginHistoryViewModel
        {
            Email = email,
            Result = result,
            From = from,
            To = to,
            Page = page,
            PageSize = LoginPageSize,
            TotalCount = total,
            Items = items
        };

        // A page number past the end shows the last page instead of an empty table
        if (model.Page > model.TotalPages)
        {
            return await GetLoginHistoryAsync(email, result, from, to, model.TotalPages);
        }

        return model;
    }

    // ==================== Users ====================

    public async Task<List<AdminUserRow>> GetUsersAsync()
    {
        var users = await _users.Users.AsNoTracking().OrderBy(u => u.Email).ToListAsync();

        var rows = new List<AdminUserRow>();
        foreach (var user in users)
        {
            rows.Add(new AdminUserRow
            {
                Email = user.Email ?? user.UserName ?? "",
                Roles = (await _users.GetRolesAsync(user)).ToList()
            });
        }
        return rows;
    }

    public async Task<ServiceResult> CreateInternalUserAsync(string email, string password, string role)
    {
        // Only these two roles can be created here (never Admin or Customer). The browser is not trusted.
        if (role != AppRoles.Pharmacist && role != AppRoles.PharmacyStaff)
            return ServiceResult.Fail("Choose Pharmacist or Pharmacy staff.", "Role");

        email = email.Trim();

        if (await _users.FindByEmailAsync(email) != null)
            return ServiceResult.Fail("An account with this email already exists.", "Email");

        var user = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };

        // Identity checks the normal password rules
        var created = await _users.CreateAsync(user, password);
        if (!created.Succeeded)
        {
            // A duplicate that slipped past the check above (two clicks at once) is reported the same way
            if (created.Errors.Any(e => e.Code.StartsWith("Duplicate")))
                return ServiceResult.Fail("An account with this email already exists.", "Email");

            return ServiceResult.Fail(string.Join(" ", created.Errors.Select(e => e.Description)), "Password");
        }

        await _users.AddToRoleAsync(user, role);
        return ServiceResult.Ok();
    }

    // ==================== Helpers ====================

    // Looks up the email addresses for a list of user ids with ONE query
    private async Task<Dictionary<string, string?>> EmailsByIdAsync(IEnumerable<string> userIds)
    {
        var ids = userIds.Distinct().ToList();
        return await _users.Users
            .AsNoTracking()
            .Where(u => ids.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.Email);
    }
}
