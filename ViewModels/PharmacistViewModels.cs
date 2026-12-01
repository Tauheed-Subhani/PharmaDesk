using PharmaDesk.Models;

namespace PharmaDesk.ViewModels;

// The numbers at the top of the pharmacist page
public class ReviewCounters
{
    public int WaitingForReview { get; set; }
    public int ApprovedToday { get; set; }
    public int RejectedToday { get; set; }
}

// The pharmacist home page: counters and the queue
public class PharmacistQueueViewModel
{
    public ReviewCounters Counters { get; set; } = new();
    public List<Order> Orders { get; set; } = new();
}

// The data of the reject form
public class RejectFormModel
{
    public string? ReasonCategory { get; set; }
    public string? ReasonNote { get; set; }
}

// The review page for one order
public class ReviewPageViewModel
{
    public Order Order { get; set; } = new();

    // Only an order that is still Pending Review can be decided
    public bool CanDecide => Order.Status == OrderStatus.PendingReview;

    public bool PrescriptionIsPdf =>
        Order.PrescriptionFile != null && Order.PrescriptionFile.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase);

    // Kept when the form is shown again after an error
    public RejectFormModel Reject { get; set; } = new();
}
