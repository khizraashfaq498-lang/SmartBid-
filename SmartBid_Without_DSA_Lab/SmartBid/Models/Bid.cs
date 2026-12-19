namespace SmartBid.Models;

public class Bid
{
    public int Id { get; set; }
    public int AuctionId { get; set; }
    public Auction? Auction { get; set; }
    public int BidderId { get; set; }
    public AppUser? Bidder { get; set; }
    public decimal Amount { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public bool IsAutoBid { get; set; }
}
