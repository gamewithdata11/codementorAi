using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace CodeMentorAI.Tests.Integration
{
    public class LoginRateLimitIntegrationTests
    {
        [Fact]
        public async Task Login_ShouldReturnTooManyRequests_AfterFiveRequests()
        {
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            // First 5 requests should not be rate-limited
            for (int i = 1; i <= 5; i++)
            {
                var response = await client.PostAsJsonAsync(
                    "api/Auth/login",
                    new
                    {
                        Email = "invalid@test.com",
                        Password = "WrongPassword123"
                    });

                Assert.NotEqual(
                    HttpStatusCode.TooManyRequests,
                    response.StatusCode);
            }

            // 6th request should be rate-limited
            var sixthResponse = await client.PostAsJsonAsync(
                "api/Auth/login",
                new
                {
                    Email = "invalid@test.com",
                    Password = "WrongPassword123"
                });

            Assert.Equal(
                HttpStatusCode.TooManyRequests,
                sixthResponse.StatusCode);
        }
    }
}