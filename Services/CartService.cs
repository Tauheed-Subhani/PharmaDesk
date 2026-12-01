using System.Text.Json;
using PharmaDesk.Models;
using PharmaDesk.Repositories.Interfaces;
using PharmaDesk.ViewModels;

namespace PharmaDesk.Services;

// The cart lives in Session as a list of { MedicineId, Quantity }.
// Prices, stock and names are ALWAYS read from the database, never from the browser.
public class CartService : ICartService
{
    private const string SessionKey = "Cart";

    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IMedicineRepository _medicines;

    public CartService(IHttpContextAccessor httpContextAccessor, IMedicineRepository medicines)
    {
        _httpContextAccessor = httpContextAccessor;
        _medicines = medicines;
    }

    private ISession Session => _httpContextAccessor.HttpContext!.Session;

    // ---------- Session helpers ----------

    private List<CartItem> LoadItems()
    {
        var json = Session.GetString(SessionKey);
        if (string.IsNullOrEmpty(json)) return new List<CartItem>();
        return JsonSerializer.Deserialize<List<CartItem>>(json) ?? new List<CartItem>();
    }

    private void SaveItems(List<CartItem> items)
    {
        Session.SetString(SessionKey, JsonSerializer.Serialize(items));
    }

    // ---------- Reading ----------

    public int GetCount()
    {
        return LoadItems().Sum(i => i.Quantity);
    }

    public async Task<CartViewModel> GetCartAsync()
    {
        var items = LoadItems();
        var cart = new CartViewModel();
        if (items.Count == 0) return cart;

        // One query for every medicine in the cart (removed ones included)
        var ids = items.Select(i => i.MedicineId).ToList();
        var medicines = (await _medicines.FindAsync(m => ids.Contains(m.Id)))
            .ToDictionary(m => m.Id);

        var changed = false;

        foreach (var item in items)
        {
            medicines.TryGetValue(item.MedicineId, out var medicine);

            // The medicine was removed by the admin (or never existed)
            if (medicine == null || !medicine.IsActive)
            {
                cart.Lines.Add(new CartLineViewModel
                {
                    MedicineId = item.MedicineId,
                    Name = medicine?.Name ?? "Medicine",
                    Strength = medicine?.Strength ?? string.Empty,
                    Quantity = item.Quantity,
                    IsAvailable = false,
                    Problem = "This medicine is no longer available. Please remove it."
                });
                continue;
            }

            var line = new CartLineViewModel
            {
                MedicineId = medicine.Id,
                Name = medicine.Name,
                Strength = medicine.Strength,
                ImagePath = medicine.ImagePath,
                UnitPrice = medicine.Price,
                Quantity = item.Quantity,
                Stock = medicine.Stock,
                RequiresPrescription = medicine.RequiresPrescription
            };

            if (medicine.Stock <= 0)
            {
                line.IsAvailable = false;
                line.Problem = "Out of stock. Please remove it.";
            }
            else if (item.Quantity > medicine.Stock)
            {
                // Stock dropped since it was added: lower the quantity to what is left
                item.Quantity = medicine.Stock;
                line.Quantity = medicine.Stock;
                line.Problem = "Only " + medicine.Stock + " left, so the quantity was lowered.";
                changed = true;
            }

            cart.Lines.Add(line);
        }

        if (changed) SaveItems(items);
        return cart;
    }

    // ---------- Changing ----------

    public async Task<CartActionResult> AddAsync(int medicineId, int quantity)
    {
        if (quantity < 1)
            return Fail("Quantity must be at least 1.");

        var medicine = (await _medicines.FindAsync(m => m.Id == medicineId && m.IsActive)).FirstOrDefault();
        if (medicine == null)
            return Fail("This medicine is not available.");

        if (medicine.Stock <= 0)
            return Fail("This medicine is out of stock.");

        var items = LoadItems();
        var existing = items.FirstOrDefault(i => i.MedicineId == medicineId);
        var alreadyInCart = existing?.Quantity ?? 0;

        // Never let the cart hold more than the stock
        if (alreadyInCart + quantity > medicine.Stock)
        {
            var message = alreadyInCart > 0
                ? "Only " + medicine.Stock + " in stock, and you already have " + alreadyInCart + " in your cart."
                : "Only " + medicine.Stock + " in stock.";
            return Fail(message);
        }

        if (existing != null)
            existing.Quantity += quantity;
        else
            items.Add(new CartItem { MedicineId = medicineId, Quantity = quantity });

        SaveItems(items);
        return new CartActionResult
        {
            Success = true,
            Message = medicine.Name + " added to your cart.",
            Count = items.Sum(i => i.Quantity)
        };
    }

    public async Task<CartActionResult> SetQuantityAsync(int medicineId, int quantity)
    {
        if (quantity < 1)
            return Fail("Quantity must be at least 1.");

        var items = LoadItems();
        var existing = items.FirstOrDefault(i => i.MedicineId == medicineId);
        if (existing == null)
            return Fail("That item is not in your cart.");

        var medicine = (await _medicines.FindAsync(m => m.Id == medicineId && m.IsActive)).FirstOrDefault();
        if (medicine == null)
            return Fail("This medicine is no longer available.");

        if (quantity > medicine.Stock)
            return Fail("Only " + medicine.Stock + " in stock.");

        existing.Quantity = quantity;
        SaveItems(items);

        return new CartActionResult
        {
            Success = true,
            Message = "Cart updated.",
            Count = items.Sum(i => i.Quantity)
        };
    }

    public CartActionResult Remove(int medicineId)
    {
        var items = LoadItems();
        items.RemoveAll(i => i.MedicineId == medicineId);
        SaveItems(items);

        return new CartActionResult
        {
            Success = true,
            Message = "Item removed.",
            Count = items.Sum(i => i.Quantity)
        };
    }

    public void Clear()
    {
        Session.Remove(SessionKey);
    }

    // A failed result still tells the browser the current cart count
    private CartActionResult Fail(string message)
    {
        return new CartActionResult { Success = false, Message = message, Count = GetCount() };
    }
}
