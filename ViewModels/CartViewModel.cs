namespace PharmaDesk.ViewModels;

// One line as shown on the cart page. Prices and stock come from the database.
public class CartLineViewModel
{
    public int MedicineId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Strength { get; set; } = string.Empty;
    public string? ImagePath { get; set; }
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public int Stock { get; set; }
    public bool RequiresPrescription { get; set; }

    // False when the medicine was removed or is out of stock
    public bool IsAvailable { get; set; } = true;

    // A short message for the customer about this line, or null
    public string? Problem { get; set; }

    public decimal LineTotal => IsAvailable ? UnitPrice * Quantity : 0;
}

public class CartViewModel
{
    public List<CartLineViewModel> Lines { get; set; } = new();

    // Only available lines count towards the total
    public decimal Total => Lines.Sum(l => l.LineTotal);

    public bool IsEmpty => Lines.Count == 0;
    public bool HasUnavailableLines => Lines.Any(l => !l.IsAvailable);
    public bool HasPrescriptionItem => Lines.Any(l => l.IsAvailable && l.RequiresPrescription);
    public int ItemCount => Lines.Where(l => l.IsAvailable).Sum(l => l.Quantity);
}
