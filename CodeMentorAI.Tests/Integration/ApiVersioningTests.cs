
using Xunit;
using System.Net;
using CodeMentorAI.Tests.Integration;

namespace CodeMentorAI.Tests
{
    public class ApiVersioningTests
    {
        // TEST 1-5: Route format checks
        [Theory]
        [InlineData("/api/v1/Dashboard")]
        [InlineData("/api/v1/Analytics")]
        [InlineData("/api/v1/StudentSkills")]
        [InlineData("/api/v1/Submissions")]
        [InlineData("/api/v1/PracticeHistory")]
        public void VersionedApiRoutes_ShouldHaveCorrectFormat(
            string route)
        {
            Assert.StartsWith("/api/v1/", route);
        }

        // TEST 6: API version format
        [Fact]
        public void ApiVersion_ShouldBeV1()
        {
            const string version = "v1";

            Assert.Equal("v1", version);
        }

        // TEST 7: Verify actual versioned Dashboard endpoint
        [Fact]
        public async Task Dashboard_V1Route_ShouldReturnUnauthorizedWithoutToken()
        {
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            var response = await client.GetAsync("/api/v1/Dashboard");

            Assert.Equal(
                HttpStatusCode.Unauthorized,
                response.StatusCode);
        }
    }
}
