using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartBid.Data;
using SmartBid.DSA;
using SmartBid.Models;
using SmartBid.Services;

namespace SmartBid.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController(
    SmartBidDbContext db,
    ApprovalQueueService queueService,
    FraudDetectionService fraudScanner,
    NotificationService notes) : Controller
{
    public async Task<IActionResult> Index()
    {
        ViewBag.Users = await db.Users.CountAsync();
        ViewBag.Auctions = await db.Auctions.CountAsync();
        ViewBag.Bids = await db.Bids.CountAsync();
        ViewBag.FraudAlerts = await db.FraudAlerts.Include(a => a.User)
            .Include(a => a.Auction).ThenInclude(a => a!.Product)
            .OrderByDescending(a => a.RiskScore).ThenByDescending(a => a.CreatedAtUtc)
            .Take(30).ToListAsync();
        ViewBag.OpenAlerts = await db.FraudAlerts.CountAsync(a => !a.IsReviewed);
        return View(await db.Products.Include(p => p.Seller).Where(p => !p.IsApproved).ToListAsync());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var pending = await db.Products.FirstOrDefaultAsync(p => p.Id == id && !p.IsApproved);
        if (pending is null) return NotFound();
        queueService.Queue.Enqueue(id);
        var nextId = queueService.Queue.Dequeue();
        var product = await db.Products.FindAsync(nextId);
        if (product is not null)
        {
            product.IsApproved = true;
            notes.Add(product.SellerId, $"Your product \"{product.Name}\" was approved. You can now create an auction for it.", "/Products");
            await db.SaveChangesAsync();
        }
        TempData["Success"] = "Product approved.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RunFraudScan()
    {
        var result = await fraudScanner.ScanAllAsync();
        TempData["Success"] = $"Smart scan completed: {result.AuctionsScanned} auctions and {result.BiddersScanned} bidders checked; {result.AlertsCreated} new alerts, {result.AlertsUpdated} updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ScanAuction(int id)
    {
        var result = await fraudScanner.ScanAuctionAsync(id);
        TempData["Success"] = $"Auction scan completed. {result.BiddersScanned} bidders checked; {result.AlertsCreated} new alerts, {result.AlertsUpdated} updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ReviewAlert(int id)
    {
        var alert = await db.FraudAlerts.FindAsync(id);
        if (alert is null) return NotFound();
        alert.IsReviewed = true;
        await db.SaveChangesAsync();
        TempData["Success"] = "Fraud alert marked as reviewed.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id)
    {
        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == id && !p.IsApproved);
        if (product is null) return NotFound();
        notes.Add(product.SellerId, $"Your product \"{product.Name}\" was not approved by the admin.", "/Dashboard");
        db.Products.Remove(product);
        await db.SaveChangesAsync();
        TempData["Success"] = "Product rejected and the seller was notified.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Analytics()
    {
        var completed = await db.Auctions.Include(a => a.Product)
            .Where(a => a.Status == "Completed" && a.HighestBidderId != null && a.Bids.Any()).ToListAsync();
        ViewBag.Revenue = completed.Sum(a => a.CurrentPrice);
        ViewBag.SoldCount = completed.Count;
        ViewBag.ActiveAuctions = await db.Auctions.CountAsync(a => a.Status == "Active" && a.EndTime > DateTime.UtcNow);
        ViewBag.TotalBids = await db.Bids.CountAsync();
        ViewBag.AutoBids = await db.Bids.CountAsync(b => b.IsAutoBid);
        ViewBag.Users = await db.Users.CountAsync();

        // Sales per category (hash-map style grouping).
        ViewBag.CategorySales = completed.GroupBy(a => a.Product?.Category ?? "General")
            .Select(g => (Name: g.Key, Value: g.Sum(a => a.CurrentPrice)))
            .OrderByDescending(x => x.Value).ToList();

        // Bids per day for the last 7 days.
        var since = DateTime.UtcNow.Date.AddDays(-6);
        var bidDays = await db.Bids.Where(b => b.CreatedAtUtc >= since)
            .Select(b => b.CreatedAtUtc).ToListAsync();
        ViewBag.BidsPerDay = Enumerable.Range(0, 7)
            .Select(i => since.AddDays(i))
            .Select(d => (Name: d.ToString("dd MMM"), Value: (decimal)bidDays.Count(x => x.Date == d)))
            .ToList();
        return View();
    }
}
