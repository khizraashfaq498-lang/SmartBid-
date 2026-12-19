using System.ComponentModel.DataAnnotations;

namespace SmartBid.Models;

public class Auction
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public decimal CurrentPrice { get; set; }
    public decimal MinimumIncrement { get; set; } = 100;
    public decimal? ReservePrice { get; set; }
    public string Status { get; set; } = "Active";
    public int? HighestBidderId { get; set; }
    public ICollection<Bid> Bids { get; set; } = new List<Bid>();
    [Timestamp] public byte[]? RowVersion { get; set; }
}
