using System.Net;
using Xunit;

namespace CodeMentorAI.Tests.Integration
{
    public class ApiVersioningIntegrationTests
        : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly HttpClient _client;

        public ApiVersioningIntegrationTests(
            CustomWebApplicationFactory factory)
        {
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task VersionedSubmissionsRoute_ShouldResolve()
        {
            var response = await _client.GetAsync(
                "api/v1.0/Submissions");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task VersionedStudentSkillsRoute_ShouldResolve()
        {
            var response = await _client.GetAsync(
                "api/v1.0/StudentSkills");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task VersionedAnalyticsRoute_ShouldResolve()
        {
            var response = await _client.GetAsync(
                "api/v1.0/Analytics");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }
    }
}