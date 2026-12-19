using Microsoft.AspNetCore.SignalR;

namespace SmartBid.Hubs;

/// <summary>Each auction page joins its own group and is told when the room changes.</summary>
public class AuctionHub : Hub
{
    public Task JoinAuction(int auctionId) =>
        Groups.AddToGroupAsync(Context.ConnectionId, $"auction-{auctionId}");
}
