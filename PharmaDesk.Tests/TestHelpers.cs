using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using PharmaDesk.Data;
using PharmaDesk.Models;
using PharmaDesk.Services;
using PharmaDesk.ViewModels;

namespace PharmaDesk.Tests;

// Things more than one test class needs
public static class TestHelpers
{
    // A new, empty database in memory. The random name means tests never share data.
    // It has nothing to do with the real SQL Server database.
    public static ApplicationDbContext NewDatabase()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options);
    }

    // Saves one medicine and returns it. Each test says only what matters to it.
    public static Medicine AddMedicine(ApplicationDbContext db, string name, int stock,
        decimal price = 100, bool needsPrescription = false, bool isActive = true)
    {
        var medicine = new Medicine
        {
            Name = name,
            Strength = "500 mg",
            Category = new Category { Name = "Test category" },
            Stock = stock,
            Price = price,
            RequiresPrescription = needsPrescription,
            IsActive = isActive
        };
        db.Medicines.Add(medicine);
        db.SaveChanges();
        return medicine;
    }

    // Gives CartService a pretend visitor with an empty session
    public static IHttpContextAccessor NewVisitor()
    {
        return new HttpContextAccessor
        {
            HttpContext = new DefaultHttpContext { Session = new FakeSession() }
        };
    }
}

// ---------- Fakes: simple stand-ins for parts a unit test must not really use ----------

// A session that keeps its values in a dictionary
public class FakeSession : ISession
{
    private readonly Dictionary<string, byte[]> _values = new();

    public string Id => "test";
    public bool IsAvailable => true;
    public IEnumerable<string> Keys => _values.Keys;
    public void Clear() => _values.Clear();
    public void Remove(string key) => _values.Remove(key);
    public void Set(string key, byte[] value) => _values[key] = value;
    public bool TryGetValue(string key, out byte[] value) => _values.TryGetValue(key, out value!);
    public Task LoadAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
}

// Writes no files. Every file is accepted.
public class FakeFileStorage : IFileStorage
{
    public string? ValidateImage(IFormFile file) => null;
    public Task<string> SaveImageAsync(IFormFile file) => Task.FromResult("/images/medicines/test.jpg");
    public void DeleteImage(string? relativePath) { }
    public string? ValidatePrescription(IFormFile file) => null;
    public Task<string> SavePrescriptionAsync(IFormFile file) => Task.FromResult("test.jpg");
    public void DeletePrescription(string? fileName) { }
    public string? GetPrescriptionPath(string? fileName) => fileName;
}

// Sends no notifications
public class FakeNotificationService : INotificationService
{
    public Task NotifyUserAsync(string userId, string message, string? link) => Task.CompletedTask;
    public Task NotifyRoleAsync(string role, string message, string? link) => Task.CompletedTask;
    public Task NotifyQueueChangedAsync(string role) => Task.CompletedTask;
    public Task<NotificationBellViewModel> GetBellAsync(string userId) => Task.FromResult(new NotificationBellViewModel());
    public Task<bool> MarkReadAsync(string userId, int notificationId) => Task.FromResult(true);
    public Task MarkAllReadAsync(string userId) => Task.CompletedTask;
    public Task<int> GetUnreadCountAsync(string userId) => Task.FromResult(0);
}

// Sends no live catalog messages
public class FakeCatalogBroadcaster : ICatalogBroadcaster
{
    public Task MedicineChangedAsync(int medicineId, string action, decimal? price = null, int? stock = null) => Task.CompletedTask;
}
