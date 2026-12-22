using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PharmaDesk.Models;
using PharmaDesk.Repositories.Interfaces;
using PharmaDesk.ViewModels;

namespace PharmaDesk.Services;

public class AdminService : IAdminService
{
    private const int LoginPageSize = 20;
    private const int LatestOrdersCount = 8;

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
        // The newest orders, with each customer's email
        var latest = await _orders.GetLatestAsync(LatestOrdersCount);
        var emails = await EmailsByIdAsync(latest.Select(o => o.UserId));

        // The medicines nobody can buy right now, so the admin can add stock
        var outOfStock = await _medicines.FindAsync(m => m.IsActive && m.Stock <= 0);

        // The rest are plain counts straight from the database
        return new AdminDashboardViewModel
        {
            TotalOrders = await _orders.CountAsync(),
            PendingReview = await _orders.CountByStatusAsync(OrderStatus.PendingReview),
            Processing = await _orders.CountByStatusAsync(OrderStatus.Processing),
            OnTheWay = await _orders.CountByStatusAsync(OrderStatus.OnTheWay),
            Delivered = await _orders.CountByStatusAsync(OrderStatus.Delivered),
            Rejected = await _orders.CountByStatusAsync(OrderStatus.Rejected),

            ActiveMedicines = await _medicines.CountAsync(m => m.IsActive),
            OutOfStockNames = outOfStock.Select(m => m.Name).OrderBy(name => name).ToList(),

            Customers = (await _users.GetUsersInRoleAsync(AppRoles.Customer)).Count,
            Pharmacists = (await _users.GetUsersInRoleAsync(AppRoles.Pharmacist)).Count,
            Staff = (await _users.GetUsersInRoleAsync(AppRoles.PharmacyStaff)).Count,
            Admins = (await _users.GetUsersInRoleAsync(AppRoles.Admin)).Count,

            Approved = await _reviews.CountAsync(r => r.Decision == ReviewDecision.Approved),
            RejectedDecisions = await _reviews.CountAsync(r => r.Decision == ReviewDecision.Rejected),

            LoginAttempts = await _logins.CountAsync(),
            FailedLogins = await _logins.CountAsync(l => !l.Success),

            LatestOrders = latest.Select(o => new AdminOrderRow
            {
                Order = o,
                CustomerEmail = emails.GetValueOrDefault(o.UserId)
            }).ToList()
        };
    }

    // ==================== Orders (read-only) ====================

    public async Task<AdminOrdersViewModel> GetOrdersAsync(string? status, string? search, DateTime? from, DateTime? to)
    {
        var (fromUtc, toUtc) = DateRange.ToUtc(from, to);
        var orders = await _orders.SearchAsync(status, search, fromUtc, toUtc);

        var emails = await EmailsByIdAsync(orders.Select(o => o.UserId));

        return new AdminOrdersViewModel
        {
            Status = status,
            Search = search,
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
            var roles = (await _users.GetRolesAsync(user)).ToList();

            // A removed account has no role left, so it is not listed
            if (roles.Count == 0) continue;

            rows.Add(new AdminUserRow
            {
                Id = user.Id,
                Email = user.Email ?? user.UserName ?? "",
                Roles = roles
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

    // ==================== Managing one account ====================

    // The roles the admin may give. Admin is NOT in this list: there is only one admin account.
    private static readonly string[] AssignableRoles = { AppRoles.Customer, AppRoles.Pharmacist, AppRoles.PharmacyStaff };

    public async Task<AdminManageUserViewModel?> GetUserForManageAsync(string userId)
    {
        var user = await _users.FindByIdAsync(userId);
        if (user == null) return null;

        var roles = await _users.GetRolesAsync(user);
        if (roles.Count == 0) return null;   // removed account

        return new AdminManageUserViewModel
        {
            Id = user.Id,
            Email = user.Email ?? user.UserName ?? "",
            Role = roles.First(),
            IsAdmin = roles.Contains(AppRoles.Admin),
            HasHistory = await HasHistoryAsync(user.Id)
        };
    }

    public async Task<ServiceResult> ChangeRoleAsync(string userId, string newRole)
    {
        // The browser is not trusted: check the role again here
        if (!AssignableRoles.Contains(newRole))
            return ServiceResult.Fail("Choose Customer, Pharmacist or Pharmacy staff.");

        var user = await _users.FindByIdAsync(userId);
        if (user == null) return ServiceResult.Fail("This account does not exist.");

        var oldRoles = await _users.GetRolesAsync(user);
        if (oldRoles.Contains(AppRoles.Admin))
            return ServiceResult.Fail("The admin account's role cannot be changed.");
        if (oldRoles.Count == 0)
            return ServiceResult.Fail("This account was removed.");
        if (oldRoles.Contains(newRole))
            return ServiceResult.Fail("The account already has this role.");

        // Swap the old role for the new one (every user has exactly one role)
        await _users.RemoveFromRolesAsync(user, oldRoles);
        await _users.AddToRoleAsync(user, newRole);

        // A new security stamp signs the user out everywhere, so the new role applies at once
        await _users.UpdateSecurityStampAsync(user);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> SetPasswordAsync(string userId, string newPassword)
    {
        var user = await _users.FindByIdAsync(userId);
        if (user == null) return ServiceResult.Fail("This account does not exist.");

        // A reset token lets us set the password without knowing the old one.
        // ResetPasswordAsync checks the normal password rules and signs the user out everywhere.
        var token = await _users.GeneratePasswordResetTokenAsync(user);
        var result = await _users.ResetPasswordAsync(user, token, newPassword);
        if (!result.Succeeded)
            return ServiceResult.Fail(string.Join(" ", result.Errors.Select(e => e.Description)), "Password.NewPassword");

        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> RemoveUserAsync(string userId)
    {
        var user = await _users.FindByIdAsync(userId);
        if (user == null) return ServiceResult.Fail("This account does not exist.");

        var roles = await _users.GetRolesAsync(user);
        if (roles.Contains(AppRoles.Admin))
            return ServiceResult.Fail("The admin account cannot be removed.");
        if (roles.Count == 0)
            return ServiceResult.Fail("This account was already removed.");

        if (!await HasHistoryAsync(user.Id))
        {
            // No orders and no decisions: delete the account for real.
            // The database also deletes their addresses, notifications and reset codes.
            await _users.DeleteAsync(user);
            return ServiceResult.Ok();
        }

        // Orders or decisions point to this account, and that history must be kept.
        // So the account stays in the database but can never be used again:
        await _users.RemoveFromRolesAsync(user, roles);                      // 1. no role, so no rights at all
        await _users.SetLockoutEnabledAsync(user, true);
        await _users.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);  // 2. locked for ever: login is refused
        await _users.UpdateSecurityStampAsync(user);                          // 3. signed out everywhere
        return ServiceResult.Ok();
    }

    // True if the user placed an order or made a prescription decision
    private async Task<bool> HasHistoryAsync(string userId)
    {
        return await _orders.CountAsync(o => o.UserId == userId) > 0
            || await _reviews.CountAsync(r => r.PharmacistId == userId) > 0;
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
