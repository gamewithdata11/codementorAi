using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace CodeMentorAI.Tests.Integration
{
    public class ForgotPasswordRateLimitIntegrationTests
    {
        [Fact]
        public async Task ForgotPassword_ShouldReturnTooManyRequests_AfterThreeRequests()
        {
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            // First 3 requests should not be rate-limited.
            for (int i = 1; i <= 3; i++)
            {
                var response = await client.PostAsJsonAsync(
                    "api/PasswordReset/forgot-password",
                    new
                    {
                        Email = "nonexistent@test.com"
                    });

                Assert.NotEqual(
                    HttpStatusCode.TooManyRequests,
                    response.StatusCode);
            }

            // 4th request should be rate-limited.
            var fourthResponse = await client.PostAsJsonAsync(
                "api/PasswordReset/forgot-password",
                new
                {
                    Email = "nonexistent@test.com"
                });

            Assert.Equal(
                HttpStatusCode.TooManyRequests,
                fourthResponse.StatusCode);
        }
    }
}