
using System.Net;
using Xunit;

namespace CodeMentorAI.Tests.Integration
{
    public class ApiIntegrationTests
    {
        [Fact]
        public async Task SwaggerEndpoint_ReturnsSuccessStatusCode()
        {
            // Arrange
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            // Act
            var response = await client.GetAsync(
                "/swagger/index.html");

            // Assert
            Assert.Equal(
                HttpStatusCode.OK,
                response.StatusCode);
        }
    }
}
