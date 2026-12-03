using System.Net;
using Xunit;

namespace CodeMentorAI.Tests.Integration
{
    public class UnauthorizedAccessIntegrationTests
        : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly HttpClient _client;

        public UnauthorizedAccessIntegrationTests(
            CustomWebApplicationFactory factory)
        {
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task Submissions_ShouldReturnUnauthorized_WithoutToken()
        {
            var response = await _client.GetAsync("api/Submissions");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task Analytics_ShouldReturnUnauthorized_WithoutToken()
        {
            var response = await _client.GetAsync("api/Analytics");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task StudentSkills_ShouldReturnUnauthorized_WithoutToken()
        {
            var response = await _client.GetAsync("api/StudentSkills");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }
    }
}