namespace PharmaDesk.Models;

// The only place the order status strings are typed.
// Everywhere else use these constants.
public static class OrderStatus
{
    public const string PendingReview = "Pending Review";
    public const string Processing = "Processing";
    public const string Rejected = "Rejected";
    public const string OnTheWay = "On the Way";
    public const string Delivered = "Delivered";

    // All statuses in the order a normal order moves through them
    public static readonly string[] All =
    {
        PendingReview, Processing, Rejected, OnTheWay, Delivered
    };

    // CSS classes for the coloured status badge (styles are in style.css)
    public static string BadgeClass(string status)
    {
        var colour = status switch
        {
            PendingReview => "status-pending",
            Processing => "status-processing",
            Rejected => "status-rejected",
            OnTheWay => "status-ontheway",
            Delivered => "status-delivered",
            _ => "status-processing"
        };
        return "status-badge " + colour;
    }
}
