using Microsoft.EntityFrameworkCore;
using SmartBid.Data;
using SmartBid.DSA;
using SmartBid.Models;

namespace SmartBid.Services;

public record FraudScanResult(int AuctionsScanned, int BiddersScanned, int AlertsCreated, int AlertsUpdated);

/// <summary>Transparent rule-based risk scanner; this is not a trained ML model.</summary>
public class FraudDetectionService(SmartBidDbContext db)
{
    public async Task<FraudScanResult> ScanAllAsync()
    {
        var auctionIds = await db.Auctions.Where(a => a.Bids.Any()).Select(a => a.Id).ToListAsync();
        var bidders = 0; var created = 0; var updated = 0;
        foreach (var id in auctionIds)
        {
            var result = await ScanAuctionAsync(id);
            bidders += result.BiddersScanned; created += result.AlertsCreated; updated += result.AlertsUpdated;
        }
        return new FraudScanResult(auctionIds.Count, bidders, created, updated);
    }

    public async Task<FraudScanResult> ScanAuctionAsync(int auctionId)
    {
        var auction = await db.Auctions.Include(a => a.Product).Include(a => a.Bids)
            .FirstOrDefaultAsync(a => a.Id == auctionId);
        if (auction is null) return new FraudScanResult(0, 0, 0, 0);

        var ordered = auction.Bids.OrderBy(b => b.CreatedAtUtc).ToList();
        var bidderMap = new ProductHashMap<List<Bid>>();
        // Proxy (auto) bids are system-generated, so they are excluded from burst rules.
        foreach (var bid in ordered.Where(b => !b.IsAutoBid))
        {
            if (!bidderMap.TryGet(bid.BidderId, out var list) || list is null)
            {
                list = new List<Bid>();
                bidderMap.Add(bid.BidderId, list);
            }
            list.Add(bid);
        }

        var created = 0; var updated = 0;
        foreach (var bidderId in ordered.Select(b => b.BidderId).Distinct())
        {
            if (!bidderMap.TryGet(bidderId, out var bidderBids) || bidderBids is null) continue;
            var score = 0;
            var reasons = new List<string>();

            if (HasBurst(bidderBids, 3, TimeSpan.FromSeconds(20)))
            { score += 35; reasons.Add("3 or more bids within 20 seconds"); }
            if (HasBurst(bidderBids, 5, TimeSpan.FromSeconds(60)))
            { score += 25; reasons.Add("5 or more bids within 60 seconds"); }
            if (auction.Product?.SellerId == bidderId)
            { score += 60; reasons.Add("seller account bid on its own product"); }

            var firstBidTime = bidderBids[0].CreatedAtUtc;
            var precedingCompetitor = ordered.Where(b => b.BidderId != bidderId && b.CreatedAtUtc < firstBidTime)
                .OrderByDescending(b => b.CreatedAtUtc).FirstOrDefault();
            if (precedingCompetitor is not null && precedingCompetitor.Amount > 0 &&
                bidderBids.Max(b => b.Amount) >= precedingCompetitor.Amount * 4)
            { score += 20; reasons.Add("bid is at least 4x the preceding competing bid"); }

            score = Math.Min(score, 100);
            if (score < 35) continue;

            var existing = await db.FraudAlerts
                .Where(a => a.AuctionId == auctionId && a.UserId == bidderId && !a.IsReviewed)
                .OrderByDescending(a => a.CreatedAtUtc).FirstOrDefaultAsync();

            if (existing is null)
            {
                db.FraudAlerts.Add(new FraudAlert { AuctionId = auctionId, UserId = bidderId,
                    RiskScore = score, Reason = string.Join("; ", reasons), CreatedAtUtc = DateTime.UtcNow });
                created++;
            }
            else
            {
                existing.RiskScore = score;
                existing.Reason = string.Join("; ", reasons);
                existing.CreatedAtUtc = DateTime.UtcNow;
                updated++;
            }
        }

        if (created > 0 || updated > 0) await db.SaveChangesAsync();
        return new FraudScanResult(1, ordered.Select(b => b.BidderId).Distinct().Count(), created, updated);
    }

    private static bool HasBurst(List<Bid> bids, int minimumCount, TimeSpan window)
    {
        for (var i = 0; i < bids.Count; i++)
        {
            var count = 0;
            for (var j = i; j < bids.Count && bids[j].CreatedAtUtc - bids[i].CreatedAtUtc <= window; j++)
                count++;
            if (count >= minimumCount) return true;
        }
        return false;
    }
}
