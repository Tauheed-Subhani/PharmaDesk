using PharmaDesk.Data;
using PharmaDesk.Models;
using PharmaDesk.Repositories;

namespace PharmaDesk.Tests;

// The admin's order search and the list of newest orders
public class OrderRepositoryTests
{
    private readonly ApplicationDbContext _db = TestHelpers.NewDatabase();
    private readonly OrderRepository _orders;

    public OrderRepositoryTests()
    {
        _orders = new OrderRepository(_db);
    }

    [Fact]
    public async Task Search_FindsByOrderNumber_AndByCustomerName()
    {
        var ali = AddOrder("Ali Khan", daysAgo: 2);
        AddOrder("Sara Ahmed", daysAgo: 1);

        var byNumber = await _orders.SearchAsync(null, "#" + ali.Id, null, null);
        var byName = await _orders.SearchAsync(null, "Sara", null, null);

        Assert.Equal("Ali Khan", Assert.Single(byNumber).ShipFullName);
        Assert.Equal("Sara Ahmed", Assert.Single(byName).ShipFullName);
    }

    [Fact]
    public async Task GetLatest_ReturnsTheNewestFirst_AndNotMoreThanAsked()
    {
        AddOrder("Oldest", daysAgo: 3);
        AddOrder("Newest", daysAgo: 1);
        AddOrder("Middle", daysAgo: 2);

        var latest = await _orders.GetLatestAsync(2);

        Assert.Equal(new[] { "Newest", "Middle" }, latest.Select(o => o.ShipFullName));
    }

    private Order AddOrder(string customerName, int daysAgo)
    {
        var order = new Order
        {
            UserId = "customer-1",
            Status = OrderStatus.Processing,
            ShipFullName = customerName,
            CreatedAt = DateTime.UtcNow.AddDays(-daysAgo)
        };
        _db.Orders.Add(order);
        _db.SaveChanges();
        return order;
    }
}
