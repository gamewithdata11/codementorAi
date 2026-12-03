using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CodeMentorAI.Data;
using CodeMentorAI.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CodeMentorAI.Tests.Integration
{
    public class SuccessfulLoginIntegrationTests
        : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly CustomWebApplicationFactory _factory;
        private readonly HttpClient _client;

        public SuccessfulLoginIntegrationTests(
            CustomWebApplicationFactory factory)
        {
            _factory = factory;
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task Login_ShouldReturnJwtToken_WhenCredentialsAreValid()
        {
            // Arrange
            using var scope = _factory.Services.CreateScope();

            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var student = new Student
            {
                FullName = "Login Test Student",
                Email = $"successlogin_{Guid.NewGuid()}@test.com",
                IsEmailVerified = true
            };

            student.PasswordHash =
                new PasswordHasher<Student>().HashPassword(
                    student, "CorrectPassword@123");

            db.Students.Add(student);
            await db.SaveChangesAsync();

            // Act
            var response = await _client.PostAsJsonAsync(
                "api/Auth/login",
                new
                {
                    Email = student.Email,
                    Password = "CorrectPassword@123"
                });

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var json = await response.Content.ReadAsStringAsync();

            using var document = JsonDocument.Parse(json);

            Assert.True(
                document.RootElement.TryGetProperty(
                    "token", out var tokenElement));

            Assert.False(string.IsNullOrWhiteSpace(
                tokenElement.GetString()));
        }
    }
}