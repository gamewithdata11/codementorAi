using System.Net;
using CodeMentorAI.Data;
using CodeMentorAI.Models;
using CodeMentorAI.Services;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CodeMentorAI.Tests.Integration
{
    public class SuccessfulEmailVerificationIntegrationTests
        : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly CustomWebApplicationFactory _factory;
        private readonly HttpClient _client;

        public SuccessfulEmailVerificationIntegrationTests(
            CustomWebApplicationFactory factory)
        {
            _factory = factory;
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task Verify_ShouldVerifyAccount_WhenTokenIsValid()
        {
            // Arrange
            using var scope = _factory.Services.CreateScope();

            var db = scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var token = "valid-verification-token";

            var student = new Student
            {
                FullName = "Valid Verification Student",
                Email = $"valid_{Guid.NewGuid()}@test.com",
                IsEmailVerified = false,
                EmailVerificationTokenHash =
                    PasswordResetTokenHelper.HashToken(token),
                EmailVerificationTokenExpiresAt =
                    DateTime.UtcNow.AddMinutes(30)
            };

            db.Students.Add(student);
            await db.SaveChangesAsync();

            // Act
            var response = await _client.GetAsync(
                $"api/EmailVerification/verify" +
                $"?email={Uri.EscapeDataString(student.Email)}" +
                $"&token={Uri.EscapeDataString(token)}");

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            // Reload student from database
            await db.Entry(student).ReloadAsync();

            Assert.True(student.IsEmailVerified);
            Assert.Null(student.EmailVerificationTokenHash);
            Assert.Null(student.EmailVerificationTokenExpiresAt);
        }
    }
}