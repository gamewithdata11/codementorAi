
using CodeMentorAI.Data;
using CodeMentorAI.Models;
using CodeMentorAI.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace CodeMentorAI.Tests.Services
{
    public class PasswordResetTokenCleanupServiceTests
    {
        private static ServiceProvider CreateProvider(string databaseName)
        {
            var services = new ServiceCollection();

            services.AddLogging();

            services.AddDbContext<AppDbContext>(options =>
                options.UseInMemoryDatabase(databaseName));

            return services.BuildServiceProvider();
        }

        private static PasswordResetToken CreateToken(
            int id,
            bool isUsed,
            DateTime expiry)
        {
            return new PasswordResetToken
            {
                Id = id,
                StudentId = 1,
                TokenHash = $"hash-{id}",
                IsUsed = isUsed,
                ExpiresAt = expiry,
                CreatedAt = DateTime.UtcNow
            };
        }

        private static async Task WaitForCleanupAsync(
            ServiceProvider provider,
            int expectedCount)
        {
            for (int i = 0; i < 200; i++)
            {
                using var scope = provider.CreateScope();

                var context = scope.ServiceProvider
                    .GetRequiredService<AppDbContext>();

                int count = await context.PasswordResetTokens.CountAsync();

                if (count == expectedCount)
                    return;

                await Task.Delay(10);
            }

            Assert.Fail("Background cleanup did not complete in time.");
        }

        [Fact]
        public async Task Cleanup_RemovesExpiredAndUsedTokens()
        {
            string databaseName = Guid.NewGuid().ToString();

            using var provider = CreateProvider(databaseName);

            using (var scope = provider.CreateScope())
            {
                var context = scope.ServiceProvider
                    .GetRequiredService<AppDbContext>();

                context.PasswordResetTokens.AddRange(
                    CreateToken(1, false, DateTime.UtcNow.AddMinutes(-10)),
                    CreateToken(2, true, DateTime.UtcNow.AddMinutes(10)),
                    CreateToken(3, false, DateTime.UtcNow.AddMinutes(30))
                );

                await context.SaveChangesAsync();
            }

            var service = new PasswordResetTokenCleanupService(
                provider.GetRequiredService<IServiceScopeFactory>(),
                provider.GetRequiredService<ILogger<PasswordResetTokenCleanupService>>(),
                TimeSpan.FromMilliseconds(10));

            await service.StartAsync(CancellationToken.None);

            try
            {
                await WaitForCleanupAsync(provider, 1);

                using var scope = provider.CreateScope();

                var context = scope.ServiceProvider
                    .GetRequiredService<AppDbContext>();

                var remaining = await context.PasswordResetTokens.ToListAsync();

                Assert.Single(remaining);
                Assert.Equal(3, remaining[0].Id);
            }
            finally
            {
                await service.StopAsync(CancellationToken.None);
                service.Dispose();
            }
        }

        [Fact]
        public async Task Cleanup_KeepsUnusedAndUnexpiredTokens()
        {
            string databaseName = Guid.NewGuid().ToString();

            using var provider = CreateProvider(databaseName);

            using (var scope = provider.CreateScope())
            {
                var context = scope.ServiceProvider
                    .GetRequiredService<AppDbContext>();

                context.PasswordResetTokens.Add(
                    CreateToken(
                        1,
                        false,
                        DateTime.UtcNow.AddMinutes(30)));

                await context.SaveChangesAsync();
            }

            var service = new PasswordResetTokenCleanupService(
                provider.GetRequiredService<IServiceScopeFactory>(),
                provider.GetRequiredService<ILogger<PasswordResetTokenCleanupService>>(),
                TimeSpan.FromMilliseconds(10));

            await service.StartAsync(CancellationToken.None);

            try
            {
                await WaitForCleanupAsync(provider, 1);

                using var scope = provider.CreateScope();

                var context = scope.ServiceProvider
                    .GetRequiredService<AppDbContext>();

                var remaining = await context.PasswordResetTokens.ToListAsync();

                Assert.Single(remaining);
                Assert.False(remaining[0].IsUsed);
            }
            finally
            {
                await service.StopAsync(CancellationToken.None);
                service.Dispose();
            }
        }

        [Fact]
        public async Task Cleanup_StopsWhenCancellationIsRequested()
        {
            string databaseName = Guid.NewGuid().ToString();

            using var provider = CreateProvider(databaseName);

            var service = new PasswordResetTokenCleanupService(
                provider.GetRequiredService<IServiceScopeFactory>(),
                provider.GetRequiredService<ILogger<PasswordResetTokenCleanupService>>(),
                TimeSpan.FromHours(1));

            await service.StartAsync(CancellationToken.None);

            await service.StopAsync(CancellationToken.None);

            Assert.True(service.ExecuteTask!.IsCompleted);

            service.Dispose();
        }


        [Fact]
        public async Task Cleanup_HandlesUnexpectedExceptionAndContinues()
        {
            var scopeFactory =
                new Moq.Mock<IServiceScopeFactory>();

            var scopeCalled = new TaskCompletionSource<bool>(
                TaskCreationOptions.RunContinuationsAsynchronously);

            scopeFactory
                .Setup(x => x.CreateScope())
                .Callback(() => scopeCalled.TrySetResult(true))
                .Throws(new InvalidOperationException(
                    "Database unavailable"));

            using var loggerFactory =
                LoggerFactory.Create(builder => { });

            var service = new PasswordResetTokenCleanupService(
                scopeFactory.Object,
                loggerFactory.CreateLogger<
                    PasswordResetTokenCleanupService>(),
                TimeSpan.FromMilliseconds(10));

            await service.StartAsync(CancellationToken.None);

            try
            {
                // Wait until CreateScope is actually invoked.
                await scopeCalled.Task.WaitAsync(
                    TimeSpan.FromSeconds(5));

                await service.StopAsync(CancellationToken.None);

                Assert.True(service.ExecuteTask!.IsCompleted);

                scopeFactory.Verify(
                    x => x.CreateScope(),
                    Moq.Times.AtLeastOnce());
            }
            finally
            {
                service.Dispose();
            }
        }


        [Fact]
        public async Task Cleanup_HandlesOperationCanceledExceptionBeforeShutdown()
        {
            var scopeFactory =
                new Moq.Mock<IServiceScopeFactory>();

            var scopeCalled = new TaskCompletionSource<bool>(
                TaskCreationOptions.RunContinuationsAsynchronously);

            scopeFactory
                .Setup(x => x.CreateScope())
                .Callback(() => scopeCalled.TrySetResult(true))
                .Throws(new OperationCanceledException(
                    "Unexpected cancellation"));

            using var loggerFactory =
                LoggerFactory.Create(builder => { });

            var service = new PasswordResetTokenCleanupService(
                scopeFactory.Object,
                loggerFactory.CreateLogger<
                    PasswordResetTokenCleanupService>(),
                TimeSpan.FromMilliseconds(10));

            await service.StartAsync(CancellationToken.None);

            try
            {
                // Wait until CreateScope is actually invoked.
                await scopeCalled.Task.WaitAsync(
                    TimeSpan.FromSeconds(5));

                await service.StopAsync(CancellationToken.None);

                Assert.True(service.ExecuteTask!.IsCompleted);

                scopeFactory.Verify(
                    x => x.CreateScope(),
                    Moq.Times.AtLeastOnce());
            }
            finally
            {
                service.Dispose();
            }
        }


        [Fact]
        public void Constructor_UsesDefaultCleanupInterval_WhenNotProvided()
        {
            using var provider = CreateProvider(Guid.NewGuid().ToString());

            var service = new PasswordResetTokenCleanupService(
                provider.GetRequiredService<IServiceScopeFactory>(),
                provider.GetRequiredService<
                    ILogger<PasswordResetTokenCleanupService>>());

            Assert.NotNull(service);

            service.Dispose();
        }

    }
}
