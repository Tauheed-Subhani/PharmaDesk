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

    // The steps an order passes through after it is placed, in order.
    // The prescription review step only exists for orders with a prescription.
    // (Used by the progress bar in "My orders" and by the order timeline.)
    public static List<string> Steps(bool hasPrescription)
    {
        var steps = new List<string>();
        if (hasPrescription) steps.Add(PendingReview);
        steps.Add(Processing);
        steps.Add(OnTheWay);
        steps.Add(Delivered);
        return steps;
    }

    // The ONLY allowed status changes. Anything else is refused.
    //   Pending Review -> Processing   (pharmacist approves)
    //   Pending Review -> Rejected     (pharmacist rejects, final)
    //   Processing     -> On the Way   (staff send it out)
    //   On the Way     -> Delivered    (staff hand it over)
    public static bool CanChange(string from, string to)
    {
        return (from, to) switch
        {
            (PendingReview, Processing) => true,
            (PendingReview, Rejected) => true,
            (Processing, OnTheWay) => true,
            (OnTheWay, Delivered) => true,
            _ => false
        };
    }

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
