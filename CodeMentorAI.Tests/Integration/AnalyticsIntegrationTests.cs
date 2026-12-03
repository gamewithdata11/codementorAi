
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Text.Json;

using CodeMentorAI.Data;
using CodeMentorAI.Models;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

using Xunit;

namespace CodeMentorAI.Tests.Integration
{
    public class AnalyticsIntegrationTests
    {
        private const string TestJwtKey =
            "integration-test-key-12345678901234567890";

        private const string TestIssuer =
            "CodeMentorAI.Tests";

        private const string TestAudience =
            "CodeMentorAI.Tests";

        private static string CreateJwtToken(int studentId)
        {
            var claims = new[]
            {
                new Claim(
                    ClaimTypes.NameIdentifier,
                    studentId.ToString()),

                new Claim("TokenVersion", "0")
            };

            var key = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(TestJwtKey));

            var credentials = new SigningCredentials(
                key,
                SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: TestIssuer,
                audience: TestAudience,
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(10),
                signingCredentials: credentials);

            return new JwtSecurityTokenHandler()
                .WriteToken(token);
        }

        private static async Task SeedStudentsAsync(
            CustomWebApplicationFactory factory)
        {
            using var scope = factory.Services.CreateScope();

            var context = scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var hasher = new PasswordHasher<Student>();

            var students = new[]
            {
                new Student
                {
                    StudentId = 1,
                    FullName = "Analytics Test Student",
                    Email = "analytics@test.com",
                    PasswordHash = hasher.HashPassword(
                        null!, "TestPassword123"),
                    CreatedAt = DateTime.UtcNow
                },
                new Student
                {
                    StudentId = 2,
                    FullName = "Other Test Student",
                    Email = "other@test.com",
                    PasswordHash = hasher.HashPassword(
                        null!, "TestPassword123"),
                    CreatedAt = DateTime.UtcNow
                }
            };

            context.Students.AddRange(students);

            await context.SaveChangesAsync();
        }

        private static async Task SeedAnalyticsDataAsync(
            CustomWebApplicationFactory factory)
        {
            using var scope = factory.Services.CreateScope();

            var context = scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var submissions = new[]
            {
                new Submission
                {
                    SubmissionId = 1,
                    StudentId = 1,
                    Code = "Console.WriteLine(1);",
                    Language = "C#",
                    Topic = "C#",
                    SubmittedAt = DateTime.UtcNow.AddDays(-3)
                },
                new Submission
                {
                    SubmissionId = 2,
                    StudentId = 1,
                    Code = "print(2)",
                    Language = "Python",
                    Topic = "Python",
                    SubmittedAt = DateTime.UtcNow.AddDays(-2)
                },
                new Submission
                {
                    SubmissionId = 3,
                    StudentId = 1,
                    Code = "Console.WriteLine(3);",
                    Language = "C#",
                    Topic = "C#",
                    SubmittedAt = DateTime.UtcNow.AddDays(-1)
                },
                new Submission
                {
                    SubmissionId = 4,
                    StudentId = 2,
                    Code = "Other student's code",
                    Language = "C#",
                    Topic = "C#",
                    SubmittedAt = DateTime.UtcNow
                }
            };

            context.Submissions.AddRange(submissions);

            await context.SaveChangesAsync();

            var reviews = new[]
            {
                new Review
                {
                    ReviewId = 1,
                    SubmissionId = 1,
                    Score = 80,
                    Feedback = "Good work",
                    Strengths = "Correct logic",
                    Improvements = "Improve efficiency",
                    ReviewedAt = DateTime.UtcNow.AddDays(-2)
                },
                new Review
                {
                    ReviewId = 2,
                    SubmissionId = 2,
                    Score = 100,
                    Feedback = "Excellent work",
                    Strengths = "Excellent solution",
                    Improvements = "None",
                    ReviewedAt = DateTime.UtcNow.AddDays(-1)
                },
                new Review
                {
                    ReviewId = 3,
                    SubmissionId = 4,
                    Score = 20,
                    Feedback = "Other student's review",
                    Strengths = "None",
                    Improvements = "Practice more",
                    ReviewedAt = DateTime.UtcNow
                }
            };

            context.Reviews.AddRange(reviews);

            await context.SaveChangesAsync();
        }

        // TEST 1: Unauthorized access
        [Fact]
        public async Task Analytics_WithoutJwt_ReturnsUnauthorized()
        {
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            var response = await client.GetAsync("/api/Analytics");

            Assert.Equal(
                HttpStatusCode.Unauthorized,
                response.StatusCode);
        }

        // TEST 2: Analytics calculations with student data
        [Fact]
        public async Task Analytics_WithValidJwt_ReturnsCorrectStatistics()
        {
            using var factory = new CustomWebApplicationFactory();

            await SeedStudentsAsync(factory);
            await SeedAnalyticsDataAsync(factory);

            using var client = factory.CreateClient();

            var token = CreateJwtToken(1);

            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            var response = await client.GetAsync("/api/Analytics");

            Assert.Equal(
                HttpStatusCode.OK,
                response.StatusCode);

            var responseBody =
                await response.Content.ReadAsStringAsync();

            using var json = JsonDocument.Parse(responseBody);

            var root = json.RootElement;

            Assert.Equal(
                "Student analytics retrieved successfully!",
                root.GetProperty("message").GetString());

            var overall = root.GetProperty("overallPerformance");

            Assert.Equal(
                3,
                overall.GetProperty("totalAttempts").GetInt32());

            Assert.Equal(
                2,
                overall.GetProperty("totalReviews").GetInt32());

            Assert.Equal(
                90,
                overall.GetProperty("averageScore").GetDouble());

            Assert.Equal(
                100,
                overall.GetProperty("highestScore").GetInt32());

            Assert.Equal(
                80,
                overall.GetProperty("lowestScore").GetInt32());

            var topics = root.GetProperty("topicPerformance");

            Assert.Equal(2, topics.GetArrayLength());

            var recent = root.GetProperty("recentPerformance");

            Assert.Equal(2, recent.GetArrayLength());
        }

        // TEST 3: Analytics when student has no data
        [Fact]
        public async Task Analytics_WithNoData_ReturnsZeroStatistics()
        {
            using var factory = new CustomWebApplicationFactory();

            await SeedStudentsAsync(factory);

            using var client = factory.CreateClient();

            var token = CreateJwtToken(1);

            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            var response = await client.GetAsync("/api/Analytics");

            Assert.Equal(
                HttpStatusCode.OK,
                response.StatusCode);

            var responseBody =
                await response.Content.ReadAsStringAsync();

            using var json = JsonDocument.Parse(responseBody);

            var overall = json.RootElement
                .GetProperty("overallPerformance");

            Assert.Equal(
                0,
                overall.GetProperty("totalAttempts").GetInt32());

            Assert.Equal(
                0,
                overall.GetProperty("totalReviews").GetInt32());

            Assert.Equal(
                0,
                overall.GetProperty("averageScore").GetDouble());

            Assert.Equal(
                0,
                overall.GetProperty("highestScore").GetInt32());

            Assert.Equal(
                0,
                overall.GetProperty("lowestScore").GetInt32());

            Assert.Empty(
                json.RootElement.GetProperty("topicPerformance")
                    .EnumerateArray());

            Assert.Empty(
                json.RootElement.GetProperty("recentPerformance")
                    .EnumerateArray());
        }
    }
}
