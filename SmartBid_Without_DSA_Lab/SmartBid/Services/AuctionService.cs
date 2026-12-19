using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using SmartBid.Data;
using SmartBid.DSA;
using SmartBid.Hubs;
using SmartBid.Models;

namespace SmartBid.Services;

public record BidResult(bool Success, string Message, decimal CurrentPrice, int? HighestBidderId);

public class AuctionService(SmartBidDbContext db, NotificationService notes, IHubContext<AuctionHub> hub)
{
    private static readonly Comparer<Bid> BidByAmount = Comparer<Bid>.Create((x, y) => x.Amount.CompareTo(y.Amount));
    private static readonly Comparer<AutoBid> AutoByMax = Comparer<AutoBid>.Create((x, y) => x.MaxAmount.CompareTo(y.MaxAmount));

    private Task BroadcastAsync(int auctionId) =>
        hub.Clients.Group($"auction-{auctionId}").SendAsync("BidUpdate");

    public async Task<BidResult> PlaceBidAsync(int auctionId, int bidderId, decimal amount)
    {
        // Serializable transaction protects against two users bidding on stale prices.
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var auction = await db.Auctions.Include(a => a.Bids).Include(a => a.Product)
            .FirstOrDefaultAsync(a => a.Id == auctionId);

        if (auction is null) return new(false, "Auction not found.", 0, null);
        if (auction.Status != "Active" || auction.EndTime <= DateTime.UtcNow)
            return new(false, "This auction is not active.", auction.CurrentPrice, auction.HighestBidderId);
        if (auction.StartTime > DateTime.UtcNow)
            return new(false, $"Bidding opens at {auction.StartTime.ToLocalTime():dd MMM yyyy, hh:mm tt}.", auction.CurrentPrice, auction.HighestBidderId);
        if (amount < auction.CurrentPrice + auction.MinimumIncrement)
            return new(false, $"Your bid must be at least {auction.CurrentPrice + auction.MinimumIncrement:N0}.", auction.CurrentPrice, auction.HighestBidderId);

        // Rebuild the custom heap from persisted bids, then insert the new bid.
        var heap = new MaxHeap<Bid>(BidByAmount);
        foreach (var existing in auction.Bids) heap.Insert(existing);
        var newBid = AddBid(auction, bidderId, amount, isAuto: false);
        heap.Insert(newBid);
        auction.CurrentPrice = heap.Peek().Amount;

        await ResolveAutoBidsAsync(auction);

        await db.SaveChangesAsync();
        await tx.CommitAsync();
        await BroadcastAsync(auctionId);
        return new(true, "Bid accepted successfully.", auction.CurrentPrice, auction.HighestBidderId);
    }

    /// <summary>Creates a bid, moves the auction forward and notifies the user who was outbid.</summary>
    private Bid AddBid(Auction auction, int bidderId, decimal amount, bool isAuto)
    {
        var previousLeader = auction.HighestBidderId;
        var bid = new Bid { AuctionId = auction.Id, BidderId = bidderId, Amount = amount, IsAutoBid = isAuto, CreatedAtUtc = DateTime.UtcNow };
        db.Bids.Add(bid);
        auction.Bids.Add(bid);
        auction.CurrentPrice = amount;
        auction.HighestBidderId = bidderId;

        if (previousLeader.HasValue && previousLeader.Value != bidderId)
            notes.Add(previousLeader.Value,
                $"You were outbid on \"{auction.Product?.Name}\". New price: Rs. {amount:N0}.",
                $"/Auctions/Details/{auction.Id}");

        // Anti-sniping: extend by 30 seconds if a valid bid arrives in the final 30 seconds.
        if (auction.EndTime - DateTime.UtcNow <= TimeSpan.FromSeconds(30))
            auction.EndTime = auction.EndTime.AddSeconds(30);
        return bid;
    }

    /// <summary>
    /// Proxy bidding. Active auto-bids are loaded into a Max Heap keyed by their limit,
    /// so the strongest challenger is always found first. The challenger only pays one
    /// increment above the next-highest competing limit.
    /// </summary>
    private async Task ResolveAutoBidsAsync(Auction auction)
    {
        var autoBids = await db.AutoBids.Where(a => a.AuctionId == auction.Id && a.IsActive).ToListAsync();
        if (autoBids.Count == 0 || !auction.HighestBidderId.HasValue) return;

        var heap = new MaxHeap<AutoBid>(AutoByMax);
        foreach (var ab in autoBids) heap.Insert(ab);
        var ordered = new List<AutoBid>();
        while (heap.Count > 0) ordered.Add(heap.ExtractMax());   // highest limit first

        var leaderId = auction.HighestBidderId.Value;
        var price = auction.CurrentPrice;
        var inc = auction.MinimumIncrement;
        var challenger = ordered.FirstOrDefault(a => a.UserId != leaderId && a.MaxAmount >= price + inc);
        if (challenger is null) return;

        var ceiling = ordered.Where(a => a.UserId != challenger.UserId).Select(a => a.MaxAmount).DefaultIfEmpty(0).Max();
        ceiling = Math.Max(ceiling, price);
        var link = $"/Auctions/Details/{auction.Id}";

        if (challenger.MaxAmount > ceiling)
        {
            AddBid(auction, challenger.UserId, Math.Min(challenger.MaxAmount, ceiling + inc), isAuto: true);
            if (auction.CurrentPrice >= challenger.MaxAmount)
                notes.Add(challenger.UserId, $"Your auto-bid limit (Rs. {challenger.MaxAmount:N0}) on \"{auction.Product?.Name}\" has been reached.", link);
        }
        else
        {
            // Strongest competing limit (normally the current leader) defends against the challenger.
            var defender = ordered.Where(a => a.UserId != challenger.UserId).OrderByDescending(a => a.MaxAmount).FirstOrDefault();
            if (defender is null) return;
            var counter = Math.Min(defender.MaxAmount, challenger.MaxAmount + inc);
            if (counter > challenger.MaxAmount)
            {
                AddBid(auction, challenger.UserId, challenger.MaxAmount, isAuto: true);
                AddBid(auction, defender.UserId, counter, isAuto: true);
            }
            else
            {
                challenger.IsActive = false;   // equal limits: the earlier auto-bid keeps the lead
            }
            notes.Add(challenger.UserId, $"Your auto-bid limit (Rs. {challenger.MaxAmount:N0}) on \"{auction.Product?.Name}\" was beaten.", link);
        }
    }

    public async Task<BidResult> SetAutoBidAsync(int auctionId, int userId, decimal maxAmount)
    {
        var auction = await db.Auctions.Include(a => a.Product).FirstOrDefaultAsync(a => a.Id == auctionId);
        if (auction is null) return new(false, "Auction not found.", 0, null);
        if (auction.Status != "Active" || auction.EndTime <= DateTime.UtcNow)
            return new(false, "This auction is not active.", auction.CurrentPrice, auction.HighestBidderId);
        if (maxAmount < auction.CurrentPrice + auction.MinimumIncrement)
            return new(false, $"Your limit must be at least {auction.CurrentPrice + auction.MinimumIncrement:N0}.", auction.CurrentPrice, auction.HighestBidderId);

        var existing = await db.AutoBids.FirstOrDefaultAsync(a => a.AuctionId == auctionId && a.UserId == userId);
        if (existing is null) db.AutoBids.Add(new AutoBid { AuctionId = auctionId, UserId = userId, MaxAmount = maxAmount });
        else { existing.MaxAmount = maxAmount; existing.IsActive = true; }
        await db.SaveChangesAsync();

        // If this user is not leading, let the new limit compete immediately.
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        auction = await db.Auctions.Include(a => a.Bids).Include(a => a.Product).FirstAsync(a => a.Id == auctionId);
        if (!auction.HighestBidderId.HasValue)
        {
            AddBid(auction, userId, auction.CurrentPrice, isAuto: true);   // first bidder opens at the starting price
        }
        else await ResolveAutoBidsAsync(auction);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        await BroadcastAsync(auctionId);
        return new(true, $"Auto-bid set. The system will bid for you up to Rs. {maxAmount:N0}.", auction.CurrentPrice, auction.HighestBidderId);
    }

    public async Task<bool> CloseAuctionAsync(int auctionId)
    {
        var auction = await db.Auctions.Include(a => a.Bids).Include(a => a.Product)
            .FirstOrDefaultAsync(a => a.Id == auctionId);
        if (auction is null || auction.Status != "Active" || auction.EndTime > DateTime.UtcNow) return false;

        var heap = new MaxHeap<Bid>(BidByAmount);
        foreach (var bid in auction.Bids) heap.Insert(bid);
        var name = auction.Product?.Name;
        var link = $"/Auctions/Details/{auction.Id}";

        if (heap.Count > 0)
        {
            var winner = heap.Peek();
            auction.CurrentPrice = winner.Amount;
            auction.HighestBidderId = winner.BidderId;
            var sold = !auction.ReservePrice.HasValue || winner.Amount >= auction.ReservePrice.Value;
            auction.Status = sold ? "Completed" : "No Sale";

            if (sold)
            {
                notes.Add(winner.BidderId, $"Congratulations! You won \"{name}\" for Rs. {winner.Amount:N0}.", link);
                if (auction.Product is not null)
                    notes.Add(auction.Product.SellerId, $"Your auction \"{name}\" sold for Rs. {winner.Amount:N0}.", link);
            }
            else if (auction.Product is not null)
                notes.Add(auction.Product.SellerId, $"Your auction \"{name}\" ended below the reserve price (No Sale).", link);
        }
        else
        {
            auction.Status = "Completed";
            if (auction.Product is not null)
                notes.Add(auction.Product.SellerId, $"Your auction \"{name}\" ended with no bids.", link);
        }

        foreach (var ab in await db.AutoBids.Where(a => a.AuctionId == auctionId && a.IsActive).ToListAsync())
            ab.IsActive = false;

        await db.SaveChangesAsync();
        await BroadcastAsync(auctionId);
        return true;
    }

    public async Task<int> CloseExpiredAuctionsAsync()
    {
        var ids = await db.Auctions
            .Where(a => a.Status == "Active" && a.EndTime <= DateTime.UtcNow)
            .Select(a => a.Id).ToListAsync();
        var closed = 0;
        foreach (var id in ids) if (await CloseAuctionAsync(id)) closed++;
        return closed;
    }

    public async Task<List<Bid>> GetBidHistoryAsync(int auctionId)
    {
        var rows = await db.Bids.Include(b => b.Bidder)
            .Where(b => b.AuctionId == auctionId)
            .OrderBy(b => b.CreatedAtUtc).ToListAsync();

        var linkedList = new BidHistoryLinkedList<Bid>();
        foreach (var row in rows) linkedList.AddLast(row);
        return linkedList.ToEnumerable().ToList();
    }
}
