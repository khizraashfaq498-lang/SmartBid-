using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartBid.Data;
using SmartBid.Models;

namespace SmartBid.Controllers;

[Authorize]
public class WatchlistController(SmartBidDbContext db) : Controller
{
    private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public async Task<IActionResult> Index()
    {
        var items = await db.WatchlistItems
            .Include(w => w.Auction).ThenInclude(a => a!.Product)
            .Where(w => w.UserId == UserId)
            .OrderByDescending(w => w.AddedAtUtc).ToListAsync();
        return View(items);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(int auctionId, string? returnTo)
    {
        var uid = UserId;
        var existing = await db.WatchlistItems.FirstOrDefaultAsync(w => w.UserId == uid && w.AuctionId == auctionId);
        if (existing is null)
        {
            if (!await db.Auctions.AnyAsync(a => a.Id == auctionId)) return NotFound();
            db.WatchlistItems.Add(new WatchlistItem { UserId = uid, AuctionId = auctionId });
            TempData["Success"] = "Added to your watchlist.";
        }
        else
        {
            db.WatchlistItems.Remove(existing);
            TempData["Success"] = "Removed from your watchlist.";
        }
        await db.SaveChangesAsync();
        return returnTo == "list"
            ? RedirectToAction(nameof(Index))
            : RedirectToAction("Details", "Auctions", new { id = auctionId });
    }
}
