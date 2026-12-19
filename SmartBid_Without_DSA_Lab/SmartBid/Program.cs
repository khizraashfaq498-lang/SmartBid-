using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using SmartBid.Data;
using SmartBid.Hubs;
using SmartBid.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();
builder.Services.AddDbContext<SmartBidDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });
builder.Services.AddAuthorization();
builder.Services.AddScoped<AuctionService>();
builder.Services.AddScoped<ProductService>();
builder.Services.AddScoped<PasswordHasherService>();
builder.Services.AddScoped<FraudDetectionService>();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddSignalR();
builder.Services.AddHostedService<AuctionCloserService>();
builder.Services.AddSingleton<ApprovalQueueService>();

var app = builder.Build();
if (!app.Environment.IsDevelopment()) { app.UseExceptionHandler("/Home/Error"); app.UseHsts(); }
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<SmartBidDbContext>();
    await db.Database.EnsureCreatedAsync();
    // Classroom convenience: if the old database lacks the new tables/columns, rebuild it with fresh demo data.
    try
    {
        await db.Notifications.AnyAsync(); await db.AutoBids.AnyAsync();
        await db.WatchlistItems.AnyAsync(); await db.Bids.AnyAsync(b => b.IsAutoBid);
    }
    catch
    {
        await db.Database.EnsureDeletedAsync();
        await db.Database.EnsureCreatedAsync();
    }
    await DemoSeeder.SeedAsync(db, scope.ServiceProvider.GetRequiredService<PasswordHasherService>());
}
app.MapHub<AuctionHub>("/hubs/auction");
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");
app.Run();
