namespace SmartBid.Models;

public class DashboardViewModel
{
    public string Role { get; set; } = "";
    // Buyer
    public List<Auction> ActiveBids { get; set; } = new();
    public List<Auction> WonAuctions { get; set; } = new();
    public int WatchlistCount { get; set; }
    // Seller
    public List<Product> MyProducts { get; set; } = new();
    public List<Auction> MyAuctions { get; set; } = new();
    public decimal TotalSales { get; set; }
    public int SoldCount { get; set; }
}
