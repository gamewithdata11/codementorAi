using System.Net;
using CodeMentorAI.Data;
using CodeMentorAI.Models;
using CodeMentorAI.Services;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CodeMentorAI.Tests.Integration
{
    public class ExpiredEmailVerificationTokenIntegrationTests
        : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly CustomWebApplicationFactory _factory;
        private readonly HttpClient _client;

        public ExpiredEmailVerificationTokenIntegrationTests(
            CustomWebApplicationFactory factory)
        {
            _factory = factory;
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task Verify_ShouldReturnBadRequest_WhenTokenExpired()
        {
            // Arrange
            using var scope = _factory.Services.CreateScope();

            var db = scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var student = new Student
            {
                FullName = "Expired Token Student",
                Email = $"expired_{Guid.NewGuid()}@test.com",
                IsEmailVerified = false,
                EmailVerificationTokenHash =
                    PasswordResetTokenHelper.HashToken("expired-token"),
                EmailVerificationTokenExpiresAt =
                    DateTime.UtcNow.AddMinutes(-10)
            };

            db.Students.Add(student);
            await db.SaveChangesAsync();

            // Act
            var response = await _client.GetAsync(
                $"api/EmailVerification/verify" +
                $"?email={Uri.EscapeDataString(student.Email)}" +
                $"&token={Uri.EscapeDataString("expired-token")}");

            // Assert
            Assert.Equal(
                HttpStatusCode.BadRequest,
                response.StatusCode);

            Assert.False(student.IsEmailVerified);
        }
    }
}