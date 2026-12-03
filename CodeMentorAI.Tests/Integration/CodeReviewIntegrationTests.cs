using CodeMentorAI.Data;
using CodeMentorAI.DTOs;
using CodeMentorAI.Models;
using CodeMentorAI.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace CodeMentorAI.Tests.Integration
{
    public class CodeReviewIntegrationTests
    {
        private class FakeCodeReviewService : ICodeReviewService
        {
            public Task<CodeReviewResult> ReviewCodeAsync(
                string code,
                string language,
                string? topic,
                CancellationToken cancellationToken = default)
            {
                return Task.FromResult(new CodeReviewResult
                {
                    Score = 90,
                    Feedback = "Excellent code.",
                    Strengths = "Good structure.",
                    Improvements = "Add comments.",
                    CorrectedCode = code,
                    CorrectionExplanation = "Minor improvements suggested."
                });
            }
        }

        private class CodeReviewTestFactory
            : CustomWebApplicationFactory
        {
            protected override void ConfigureWebHost(
                IWebHostBuilder builder)
            {
                base.ConfigureWebHost(builder);

                builder.ConfigureTestServices(services =>
                {
                    services.RemoveAll<ICodeReviewService>();

                    services.AddScoped<ICodeReviewService,
                        FakeCodeReviewService>();
                });
            }
        }

        private async Task<Student> CreateStudent(
            AppDbContext context,
            string email)
        {
            var student = new Student
            {
                FullName = "Review Test Student",
                Email = email,
                IsEmailVerified = true,
                CreatedAt = DateTime.UtcNow
            };

            var passwordHasher = new PasswordHasher<Student>();

            student.PasswordHash = passwordHasher.HashPassword(
                student, "TestPassword123!");

            context.Students.Add(student);
            await context.SaveChangesAsync();

            return student;
        }

        private async Task<string> Login(
            HttpClient client,
            string email)
        {
            var response = await client.PostAsJsonAsync(
                "/api/Auth/login",
                new
                {
                    email = email,
                    password = "TestPassword123!"
                });

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var loginData = await response.Content
                .ReadFromJsonAsync<LoginResponse>();

            Assert.NotNull(loginData);

            return loginData!.Token;
        }

        private class LoginResponse
        {
            public string Token { get; set; } = string.Empty;
        }

        [Fact]
        public async Task ReviewSubmission_ShouldSaveReviewAndUpdateSkill()
        {
            // Arrange
            using var factory = new CodeReviewTestFactory();
            using var client = factory.CreateClient();
            using var scope = factory.Services.CreateScope();

            var context = scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var student = await CreateStudent(
                context, "review@test.com");

            var submission = new Submission
            {
                StudentId = student.StudentId,
                Code = "Console.WriteLine(\"Hello\");",
                Language = "C#",
                Topic = "C# Basics"
            };

            context.Submissions.Add(submission);
            await context.SaveChangesAsync();

            var token = await Login(client, "review@test.com");

            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            // Act
            var response = await client.PostAsync(
                $"/api/CodeReview/{submission.SubmissionId}",
                null);

            // Assert: API response
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var responseJson =
                await response.Content.ReadAsStringAsync();

            using var document = JsonDocument.Parse(responseJson);
            var root = document.RootElement;

            Assert.Equal(
                "AI code review completed successfully!",
                root.GetProperty("message").GetString());

            Assert.Equal(
                90,
                root.GetProperty("score").GetInt32());

            // Assert: Review saved
            var savedReview = await context.Reviews
                .FirstOrDefaultAsync(
                    r => r.SubmissionId == submission.SubmissionId);

            Assert.NotNull(savedReview);
            Assert.Equal(90, savedReview.Score);
            Assert.Equal("Excellent code.", savedReview.Feedback);

            // Assert: Student skill created
            var skill = await context.StudentSkills
                .FirstOrDefaultAsync(s =>
                    s.StudentId == student.StudentId &&
                    s.Topic == "C# Basics");

            Assert.NotNull(skill);
            Assert.Equal(1, skill.TotalAttempts);
            Assert.Equal(90, skill.AverageScore);
        }

        [Fact]
        public async Task ReviewSubmission_ShouldReturnNotFound_WhenSubmissionBelongsToAnotherStudent()
        {
            // Arrange
            using var factory = new CodeReviewTestFactory();
            using var client = factory.CreateClient();
            using var scope = factory.Services.CreateScope();

            var context = scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var student1 = await CreateStudent(
                context, "owner1@test.com");

            var student2 = await CreateStudent(
                context, "owner2@test.com");

            var submission = new Submission
            {
                StudentId = student2.StudentId,
                Code = "Unauthorized code",
                Language = "Python",
                Topic = "ML"
            };

            context.Submissions.Add(submission);
            await context.SaveChangesAsync();

            // Login as Student 1
            var token = await Login(client, "owner1@test.com");

            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            // Act
            var response = await client.PostAsync(
                $"/api/CodeReview/{submission.SubmissionId}",
                null);

            // Assert
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

            // Verify no review was created for the other student's submission
            var reviewExists = await context.Reviews
                .AnyAsync(r =>
                    r.SubmissionId == submission.SubmissionId);

            Assert.False(reviewExists);
        }
    }
}