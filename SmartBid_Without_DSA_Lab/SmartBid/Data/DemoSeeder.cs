using Microsoft.EntityFrameworkCore;
using SmartBid.Models;
using SmartBid.Services;

namespace SmartBid.Data;

public static class DemoSeeder
{
    public static async Task SeedAsync(SmartBidDbContext db, PasswordHasherService hasher)
    {
        if (await db.Users.AnyAsync()) return;

        var admin = new AppUser { FullName = "SmartBid Admin", Email = "admin@smartbid.local", Role = "Admin" };
        var seller = new AppUser { FullName = "Demo Seller", Email = "seller@smartbid.local", Role = "Seller" };
        var buyer = new AppUser { FullName = "Demo Buyer", Email = "buyer@smartbid.local", Role = "Buyer" };
        admin.PasswordHash = hasher.Hash(admin, "Admin123!");
        seller.PasswordHash = hasher.Hash(seller, "Seller123!");
        buyer.PasswordHash = hasher.Hash(buyer, "Buyer123!");
        db.Users.AddRange(admin, seller, buyer);
        await db.SaveChangesAsync();

        Product P(string n, string d, string c, decimal price) =>
            new() { Name = n, Description = d, Category = c, StartingPrice = price, SellerId = seller.Id, IsApproved = true };
        var products = new[]
        {
            P("Wireless Headphones", "Noise-cancelling wireless headphones.", "Electronics", 5000),
            P("Classic Wrist Watch", "Elegant everyday wrist watch.", "Accessories", 3500),
            P("Gaming Laptop", "15-inch laptop, 16GB RAM, lightly used.", "Electronics", 120000),
            P("Vintage Camera", "Working 35mm film camera from the 1970s.", "Collectibles", 18000),
            P("Leather Handbag", "Genuine leather handbag, brand new.", "Accessories", 9000),
            P("Road Bike", "Lightweight aluminium road bike.", "Vehicles", 45000),
        };
        db.Products.AddRange(products);
        await db.SaveChangesAsync();

        var hours = new[] { 5, 8, 12, 24, 30, 48 };
        for (var i = 0; i < products.Length; i++)
            db.Auctions.Add(new Auction
            {
                ProductId = products[i].Id, StartTime = DateTime.UtcNow.AddHours(-1), EndTime = DateTime.UtcNow.AddHours(hours[i]),
                CurrentPrice = products[i].StartingPrice, MinimumIncrement = Math.Max(100, products[i].StartingPrice / 50), Status = "Active"
            });
        await db.SaveChangesAsync();
    }
}
