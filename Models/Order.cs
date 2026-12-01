using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PharmaDesk.Models;

public class Order
{
    public const string CashOnDelivery = "Cash on Delivery";

    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    // One of the OrderStatus constants. Only OrderService sets this.
    [Required, MaxLength(30)]
    public string Status { get; set; } = string.Empty;

    [Required, MaxLength(30)]
    public string PaymentMethod { get; set; } = CashOnDelivery;

    [Column(TypeName = "decimal(18,2)")]
    public decimal Total { get; set; }

    // A COPY of the delivery address at order time.
    // Editing the address book later must never change an old order.
    [Required, MaxLength(100)]
    public string ShipFullName { get; set; } = string.Empty;

    [Required, MaxLength(20)]
    public string ShipPhone { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    public string ShipLine1 { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? ShipLine2 { get; set; }

    [Required, MaxLength(100)]
    public string ShipCity { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string ShipProvince { get; set; } = string.Empty;

    [Required, MaxLength(10)]
    public string ShipPostalCode { get; set; } = string.Empty;

    // File NAME only (random GUID). The file is stored outside wwwroot in App_Data/prescriptions.
    [MaxLength(100)]
    public string? PrescriptionFile { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Concurrency token: stops two people changing the same order at once
    [Timestamp]
    public byte[]? RowVersion { get; set; }

    public List<OrderItem> Items { get; set; } = new();
}
