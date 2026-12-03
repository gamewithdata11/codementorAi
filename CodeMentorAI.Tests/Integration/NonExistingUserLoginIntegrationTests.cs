using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace CodeMentorAI.Tests.Integration
{
    public class NonExistingUserLoginIntegrationTests
        : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly HttpClient _client;

        public NonExistingUserLoginIntegrationTests(
            CustomWebApplicationFactory factory)
        {
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task Login_ShouldReject_WhenUserDoesNotExist()
        {
            // Act
            var response = await _client.PostAsJsonAsync(
                "api/Auth/login",
                new
                {
                    Email = $"missing_{Guid.NewGuid()}@test.com",
                    Password = "Password@123"
                });

            // Assert
            Assert.NotEqual(
                HttpStatusCode.OK,
                response.StatusCode);

            Assert.False(response.IsSuccessStatusCode);
        }
    }
}