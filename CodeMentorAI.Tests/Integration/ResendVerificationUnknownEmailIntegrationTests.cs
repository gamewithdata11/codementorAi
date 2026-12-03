using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace CodeMentorAI.Tests.Integration
{
    public class ResendVerificationUnknownEmailIntegrationTests
        : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly HttpClient _client;

        public ResendVerificationUnknownEmailIntegrationTests(
            CustomWebApplicationFactory factory)
        {
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task Resend_ShouldReturnOk_WhenEmailDoesNotExist()
        {
            // Arrange
            var request = new
            {
                Email = $"unknown_{Guid.NewGuid()}@test.com"
            };

            // Act
            var response = await _client.PostAsJsonAsync(
                "api/EmailVerification/resend",
                request);

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
    }
}