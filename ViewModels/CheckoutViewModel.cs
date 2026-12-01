using PharmaDesk.Models;

namespace PharmaDesk.ViewModels;

// Everything the checkout page shows
public class CheckoutViewModel
{
    public CartViewModel Cart { get; set; } = new();
    public List<Address> Addresses { get; set; } = new();

    // The address radio button that is ticked
    public int? SelectedAddressId { get; set; }

    public bool NeedsPrescription => Cart.HasPrescriptionItem;
}
