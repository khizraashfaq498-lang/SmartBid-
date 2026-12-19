using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartBid.Data;

namespace SmartBid.Controllers;

[Authorize]
public class NotificationsController(SmartBidDbContext db) : Controller
{
    private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public async Task<IActionResult> Index()
    {
        var uid = UserId;
        var list = await db.Notifications.Where(n => n.UserId == uid)
            .OrderByDescending(n => n.CreatedAtUtc).Take(100).ToListAsync();
        return View(list);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllRead()
    {
        var uid = UserId;
        foreach (var n in await db.Notifications.Where(n => n.UserId == uid && !n.IsRead).ToListAsync())
            n.IsRead = true;
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    // Opening a notification marks it read, then goes to the related auction.
    public async Task<IActionResult> Open(int id)
    {
        var uid = UserId;
        var n = await db.Notifications.FirstOrDefaultAsync(x => x.Id == id && x.UserId == uid);
        if (n is null) return NotFound();
        n.IsRead = true;
        await db.SaveChangesAsync();
        return Redirect(string.IsNullOrEmpty(n.Link) || !n.Link.StartsWith('/') ? "/Notifications" : n.Link);
    }
}
