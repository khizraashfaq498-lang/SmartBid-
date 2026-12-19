using Microsoft.EntityFrameworkCore;
using SmartBid.Models;

namespace SmartBid.Data;

public class SmartBidDbContext(DbContextOptions<SmartBidDbContext> options) : DbContext(options)
{
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Auction> Auctions => Set<Auction>();
    public DbSet<Bid> Bids => Set<Bid>();
    public DbSet<FraudAlert> FraudAlerts => Set<FraudAlert>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<WatchlistItem> WatchlistItems => Set<WatchlistItem>();
    public DbSet<AutoBid> AutoBids => Set<AutoBid>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AppUser>().HasIndex(x => x.Email).IsUnique();
        modelBuilder.Entity<Product>().Property(x => x.StartingPrice).HasPrecision(18, 2);
        modelBuilder.Entity<Auction>().Property(x => x.CurrentPrice).HasPrecision(18, 2);
        modelBuilder.Entity<Auction>().Property(x => x.MinimumIncrement).HasPrecision(18, 2);
        modelBuilder.Entity<Auction>().Property(x => x.ReservePrice).HasPrecision(18, 2);
        modelBuilder.Entity<Bid>().Property(x => x.Amount).HasPrecision(18, 2);
        modelBuilder.Entity<Auction>().HasOne(x => x.Product).WithMany(x => x.Auctions)
            .HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Bid>().HasOne(x => x.Auction).WithMany(x => x.Bids)
            .HasForeignKey(x => x.AuctionId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<Bid>().HasOne(x => x.Bidder).WithMany()
            .HasForeignKey(x => x.BidderId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<FraudAlert>().HasOne(x => x.User).WithMany()
            .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<FraudAlert>().HasOne(x => x.Auction).WithMany()
            .HasForeignKey(x => x.AuctionId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<AutoBid>().Property(x => x.MaxAmount).HasPrecision(18, 2);
        modelBuilder.Entity<AutoBid>().HasOne(x => x.Auction).WithMany()
            .HasForeignKey(x => x.AuctionId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<AutoBid>().HasOne(x => x.User).WithMany()
            .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<WatchlistItem>().HasIndex(x => new { x.UserId, x.AuctionId }).IsUnique();
        modelBuilder.Entity<WatchlistItem>().HasOne(x => x.Auction).WithMany()
            .HasForeignKey(x => x.AuctionId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<WatchlistItem>().HasOne(x => x.User).WithMany()
            .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Notification>().HasOne(x => x.User).WithMany()
            .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
