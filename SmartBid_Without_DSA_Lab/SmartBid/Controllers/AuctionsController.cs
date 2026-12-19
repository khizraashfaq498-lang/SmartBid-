using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartBid.Data;
using SmartBid.Models;
using SmartBid.Services;

namespace SmartBid.Controllers;

public class AuctionsController(SmartBidDbContext db, AuctionService auctionService, FraudDetectionService fraudScanner) : Controller
{
    private int? CurrentUserId =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    public async Task<IActionResult> Details(int id)
    {
        // Close an expired auction when its page is opened (the background worker also does this).
        await auctionService.CloseAuctionAsync(id);
        var auction = await db.Auctions.Include(a => a.Product).ThenInclude(p => p!.Seller)
            .FirstOrDefaultAsync(a => a.Id == id);
        if (auction is null) return NotFound();
        ViewBag.History = await auctionService.GetBidHistoryAsync(id);

        var userId = CurrentUserId;
        ViewBag.UserId = userId ?? 0;
        ViewBag.IsWatched = userId.HasValue && await db.WatchlistItems.AnyAsync(w => w.UserId == userId && w.AuctionId == id);
        ViewBag.MyAutoBid = userId.HasValue
            ? await db.AutoBids.FirstOrDefaultAsync(a => a.UserId == userId && a.AuctionId == id && a.IsActive)
            : null;
        ViewBag.LeaderName = auction.HighestBidderId.HasValue
            ? (await db.Users.FindAsync(auction.HighestBidderId.Value))?.FullName : null;
        return View(auction);
    }

    [Authorize(Roles = "Buyer,Seller")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Bid(int id, decimal amount)
    {
        var result = await auctionService.PlaceBidAsync(id, CurrentUserId!.Value, amount);
        if (result.Success)
            await fraudScanner.ScanAuctionAsync(id); // refresh risk indicators after every accepted bid
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = "Buyer,Seller")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AutoBid(int id, decimal maxAmount)
    {
        var result = await auctionService.SetAutoBidAsync(id, CurrentUserId!.Value, maxAmount);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = "Buyer,Seller")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelAutoBid(int id)
    {
        var userId = CurrentUserId!.Value;
        var ab = await db.AutoBids.FirstOrDefaultAsync(a => a.AuctionId == id && a.UserId == userId && a.IsActive);
        if (ab is not null) { ab.IsActive = false; await db.SaveChangesAsync(); }
        TempData["Success"] = "Auto-bid cancelled.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = "Seller")]
    [HttpGet] public async Task<IActionResult> Create(int productId)
    {
        var userId = CurrentUserId!.Value;
        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == productId && p.SellerId == userId && p.IsApproved);
        if (product is null) return NotFound();
        ViewBag.Product = product;
        return View(new Auction { ProductId = productId, StartTime = DateTime.Now.AddMinutes(5), EndTime = DateTime.Now.AddHours(2), CurrentPrice = product.StartingPrice });
    }

    [Authorize(Roles = "Seller")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Auction model)
    {
        var userId = CurrentUserId!.Value;
        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == model.ProductId && p.SellerId == userId && p.IsApproved);
        if (product is null) return NotFound();
        if (model.StartTime < DateTime.Now.AddMinutes(-1) || model.EndTime <= model.StartTime || model.MinimumIncrement <= 0)
        {
            ModelState.AddModelError("", "Start time must be now or in the future, end time must be after start time, and minimum increment must be positive.");
            ViewBag.Product = product;
            return View(model);
        }
        // datetime-local values arrive as server-local clock values; store all auction times in UTC.
        model.StartTime = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(model.StartTime, DateTimeKind.Unspecified));
        model.EndTime = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(model.EndTime, DateTimeKind.Unspecified));
        model.CurrentPrice = product.StartingPrice;
        model.Status = "Active";
        db.Auctions.Add(model);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Details), new { id = model.Id });
    }

    // Lightweight feed. SignalR tells the page when to call it; slow polling is only a fallback.
    [HttpGet]
    public async Task<IActionResult> LiveData(int id)
    {
        await auctionService.CloseAuctionAsync(id);
        var auction = await db.Auctions.Include(a => a.Bids).ThenInclude(b => b.Bidder)
            .FirstOrDefaultAsync(a => a.Id == id);
        if (auction is null) return NotFound();
        return Json(new {
            currentPrice = auction.CurrentPrice,
            minimumNextBid = auction.CurrentPrice + auction.MinimumIncrement,
            startTime = DateTime.SpecifyKind(auction.StartTime, DateTimeKind.Utc).ToString("O"),
            endTime = DateTime.SpecifyKind(auction.EndTime, DateTimeKind.Utc).ToString("O"),
            status = auction.Status,
            leaderId = auction.HighestBidderId,
            bids = auction.Bids.OrderByDescending(b => b.CreatedAtUtc).Take(30).Select(b => new {
                bidder = b.Bidder == null ? "Buyer" : b.Bidder.FullName,
                amount = b.Amount,
                isAuto = b.IsAutoBid,
                time = DateTime.SpecifyKind(b.CreatedAtUtc, DateTimeKind.Utc).ToString("O")
            }).ToList()
        });
    }
}
