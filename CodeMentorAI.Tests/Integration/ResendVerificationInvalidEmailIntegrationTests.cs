using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace CodeMentorAI.Tests.Integration
{
    public class ResendVerificationInvalidEmailIntegrationTests
        : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly HttpClient _client;

        public ResendVerificationInvalidEmailIntegrationTests(
            CustomWebApplicationFactory factory)
        {
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task Resend_ShouldReturnBadRequest_WhenEmailIsInvalid()
        {
            // Arrange
            var request = new
            {
                Email = "invalid-email"
            };

            // Act
            var response = await _client.PostAsJsonAsync(
                "api/EmailVerification/resend",
                request);

            // Assert
            Assert.Equal(
                HttpStatusCode.BadRequest,
                response.StatusCode);
        }
    }
}