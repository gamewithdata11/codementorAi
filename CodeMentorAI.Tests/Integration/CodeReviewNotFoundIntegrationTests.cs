using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using CodeMentorAI.Models;
using CodeMentorAI.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CodeMentorAI.Tests.Integration
{
    public class CodeReviewNotFoundIntegrationTests
        : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly CustomWebApplicationFactory _factory;
        private readonly HttpClient _client;

        public CodeReviewNotFoundIntegrationTests(
            CustomWebApplicationFactory factory)
        {
            _factory = factory;
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task CodeReview_ShouldReturnNotFound_WhenSubmissionDoesNotExist()
        {
            using var scope = _factory.Services.CreateScope();

            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var student = new Student
            {
                FullName = "Test Student",
                Email = "notfound@test.com",
                IsEmailVerified = true
            };

            student.PasswordHash =
                new PasswordHasher<Student>().HashPassword(student, "Test@123");

            db.Students.Add(student);
            await db.SaveChangesAsync();

            var loginResponse = await _client.PostAsJsonAsync(
                "api/Auth/login",
                new
                {
                    Email = student.Email,
                    Password = "Test@123"
                });

            loginResponse.EnsureSuccessStatusCode();

            var loginData = await loginResponse.Content
                .ReadFromJsonAsync<LoginResponse>();

            _client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", loginData!.Token);

            var response = await _client.PostAsync(
                "api/CodeReview/999999",
                null);

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        private class LoginResponse
        {
            public string Token { get; set; } = string.Empty;
        }
    }
}