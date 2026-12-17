using Microsoft.EntityFrameworkCore;
using PolyglotWorld.Data;
using PolyglotWorld.Models;

namespace PolyglotWorld.Services;

/// <summary>Runs in the background: when a VIP period has ended, the learner goes back to a normal account.</summary>
public class VipExpiryService : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(10);

    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<VipExpiryService> _logger;

    public VipExpiryService(IServiceScopeFactory scopes, ILogger<VipExpiryService> logger)
    {
        _scopes = scopes;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var notifier = scope.ServiceProvider.GetRequiredService<INotifier>();
                var now = DateTime.UtcNow;

                var expiredUsers = await db.Users
                    .Where(u => u.IsVip && u.VipExpiry != null && u.VipExpiry < now).ToListAsync(stoppingToken);
                foreach (var u in expiredUsers) u.IsVip = false;

                var endedSubs = await db.Subscriptions
                    .Where(s => s.Status == SubscriptionStatus.Active && s.EndDate < now).ToListAsync(stoppingToken);
                foreach (var s in endedSubs) s.Status = SubscriptionStatus.Expired;

                if (expiredUsers.Any() || endedSubs.Any()) await db.SaveChangesAsync(stoppingToken);

                foreach (var u in expiredUsers) notifier.VipExpired(u);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "VIP expiry check failed. It will try again later.");
            }

            try { await Task.Delay(Interval, stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }
}
