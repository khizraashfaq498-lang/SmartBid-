namespace SmartBid.Models;

/// <summary>Proxy bid: the system bids on the user's behalf up to MaxAmount.</summary>
public class AutoBid
{
    public int Id { get; set; }
    public int AuctionId { get; set; }
    public Auction? Auction { get; set; }
    public int UserId { get; set; }
    public AppUser? User { get; set; }
    public decimal MaxAmount { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
