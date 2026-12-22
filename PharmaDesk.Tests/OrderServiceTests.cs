using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using PharmaDesk.Data;
using PharmaDesk.Models;
using PharmaDesk.Repositories;
using PharmaDesk.Services;

namespace PharmaDesk.Tests;

// The most important rules of the app: the order flow, the prescription and the stock
public class OrderServiceTests
{
    private const string CustomerId = "customer-1";
    private const string PharmacistId = "pharmacist-1";

    private readonly ApplicationDbContext _db = TestHelpers.NewDatabase();
    private readonly CartService _cart;
    private readonly OrderService _orders;

    // The real services and repositories, with the in-memory database and the fakes
    public OrderServiceTests()
    {
        _cart = new CartService(TestHelpers.NewVisitor(), new MedicineRepository(_db));
        _orders = new OrderService(
            _cart,
            new AddressService(new Repository<Address>(_db)),
            new OrderRepository(_db),
            new Repository<PrescriptionReview>(_db),
            new FakeFileStorage(),
            new FakeNotificationService(),
            new FakeCatalogBroadcaster(),
            NullLogger<OrderService>.Instance);
    }

    // ---------- Placing an order ----------

    [Fact]
    public async Task PlaceOrder_NoPrescriptionMedicine_GoesToProcessing_AndStockStays()
    {
        var medicine = TestHelpers.AddMedicine(_db, "Panadol", stock: 10, price: 50);
        var address = AddAddress();
        await _cart.AddAsync(medicine.Id, 2);

        var result = await _orders.PlaceOrderAsync(CustomerId, address.Id, prescription: null);

        Assert.True(result.Success);
        var order = _db.Orders.Single();
        Assert.Equal(OrderStatus.Processing, order.Status);
        Assert.Equal(100, order.Total);
        Assert.Equal(10, StockOf(medicine));       // stock is NOT taken when ordering
        Assert.Equal(0, _cart.GetCount());         // the cart is empty again
    }

    [Fact]
    public async Task PlaceOrder_PrescriptionMedicineWithoutFile_IsRefused()
    {
        var medicine = TestHelpers.AddMedicine(_db, "Amoxil", stock: 10, needsPrescription: true);
        var address = AddAddress();
        await _cart.AddAsync(medicine.Id, 1);

        var result = await _orders.PlaceOrderAsync(CustomerId, address.Id, prescription: null);

        Assert.False(result.Success);
        Assert.Equal("prescription", result.Field);
        Assert.Empty(_db.Orders);
    }

    [Fact]
    public async Task PlaceOrder_PrescriptionMedicineWithFile_WaitsForThePharmacist()
    {
        var medicine = TestHelpers.AddMedicine(_db, "Amoxil", stock: 10, needsPrescription: true);
        var address = AddAddress();
        await _cart.AddAsync(medicine.Id, 1);

        // A pretend uploaded file with 3 bytes in it
        var file = new FormFile(new MemoryStream(new byte[] { 1, 2, 3 }), 0, 3, "prescription", "prescription.jpg");
        var result = await _orders.PlaceOrderAsync(CustomerId, address.Id, file);

        Assert.True(result.Success);
        Assert.Equal(OrderStatus.PendingReview, _db.Orders.Single().Status);
    }

    // ---------- Pharmacist ----------

    [Fact]
    public async Task Review_Approve_MovesToProcessing_AndStockStays()
    {
        var medicine = TestHelpers.AddMedicine(_db, "Amoxil", stock: 10, needsPrescription: true);
        var order = AddOrder(OrderStatus.PendingReview, (medicine, 2));

        var result = await _orders.ReviewAsync(order.Id, PharmacistId, approve: true, null, null);

        Assert.True(result.Success);
        Assert.Equal(OrderStatus.Processing, StatusOf(order));
        Assert.Equal(10, StockOf(medicine));
    }

    [Fact]
    public async Task Review_RejectWithoutReason_IsRefused()
    {
        var medicine = TestHelpers.AddMedicine(_db, "Amoxil", stock: 10, needsPrescription: true);
        var order = AddOrder(OrderStatus.PendingReview, (medicine, 1));

        var result = await _orders.ReviewAsync(order.Id, PharmacistId, approve: false, null, null);

        Assert.False(result.Success);
        Assert.Equal(OrderStatus.PendingReview, StatusOf(order));
    }

    [Fact]
    public async Task Review_RejectWithReason_MovesToRejected()
    {
        var medicine = TestHelpers.AddMedicine(_db, "Amoxil", stock: 10, needsPrescription: true);
        var order = AddOrder(OrderStatus.PendingReview, (medicine, 1));

        var result = await _orders.ReviewAsync(order.Id, PharmacistId, approve: false, "Prescription expired", null);

        Assert.True(result.Success);
        Assert.Equal(OrderStatus.Rejected, StatusOf(order));
        Assert.Equal("Prescription expired", _db.PrescriptionReviews.Single().ReasonCategory);
    }

    [Fact]
    public async Task Review_RejectWithOther_NeedsAWrittenReason()
    {
        var medicine = TestHelpers.AddMedicine(_db, "Amoxil", stock: 10, needsPrescription: true);
        var order = AddOrder(OrderStatus.PendingReview, (medicine, 1));

        var result = await _orders.ReviewAsync(order.Id, PharmacistId, approve: false, RejectionReasons.Other, "");

        Assert.False(result.Success);
        Assert.Equal("ReasonNote", result.Field);
    }

    // ---------- Staff and stock ----------

    [Fact]
    public async Task MarkOnTheWay_EnoughStock_TakesTheStock()
    {
        var medicine = TestHelpers.AddMedicine(_db, "Panadol", stock: 10);
        var order = AddOrder(OrderStatus.Processing, (medicine, 3));

        var result = await _orders.MarkOnTheWayAsync(order.Id);

        Assert.True(result.Success);
        Assert.Equal(OrderStatus.OnTheWay, StatusOf(order));
        Assert.Equal(7, StockOf(medicine));
    }

    [Fact]
    public async Task MarkOnTheWay_OneItemTooShort_ChangesNothing()
    {
        var enough = TestHelpers.AddMedicine(_db, "Panadol", stock: 10);
        var tooFew = TestHelpers.AddMedicine(_db, "Brufen", stock: 1);
        var order = AddOrder(OrderStatus.Processing, (enough, 2), (tooFew, 5));

        var result = await _orders.MarkOnTheWayAsync(order.Id);

        Assert.False(result.Success);
        Assert.Contains("Brufen", result.Error);   // staff are told which medicine is short
        Assert.Equal(OrderStatus.Processing, StatusOf(order));
        Assert.Equal(10, StockOf(enough));
        Assert.Equal(1, StockOf(tooFew));
    }

    [Fact]
    public async Task MarkOnTheWay_NotReviewedYet_IsRefused()
    {
        var medicine = TestHelpers.AddMedicine(_db, "Amoxil", stock: 10, needsPrescription: true);
        var order = AddOrder(OrderStatus.PendingReview, (medicine, 1));

        var result = await _orders.MarkOnTheWayAsync(order.Id);

        Assert.False(result.Success);
        Assert.Equal(10, StockOf(medicine));
    }

    // ---------- Privacy ----------

    [Fact]
    public async Task GetOrder_OfAnotherCustomer_ReturnsNothing()
    {
        var medicine = TestHelpers.AddMedicine(_db, "Panadol", stock: 10);
        var order = AddOrder(OrderStatus.Processing, (medicine, 1));

        Assert.NotNull(await _orders.GetOrderForCustomerAsync(order.Id, CustomerId));
        Assert.Null(await _orders.GetOrderForCustomerAsync(order.Id, "another-customer"));
    }

    // ---------- Small helpers for the tests above ----------

    private Address AddAddress()
    {
        var address = new Address
        {
            UserId = CustomerId, FullName = "Test Customer", Phone = "03001234567",
            Line1 = "Street 1", City = "Lahore", Province = "Punjab", PostalCode = "54000"
        };
        _db.Addresses.Add(address);
        _db.SaveChanges();
        return address;
    }

    // Saves an order that already has a status. Each item is a medicine and a quantity.
    private Order AddOrder(string status, params (Medicine Medicine, int Quantity)[] items)
    {
        var order = new Order { UserId = CustomerId, Status = status };

        // An order that waits for the pharmacist always has a prescription file
        if (status == OrderStatus.PendingReview) order.PrescriptionFile = "test.jpg";

        foreach (var item in items)
        {
            order.Items.Add(new OrderItem { MedicineId = item.Medicine.Id, Quantity = item.Quantity, UnitPrice = item.Medicine.Price });
        }
        _db.Orders.Add(order);
        _db.SaveChanges();
        return order;
    }

    // These read what is really SAVED (not what is only changed in memory)
    private int StockOf(Medicine medicine)
    {
        _db.ChangeTracker.Clear();
        return _db.Medicines.Single(m => m.Id == medicine.Id).Stock;
    }

    private string StatusOf(Order order)
    {
        _db.ChangeTracker.Clear();
        return _db.Orders.Single(o => o.Id == order.Id).Status;
    }
}
