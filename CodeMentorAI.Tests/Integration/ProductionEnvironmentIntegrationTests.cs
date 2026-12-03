using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Hosting;
using Xunit;

namespace CodeMentorAI.Tests.Integration
{
    public class ProductionEnvironmentIntegrationTests
    {
        [Fact]
        public async Task ProductionEnvironment_ShouldNotExposeSwagger()
        {
            // Arrange
            using var factory = new WebApplicationFactory<Program>()
                .WithWebHostBuilder(builder =>
                {
                    builder.UseEnvironment("Production");

                    builder.ConfigureAppConfiguration(
                        (context, configuration) =>
                        {
                            configuration.AddInMemoryCollection(
                                new Dictionary<string, string?>
                                {
                                    ["Jwt:Key"] =
                                        "integration-test-key-12345678901234567890",
                                    ["Jwt:Issuer"] =
                                        "CodeMentorAI.Tests",
                                    ["Jwt:Audience"] =
                                        "CodeMentorAI.Tests"
                                });
                        });
                });

            var client = factory.CreateClient();

            // Act
            var response = await client.GetAsync("/swagger/index.html");

            // Assert
            Assert.Equal(
                HttpStatusCode.NotFound,
                response.StatusCode);
        }
    }
}