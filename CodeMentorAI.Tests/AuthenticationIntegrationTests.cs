using CodeMentorAI.Tests.Integration;
using Xunit;

namespace CodeMentorAI.Tests
{
    public class AuthenticationIntegrationTests
    {
        [Fact]
        public async Task Dashboard_ShouldReturnUnauthorized_WhenNoToken()
        {
            // Arrange
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            // Act
            var response = await client.GetAsync("/api/Dashboard");

            // Assert
            Assert.Equal(
                System.Net.HttpStatusCode.Unauthorized,
                response.StatusCode);
        }
    }
}