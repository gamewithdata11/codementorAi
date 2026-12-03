using CodeMentorAI.Data;
using CodeMentorAI.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Xunit;

namespace CodeMentorAI.Tests.Integration
{
    public class SubmissionValidationIntegrationTests
    {
        [Fact]
        public async Task SubmitCode_ShouldReturnBadRequest_WhenCodeIsMissing()
        {
            // Arrange
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            using var scope = factory.Services.CreateScope();
            var context = scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var student = new Student
            {
                FullName = "Validation Student",
                Email = "validation@test.com",
                IsEmailVerified = true,
                CreatedAt = DateTime.UtcNow
            };

            student.PasswordHash = new PasswordHasher<Student>()
                .HashPassword(student, "TestPassword123!");

            context.Students.Add(student);
            await context.SaveChangesAsync();

            var loginResponse = await client.PostAsJsonAsync(
                "/api/Auth/login",
                new
                {
                    email = "validation@test.com",
                    password = "TestPassword123!"
                });

            var loginData = await loginResponse.Content
                .ReadFromJsonAsync<LoginResponse>();

            Assert.NotNull(loginData);

            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer", loginData!.Token);

            // Act
            var response = await client.PostAsJsonAsync(
                "/api/Submissions",
                new
                {
                    code = "",
                    language = "C#",
                    topic = "Basics"
                });

            // Assert
            Assert.Equal(HttpStatusCode.BadRequest,
                response.StatusCode);
        }

        [Fact]
        public async Task SubmitCode_ShouldReturnBadRequest_WhenCodeExceedsLimit()
        {
            // Arrange
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            using var scope = factory.Services.CreateScope();
            var context = scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var student = new Student
            {
                FullName = "Validation Student",
                Email = "validation2@test.com",
                IsEmailVerified = true,
                CreatedAt = DateTime.UtcNow
            };

            student.PasswordHash = new PasswordHasher<Student>()
                .HashPassword(student, "TestPassword123!");

            context.Students.Add(student);
            await context.SaveChangesAsync();

            var loginResponse = await client.PostAsJsonAsync(
                "/api/Auth/login",
                new
                {
                    email = "validation2@test.com",
                    password = "TestPassword123!"
                });

            var loginData = await loginResponse.Content
                .ReadFromJsonAsync<LoginResponse>();

            Assert.NotNull(loginData);

            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer", loginData!.Token);

            // Act
            var response = await client.PostAsJsonAsync(
                "/api/Submissions",
                new
                {
                    code = new string('A', 10001),
                    language = "C#",
                    topic = "Basics"
                });

            // Assert
            Assert.Equal(HttpStatusCode.BadRequest,
                response.StatusCode);
        }

        private class LoginResponse
        {
            public string Token { get; set; } = string.Empty;
        }
    }
}