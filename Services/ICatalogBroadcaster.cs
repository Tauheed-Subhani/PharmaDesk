namespace PharmaDesk.Services;

// Tells everyone looking at the catalog that a medicine changed.
// The message is tiny: the id, what happened, and the changed price or stock.
public interface ICatalogBroadcaster
{
    // action is "added", "updated" or "removed"
    Task MedicineChangedAsync(int medicineId, string action, decimal? price = null, int? stock = null);
}
