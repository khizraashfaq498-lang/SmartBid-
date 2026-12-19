using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartBid.Data;

namespace SmartBid.Controllers;

public class HomeController(SmartBidDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        ViewBag.ActiveAuctions = await db.Auctions.CountAsync(a => a.Status == "Active" && a.EndTime > DateTime.UtcNow);
        ViewBag.Products = await db.Products.CountAsync(p => p.IsApproved);
        ViewBag.Bids = await db.Bids.CountAsync();
        var auctions = await db.Auctions.Include(a => a.Product)
            .Where(a => a.Status == "Active" && a.EndTime > DateTime.UtcNow)
            .OrderBy(a => a.EndTime).Take(6).ToListAsync();
        return View(auctions);
    }
}
