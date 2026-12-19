using System.ComponentModel.DataAnnotations;

namespace SmartBid.Models;

public class Product
{
    public int Id { get; set; }
    [Required, StringLength(100)] public string Name { get; set; } = "";
    [Required, StringLength(1000)] public string Description { get; set; } = "";
    [Required, StringLength(50)] public string Category { get; set; } = "General";
    public decimal StartingPrice { get; set; }
    public bool IsApproved { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public int SellerId { get; set; }
    public AppUser? Seller { get; set; }
    public ICollection<Auction> Auctions { get; set; } = new List<Auction>();
}
