using PharmaDesk.Data;
using PharmaDesk.Repositories;
using PharmaDesk.Services;

namespace PharmaDesk.Tests;

// The cart rules: never more than the stock, and prices always from the database
public class CartServiceTests
{
    // xUnit makes a new CartServiceTests object for every test, so each test starts clean
    private readonly ApplicationDbContext _db = TestHelpers.NewDatabase();
    private readonly CartService _cart;

    public CartServiceTests()
    {
        _cart = new CartService(TestHelpers.NewVisitor(), new MedicineRepository(_db));
    }

    [Fact]
    public async Task Add_EnoughStock_AddsTheMedicine()
    {
        // Arrange: prepare the data
        var medicine = TestHelpers.AddMedicine(_db, "Panadol", stock: 10);

        // Act: run the method we are testing
        var result = await _cart.AddAsync(medicine.Id, 2);

        // Assert: check the answer
        Assert.True(result.Success);
        Assert.Equal(2, result.Count);
    }

    [Fact]
    public async Task Add_MoreThanStock_IsRefused()
    {
        var medicine = TestHelpers.AddMedicine(_db, "Panadol", stock: 5);

        var result = await _cart.AddAsync(medicine.Id, 6);

        Assert.False(result.Success);
        Assert.Equal(0, _cart.GetCount());
    }

    [Fact]
    public async Task Add_CountsWhatIsAlreadyInTheCart()
    {
        var medicine = TestHelpers.AddMedicine(_db, "Panadol", stock: 5);
        await _cart.AddAsync(medicine.Id, 3);

        // 3 + 3 = 6, but there are only 5
        var result = await _cart.AddAsync(medicine.Id, 3);

        Assert.False(result.Success);
        Assert.Equal(3, _cart.GetCount());
    }

    [Fact]
    public async Task Add_OutOfStock_IsRefused()
    {
        var medicine = TestHelpers.AddMedicine(_db, "Panadol", stock: 0);

        var result = await _cart.AddAsync(medicine.Id, 1);

        Assert.False(result.Success);
    }

    [Fact]
    public async Task Add_RemovedMedicine_IsRefused()
    {
        var medicine = TestHelpers.AddMedicine(_db, "Panadol", stock: 10, isActive: false);

        var result = await _cart.AddAsync(medicine.Id, 1);

        Assert.False(result.Success);
    }

    [Fact]
    public async Task GetCart_UsesTheNewPriceFromTheDatabase()
    {
        var medicine = TestHelpers.AddMedicine(_db, "Panadol", stock: 10, price: 100);
        await _cart.AddAsync(medicine.Id, 2);

        // The admin changes the price while the medicine is in the cart
        medicine.Price = 150;
        _db.SaveChanges();

        var cart = await _cart.GetCartAsync();

        Assert.Equal(300, cart.Total);
    }
}
