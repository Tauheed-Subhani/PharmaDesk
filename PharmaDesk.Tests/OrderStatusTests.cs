using PharmaDesk.Models;

namespace PharmaDesk.Tests;

// Which status changes are allowed, and which steps an order has
public class OrderStatusTests
{
    // A [Theory] runs the same test once for every [InlineData] line
    [Theory]
    [InlineData(OrderStatus.PendingReview, OrderStatus.Processing)]
    [InlineData(OrderStatus.PendingReview, OrderStatus.Rejected)]
    [InlineData(OrderStatus.Processing, OrderStatus.OnTheWay)]
    [InlineData(OrderStatus.OnTheWay, OrderStatus.Delivered)]
    public void CanChange_AllowedChange_ReturnsTrue(string from, string to)
    {
        Assert.True(OrderStatus.CanChange(from, to));
    }

    [Theory]
    [InlineData(OrderStatus.PendingReview, OrderStatus.OnTheWay)]  // skips the pharmacist
    [InlineData(OrderStatus.Processing, OrderStatus.Delivered)]    // skips a step
    [InlineData(OrderStatus.Rejected, OrderStatus.Processing)]     // rejected is final
    [InlineData(OrderStatus.Delivered, OrderStatus.OnTheWay)]      // cannot go backwards
    public void CanChange_ForbiddenChange_ReturnsFalse(string from, string to)
    {
        Assert.False(OrderStatus.CanChange(from, to));
    }

    [Fact]
    public void Steps_OnlyPrescriptionOrders_HaveTheReviewStep()
    {
        Assert.Contains(OrderStatus.PendingReview, OrderStatus.Steps(hasPrescription: true));
        Assert.DoesNotContain(OrderStatus.PendingReview, OrderStatus.Steps(hasPrescription: false));
    }
}
