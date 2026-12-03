using System.Net;
using System.Net.Http.Json;
using CodeMentorAI.Data;
using CodeMentorAI.Models;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CodeMentorAI.Tests.Integration
{
    public class ResendVerificationAlreadyVerifiedIntegrationTests
        : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly CustomWebApplicationFactory _factory;
        private readonly HttpClient _client;

        public ResendVerificationAlreadyVerifiedIntegrationTests(
            CustomWebApplicationFactory factory)
        {
            _factory = factory;
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task Resend_ShouldReturnOk_WhenEmailAlreadyVerified()
        {
            // Arrange
            using var scope = _factory.Services.CreateScope();

            var db = scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var student = new Student
            {
                FullName = "Verified Resend Student",
                Email = $"resend_verified_{Guid.NewGuid()}@test.com",
                IsEmailVerified = true
            };

            db.Students.Add(student);
            await db.SaveChangesAsync();

            var request = new
            {
                Email = student.Email
            };

            // Act
            var response = await _client.PostAsJsonAsync(
                "api/EmailVerification/resend",
                request);

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
    }
}