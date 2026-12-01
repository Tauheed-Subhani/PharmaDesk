using Microsoft.AspNetCore.SignalR;
using PharmaDesk.Hubs;

namespace PharmaDesk.Services;

public class CatalogBroadcaster : ICatalogBroadcaster
{
    private readonly IHubContext<CatalogHub> _hub;
    private readonly ILogger<CatalogBroadcaster> _logger;

    public CatalogBroadcaster(IHubContext<CatalogHub> hub, ILogger<CatalogBroadcaster> logger)
    {
        _hub = hub;
        _logger = logger;
    }

    public async Task MedicineChangedAsync(int medicineId, string action, decimal? price = null, int? stock = null)
    {
        try
        {
            // Only small facts are sent, never a whole page. The page fetches what it needs.
            await _hub.Clients.All.SendAsync("catalogChanged", new { id = medicineId, action, price, stock });
        }
        catch (Exception ex)
        {
            // A live update is a bonus: it must never break the request that caused it
            _logger.LogError(ex, "Could not push the catalog change for medicine {MedicineId}", medicineId);
        }
    }
}
