using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CodeMentorAI.Data;
using CodeMentorAI.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CodeMentorAI.Tests.Integration
{
    public class LoginTokenDashboardIntegrationTests
        : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly CustomWebApplicationFactory _factory;
        private readonly HttpClient _client;

        public LoginTokenDashboardIntegrationTests(
            CustomWebApplicationFactory factory)
        {
            _factory = factory;
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task LoginToken_ShouldAccessProtectedDashboard()
        {
            // Arrange
            using var scope = _factory.Services.CreateScope();

            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var student = new Student
            {
                FullName = "Dashboard Test Student",
                Email = $"dashboard_{Guid.NewGuid()}@test.com",
                IsEmailVerified = true
            };

            student.PasswordHash =
                new PasswordHasher<Student>().HashPassword(
                    student, "CorrectPassword@123");

            db.Students.Add(student);
            await db.SaveChangesAsync();

            // Act: Login
            var loginResponse = await _client.PostAsJsonAsync(
                "api/Auth/login",
                new
                {
                    Email = student.Email,
                    Password = "CorrectPassword@123"
                });

            Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

            var loginJson =
                await loginResponse.Content.ReadAsStringAsync();

            using var document = JsonDocument.Parse(loginJson);

            var token = document.RootElement
                .GetProperty("token")
                .GetString();

            Assert.False(string.IsNullOrWhiteSpace(token));

            // Act: Access protected Dashboard
            _client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            var dashboardResponse =
                await _client.GetAsync("api/Dashboard");

            // Assert
            Assert.Equal(
                HttpStatusCode.OK,
                dashboardResponse.StatusCode);
        }
    }
}