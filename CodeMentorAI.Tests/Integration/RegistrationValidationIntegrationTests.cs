
using CodeMentorAI.Data;
using CodeMentorAI.Models;
using CodeMentorAI.Tests.Integration;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace CodeMentorAI.Tests.Integration
{
    public class RegistrationValidationIntegrationTests
    {
        [Fact]
        public async Task Register_MissingFullName_ReturnsBadRequest()
        {
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            var request = new
            {
                fullName = "",
                email = "student@example.com",
                password = "Password123"
            };

            var response = await client.PostAsJsonAsync(
                "/api/Auth/register", request);

            Assert.Equal(
                HttpStatusCode.BadRequest,
                response.StatusCode);
        }

        [Fact]
        public async Task Register_InvalidEmail_ReturnsBadRequest()
        {
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            var request = new
            {
                fullName = "Test Student",
                email = "invalid-email",
                password = "Password123"
            };

            var response = await client.PostAsJsonAsync(
                "/api/Auth/register", request);

            Assert.Equal(
                HttpStatusCode.BadRequest,
                response.StatusCode);
        }

        [Fact]
        public async Task Register_ShortPassword_ReturnsBadRequest()
        {
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            var request = new
            {
                fullName = "Test Student",
                email = "student@example.com",
                password = "123"
            };

            var response = await client.PostAsJsonAsync(
                "/api/Auth/register", request);

            Assert.Equal(
                HttpStatusCode.BadRequest,
                response.StatusCode);
        }
        [Fact]
        public async Task Register_ExistingEmail_ReturnsBadRequest()
        {
            using var factory = new CustomWebApplicationFactory();

            // Seed an existing student
            using (var scope = factory.Services.CreateScope())
            {
                var context = scope.ServiceProvider
                    .GetRequiredService<AppDbContext>();

                context.Students.Add(new Student
                {
                    FullName = "Existing Student",
                    Email = "student@example.com",
                    PasswordHash = "test-hash",
                    CreatedAt = DateTime.UtcNow,
                    IsEmailVerified = false
                });

                await context.SaveChangesAsync();
            }

            using var client = factory.CreateClient();

            var request = new
            {
                fullName = "New Student",
                email = "student@example.com",
                password = "Password123"
            };

            var response = await client.PostAsJsonAsync(
                "/api/Auth/register", request);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

            var body = await response.Content.ReadAsStringAsync();

            Assert.Contains("Email already registered.", body);
        }
    }
}
