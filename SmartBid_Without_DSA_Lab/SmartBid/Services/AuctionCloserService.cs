namespace SmartBid.Services;

/// <summary>Background worker: closes expired auctions every 10 seconds, even if nobody opens the page.</summary>
public class AuctionCloserService(IServiceScopeFactory scopes, ILogger<AuctionCloserService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(10));
        do
        {
            try
            {
                using var scope = scopes.CreateScope();
                var closed = await scope.ServiceProvider.GetRequiredService<AuctionService>().CloseExpiredAuctionsAsync();
                if (closed > 0) logger.LogInformation("Closed {Count} expired auction(s).", closed);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Auction closer failed; will retry.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
