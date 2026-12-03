using System.Net;
using System.Net.Http.Headers;
using Xunit;

namespace CodeMentorAI.Tests.Integration
{
    public class InvalidTokenIntegrationTests
        : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly HttpClient _client;

        public InvalidTokenIntegrationTests(
            CustomWebApplicationFactory factory)
        {
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task Submissions_ShouldReturnUnauthorized_WhenTokenIsInvalid()
        {
            _client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", "invalid.fake.token");

            var response = await _client.GetAsync("api/Submissions");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task Analytics_ShouldReturnUnauthorized_WhenTokenIsInvalid()
        {
            _client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", "invalid.fake.token");

            var response = await _client.GetAsync("api/Analytics");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }
    }
}