using System.ComponentModel.DataAnnotations;
using PharmaDesk.Models;

namespace PharmaDesk.ViewModels;

// ---------- Dashboard ----------

public class AdminDashboardViewModel
{
    // Orders
    public int TotalOrders { get; set; }
    public int PendingReview { get; set; }
    public int Processing { get; set; }
    public int OnTheWay { get; set; }
    public int Delivered { get; set; }
    public int Rejected { get; set; }

    // Catalog
    public int ActiveMedicines { get; set; }
    public List<string> OutOfStockNames { get; set; } = new();

    // People
    public int Customers { get; set; }
    public int Pharmacists { get; set; }
    public int Staff { get; set; }
    public int Admins { get; set; }

    // Pharmacist decisions
    public int Approved { get; set; }
    public int RejectedDecisions { get; set; }

    // Logins
    public int LoginAttempts { get; set; }
    public int FailedLogins { get; set; }

    // The newest orders, for the table
    public List<AdminOrderRow> LatestOrders { get; set; } = new();
}

// ---------- Orders ----------

public class AdminOrderRow
{
    public Order Order { get; set; } = new();
    public string? CustomerEmail { get; set; }
}

public class AdminOrdersViewModel
{
    public List<AdminOrderRow> Rows { get; set; } = new();
    public string? Status { get; set; }
    public string? Search { get; set; }   // an order number or a customer name
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
}

public class AdminOrderDetailsViewModel
{
    public Order Order { get; set; } = new();
    public string? CustomerEmail { get; set; }
    public PrescriptionReview? Review { get; set; }
    public string? PharmacistEmail { get; set; }
}

// ---------- Review history ----------

public class AdminReviewRow
{
    public PrescriptionReview Review { get; set; } = new();
    public Order Order { get; set; } = new();
    public string? PharmacistEmail { get; set; }

    // How long the customer waited: decision time minus the time the order was placed
    public TimeSpan Turnaround => Review.DecidedAt - Order.CreatedAt;
}

public class AdminReviewsViewModel
{
    public List<AdminReviewRow> Rows { get; set; } = new();

    // Every rejection reason with how many times it was used (also the ones used 0 times)
    public List<KeyValuePair<string, int>> ReasonCounts { get; set; } = new();

    public string? Decision { get; set; }
    public string? Reason { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
}

// ---------- Login history ----------

public class AdminLoginHistoryViewModel
{
    public List<LoginHistory> Items { get; set; } = new();

    public string? Email { get; set; }

    // "success", "failed" or empty for all
    public string? Result { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }

    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public int TotalCount { get; set; }
    public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
}

// ---------- Users ----------

public class AdminUserRow
{
    public string Id { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public List<string> Roles { get; set; } = new();
}

// The "Manage" page for one user: change role, set a new password, remove
public class AdminManageUserViewModel
{
    public string Id { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    // The role the user has now (every active user has exactly one)
    public string Role { get; set; } = string.Empty;

    // The admin account: its role can never change and it can never be removed
    public bool IsAdmin { get; set; }

    // True if the user placed orders or made prescription decisions (that history is always kept)
    public bool HasHistory { get; set; }

    public AdminSetPasswordViewModel Password { get; set; } = new();
}

public class AdminSetPasswordViewModel
{
    [Required(ErrorMessage = "Choose a new password.")]
    [DataType(DataType.Password)]
    [Display(Name = "New password")]
    public string NewPassword { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [Display(Name = "Confirm new password")]
    [Compare("NewPassword", ErrorMessage = "The two passwords do not match.")]
    public string? ConfirmPassword { get; set; }
}

public class CreateInternalUserViewModel
{
    [Required(ErrorMessage = "Enter the email address.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Choose a password.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [Display(Name = "Confirm password")]
    [Compare("Password", ErrorMessage = "The two passwords do not match.")]
    public string? ConfirmPassword { get; set; }

    // Only Pharmacist or PharmacyStaff can be created here (checked again on the server)
    [Required(ErrorMessage = "Choose a role.")]
    public string Role { get; set; } = string.Empty;
}

// The page numbers under a table
public class PagerViewModel
{
    public int Page { get; set; }
    public int TotalPages { get; set; }
    public string Controller { get; set; } = string.Empty;
    public string Action { get; set; } = "Index";

    // The filters, so the Previous / Next links keep them
    public Dictionary<string, string?> Query { get; set; } = new();
}
