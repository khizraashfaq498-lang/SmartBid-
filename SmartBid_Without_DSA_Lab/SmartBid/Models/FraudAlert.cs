namespace SmartBid.Models;

public class FraudAlert
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public AppUser? User { get; set; }
    public int AuctionId { get; set; }
    public Auction? Auction { get; set; }
    public string Reason { get; set; } = "";
    public int RiskScore { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public bool IsReviewed { get; set; }
}
