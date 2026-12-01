namespace PharmaDesk.Models;

// One line of the cart. The cart is NOT a database table:
// it is a list of these kept in the user's Session.
public class CartItem
{
    public int MedicineId { get; set; }
    public int Quantity { get; set; }
}
