using System.Net;
using System.Net.Http.Json;
using CodeMentorAI.Data;
using CodeMentorAI.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CodeMentorAI.Tests.Integration
{
    public class WrongPasswordLoginIntegrationTests
        : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly CustomWebApplicationFactory _factory;
        private readonly HttpClient _client;

        public WrongPasswordLoginIntegrationTests(
            CustomWebApplicationFactory factory)
        {
            _factory = factory;
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task Login_ShouldReject_WhenPasswordIsIncorrect()
        {
            // Arrange
            using var scope = _factory.Services.CreateScope();

            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var student = new Student
            {
                FullName = "Verified Student",
                Email = $"wrongpass_{Guid.NewGuid()}@test.com",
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
                    Password = "WrongPassword@123"
                });

            // Assert
            Assert.NotEqual(
                HttpStatusCode.OK,
                response.StatusCode);

            Assert.False(response.IsSuccessStatusCode);
        }
    }
}