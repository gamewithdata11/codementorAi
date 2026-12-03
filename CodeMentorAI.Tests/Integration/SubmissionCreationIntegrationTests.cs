using Microsoft.EntityFrameworkCore;
using CodeMentorAI.Data;
using CodeMentorAI.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace CodeMentorAI.Tests.Integration
{
    public class SubmissionCreationIntegrationTests
    {
        [Fact]
        public async Task SubmitCode_ShouldSaveSubmissionForAuthenticatedStudent()
        {
            // Arrange
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            using var scope = factory.Services.CreateScope();
            var context = scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var passwordHasher = new PasswordHasher<Student>();

            var student = new Student
            {
                FullName = "Submission Test Student",
                Email = "submit@test.com",
                IsEmailVerified = true,
                CreatedAt = DateTime.UtcNow
            };

            student.PasswordHash = passwordHasher.HashPassword(
                student, "TestPassword123!");

            context.Students.Add(student);
            await context.SaveChangesAsync();

            // Login
            var loginResponse = await client.PostAsJsonAsync(
                "/api/Auth/login",
                new
                {
                    email = "submit@test.com",
                    password = "TestPassword123!"
                });

            Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

            var loginData = await loginResponse.Content
                .ReadFromJsonAsync<LoginResponse>();

            Assert.NotNull(loginData);

            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer", loginData!.Token);

            // Act: Submit code
            var submissionRequest = new
            {
                Code = "Console.WriteLine(\"Hello World\");",
                Language = "C#",
                Topic = "Basics"
            };

            var response = await client.PostAsJsonAsync(
                "/api/Submissions",
                submissionRequest);

            // Assert: API response
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var responseJson = await response.Content.ReadAsStringAsync();

            using var document = JsonDocument.Parse(responseJson);
            var root = document.RootElement;

            Assert.Equal(
                "Code submitted successfully!",
                root.GetProperty("message").GetString());

            Assert.Equal(
                student.StudentId,
                root.GetProperty("studentId").GetInt32());

            // Assert: Submission saved in database
            var savedSubmission = await context.Submissions
                .FirstOrDefaultAsync(s =>
                    s.StudentId == student.StudentId);

            Assert.NotNull(savedSubmission);
            Assert.Equal(
                submissionRequest.Code,
                savedSubmission.Code);

            Assert.Equal(
                submissionRequest.Language,
                savedSubmission.Language);

            Assert.Equal(
                submissionRequest.Topic,
                savedSubmission.Topic);
        }

        private class LoginResponse
        {
            public string Token { get; set; } = string.Empty;
        }
    }
}