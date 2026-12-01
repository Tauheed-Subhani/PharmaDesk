using PharmaDesk.Models;

namespace PharmaDesk.ViewModels;

// A customer's order together with the pharmacist's decision (if there is one)
public class OrderDetailsViewModel
{
    public Order Order { get; set; } = new();

    // Set when the pharmacist reviewed the prescription (approved or rejected)
    public PrescriptionReview? Review { get; set; }
}

// The staff home page: what to send out and what is on its way
public class StaffQueueViewModel
{
    public List<Order> Processing { get; set; } = new();
    public List<Order> OnTheWay { get; set; } = new();
}
