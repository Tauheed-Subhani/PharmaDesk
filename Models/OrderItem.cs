using System.ComponentModel.DataAnnotations.Schema;

namespace PharmaDesk.Models;

public class OrderItem
{
    public int Id { get; set; }

    public int OrderId { get; set; }
    public Order? Order { get; set; }

    public int MedicineId { get; set; }
    public Medicine? Medicine { get; set; }

    public int Quantity { get; set; }

    // The price when the order was placed. Later price changes do not touch it.
    [Column(TypeName = "decimal(18,2)")]
    public decimal UnitPrice { get; set; }
}
