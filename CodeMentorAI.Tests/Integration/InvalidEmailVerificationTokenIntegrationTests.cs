using System.Net;
using CodeMentorAI.Data;
using CodeMentorAI.Models;
using CodeMentorAI.Services;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CodeMentorAI.Tests.Integration
{
    public class InvalidEmailVerificationTokenIntegrationTests
        : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly CustomWebApplicationFactory _factory;
        private readonly HttpClient _client;

        public InvalidEmailVerificationTokenIntegrationTests(
            CustomWebApplicationFactory factory)
        {
            _factory = factory;
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task Verify_ShouldReturnBadRequest_WhenTokenIsInvalid()
        {
            // Arrange
            using var scope = _factory.Services.CreateScope();

            var db = scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var student = new Student
            {
                FullName = "Verification Test Student",
                Email = $"verify_{Guid.NewGuid()}@test.com",
                IsEmailVerified = false,
                EmailVerificationTokenHash =
                    PasswordResetTokenHelper.HashToken("correct-token"),
                EmailVerificationTokenExpiresAt =
                    DateTime.UtcNow.AddMinutes(30)
            };

            db.Students.Add(student);
            await db.SaveChangesAsync();

            // Act
            var response = await _client.GetAsync(
                $"api/EmailVerification/verify" +
                $"?email={Uri.EscapeDataString(student.Email)}" +
                $"&token={Uri.EscapeDataString("wrong-token")}");

            // Assert
            Assert.Equal(
                HttpStatusCode.BadRequest,
                response.StatusCode);

            // Verify the account remains unverified
            Assert.False(student.IsEmailVerified);
        }
    }
}