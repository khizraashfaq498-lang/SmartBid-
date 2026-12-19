using Microsoft.EntityFrameworkCore;
using SmartBid.Data;
using SmartBid.Models;

namespace SmartBid.Services;

public class NotificationService(SmartBidDbContext db)
{
    /// <summary>Adds a notification to the change tracker; caller saves.</summary>
    public void Add(int userId, string message, string? link = null) =>
        db.Notifications.Add(new Notification { UserId = userId, Message = message, Link = link });

    public Task<int> UnreadCountAsync(int userId) =>
        db.Notifications.CountAsync(n => n.UserId == userId && !n.IsRead);
}
