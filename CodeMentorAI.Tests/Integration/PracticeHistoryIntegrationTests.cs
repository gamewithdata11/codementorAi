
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
    public class PracticeHistoryIntegrationTests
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

            context.Students.AddRange(
                new Student
                {
                    StudentId = 1,
                    FullName = "Student One",
                    Email = "student1@test.com",
                    PasswordHash = hasher.HashPassword(
                        null!, "TestPassword123"),
                    CreatedAt = DateTime.UtcNow
                },
                new Student
                {
                    StudentId = 2,
                    FullName = "Student Two",
                    Email = "student2@test.com",
                    PasswordHash = hasher.HashPassword(
                        null!, "TestPassword123"),
                    CreatedAt = DateTime.UtcNow
                });

            await context.SaveChangesAsync();
        }

        private static async Task SeedPracticeHistoryAsync(
            CustomWebApplicationFactory factory)
        {
            using var scope = factory.Services.CreateScope();

            var context = scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            context.Submissions.AddRange(
                new Submission
                {
                    SubmissionId = 1,
                    StudentId = 1,
                    Code = "Console.WriteLine(1);",
                    Language = "C#",
                    Topic = "OOP",
                    SubmittedAt = DateTime.UtcNow.AddDays(-3)
                },
                new Submission
                {
                    SubmissionId = 2,
                    StudentId = 1,
                    Code = "print(2)",
                    Language = "Python",
                    Topic = "Loops",
                    SubmittedAt = DateTime.UtcNow.AddDays(-2)
                },
                new Submission
                {
                    SubmissionId = 3,
                    StudentId = 2,
                    Code = "System.out.println(3);",
                    Language = "Java",
                    Topic = "Arrays",
                    SubmittedAt = DateTime.UtcNow
                });

            await context.SaveChangesAsync();

            context.Reviews.AddRange(
                new Review
                {
                    ReviewId = 1,
                    SubmissionId = 1,
                    Score = 80,
                    Feedback = "Good",
                    ReviewedAt = DateTime.UtcNow.AddDays(-2)
                },
                new Review
                {
                    ReviewId = 2,
                    SubmissionId = 2,
                    Score = 95,
                    Feedback = "Excellent",
                    ReviewedAt = DateTime.UtcNow.AddDays(-1)
                },
                new Review
                {
                    ReviewId = 3,
                    SubmissionId = 3,
                    Score = 70,
                    Feedback = "Other student review",
                    ReviewedAt = DateTime.UtcNow
                });

            await context.SaveChangesAsync();
        }

        // TEST 1: Unauthorized access
        [Fact]
        public async Task PracticeHistory_WithoutJwt_ReturnsUnauthorized()
        {
            using var factory = new CustomWebApplicationFactory();
            using var client = factory.CreateClient();

            var response = await client.GetAsync(
                "/api/PracticeHistory");

            Assert.Equal(
                HttpStatusCode.Unauthorized,
                response.StatusCode);
        }

        // TEST 2: Retrieve practice history
        [Fact]
        public async Task PracticeHistory_WithValidJwt_ReturnsHistory()
        {
            using var factory = new CustomWebApplicationFactory();

            await SeedStudentsAsync(factory);
            await SeedPracticeHistoryAsync(factory);

            using var client = factory.CreateClient();

            var token = CreateJwtToken(1);

            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            var response = await client.GetAsync(
                "/api/PracticeHistory");

            Assert.Equal(
                HttpStatusCode.OK,
                response.StatusCode);

            var responseBody =
                await response.Content.ReadAsStringAsync();

            using var json = JsonDocument.Parse(responseBody);

            var history = json.RootElement;

            Assert.Equal(2, history.GetArrayLength());

            // Newest review should appear first
            Assert.Equal(
                2,
                history[0].GetProperty("submissionId").GetInt32());

            Assert.Equal(
                "Python",
                history[0].GetProperty("language").GetString());

            Assert.Equal(
                95,
                history[0].GetProperty("score").GetInt32());

            Assert.Equal(
                1,
                history[1].GetProperty("submissionId").GetInt32());

            Assert.Equal(
                "C#",
                history[1].GetProperty("language").GetString());
        }

        // TEST 3: Empty practice history
        [Fact]
        public async Task PracticeHistory_WithNoHistory_ReturnsEmptyArray()
        {
            using var factory = new CustomWebApplicationFactory();

            await SeedStudentsAsync(factory);

            using var client = factory.CreateClient();

            var token = CreateJwtToken(1);

            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            var response = await client.GetAsync(
                "/api/PracticeHistory");

            Assert.Equal(
                HttpStatusCode.OK,
                response.StatusCode);

            var responseBody =
                await response.Content.ReadAsStringAsync();

            using var json = JsonDocument.Parse(responseBody);

            Assert.Equal(
                0,
                json.RootElement.GetArrayLength());
        }

        // TEST 4: Student data isolation
        [Fact]
        public async Task PracticeHistory_ReturnsOnlyAuthenticatedStudentsHistory()
        {
            using var factory = new CustomWebApplicationFactory();

            await SeedStudentsAsync(factory);
            await SeedPracticeHistoryAsync(factory);

            using var client = factory.CreateClient();

            var token = CreateJwtToken(1);

            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            var response = await client.GetAsync(
                "/api/PracticeHistory");

            Assert.Equal(
                HttpStatusCode.OK,
                response.StatusCode);

            var responseBody =
                await response.Content.ReadAsStringAsync();

            using var json = JsonDocument.Parse(responseBody);

            foreach (var item in json.RootElement.EnumerateArray())
            {
                Assert.NotEqual(
                    3,
                    item.GetProperty("submissionId").GetInt32());

                Assert.NotEqual(
                    "Java",
                    item.GetProperty("language").GetString());
            }
        }
    }
}
