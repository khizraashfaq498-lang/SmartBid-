using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartBid.Data;
using SmartBid.Models;

namespace SmartBid.Controllers;

[Authorize]
public class DashboardController(SmartBidDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var uid = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var role = User.FindFirstValue(ClaimTypes.Role) ?? "Buyer";
        if (role == "Admin") return RedirectToAction("Index", "Admin");

        var vm = new DashboardViewModel { Role = role };
        vm.WatchlistCount = await db.WatchlistItems.CountAsync(w => w.UserId == uid);

        // Auctions this user has bid on, still running.
        vm.ActiveBids = await db.Auctions.Include(a => a.Product)
            .Where(a => a.Status == "Active" && a.Bids.Any(b => b.BidderId == uid))
            .OrderBy(a => a.EndTime).ToListAsync();
        vm.WonAuctions = await db.Auctions.Include(a => a.Product)
            .Where(a => a.Status == "Completed" && a.HighestBidderId == uid)
            .OrderByDescending(a => a.EndTime).ToListAsync();

        if (role == "Seller")
        {
            vm.MyProducts = await db.Products.Include(p => p.Auctions)
                .Where(p => p.SellerId == uid).OrderByDescending(p => p.CreatedAtUtc).ToListAsync();
            vm.MyAuctions = await db.Auctions.Include(a => a.Product).Include(a => a.Bids)
                .Where(a => a.Product!.SellerId == uid).OrderByDescending(a => a.EndTime).ToListAsync();
            var sold = vm.MyAuctions.Where(a => a.Status == "Completed" && a.HighestBidderId.HasValue && a.Bids.Any()).ToList();
            vm.SoldCount = sold.Count;
            vm.TotalSales = sold.Sum(a => a.CurrentPrice);
        }
        return View(vm);
    }
}
