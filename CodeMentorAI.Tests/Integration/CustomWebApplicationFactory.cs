using Microsoft.EntityFrameworkCore.Infrastructure;
using CodeMentorAI.Data;
using CodeMentorAI.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace CodeMentorAI.Tests.Integration
{
    public class CustomWebApplicationFactory
        : WebApplicationFactory<Program>
    {
        private readonly string _databaseName =
            "CodeMentorAI_Integration_" + Guid.NewGuid();

        protected override void ConfigureWebHost(
            IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");

            builder.ConfigureAppConfiguration(
                (context, configuration) =>
                {
                    configuration.AddInMemoryCollection(
                        new Dictionary<string, string?>
                        {
                            ["Jwt:Key"] ="integration-test-key-12345678901234567890",
                            ["Jwt:Issuer"] = "CodeMentorAI.Tests",
                            ["Jwt:Audience"] = "CodeMentorAI.Tests"
                        });
                });

            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<
    IDbContextOptionsConfiguration<AppDbContext>>();

                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<AppDbContext>();
                // Use a separate in-memory database.
                services.AddDbContext<AppDbContext>(options =>
                    options.UseInMemoryDatabase(_databaseName));

                // Disable the background cleanup service during tests.
                var hostedService = services.FirstOrDefault(
                    descriptor =>
                        descriptor.ServiceType == typeof(IHostedService) &&
                        descriptor.ImplementationType ==
                            typeof(PasswordResetTokenCleanupService));

                if (hostedService != null)
                {
                    services.Remove(hostedService);
                }
            });
        }
    }
}
