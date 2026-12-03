using CodeMentorAI.Data;
using CodeMentorAI.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Xunit;

namespace CodeMentorAI.Tests.Integration
{
    public class ValidTokenIntegrationTests
    {
        [Fact]
        public async Task Dashboard_ShouldReturnSuccess_WhenValidTokenProvided()
        {
            // Arrange
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            using var scope = factory.Services.CreateScope();

            var context = scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var student = new Student
            {
                FullName = "Integration Test Student",
                Email = "integration@test.com",
                IsEmailVerified = true,
                CreatedAt = DateTime.UtcNow
            };

            var passwordHasher = new PasswordHasher<Student>();

            student.PasswordHash = passwordHasher.HashPassword(
                student,
                "TestPassword123!"
            );

            context.Students.Add(student);
            await context.SaveChangesAsync();

            // Act: Login
            var loginResponse = await client.PostAsJsonAsync(
                "/api/Auth/login",
                new
                {
                    email = "integration@test.com",
                    password = "TestPassword123!"
                });

            Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

            var loginData = await loginResponse.Content
                .ReadFromJsonAsync<LoginResponse>();

            Assert.NotNull(loginData);
            Assert.NotNull(loginData.Token);

            // Act: Access protected Dashboard
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    loginData.Token
                );

            var dashboardResponse =
                await client.GetAsync("/api/Dashboard");

            // Assert
            Assert.Equal(
                HttpStatusCode.OK,
                dashboardResponse.StatusCode);
        }

        private class LoginResponse
        {
            public string Token { get; set; } = string.Empty;
        }
    }
}