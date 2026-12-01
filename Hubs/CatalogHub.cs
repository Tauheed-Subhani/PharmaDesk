using Microsoft.AspNetCore.SignalR;

namespace PharmaDesk.Hubs;

// Live catalog changes. Open to everybody, guests included (the catalog is public).
// It has no methods: the server pushes "a medicine changed" messages, see CatalogBroadcaster.
public class CatalogHub : Hub
{
}
