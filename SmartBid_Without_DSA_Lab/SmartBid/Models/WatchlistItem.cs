namespace SmartBid.Models;

public class WatchlistItem
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public AppUser? User { get; set; }
    public int AuctionId { get; set; }
    public Auction? Auction { get; set; }
    public DateTime AddedAtUtc { get; set; } = DateTime.UtcNow;
}
