using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace CodeMentorAI.Tests.Integration
{
    public class ResetPasswordRateLimitIntegrationTests
    {
        [Fact]
        public async Task ResetPassword_ShouldReturnTooManyRequests_AfterFiveRequests()
        {
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            // First 5 requests should not be rate-limited.
            for (int i = 1; i <= 5; i++)
            {
                var response = await client.PostAsJsonAsync(
                    "api/PasswordReset/reset-password",
                    new
                    {
                        Email = "nonexistent@test.com",
                        Token = "invalid-token",
                        NewPassword = "NewPassword@123"
                    });

                Assert.NotEqual(
                    HttpStatusCode.TooManyRequests,
                    response.StatusCode);
            }

            // 6th request should be rate-limited.
            var sixthResponse = await client.PostAsJsonAsync(
                "api/PasswordReset/reset-password",
                new
                {
                    Email = "nonexistent@test.com",
                    Token = "invalid-token",
                    NewPassword = "NewPassword@123"
                });

            Assert.Equal(
                HttpStatusCode.TooManyRequests,
                sixthResponse.StatusCode);
        }
    }
}