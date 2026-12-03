
using CodeMentorAI.Data;
using Microsoft.EntityFrameworkCore;

namespace CodeMentorAI.Services
{
    public class PasswordResetTokenCleanupService : BackgroundService
    {
        private readonly TimeSpan _cleanupInterval;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<PasswordResetTokenCleanupService> _logger;

        public PasswordResetTokenCleanupService(
            IServiceScopeFactory scopeFactory,
            ILogger<PasswordResetTokenCleanupService> logger,
            TimeSpan? cleanupInterval = null)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
            _cleanupInterval = cleanupInterval ?? TimeSpan.FromHours(1);
        }

        protected override async Task ExecuteAsync(
            CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(
                        _cleanupInterval,
                        stoppingToken);

                    using var scope = _scopeFactory.CreateScope();

                    var context = scope.ServiceProvider
                        .GetRequiredService<AppDbContext>();

                    var tokensToDelete = await context.PasswordResetTokens
                        .Where(t =>
                            t.IsUsed ||
                            t.ExpiresAt <= DateTime.UtcNow)
                        .ToListAsync(stoppingToken);

                    if (tokensToDelete.Count > 0)
                    {
                        context.PasswordResetTokens.RemoveRange(
                            tokensToDelete);

                        await context.SaveChangesAsync(stoppingToken);

                        _logger.LogInformation(
                            "Removed {Count} expired or used password reset tokens.",
                            tokensToDelete.Count);
                    }
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Password reset token cleanup failed.");
                }
            }
        }
    }
}
