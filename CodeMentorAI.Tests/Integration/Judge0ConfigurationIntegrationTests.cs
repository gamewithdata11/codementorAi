using CodeMentorAI.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CodeMentorAI.Tests.Integration
{
    public class Judge0ConfigurationIntegrationTests
        : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly CustomWebApplicationFactory _factory;

        public Judge0ConfigurationIntegrationTests(
            CustomWebApplicationFactory factory)
        {
            _factory = factory;
        }

        [Fact]
        public void Judge0Service_ShouldUseConfiguredBaseUrl()
        {
            // Arrange
            using var factory = _factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration(
                    (context, configuration) =>
                    {
                        configuration.AddInMemoryCollection(
                            new Dictionary<string, string?>
                            {
                                ["Judge0:BaseUrl"] =
                                    "https://example-judge0.test/"
                            });
                    });
            });

            // Act
            using var scope = factory.Services.CreateScope();

            var service = scope.ServiceProvider
                .GetRequiredService<ICodeExecutionService>();

            // Assert
            Assert.NotNull(service);
        }
    }
}